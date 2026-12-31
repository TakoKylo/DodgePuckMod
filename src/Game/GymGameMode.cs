using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// What the modes in the gym have in common, on the server. They run on the game's own phases, positions and
    /// chat commands, but they aren't hockey: pucks are balls, everyone starts somewhere else, and there are no
    /// goalies, no puck to drop and no hockey statistics.
    /// </summary>
    public abstract partial class GymGameMode<TConfig> : PublicGameMode<TConfig>, IGymMode where TConfig : PublicGameModeConfig, new()
    {
        // How often the line-up starts over for a team with nobody in position, before giving up.
        private const int MaxLineUpsWaited = 5;

        private protected static readonly PlayerTeam[] Teams = { PlayerTeam.Blue, PlayerTeam.Red };

        private sealed class Tally
        {
            public int Goals, Assists;
        }

        private readonly EventListener listener = new EventListener();
        private readonly Dictionary<PlayerPosition, Vector3> hockeyStarts = new Dictionary<PlayerPosition, Vector3>();
        private readonly Dictionary<Player, Tally> tallies = new Dictionary<Player, Tally>();
        private int lineUpsWaited;
        private bool clockStopped;

        private protected GymGameMode(string file, string fileArgument, string argument, string variable) : base(file, fileArgument, argument, variable)
        {
        }

        /// <summary>What it is called in a sentence.</summary>
        private protected abstract string Title { get; }

        /// <summary>The mode's own part of starting: its court. The level and the settings are there by now.</summary>
        private protected abstract void PutUp();

        /// <summary>And of ending, when the balls are gone already.</summary>
        private protected abstract void TakeDown();

        /// <summary>Where on the court somebody starts, whose hockey position is there.</summary>
        private protected abstract Vector3 StartOf(PlayerPosition position, Vector3 inHockey);

        private protected abstract void MakeBall(Puck puck);

        /// <summary>After every physics step.</summary>
        private protected abstract void Step(float deltaTime);

        /// <summary>Tells the clients how things stand, or that the mode is off.</summary>
        private protected abstract void PublishState(bool active);

        // The game's backend records matches as hockey.
        protected override bool CanCreateMatch => false;
        protected override bool HasWarmupPucks => false;

        // ---- lifecycle ----

        // The first thing Initialize does that has both the level and the config, and still before warmup starts.
        protected override void HandleConfigLoaded()
        {
            base.HandleConfigLoaded();
            Arena.Is(Level);
            PutUp();
            MoveStarts();
            listener.Subscribe<PuckSpawned>(message => { if (!message.Puck.IsReplay) MakeBall(message.Puck); });
            listener.Subscribe<PlayerBodySpawned>(message => { if (message.PlayerBody.Player && !message.PlayerBody.Player.IsReplay) BallBody.AddLegs(message.PlayerBody); });
            listener.Subscribe<PlayerBodyDespawned>(message => StopTouching(message.PlayerBody.Rigidbody));
            listener.Subscribe<StickDespawned>(message => StopTouching(message.Stick.Rigidbody));
            PhysicsManager.OnAfterSimulate += AfterSimulate;
            // Bots that are there already come from another mode.
            TeachBots();
            PublishState(true);
        }

        public override bool Dispose()
        {
            if (!IsInitialized) return false;
            PhysicsManager.OnAfterSimulate -= AfterSimulate;
            listener.Dispose();
            GameManager.Server_StopSlowMotion();
            EventManager.Trigger<PucksDespawnRequested>();
            TakeDown();
            tallies.Clear();
            clockStopped = false;
            lineUpsWaited = 0;
            foreach (var body in PlayerRegistry.GetPlayerBodies()) BallBody.RemoveLegs(body);
            foreach (var start in hockeyStarts)
                if (start.Key) start.Key.transform.localPosition = start.Value;
            hockeyStarts.Clear();
            // Test bots go back to playing hockey.
            BotManager.Server_SetBotBehavior(BotManager.DefaultBehavior);
            if (!GameModes.StaysInGym) PublishState(false);
            return base.Dispose();
        }

        void IGymMode.SayOver() => PublishState(false);

        /// <summary>
        /// Somebody's old body or stick, which is there until the frame ends. What comes over the network, a chat command or
        /// a vote, is before the physics step of its frame: whoever stood where they start would be thrown out of their own
        /// old body.
        /// </summary>
        private static void StopTouching(Rigidbody old)
        {
            if (old) old.detectCollisions = false;
        }

        private void AfterSimulate(float deltaTime)
        {
            if (!IsInitialized) return;
            Stalls.Ours.Start();
            try { Step(deltaTime); }
            finally { Stalls.Ours.Stop(); }
        }

        /// <summary>
        /// Moves the hockey starting positions to where this mode wants them. The game spawns everyone
        /// from these, bots included. Only the server's copies move.
        /// </summary>
        private void MoveStarts()
        {
            foreach (var position in PlayerRegistry.GetPlayerPositions())
            {
                if (!PlayerUtils.IsPlayingTeam(position.Team)) continue;
                hockeyStarts[position] = position.transform.localPosition;
                position.transform.position = Arena.ToWorld(StartOf(position, Arena.ToCourt(position.transform.position)));
            }
        }

        // ---- match flow ----

        protected override void StartGame(GamePhase phase = GamePhase.Warmup)
        {
            tallies.Clear();
            StartClock();
            var seats = Seats.Taken(keepSeats);
            base.StartGame(phase);
            Seats.GiveBack(seats, false);
        }

        protected override void ClearGameResult()
        {
            base.ClearGameResult();
            foreach (var player in PlayerRegistry.GetPlayers()) ShowTally(player);
        }

        protected override void HandleFaceOffTimedOut()
        {
            var empty = Teams.Where(t => Fielded(t) == 0).ToList();
            if (empty.Count > 0)
            {
                // Someone still choosing a position should not cost their team the round.
                if (lineUpsWaited == 0)
                    Broadcast($"Waiting for {string.Join(" and ", empty.Select(TeamName))} to pick positions...");
                if (++lineUpsWaited > MaxLineUpsWaited)
                {
                    lineUpsWaited = 0;
                    StartGame();
                    return;
                }
                GameManager.Server_SetGameState(null, Config.phaseDurationMap[GamePhase.FaceOff]);
                return;
            }
            lineUpsWaited = 0;
            GameManager.Server_SetGameState(GamePhase.Play, Config.phaseDurationMap[GamePhase.Play], isOvertime: false);
        }

        private int Fielded(PlayerTeam team) => PlayerRegistry.GetPlayersByTeam(team).Count(p => CanPlayerEnterPhase(p, PlayerPhase.Play));

        // Not the base: it drops the hockey puck.
        protected override void HandlePlayStarted()
        {
        }

        /// <summary>For what goes on until somebody wins it: the time stands still at zero.</summary>
        private protected void StopClock()
        {
            GameManager.Server_StopTicking();
            clockStopped = true;
        }

        private protected void StartClock()
        {
            if (!clockStopped) return;
            clockStopped = false;
            GameManager.Server_StartTicking();
        }

        /// <summary>Back to warmup when nobody is left in a team.</summary>
        private protected bool EndedForWantOfPlayers()
        {
            if (!GameplayUtils.IsGameInProgress(GameManager.Phase)) return false;
            var gone = Teams.Where(t => PlayerRegistry.CountPlayersByTeam(t) == 0).ToList();
            if (gone.Count == 0) return false;
            Broadcast($"{string.Join(" and ", gone.Select(TeamName))} {(gone.Count > 1 ? "have" : "has")} nobody left. Back to warmup.");
            StartGame();
            return true;
        }

        // ---- players coming and going ----

        protected override void HandlePlayerPositionClaimRequested(Player player, PlayerPosition position)
        {
            if (position.Role == PlayerRole.Goalie)
            {
                Server_SendErrorMessage(player, $"There are no goalies in {Title}. Pick another position.");
                return;
            }
            base.HandlePlayerPositionClaimRequested(player, position);
        }

        protected override void HandlePlayerTeamChanged(Player player, PlayerTeam oldPlayerTeam, PlayerTeam newPlayerTeam)
        {
            base.HandlePlayerTeamChanged(player, oldPlayerTeam, newPlayerTeam);
            ShowTally(player);
        }

        protected override void HandlePlayerLeft(Player player)
        {
            base.HandlePlayerLeft(player);
            tallies.Remove(player);
            SendBotsHome(player);
        }

        // ---- what would keep hockey statistics: shots, saves, possession, hits, goals ----

        protected override void HandlePuckTouched(Puck puck, Player player, bool isStick)
        {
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

        protected override void HandlePlayerBodyTackled(PlayerBody playerBody, PlayerBody targetPlayerBody)
        {
        }

        protected override void HandlePuckEnterGoal(PlayerTeam team, Puck puck)
        {
        }

        // ---- telling everyone ----

        /// <summary>The scoreboard's goals and assists columns show what counts in this mode instead.</summary>
        private protected void Credit(Player player, int goals, int assists = 0)
        {
            if (!player) return;
            if (!tallies.TryGetValue(player, out var tally)) tallies[player] = tally = new Tally();
            tally.Goals += goals;
            tally.Assists += assists;
            ShowTally(player);
        }

        private void ShowTally(Player player)
        {
            tallies.TryGetValue(player, out var tally);
            player.Server_SetPoints(tally?.Goals ?? 0, tally?.Assists ?? 0);
        }

        /// <summary>News in the chat, for clients that don't show it in another way.</summary>
        private protected void Tell(ulong[] clients, string text)
        {
            Log.Info(text);
            if (clients.Length > 0) ChatManager.Server_SendChatMessage(text, Colors.Game, clients);
        }

        private protected void Broadcast(string text)
        {
            Log.Info(text);
            ChatManager.Server_BroadcastChatMessage(text, Colors.Game);
        }

        private protected static ulong Id(Player player) => player ? player.NetworkObjectId : 0;
        private protected static string TeamName(PlayerTeam team) => PlayerUtils.WrapInTeamColor(team.ToString(), team);
        private protected string Score(PlayerTeam team) =>
            PlayerUtils.WrapInTeamColor((team == PlayerTeam.Blue ? GameManager.BlueScore : GameManager.RedScore).ToString(), team);
    }
}
