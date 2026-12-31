using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Volleyball inside walls, played with the sticks, as one of the game's own modes. It runs on the server.
    ///
    /// The ball stays in play off the players and most walls, see <see cref="Course"/> for what is out. When it comes
    /// down on the floor the other side gets the point. A team may touch it three times before it has to be over the
    /// net; only sticks count for that. Whoever wins the point has the next serve.
    ///
    /// It uses the game's own phases: FaceOff once, when a game starts, Play for a rally with its serve, and
    /// BlueScore/RedScore after a point. From there it goes straight on to the next Play. Nobody has to line up,
    /// as the net keeps both teams where they belong. The period number is the rally.
    /// </summary>
    public sealed partial class VolleyballGameMode : GymGameMode<VolleyballConfig>
    {
        public const string ModeName = "volleyball";

        // The ball waits for the serve just off the floor, where a shot along the ice hits it, and at the back: this far
        // from the wall there, so that somebody has room behind it.
        private const float ServeHeight = 0.1f, ServeFromWall = 2.5f;

        // It is stuck somewhere when it hasn't moved for this many seconds.
        private const float StuckFor = 2.5f, StuckSpeed = 0.4f;

        // Where blue's warmup balls lie, across and from the net to the back wall. Red has them the other way round. Well away
        // from where everybody starts: sticks are long, and a ball that comes in on one gets shot away.
        private static readonly Vector2[] WarmupSpots =
        {
            new Vector2(0f, 0.2f), new Vector2(0.85f, 0.5f), new Vector2(-0.85f, 0.5f), new Vector2(0f, 0.86f), new Vector2(0.85f, 0.9f),
            new Vector2(-0.85f, 0.9f), new Vector2(0.85f, 0.12f), new Vector2(-0.85f, 0.12f), new Vector2(0.42f, 0.92f), new Vector2(-0.42f, 0.92f),
        };

        private readonly Dictionary<Player, int> served = new Dictionary<Player, int>();    // in which rally they last did

        private VolleyCourt court;
        private Cage cage;

        // The ball that is played for. In warmup there are others, and nothing counts.
        private Puck ball;
        private int placing;
        private bool stateDirty, teamsChanged, won;

        // The serve: whose it is, and where the ball waits for it.
        private PlayerTeam serves = PlayerTeam.Blue;
        private Player server;
        private Vector3 spot;
        private bool waits;

        // The rally: whose touches are counted, how many there were, and who had the last two of one team.
        private PlayerTeam side;
        private int touches, rally;
        private Player last, before;
        private int serveHits;          // how often the ball was hit to serve it: once, or twice to pop it up first
        private bool tapped;            // it was only popped up so far
        private float onSide;           // which side of the net the ball is on
        private Course course;          // what it has met since the last touch
        private double servedAt;
        private float stuck;

        public VolleyballGameMode()
            : base("./volleyball_game_mode_config.json", "--volleyballGameModeConfigPath", "--volleyballGameModeConfig", "PUCK_VOLLEYBALL_GAME_MODE_CONFIG")
        {
        }

        internal VolleyCourt Field => court;

        /// <summary>The ball in play, from the serve until it is down.</summary>
        internal Puck InPlay => ball && GameManager.Phase == GamePhase.Play ? ball : null;

        /// <summary>Whose serve it is, as long as the ball waits for it.</summary>
        internal PlayerTeam Serving => waits ? serves : PlayerTeam.None;
        internal Player Server => waits ? server : null;

        internal int TouchesOf(PlayerTeam team) => team == side ? touches : 0;
        internal Player LastTouch => last;
        internal int RallyTouches => rally;
        internal Course Course => course;
        internal int HitsToServe => serveHits;

        // ---- lifecycle ----

        private protected override string Title => ModeName;

        private protected override void PutUp()
        {
            court = VolleyCourt.From(Config);
            cage = new Cage(Level, court);
        }

        private protected override void TakeDown()
        {
            ForgetRally();
            served.Clear();
            cage?.Remove();
            cage = null;
        }

        private protected override void MakeBall(Puck puck)
        {
            if (!BallBody.Shape(puck, court.BallRadius, court.Bounce, Mathf.Max(0f, Config.stickReach))) return;
            puck.Rigidbody.linearDamping = 0f;      // see Fly
            puck.gameObject.AddComponent<VolleyBall>();
            puck.gameObject.AddComponent<SameBall>();
        }

        private protected override Vector3 StartOf(PlayerPosition position, Vector3 inHockey) => court.StartOf(position.Name, position.Team, inHockey);

        private protected override BotBrain NewBrain(bool plays) => new VolleyBot(this, plays);

        private protected override string TestStarted =>
            "Test game. /skip gives the point away while a serve is due, /bots still has the bots stand around, /bots clear removes them";

        // ---- match flow ----

        // Between two rallies there are only a few seconds.
        protected override bool IsMusicPhase(GamePhase gamePhase) => !GameplayUtils.IsGameInProgress(gamePhase) || gamePhase == GamePhase.FaceOff;

        protected override void StartGame(GamePhase phase = GamePhase.Warmup)
        {
            ForgetRally();
            served.Clear();
            won = false;
            base.StartGame(phase);
        }

        protected override void HandleWarmupStarted()
        {
            base.HandleWarmupStarted();
            ForgetRally();
            for (int i = 0; i < Mathf.Clamp(Config.warmupBalls, 0, 2 * WarmupSpots.Length); i++)
            {
                // Blue gets one, then red.
                var at = WarmupSpots[i / 2] * (i % 2 == 0 ? 1f : -1f);
                Place(() => Arena.ToWorld(new Vector3(at.x * court.HalfWidth, court.Lying + 0.5f, at.y * court.HalfLength)), null);
            }
        }

        protected override void HandleFaceOffStarted()
        {
            base.HandleFaceOffStarted();
            GameManager.Server_StopSlowMotion();
            ForgetRally();
            serves = Random.value < 0.5f ? PlayerTeam.Blue : PlayerTeam.Red;
        }

        protected override void HandlePlayStarted() => PrepareServe();

        protected override void HandlePlayTimedOut()
        {
            // Only a moderator can get here once it is served.
            if (waits && ball) TooLate();
            else Again();
        }

        // The base versions also time the cheer and the slow motion for a replay, and there is none.
        protected override void HandleBlueScoreStarted() => Cheer(GamePhase.BlueScore);
        protected override void HandleRedScoreStarted() => Cheer(GamePhase.RedScore);

        private void Cheer(GamePhase phase)
        {
            Level.Server_PlayCheerSound(Config.phaseDurationMap[phase]);
            if (won) Server_StartGoalSlowMotion();
        }

        protected override void HandleBlueScoreTimedOut() => NextRally();
        protected override void HandleRedScoreTimedOut() => NextRally();

        private void NextRally()
        {
            if (won) EndGame();
            else GameManager.Server_SetGameState(GamePhase.Play, Config.phaseDurationMap[GamePhase.Play], GameManager.Period + 1);
        }

        protected override void HandleGameOverStarted()
        {
            GameManager.Server_StopSlowMotion();
            ForgetRally();
            base.HandleGameOverStarted();
        }

        /// <summary>Whether a team with this many points has won against that many.</summary>
        private bool Wins(int points, int others) =>
            points >= Config.pointsToWin && points - others >= Config.winBy || Config.pointLimit > 0 && points >= Config.pointLimit && points > others;

        // ---- players coming and going ----

        /// <summary>The next rally is only seconds away, and there is always room for one more. So nobody waits.</summary>
        protected override void PreparePlayerForGamePhase(Player player, GamePhase gamePhase)
        {
            if (gamePhase == GamePhase.Play && player.Phase != PlayerPhase.Play && CanPlayerEnterPhase(player, PlayerPhase.Play))
            {
                player.Server_CancelDelayedGameState();
                player.Server_SetGameState(PlayerPhase.Play);
            }
            else base.PreparePlayerForGamePhase(player, gamePhase);
        }

        protected override void HandlePlayerTeamChanged(Player player, PlayerTeam oldPlayerTeam, PlayerTeam newPlayerTeam)
        {
            base.HandlePlayerTeamChanged(player, oldPlayerTeam, newPlayerTeam);
            Forget(player);
        }

        protected override void HandlePlayerLeft(Player player)
        {
            base.HandlePlayerLeft(player);
            Forget(player);
        }

        private void Forget(Player player)
        {
            served.Remove(player);
            if (server == player) server = null;
            if (last == player) last = null;
            if (before == player) before = null;
            teamsChanged = true;
        }

        // ---- every physics step ----

        private protected override void Step(float deltaTime)
        {
            foreach (var puck in PuckRegistry.GetPucks())
            {
                if (!puck || !puck.TryGetComponent<VolleyBall>(out var one)) continue;
                one.Step(this, deltaTime);
                Fly(puck);
            }
            if (ball && GameManager.Phase == GamePhase.Play)
            {
                if (waits) Hold();
                else Watch(deltaTime);
            }
            if (teamsChanged)
            {
                teamsChanged = false;
                EndedForWantOfPlayers();
            }
            if (stateDirty) PublishState(true);
        }

        /// <summary>It is lighter than anything else here, so it falls slower, and the air holds it back.</summary>
        private void Fly(Puck puck)
        {
            var body = puck.Rigidbody;
            BallBody.Settle(puck, court.BallRadius);
            if (body.IsSleeping()) return;
            var speed = body.linearVelocity;
            body.AddForce(Arena.WayInWorld(Vector3.down * court.Fall) - Physics.gravity - new Vector3(speed.x, 0f, speed.z) * court.Drag, ForceMode.Acceleration);
        }

        /// <summary>Until somebody serves the ball stays where it is, whatever else happens to it.</summary>
        private void Hold()
        {
            if (!server && NextServer() is Player next && next) (server, stateDirty) = (next, true);
            var body = ball.Rigidbody;
            body.position = spot;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.up * 1.5f;
        }

        private void Watch(float deltaTime)
        {
            var at = Arena.ToCourt(ball.Rigidbody.position);
            if (at.z * onSide < 0f)
            {
                // Over the net. Whoever it comes from can start counting again if it gets back to them.
                onSide = Mathf.Sign(at.z);
                if (course.Crosses(at.z, out var how))
                {
                    Out(how);
                    return;
                }
                side = PlayerTeam.None;
                touches = 0;
                stateDirty = true;
            }
            stuck = ball.Rigidbody.linearVelocity.magnitude < StuckSpeed ? stuck + deltaTime : 0f;
            bool outside = Mathf.Abs(at.x) > court.HalfWidth + 1f || Mathf.Abs(at.z) > court.HalfLength + 1f || at.y < -1f || at.y > VolleyCourt.Roof + 1f;
            if (stuck > StuckFor || outside) Again();
        }

        // ---- the ball ----

        /// <summary>A new one, in the next frame: whatever this one took away is still there until it ends.</summary>
        private void Place(System.Func<Vector3> where, System.Action<Puck> then)
        {
            int now = placing;
            Runner.NextFrame(() =>
            {
                if (now == placing && IsInitialized) EventManager.Trigger(new PuckSpawnRequested(where(), Quaternion.identity, false, then));
            });
        }

        private void ForgetRally()
        {
            placing++;
            ball = null;
            server = last = before = null;
            side = PlayerTeam.None;
            touches = rally = serveHits = 0;
            waits = false;
            course = default;
            stuck = 0f;
            stateDirty = true;
        }

        // ---- telling everyone ----

        private protected override void PublishState(bool active)
        {
            stateDirty = false;
            // The game's own parts are out of reach once the mode is over.
            VolleyWire.Publish(!active ? new VolleyState { Court = court } : new VolleyState
            {
                Active = true,
                Court = court,
                Serves = Serving,
                Server = Id(Server),
                Side = side,
                Touches = touches,
                Rally = rally,
                Course = course,
                MatchPoint = GameplayUtils.IsGameInProgress(GameManager.Phase) && (Wins(GameManager.BlueScore + 1, GameManager.RedScore) || Wins(GameManager.RedScore + 1, GameManager.BlueScore)),
            });
        }

        /// <param name="chat">The same news for clients that don't know of volleyball.</param>
        private void Announce(VolleyEvent happening, string chat)
        {
            VolleyWire.Publish(happening);
            Tell(VolleyWire.WithoutMod(), chat);
        }
    }
}
