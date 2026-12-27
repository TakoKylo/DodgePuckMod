using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Dodgeball as one of the game's own modes, running on the server.
    ///
    /// A match is a series of rounds. Get hit by a ball an opponent threw, or cross the centre line or
    /// your back line, and you are out: on the floor until a teammate scores in the other team's goal,
    /// which brings back whoever has been out the longest. The last team with someone standing takes
    /// the round. If the clock runs out first it is sudden death: nobody comes back and the back lines
    /// close in.
    ///
    /// Rounds use the game's own phases: FaceOff (lined up), Play, BlueScore/RedScore (round won) or
    /// Intermission (round drawn). The period number is the round, and overtime is sudden death.
    /// </summary>
    public sealed class DodgeballGameMode : PublicGameMode<DodgeballConfig>
    {
        public const string ModeName = "dodgeball";

        // What the referee does to things past a line, in m/s².
        private const float PlayerPushback = 12f;
        private const float BallPushback = 1.5f;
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

        private readonly EventListener listener = new EventListener();
        private readonly Dictionary<PlayerPosition, Vector3> hockeyStarts = new Dictionary<PlayerPosition, Vector3>();
        private readonly Dictionary<PlayerTeam, List<Player>> waiting = Teams.ToDictionary(t => t, t => new List<Player>());
        private readonly Dictionary<Puck, Player> throwers = new Dictionary<Puck, Player>();
        private readonly Dictionary<Player, float> protectedUntil = new Dictionary<Player, float>();
        private readonly Dictionary<Player, Tally> tallies = new Dictionary<Player, Tally>();
        private readonly List<Puck> toRecycle = new List<Puck>();

        private Court court;
        private Walls walls;
        private bool roundCheckDue;
        private bool stateDirty;
        private int faceOffsWaited;

        public DodgeballGameMode()
            : base("./dodgeball_game_mode_config.json", "--dodgeballGameModeConfigPath", "--dodgeballGameModeConfig", "PUCK_DODGEBALL_GAME_MODE_CONFIG")
        {
        }

        // The game's backend records matches as hockey.
        protected override bool CanCreateMatch => false;
        protected override bool HasWarmupPucks => false;

        internal bool InSuddenDeath => GameManager.Phase == GamePhase.Play && GameManager.IsOvertime;
        internal float BackLineNow => court.BackLineAt(InSuddenDeath, GameManager.SecondsUntilPhaseExpires);
        internal IEnumerable<Player> WaitingFor(PlayerTeam team) => waiting[team];
        internal bool IsOut(Player player) => waiting.TryGetValue(player.Team, out var queue) && queue.Contains(player);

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
            foreach (var body in PlayerRegistry.GetPlayerBodies()) BallBody.RemoveLegs(body);
            foreach (var start in hockeyStarts)
                if (start.Key) start.Key.transform.position = start.Value;
            hockeyStarts.Clear();
            walls?.Remove();
            walls = null;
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
            base.StartGame(phase);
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

        // Not the base: it drops the hockey puck. The balls are already on the line.
        protected override void HandlePlayStarted()
        {
        }

        protected override void HandlePlayTimedOut()
        {
            int blue = Standing(PlayerTeam.Blue), red = Standing(PlayerTeam.Red);
            if (!GameManager.IsOvertime && Config.suddenDeath)
            {
                GameManager.Server_SetGameState(GamePhase.Play, Config.suddenDeathSeconds, isOvertime: true);
                Level.Server_PlayHornSound();
                Broadcast("<b>Sudden death!</b> No more revivals, and the back lines are closing in.");
                Announce(new GameEvent { What = Happening.SuddenDeath });
                return;
            }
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
            foreach (var team in Teams) waiting[team].Clear();
            foreach (var body in PlayerRegistry.GetPlayerBodies()) Knockdown.Forget(body);
            throwers.Clear();
            protectedUntil.Clear();
            toRecycle.Clear();
            roundCheckDue = false;
            stateDirty = true;
        }

        // ---- players coming and going ----

        protected override void PreparePlayerForGamePhase(Player player, GamePhase gamePhase)
        {
            // Someone who joins, or steps back in, during a round waits like anyone who is out.
            if (gamePhase == GamePhase.Play && player.Phase != PlayerPhase.Play && CanPlayerEnterPhase(player, PlayerPhase.Play))
            {
                player.Server_CancelDelayedGameState();
                if (!IsOut(player)) waiting[player.Team].Add(player);
                stateDirty = true;
                ChatManager.Server_SendChatMessage(InSuddenDeath
                    ? "You're in from the next round."
                    : "The round has started. You're in when your team scores a goal, or from the next round.", Colors.Game, player.OwnerClientId);
                return;
            }
            base.PreparePlayerForGamePhase(player, gamePhase);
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
        }

        protected override void HandlePlayerBodyDespawned(PlayerBody playerBody)
        {
            base.HandlePlayerBodyDespawned(playerBody);
            Knockdown.Forget(playerBody);
            roundCheckDue = true;
        }

        private void StopWaiting(Player player)
        {
            foreach (var team in Teams) waiting[team].Remove(player);
            stateDirty = true;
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
            if (!isStick) HandleBallHit(puck, player);
            else if (!IsOut(player)) throwers[puck] = player;   // also how a block works: the ball is yours now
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
            throwers.Remove(puck);
            toRecycle.Remove(puck);
        }

        // Body checks are allowed, but the base would show them as hockey hits.
        protected override void HandlePlayerBodyTackled(PlayerBody playerBody, PlayerBody targetPlayerBody)
        {
        }

        private void HandleBallHit(Puck puck, Player player)
        {
            // The ball's own speed: skating into one that is lying there is not a hit.
            var velocity = puck.VelocityBeforeCollisions;
            if (velocity.magnitude < Config.minimumHitSpeed || IsOut(player)) return;

            throwers.TryGetValue(puck, out var thrower);
            bool counts = GameManager.Phase == GamePhase.Play && thrower && thrower != player
                && (thrower.Team != player.Team || Config.friendlyFire) && !IsProtected(player);
            if (!counts)
            {
                Announce(new GameEvent { What = Happening.HarmlessHit, Subject = Id(player), Other = Id(thrower), Where = puck.transform.position });
                return;
            }

            if (thrower.Team != player.Team) TallyOf(thrower).Hits++;
            ShowTally(thrower);
            var push = Vector3.ProjectOnPlane(velocity, Vector3.up);
            PutOut(player, Vector3.ClampMagnitude(push * 0.2f, 4f));
            Announce(new GameEvent { What = Happening.Hit, Subject = Id(player), Other = Id(thrower), Team = player.Team, Where = puck.transform.position },
                $"{PlayerUtils.GetColoredUsername(thrower)} hit {PlayerUtils.GetColoredUsername(player)}");
        }

        protected override void HandlePuckEnterGoal(PlayerTeam team, Puck puck)
        {
            if (toRecycle.Contains(puck)) return;
            toRecycle.Add(puck);
            if (GameManager.Phase != GamePhase.Play || InSuddenDeath || !(PlayerUtils.GetOpposingTeam(team) is PlayerTeam scoring)) return;

            throwers.TryGetValue(puck, out var scorer);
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

        // ---- being out ----

        private bool IsProtected(Player player) => protectedUntil.TryGetValue(player, out float until) && Time.time < until;

        private void PutOut(Player player, Vector3 push)
        {
            waiting[player.Team].Add(player);
            Knockdown.Put(player.PlayerBody, push);
            stateDirty = true;
            roundCheckDue = true;
        }

        private Player ReviveNext(PlayerTeam team)
        {
            var queue = waiting[team];
            while (queue.Count > 0)
            {
                var player = queue[0];
                queue.RemoveAt(0);
                stateDirty = true;
                if (!player || !CanPlayerEnterPhase(player, PlayerPhase.Play)) continue;    // gave up their position

                protectedUntil[player] = Time.time + Config.reviveProtection;
                if (player.Phase == PlayerPhase.Play)
                {
                    var start = player.PlayerPosition.transform;
                    player.Server_SpawnCharacter(start.position, start.rotation, player.Role);
                }
                else player.Server_SetGameState(PlayerPhase.Play);
                return player;
            }
            return null;
        }

        private bool IsStanding(Player player) => player.Phase == PlayerPhase.Play && player.IsCharacterSpawned && !IsOut(player);
        internal int Standing(PlayerTeam team) => PlayerRegistry.GetPlayersByTeam(team).Count(IsStanding);
        private int Fielded(PlayerTeam team) => PlayerRegistry.GetPlayersByTeam(team).Count(p => CanPlayerEnterPhase(p, PlayerPhase.Play));

        // ---- every physics step ----

        private void Tick(float deltaTime)
        {
            if (!IsInitialized) return;
            if (GameManager.Phase == GamePhase.Play) CheckLines();
            CheckBalls();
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
            float backLine = BackLineNow;
            foreach (var body in PlayerRegistry.GetPlayerBodies())
            {
                var player = body.Player;
                if (!player || player.IsReplay || !PlayerUtils.IsPlayingTeam(player.Team)) continue;
                int side = Court.Side(player.Team);
                float depth = body.transform.position.z * side;   // 0 at the centre line, growing towards their goal
                bool overCentre = depth < 0f, overBack = depth > backLine;
                if (!overCentre && !overBack) continue;

                if (!IsOut(player))
                {
                    if (IsProtected(player) || (depth > -Config.lineMargin && depth < backLine + Config.lineMargin)) continue;
                    PutOut(player, Vector3.forward * (side * (overCentre ? 2f : -2f)));
                    Announce(new GameEvent
                    {
                        What = overCentre ? Happening.CrossedCentre : Happening.CrossedBackLine,
                        Subject = Id(player), Team = player.Team, Where = body.transform.position,
                    }, PlayerUtils.GetColoredUsername(player) + (overCentre ? " crossed the centre line" : " crossed the back line"));
                }
                // Slide them back into their own court, so they don't lie in the way.
                body.Rigidbody.AddForce(Vector3.forward * (side * (overCentre ? PlayerPushback : -PlayerPushback)), ForceMode.Acceleration);
            }
        }

        private void CheckBalls()
        {
            float backLine = BackLineNow;
            foreach (var puck in PuckRegistry.GetPucks())
            {
                if (puck.IsReplay) continue;
                var position = puck.transform.position;
                if (position.y < -2f || Mathf.Abs(position.z) > OutOfBounds || Mathf.Abs(position.x) > OutOfBounds)
                {
                    if (!toRecycle.Contains(puck)) toRecycle.Add(puck);
                    continue;
                }
                // Nobody is allowed back there to fetch it, so it rolls out by itself.
                if (Mathf.Abs(position.z) <= backLine) continue;
                var push = Vector3.back * (Mathf.Sign(position.z) * BallPushback);
                if (Mathf.Abs(position.z) > BehindGoal && Mathf.Abs(position.x) < 2.5f)
                    push = Vector3.right * (position.x < 0f ? -BallPushback : BallPushback);   // around the net
                puck.Rigidbody.AddForce(push, ForceMode.Acceleration);
            }
            if (toRecycle.Count == 0) return;
            foreach (var puck in toRecycle.ToList())
                if (puck && puck.IsSpawned) EventManager.Trigger(new PuckDespawnRequested(puck));
            int balls = toRecycle.Count;
            toRecycle.Clear();
            if (GameManager.Phase == GamePhase.Play || GameManager.Phase == GamePhase.Warmup)
                for (int i = 0; i < balls; i++) SpawnBall(0f);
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
