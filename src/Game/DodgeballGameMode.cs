using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Dodgeball as one of the game's own modes, running on the server.
    ///
    /// A match is a series of rounds. Get hit by a ball an opponent shot that hasn't bounced yet, or cross
    /// the centre line or your back line, and you are out: you watch until a teammate scores in the other
    /// team's goal, which brings back whoever has been out the longest. Getting your stick on a shot
    /// doesn't save you, but tip it into your own net and whoever shot it is out. The last team with
    /// someone standing takes the round. If the clock runs out first it is sudden death: nobody comes
    /// back, and the court closes in, first from behind up to the dotted lines and then from all around,
    /// until only the centre circle is left.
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

        /// <summary>
        /// Who last had a stick on a ball, and the opponent whose shot it was if they only just did. This
        /// is for goals, which also count when it bounced. Who it puts out is up to <see cref="Flight"/>.
        /// </summary>
        private struct Throw
        {
            public Player By;
            public Player TippedFrom;
            public float TippedAt;
        }

        private readonly EventListener listener = new EventListener();
        private readonly Dictionary<PlayerPosition, Vector3> hockeyStarts = new Dictionary<PlayerPosition, Vector3>();
        private readonly Dictionary<Puck, Throw> throws = new Dictionary<Puck, Throw>();
        private readonly Dictionary<Player, Tally> tallies = new Dictionary<Player, Tally>();
        private readonly List<Puck> toRecycle = new List<Puck>();
        private readonly List<float> toPlace = new List<float>();
        private readonly HashSet<ulong> live = new HashSet<ulong>();

        private Court court;
        private Walls walls;
        private bool roundCheckDue;
        private bool stateDirty;
        private double closingSince;
        private float nextLiveCheck;
        private bool sidesClosing;
        private bool clockStopped;
        private int faceOffsWaited;
        private int placeAfterFrame;

        private const string SettingsFile = "./dodgeball_game_mode_config.json";
        private const string SettingsFileArgument = "--dodgeballGameModeConfigPath";

        public DodgeballGameMode()
            : base(SettingsFile, SettingsFileArgument, "--dodgeballGameModeConfig", "PUCK_DODGEBALL_GAME_MODE_CONFIG")
        {
        }

        // The game's backend records matches as hockey.
        protected override bool CanCreateMatch => false;
        protected override bool HasWarmupPucks => false;

        internal bool InSuddenDeath => GameManager.Phase == GamePhase.Play && GameManager.IsOvertime;
        private float SuddenDeathSeconds => InSuddenDeath && closingSince > 0 ? (float)(Wire.Now - closingSince) : 0f;
        internal Area AreaNow => court.AreaAt(SuddenDeathSeconds);

        // ---- lifecycle ----

        public override bool Initialize(Level level, ServerManager serverManager, GameManager gameManager, ChatManager chatManager, ReplayManager replayManager, VoteManager voteManager, AudioManager audioManager)
        {
            if (!IsInitialized) OldSettings.Update(CommandLineUtils.GetCommandLineArgument(SettingsFileArgument) ?? SettingsFile);
            return base.Initialize(level, serverManager, gameManager, chatManager, replayManager, voteManager, audioManager);
        }

        // The first thing Initialize does that has both the level and the config, and still before warmup starts.
        protected override void HandleConfigLoaded()
        {
            base.HandleConfigLoaded();
            court = Court.From(Config);
            Arena.Is(Level);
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
                if (start.Key) start.Key.transform.localPosition = start.Value;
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
                hockeyStarts[position] = position.transform.localPosition;
                var start = Arena.ToCourt(position.transform.position);
                // The goalie starts behind the back line, and a bot may still take the spot.
                float furthest = Mathf.Max(0f, court.BackLine - 2f);
                start.z = Court.Side(position.Team) * Mathf.Min(Mathf.Abs(start.z) + Config.spawnSetback, furthest);
                position.transform.position = Arena.ToWorld(start);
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
            toRecycle.Clear();
            toPlace.Clear();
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
                QueueBall(count == 1 ? 0f : Mathf.Lerp(-spread, spread, i / (count - 1f)));
        }

        /// <summary>A new ball on the centre line, in the next frame: whatever this one took away is still there until it ends.</summary>
        private void QueueBall(float x)
        {
            toPlace.Add(x);
            placeAfterFrame = Time.frameCount;
        }

        private void PlaceBalls()
        {
            if (toPlace.Count == 0 || Time.frameCount <= placeAfterFrame) return;
            foreach (float x in toPlace) EventManager.Trigger(new PuckSpawnRequested(RoomForBall(x), Quaternion.identity, false, null));
            toPlace.Clear();
        }

        /// <summary>That place on the centre line, or the closest one with nothing in it. A ball that starts inside something gets shot away.</summary>
        private Vector3 RoomForBall(float x)
        {
            const float gap = 0.1f;
            float reach = Config.ballRadius + gap, end = Court.HalfWidth - 2f * reach;
            Vector3 At(float there) => Arena.ToWorld(new Vector3(there, 0f, 0f)) + Vector3.up * reach;
            for (float off = 0f; off < end; off += 2f * reach)
                foreach (float there in new[] { x - off, x + off })
                    if (Mathf.Abs(there) <= end && !Physics.CheckSphere(At(there), reach, ~LayerMask.GetMask("Ice"), QueryTriggerInteraction.Ignore))
                        return At(there);
            return At(x);
        }

        // None of the touch handlers call the base, which keeps hockey statistics: shots, saves, possession.
        protected override void HandlePuckTouched(Puck puck, Player player, bool isStick)
        {
            if (isStick && !IsOut(player)) TakeBall(puck, player);
        }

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
            foreach (var puck in PuckRegistry.GetPucks())
                if (puck && puck.TryGetComponent<Flight>(out var flight)) flight.Step(this, Config.minimumHitSpeed, Config.friendlyFire);
        }

        /// <summary>Lets everyone see which balls are dangerous: those have a trail.</summary>
        private void ShowLiveBalls()
        {
            if (Time.fixedTime < nextLiveCheck) return;
            nextLiveCheck = Time.fixedTime + 0.05f;
            live.Clear();
            foreach (var puck in PuckRegistry.GetPucks())
                if (puck && puck.TryGetComponent<Flight>(out var flight) && flight.IsLive(Config.minimumHitSpeed)) live.Add(puck.NetworkObjectId);
            Wire.Publish(live);
        }

        /// <summary>For the checks: a ball has come to somebody's body, and whose shot it was if it counts.</summary>
        internal static event System.Action<Puck, Player, Player> Judged;

        /// <summary>A ball has come to somebody's body: are they out?</summary>
        internal void JudgeTouch(Puck puck, Flight flight, Touch touch)
        {
            var player = touch.Player;
            if (!player || IsOut(player)) return;
            var thrower = flight.ShooterAt(touch, Config.minimumHitSpeed, Config.friendlyFire);
            Judged?.Invoke(puck, player, thrower);
            if (!thrower || GameManager.Phase != GamePhase.Play || IsProtected(player))
            {
                // The ball's own speed: skating into one that is lying there makes no sound.
                if (touch.Velocity.magnitude >= Config.minimumHitSpeed)
                    Announce(new GameEvent { What = Happening.HarmlessHit, Subject = Id(player), Other = Id(thrower), Where = touch.Where });
                return;
            }

            if (thrower.Team != player.Team) TallyOf(thrower).Hits++;
            ShowTally(thrower);
            var push = Vector3.ProjectOnPlane(touch.Velocity, Vector3.up);
            PutOut(player, Vector3.ClampMagnitude(push * 0.2f, 4f));
            if (throws.TryGetValue(puck, out var ball))
            {
                // It did its work, so whoever shot it can't go out as well when it ends up in the net.
                ball.TippedFrom = null;
                throws[puck] = ball;
            }

            var via = flight.Between(thrower, player);
            var hit = new GameEvent
            {
                What = Happening.Hit, Subject = Id(player), Other = Id(thrower), Team = player.Team, Where = touch.Where,
                Part = touch.Part, Off = via ? Bounce.Player : Bounce.None, Via = Id(via),
            };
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
            ShowLiveBalls();
            if (GameManager.Phase == GamePhase.Play) CheckLines();
            CheckBalls();
            PlaceBalls();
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
                var at = Arena.ToCourt(body.transform.position);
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
                    var what = overCentre ? Happening.CrossedCentre : IsCaught(at, Arena.WayOnCourt(body.Rigidbody.linearVelocity), area) ? Happening.CaughtByZone
                        : area.IsCircle ? Happening.LeftCircle : Mathf.Abs(away.z) >= Mathf.Abs(away.x) ? Happening.CrossedBackLine : Happening.CrossedSideLine;
                    PutOut(player, (overCentre ? Vector3.forward * side : away) * 2f);
                    var crossed = new GameEvent { What = what, Subject = Id(player), Team = player.Team, Where = body.transform.position };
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
                var at = Arena.ToCourt(puck.transform.position);
                if (at.y < -2f || Mathf.Abs(at.z) > OutOfBounds || Mathf.Abs(at.x) > OutOfBounds)
                {
                    if (!toRecycle.Contains(puck)) toRecycle.Add(puck);
                    continue;
                }
                BallBody.Settle(puck, Config.ballRadius);
                // Nobody is allowed out there to fetch it, so it rolls back by itself.
                float outside = area.Outside(at);
                if (Mathf.Abs(at.z) > BehindGoal && Mathf.Abs(at.x) < 2.5f)     // around the net
                    puck.Rigidbody.AddForce(new Vector3(at.x < 0f ? -1f : 1f, 0f, 0f) * (InSuddenDeath ? BallRecall : BallPushback), ForceMode.Acceleration);
                else if (InSuddenDeath) Recall(puck, area.Outwards(at), outside);
                else if (outside > 0f) puck.Rigidbody.AddForce(area.Outwards(at) * -BallPushback, ForceMode.Acceleration);
            }
            if (toRecycle.Count == 0) return;
            var gone = toRecycle.ToList();      // each one taken away also leaves that list
            foreach (var puck in gone)
                if (puck && puck.IsSpawned) EventManager.Trigger(new PuckDespawnRequested(puck));
            toRecycle.Clear();
            if (GameManager.Phase == GamePhase.Play || GameManager.Phase == GamePhase.Warmup)
                for (int i = 0; i < gone.Count; i++) QueueBall(0f);
        }

        /// <summary>
        /// Sudden death: brings a ball back to where there still are players, faster from further away, and
        /// lets go of it a little inside the edge. There has to be one within reach until the end.
        /// </summary>
        private static void Recall(Puck puck, Vector3 outwards, float outside)
        {
            if (outside < -RecallInside) return;
            var velocity = Vector3.ProjectOnPlane(puck.Rigidbody.linearVelocity, Vector3.up);
            var wanted = outwards * -Mathf.Min(1.5f + 0.5f * Mathf.Max(0f, outside), 7f);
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
