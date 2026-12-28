using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Dodgeball as one of the game's own modes, running on the server.
    ///
    /// A match is a series of rounds. Get hit by a ball an opponent threw, or cross the centre line or
    /// your back line, and you are out: you watch until a teammate scores in the other team's goal,
    /// which brings back whoever has been out the longest. Get your stick on a shot and tip it into your
    /// own net, and whoever shot it is out instead. The last team with someone standing takes the round.
    /// If the clock runs out first it is sudden death: nobody comes back, and the court closes in, first
    /// from behind up to the dotted lines and then from all around, until only the centre circle is left.
    ///
    /// Rounds use the game's own phases: FaceOff (lined up), Play, BlueScore/RedScore (round won) or
    /// Intermission (round drawn). The period number is the round, and overtime is sudden death.
    /// </summary>
    public sealed partial class DodgeballGameMode : PublicGameMode<DodgeballConfig>
    {
        public const string ModeName = "dodgeball";

        // What the referee does to things past a line, in m/s².
        private const float PlayerPushback = 12f;
        private const float BallPushback = 1.5f;
        private const float BallRecall = 8f, RecallInside = 0.5f;    // the same in sudden death
        private const float BehindGoal = 41.5f;
        private const float OutOfBounds = 60f;

        // How often the face-off starts over for a team with nobody in position, before giving up.
        private const int MaxFaceOffsWaited = 5;

        private static readonly PlayerTeam[] Teams = { PlayerTeam.Blue, PlayerTeam.Red };

        private sealed class Tally
        {
            public int Hits;
            public int Revives;
        }

        /// <summary>Whose ball it is, and the opponent whose shot it was if they only just got a stick on it.</summary>
        private struct Throw
        {
            public Player By;
            public Player TippedFrom;
            public float TippedAt;
        }

        /// <summary>A ball that touched someone. It is judged after the physics step, see <see cref="Flight"/>.</summary>
        private struct Touch
        {
            public Puck Ball;
            public Player Player;
            public Player Thrower;
            public Vector3 Velocity;
            public Vector3 Where;
        }

        private readonly EventListener listener = new EventListener();
        private readonly Dictionary<PlayerPosition, Vector3> hockeyStarts = new Dictionary<PlayerPosition, Vector3>();
        private readonly Dictionary<Puck, Throw> throws = new Dictionary<Puck, Throw>();
        private readonly List<Touch> touches = new List<Touch>();
        private readonly Dictionary<Player, Tally> tallies = new Dictionary<Player, Tally>();
        private readonly List<Puck> toRecycle = new List<Puck>();

        private Court court;
        private Walls walls;
        private bool roundCheckDue;
        private bool stateDirty;
        private double closingSince;
        private bool sidesClosing;
        private bool clockStopped;
        private int faceOffsWaited;

        public DodgeballGameMode()
            : base("./dodgeball_game_mode_config.json", "--dodgeballGameModeConfigPath", "--dodgeballGameModeConfig", "PUCK_DODGEBALL_GAME_MODE_CONFIG")
        {
        }

        // The game's backend records matches as hockey.
        protected override bool CanCreateMatch => false;
        protected override bool HasWarmupPucks => false;

        internal bool InSuddenDeath => GameManager.Phase == GamePhase.Play && GameManager.IsOvertime;
        private float SuddenDeathSeconds => InSuddenDeath && closingSince > 0 ? (float)(Wire.Now - closingSince) : 0f;
        internal Area AreaNow => court.AreaAt(SuddenDeathSeconds);

        // ---- lifecycle ----

        // The first thing Initialize does that has both the level and the config, and still before warmup starts.
        protected override void HandleConfigLoaded()
        {
            base.HandleConfigLoaded();
            court = Court.From(Config);
            MoveStarts();
            walls = new Walls(Level);
            listener.Subscribe<PuckSpawned>(message => { if (!message.Puck.IsReplay) BallBody.MakeBall(message.Puck, Config.ballRadius, Config.ballBounciness); });
            listener.Subscribe<PlayerBodySpawned>(message => { if (message.PlayerBody.Player && !message.PlayerBody.Player.IsReplay) BallBody.AddLegs(message.PlayerBody); });
            PhysicsManager.OnAfterSimulate += Tick;
            PublishState(true);
        }

        public override bool Dispose()
        {
            if (!IsInitialized) return false;
            PhysicsManager.OnAfterSimulate -= Tick;
            listener.Dispose();
            GameManager.Server_StopSlowMotion();
            EventManager.Trigger<PucksDespawnRequested>();
            ResetRound();
            Knockdown.Clear();
            tallies.Clear();
            walls?.Remove();
            walls = null;
            foreach (var body in PlayerRegistry.GetPlayerBodies()) BallBody.RemoveLegs(body);
            foreach (var start in hockeyStarts)
                if (start.Key) start.Key.transform.position = start.Value;
            hockeyStarts.Clear();
            // Test bots go back to playing hockey.
            BotManager.Server_SetBotBehavior(BotManager.DefaultBehavior);
            PublishState(false);
            return base.Dispose();
        }

        /// <summary>
        /// Moves the hockey starting positions to where dodgeball wants them. The game spawns everyone
        /// from these, bots included. Only the server's copies move.
        /// </summary>
        private void MoveStarts()
        {
            foreach (var position in PlayerRegistry.GetPlayerPositions())
            {
                if (!PlayerUtils.IsPlayingTeam(position.Team)) continue;
                var start = position.transform.position;
                hockeyStarts[position] = start;
                // The goalie starts behind the back line, and a bot may still take the spot.
                float furthest = Mathf.Max(0f, court.BackLine - 2f);
                start.z = Court.Side(position.Team) * Mathf.Min(Mathf.Abs(start.z) + Config.spawnSetback, furthest);
                position.transform.position = start;
            }
        }

        // ---- match flow ----

        protected override void StartGame(GamePhase phase = GamePhase.Warmup)
        {
            ResetRound();
            tallies.Clear();
            var seats = SeatsToKeep();
            base.StartGame(phase);
            foreach (var seat in seats)
                if (!seat.Value.IsClaimed) seat.Value.Server_Claim(seat.Key);
        }

        protected override void ClearGameResult()
        {
            base.ClearGameResult();
            foreach (var player in PlayerRegistry.GetPlayers()) ShowTally(player);
        }

        protected override void HandleWarmupStarted()
        {
            base.HandleWarmupStarted();
            ResetRound();
            SpawnBalls();
        }

        protected override void HandleFaceOffStarted()
        {
            base.HandleFaceOffStarted();
            GameManager.Server_StopSlowMotion();
            ResetRound();
            SpawnBalls();
        }

        protected override void HandleFaceOffTimedOut()
        {
            var empty = Teams.Where(t => Fielded(t) == 0).ToList();
            if (empty.Count > 0)
            {
                // Someone still choosing a position should not cost their team the round.
                if (faceOffsWaited == 0)
                    Broadcast($"Waiting for {string.Join(" and ", empty.Select(TeamName))} to pick positions...");
                if (++faceOffsWaited > MaxFaceOffsWaited)
                {
                    faceOffsWaited = 0;
                    StartGame();
                    return;
                }
                GameManager.Server_SetGameState(null, Config.phaseDurationMap[GamePhase.FaceOff]);
                return;
            }
            faceOffsWaited = 0;
            GameManager.Server_SetGameState(GamePhase.Play, Config.phaseDurationMap[GamePhase.Play], isOvertime: false);
        }

        private int Fielded(PlayerTeam team) => PlayerRegistry.GetPlayersByTeam(team).Count(p => CanPlayerEnterPhase(p, PlayerPhase.Play));

        // Not the base: it drops the hockey puck. The balls are already on the line.
        protected override void HandlePlayStarted()
        {
        }

        protected override void HandlePlayTimedOut()
        {
            int blue = Standing(PlayerTeam.Blue), red = Standing(PlayerTeam.Red);
            if (!GameManager.IsOvertime && Config.suddenDeath)
            {
                // No clock from here: it goes on until one team has nobody left. Tick starts it again.
                GameManager.Server_StopTicking();
                clockStopped = true;
                sidesClosing = false;
                closingSince = Wire.Now;
                stateDirty = true;
                GameManager.Server_SetGameState(GamePhase.Play, 0, isOvertime: true);
                Level.Server_PlayHornSound();
                Broadcast("<b>Sudden death!</b> No more revivals. The back lines close in to the dotted lines, and after that everything does.");
                Announce(new GameEvent { What = Happening.SuddenDeath });
                return;
            }
            // Sudden death only gets here when a moderator skips it.
            EndRound(blue > red ? PlayerTeam.Blue : red > blue ? PlayerTeam.Red : PlayerTeam.None);
        }

        private void EndRound(PlayerTeam winner)
        {
            if (GameManager.Phase != GamePhase.Play) return;
            switch (winner)
            {
                case PlayerTeam.Blue:
                    GameManager.Server_SetGameState(GamePhase.BlueScore, Config.phaseDurationMap[GamePhase.BlueScore], blueScore: GameManager.BlueScore + 1);
                    break;
                case PlayerTeam.Red:
                    GameManager.Server_SetGameState(GamePhase.RedScore, Config.phaseDurationMap[GamePhase.RedScore], redScore: GameManager.RedScore + 1);
                    break;
                default:
                    GameManager.Server_SetGameState(GamePhase.Intermission, Config.phaseDurationMap[GamePhase.Intermission]);
                    Broadcast("Round drawn. Nobody gets the point.");
                    Announce(new GameEvent { What = Happening.RoundDrawn });
                    return;
            }
            UpdateGameResult();
            Broadcast($"{TeamName(winner)} wins the round! {Score(PlayerTeam.Blue)} - {Score(PlayerTeam.Red)}");
            Announce(new GameEvent { What = Happening.RoundWon, Team = winner });
        }

        // The base versions also time the cheer and the slow motion for a replay, and there is none.
        protected override void HandleBlueScoreStarted()
        {
            Level.Server_PlayCheerSound(Config.phaseDurationMap[GamePhase.BlueScore]);
            Level.Server_PlayRedGoalSound();
            Server_StartGoalSlowMotion();
        }

        protected override void HandleRedScoreStarted()
        {
            Level.Server_PlayCheerSound(Config.phaseDurationMap[GamePhase.RedScore]);
            Level.Server_PlayBlueGoalSound();
            Server_StartGoalSlowMotion();
        }

        protected override void HandleBlueScoreTimedOut() => NextRound();
        protected override void HandleRedScoreTimedOut() => NextRound();
        protected override void HandleIntermissionTimedOut() => NextRound();

        private void NextRound()
        {
            if (Mathf.Max(GameManager.BlueScore, GameManager.RedScore) >= Config.pointsToWin)
            {
                EndGame();
                return;
            }
            GameManager.Server_SetGameState(GamePhase.FaceOff, Config.phaseDurationMap[GamePhase.FaceOff], GameManager.Period + 1, isOvertime: false);
        }

        private void ResetRound()
        {
            ForgetWhoIsOut();
            foreach (var body in PlayerRegistry.GetPlayerBodies()) Knockdown.Forget(body);
            throws.Clear();
            touches.Clear();
            toRecycle.Clear();
            roundCheckDue = false;
            closingSince = 0;
            stateDirty = true;
        }

        // ---- players coming and going ----

        protected override void PreparePlayerForGamePhase(Player player, GamePhase gamePhase)
        {
            if (gamePhase == GamePhase.Play && player.Phase != PlayerPhase.Play && CanPlayerEnterPhase(player, PlayerPhase.Play)) WaitFromNow(player);
            else base.PreparePlayerForGamePhase(player, gamePhase);
        }

        protected override void HandlePlayerPositionClaimRequested(Player player, PlayerPosition position)
        {
            if (position.Role == PlayerRole.Goalie)
            {
                Server_SendErrorMessage(player, "There are no goalies in dodgeball. Pick another position.");
                return;
            }
            base.HandlePlayerPositionClaimRequested(player, position);
        }

        protected override void HandlePlayerTeamChanged(Player player, PlayerTeam oldPlayerTeam, PlayerTeam newPlayerTeam)
        {
            base.HandlePlayerTeamChanged(player, oldPlayerTeam, newPlayerTeam);
            StopWaiting(player);
            ShowTally(player);
        }

        protected override void HandlePlayerLeft(Player player)
        {
            base.HandlePlayerLeft(player);
            StopWaiting(player);
            tallies.Remove(player);
            protectedUntil.Remove(player);
            SendBotsHome(player);
        }

        protected override void HandlePlayerBodyDespawned(PlayerBody playerBody)
        {
            base.HandlePlayerBodyDespawned(playerBody);
            Knockdown.Forget(playerBody);
            roundCheckDue = true;
        }

        // ---- balls ----

        private void SpawnBalls()
        {
            int count = Mathf.Max(1, Config.ballCount);
            const float spread = 18f;   // the rink is 22.5 to each side
            for (int i = 0; i < count; i++)
                SpawnBall(count == 1 ? 0f : Mathf.Lerp(-spread, spread, i / (count - 1f)));
        }

        private void SpawnBall(float x) =>
            EventManager.Trigger(new PuckSpawnRequested(new Vector3(x, Config.ballRadius + 0.1f, 0f), Quaternion.identity, false, null));

        // None of the touch handlers call the base, which keeps hockey statistics: shots, saves, possession.
        protected override void HandlePuckTouched(Puck puck, Player player, bool isStick)
        {
            if (isStick)
            {
                if (!IsOut(player)) TakeBall(puck, player);
                return;
            }
            // The ball's own speed: skating into one that is lying there is not a hit.
            var velocity = puck.VelocityBeforeCollisions;
            if (velocity.magnitude < Config.minimumHitSpeed) return;
            throws.TryGetValue(puck, out var ball);
            touches.Add(new Touch { Ball = puck, Player = player, Thrower = ball.By, Velocity = velocity, Where = puck.transform.position });
        }

        /// <summary>Also how a block works: the ball is yours now.</summary>
        private void TakeBall(Puck puck, Player player)
        {
            throws.TryGetValue(puck, out var before);
            var now = new Throw { By = player };
            if (before.By && before.By.Team == player.Team)
            {
                // The same stick again, or a teammate's: still the same tip.
                now.TippedFrom = before.TippedFrom;
                now.TippedAt = before.TippedAt;
            }
            else if (before.By && puck.VelocityBeforeCollisions.magnitude >= Config.minimumHitSpeed)
            {
                // It was still flying. Picking up a ball that has stopped is not a tip.
                now.TippedFrom = before.By;
                now.TippedAt = Time.time;
            }
            throws[puck] = now;
            if (puck.TryGetComponent<Flight>(out var flight)) flight.Restart();
        }

        protected override void HandlePuckReleased(Puck puck, Player player, bool isStick, Vector3 position, Vector3 velocity, float releasedAt)
        {
        }

        protected override void HandlePuckControlGained(Puck puck, Player player)
        {
        }

        protected override void HandlePuckControlLost(Puck puck, Player player, PuckControlLossReason reason)
        {
        }

        protected override void HandlePuckDespawned(Puck puck)
        {
            base.HandlePuckDespawned(puck);
            throws.Remove(puck);
            toRecycle.Remove(puck);
        }

        // Body checks are allowed, but the base would show them as hockey hits.
        protected override void HandlePlayerBodyTackled(PlayerBody playerBody, PlayerBody targetPlayerBody)
        {
        }

        private void JudgeTouches()
        {
            foreach (var touch in touches) JudgeTouch(touch);
            touches.Clear();
        }

        private void JudgeTouch(Touch touch)
        {
            Player player = touch.Player, thrower = touch.Thrower;
            if (!player || IsOut(player)) return;
            bool counts = GameManager.Phase == GamePhase.Play && thrower && thrower != player
                && (thrower.Team != player.Team || Config.friendlyFire) && !IsProtected(player);
            if (!counts)
            {
                Announce(new GameEvent { What = Happening.HarmlessHit, Subject = Id(player), Other = Id(thrower), Where = touch.Where });
                return;
            }

            if (thrower.Team != player.Team) TallyOf(thrower).Hits++;
            ShowTally(thrower);
            var push = Vector3.ProjectOnPlane(touch.Velocity, Vector3.up);
            PutOut(player, Vector3.ClampMagnitude(push * 0.2f, 4f));

            var hit = new GameEvent { What = Happening.Hit, Subject = Id(player), Other = Id(thrower), Team = player.Team, Where = touch.Where };
            Player via = null;
            if (touch.Ball && touch.Ball.TryGetComponent<Flight>(out var flight) && flight.Struck == player)
            {
                hit.Part = flight.Part;
                hit.Off = flight.Off;
                if (flight.OffPlayer != player && flight.OffPlayer != thrower) via = flight.OffPlayer;
                if (hit.Off == Bounce.Player && !via) hit.Off = Bounce.None;
                hit.Via = Id(via);
            }
            Announce(hit, $"{PlayerUtils.GetColoredUsername(thrower)} hit {PlayerUtils.GetColoredUsername(player)}: {Words.How(hit)}" + (via ? " " + PlayerUtils.GetColoredUsername(via) : ""));
        }

        protected override void HandlePuckEnterGoal(PlayerTeam team, Puck puck)
        {
            if (toRecycle.Contains(puck)) return;
            toRecycle.Add(puck);
            if (GameManager.Phase != GamePhase.Play || !(PlayerUtils.GetOpposingTeam(team) is PlayerTeam scoring)) return;

            throws.TryGetValue(puck, out var ball);
            if (ball.By && ball.By.Team == team && ball.TippedFrom && Time.time - ball.TippedAt <= Config.tipSeconds)
            {
                TipIn(ball, puck);
                return;
            }
            if (InSuddenDeath) return;

            var scorer = ball.By;
            if (scorer && scorer.Team != scoring) scorer = null;    // an own goal still counts for the other team
            var revived = ReviveNext(scoring);
            if (!revived) return;

            if (scorer)
            {
                TallyOf(scorer).Revives++;
                ShowTally(scorer);
            }
            Announce(new GameEvent { What = Happening.Revived, Subject = Id(revived), Other = Id(scorer), Team = scoring, Where = puck.transform.position },
                $"{PlayerUtils.GetColoredUsername(revived)} is back in" + (scorer ? $", thanks to {PlayerUtils.GetColoredUsername(scorer)}" : ""));
        }

        /// <summary>The opposite of a revival: the shot was tipped into the tipper's own net, so the shooter is out.</summary>
        private void TipIn(Throw ball, Puck puck)
        {
            Player tipper = ball.By, shooter = ball.TippedFrom;
            if (!IsStanding(shooter) || IsProtected(shooter)) return;
            TallyOf(tipper).Hits++;
            ShowTally(tipper);
            PutOut(shooter, Vector3.zero);
            Announce(new GameEvent { What = Happening.TippedIn, Subject = Id(shooter), Other = Id(tipper), Team = shooter.Team, Where = puck.transform.position },
                $"{PlayerUtils.GetColoredUsername(tipper)} tipped in a shot by {PlayerUtils.GetColoredUsername(shooter)}, who is out");
        }

        // ---- every physics step ----

        private void Tick(float deltaTime)
        {
            if (!IsInitialized) return;
            if (clockStopped && !InSuddenDeath)
            {
                clockStopped = false;
                GameManager.Server_StartTicking();
            }
            JudgeTouches();
            if (GameManager.Phase == GamePhase.Play) CheckLines();
            CheckBalls();
            ClearFloor();
            if (!sidesClosing && InSuddenDeath && AreaNow.Side < Court.HalfWidth)
            {
                sidesClosing = true;
                Level.Server_PlayHornSound();
                Broadcast("It all closes in now. Get to the centre circle!");
                Announce(new GameEvent { What = Happening.SidesClosing });
            }
            if (roundCheckDue)
            {
                // Once per step, so two players who hit each other at the same moment draw.
                roundCheckDue = false;
                CheckRound();
            }
            if (stateDirty) PublishState(true);
        }

        private void CheckLines()
        {
            var area = AreaNow;
            foreach (var body in PlayerRegistry.GetPlayerBodies())
            {
                var player = body.Player;
                if (!player || player.IsReplay || !PlayerUtils.IsPlayingTeam(player.Team)) continue;
                int side = Court.Side(player.Team);
                var at = body.transform.position;
                // How far past the centre line they are, and past the nearest of the other lines.
                float centre = -at.z * side, outside = area.Outside(at);
                bool overCentre = centre >= outside;
                float past = Mathf.Max(centre, outside);
                if (past <= 0f) continue;

                if (!IsOut(player))
                {
                    if (IsProtected(player) || past < Config.lineMargin) continue;
                    // Over the centre line they go back to their own half. Anywhere else they are out of the way.
                    var away = area.Outwards(at);
                    var what = overCentre ? Happening.CrossedCentre : IsCaught(at, body.Rigidbody.linearVelocity, area) ? Happening.CaughtByZone
                        : area.IsCircle ? Happening.LeftCircle : Mathf.Abs(away.z) >= Mathf.Abs(away.x) ? Happening.CrossedBackLine : Happening.CrossedSideLine;
                    PutOut(player, (overCentre ? Vector3.forward * side : away) * 2f);
                    var crossed = new GameEvent { What = what, Subject = Id(player), Team = player.Team, Where = at };
                    Announce(crossed, $"{PlayerUtils.GetColoredUsername(player)} {(what == Happening.CaughtByZone ? "was " : "")}{Words.How(crossed)}");
                }
                // The closing lines leave whoever is down behind them. The other half has to stay clear.
                if (overCentre) body.Rigidbody.AddForce(Vector3.forward * (side * PlayerPushback), ForceMode.Acceleration);
            }
        }

        /// <summary>Whether the closing line went over someone, instead of them over the line.</summary>
        private bool IsCaught(Vector3 at, Vector3 velocity, Area area)
        {
            const float before = 0.25f;
            float elapsed = SuddenDeathSeconds;
            if (elapsed <= before) return false;
            float closing = (area.Outside(at) - court.AreaAt(elapsed - before).Outside(at)) / before;
            return closing > 0.05f && Vector3.Dot(velocity, area.Outwards(at)) < closing;
        }

        private void CheckBalls()
        {
            var area = AreaNow;
            foreach (var puck in PuckRegistry.GetPucks())
            {
                if (puck.IsReplay) continue;
                var position = puck.transform.position;
                if (position.y < -2f || Mathf.Abs(position.z) > OutOfBounds || Mathf.Abs(position.x) > OutOfBounds)
                {
                    if (!toRecycle.Contains(puck)) toRecycle.Add(puck);
                    continue;
                }
                BallBody.Settle(puck, Config.ballRadius);
                // Nobody is allowed out there to fetch it, so it rolls back by itself.
                float outside = area.Outside(position);
                if (Mathf.Abs(position.z) > BehindGoal && Mathf.Abs(position.x) < 2.5f)     // around the net
                    puck.Rigidbody.AddForce(new Vector3(position.x < 0f ? -1f : 1f, 0f, 0f) * (InSuddenDeath ? BallRecall : BallPushback), ForceMode.Acceleration);
                else if (InSuddenDeath) Recall(puck, area, outside);
                else if (outside > 0f) puck.Rigidbody.AddForce(area.Outwards(position) * -BallPushback, ForceMode.Acceleration);
            }
            if (toRecycle.Count == 0) return;
            foreach (var puck in toRecycle.ToList())
                if (puck && puck.IsSpawned) EventManager.Trigger(new PuckDespawnRequested(puck));
            int balls = toRecycle.Count;
            toRecycle.Clear();
            if (GameManager.Phase == GamePhase.Play || GameManager.Phase == GamePhase.Warmup)
                for (int i = 0; i < balls; i++) SpawnBall(0f);
        }

        /// <summary>
        /// Sudden death: brings a ball back to where there still are players, faster from further away, and
        /// lets go of it a little inside the edge. There has to be one within reach until the end.
        /// </summary>
        private static void Recall(Puck puck, Area area, float outside)
        {
            if (outside < -RecallInside) return;
            var velocity = Vector3.ProjectOnPlane(puck.Rigidbody.linearVelocity, Vector3.up);
            var wanted = area.Outwards(puck.transform.position) * -Mathf.Min(1.5f + 0.5f * Mathf.Max(0f, outside), 7f);
            puck.Rigidbody.AddForce(Vector3.ClampMagnitude((wanted - velocity) * 3f, BallRecall), ForceMode.Acceleration);
        }

        private void CheckRound()
        {
            if (!GameplayUtils.IsGameInProgress(GameManager.Phase)) return;
            var gone = Teams.Where(t => PlayerRegistry.CountPlayersByTeam(t) == 0).ToList();
            if (gone.Count > 0)
            {
                Broadcast($"{string.Join(" and ", gone.Select(TeamName))} {(gone.Count > 1 ? "have" : "has")} nobody left. Back to warmup.");
                StartGame();
                return;
            }
            if (GameManager.Phase != GamePhase.Play) return;
            bool blue = Standing(PlayerTeam.Blue) > 0, red = Standing(PlayerTeam.Red) > 0;
            if (blue && red) return;
            EndRound(blue ? PlayerTeam.Blue : red ? PlayerTeam.Red : PlayerTeam.None);
        }

        // ---- telling everyone ----

        private Tally TallyOf(Player player)
        {
            if (!tallies.TryGetValue(player, out var tally)) tallies[player] = tally = new Tally();
            return tally;
        }

        /// <summary>The scoreboard's goals and assists columns show hits and revives.</summary>
        private void ShowTally(Player player)
        {
            var tally = TallyOf(player);
            player.Server_SetPoints(tally.Hits, tally.Revives);
        }

        private void PublishState(bool active)
        {
            stateDirty = false;
            Wire.Publish(new SharedState
            {
                Active = active,
                Court = court,
                ClosingSince = closingSince,
                Out = Teams.SelectMany(t => waiting[t]).Where(p => p).Select(Id).ToArray(),
            });
        }

        /// <param name="chat">The same news for clients without the mod, which have no kill feed.</param>
        private void Announce(GameEvent happening, string chat = null)
        {
            Wire.Publish(happening);
            if (chat == null) return;
            Log.Info(chat);
            var clients = Wire.WithoutMod();
            if (clients.Length > 0) ChatManager.Server_SendChatMessage(chat, Colors.Game, clients);
        }

        private void Broadcast(string text)
        {
            Log.Info(text);
            ChatManager.Server_BroadcastChatMessage(text, Colors.Game);
        }

        private static ulong Id(Player player) => player ? player.NetworkObjectId : 0;
        private static string TeamName(PlayerTeam team) => PlayerUtils.WrapInTeamColor(team.ToString(), team);
        private string Score(PlayerTeam team) =>
            PlayerUtils.WrapInTeamColor((team == PlayerTeam.Blue ? GameManager.BlueScore : GameManager.RedScore).ToString(), team);
    }
}
