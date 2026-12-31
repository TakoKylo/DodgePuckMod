using System.Collections.Generic;

namespace Dodgeball
{
    /// <summary>
    /// <c>volleyball_game_mode_config.json</c> next to the server. The game writes the file with these
    /// defaults the first time, and fills in anything missing from it later.
    /// </summary>
    public class VolleyballConfig : PublicGameModeConfig
    {
        public VolleyballConfig()
        {
            phaseDurationMap = new Dictionary<GamePhase, int>
            {
                { GamePhase.None, 0 },
                { GamePhase.Warmup, 60 },
                { GamePhase.PreGame, 10 },
                { GamePhase.FaceOff, 4 },
                { GamePhase.Play, 10 },         // to begin the serve. After that a rally takes as long as it takes
                { GamePhase.BlueScore, 3 },
                { GamePhase.RedScore, 3 },
                { GamePhase.Replay, 0 },        // not used
                { GamePhase.Intermission, 0 },  // not used
                { GamePhase.GameOver, 15 },
                { GamePhase.PostGame, 10 },
            };
            goalieCreaseProtection = false;
        }

        public int pointsToWin { get; set; } = 15;

        /// <summary>How many points a team has to be in front to win.</summary>
        public int winBy { get; set; } = 2;

        /// <summary>With this many points a team has won, however close it is. 0 for no limit.</summary>
        public int pointLimit { get; set; } = 21;

        /// <summary>How often a team may touch the ball before it has to be over the net.</summary>
        public int touchesPerSide { get; set; } = 3;

        /// <summary>To practise with until the game starts.</summary>
        public int warmupBalls { get; set; } = 6;

        /// <summary>From wall to wall, in metres. The hall has room for 44 by 90.</summary>
        public float courtWidth { get; set; } = 18f;
        public float courtLength { get; set; } = 28f;
        public float netHeight { get; set; } = 2.2f;

        public float ballRadius { get; set; } = 0.3f;
        public float ballBounciness { get; set; } = 0.75f;

        /// <summary>How fast it falls, 1 being like everything else.</summary>
        public float ballFall { get; set; } = 0.7f;

        /// <summary>How much of its speed along the floor the air takes away in a second.</summary>
        public float ballDrag { get; set; } = 0.15f;

        /// <summary>The hardest a ball can be hit, in m/s: one above the net, and one below it.</summary>
        public float smashSpeed { get; set; } = 20f;
        public float passSpeed { get; set; } = 10f;

        /// <summary>
        /// How much of a stick's push a ball below the net's top gets along the floor. With all of it hardly
        /// anybody can pass to a teammate.
        /// </summary>
        public float passPower { get; set; } = 0.6f;

        /// <summary>
        /// A stick that is swung lifts a ball from below the net's top to this far above it, in metres. Sticks can't do
        /// that by themselves: of the hardest shots only one in ten gets a metre off the floor. 0 leaves balls alone.
        /// </summary>
        public float lift { get; set; } = 1f;

        /// <summary>The same for a stick that is only held there. Below 0 the ball stays lower than the net.</summary>
        public float heldLift { get; set; } = 0f;

        /// <summary>The same as passSpeed for a serve from the floor: it has the whole half to go.</summary>
        public float serveSpeed { get; set; } = 13f;

        /// <summary>
        /// A ball that would miss the net's top by up to this much, in metres, still gets over. The rest is up to the
        /// players.
        /// </summary>
        public float netHelp { get; set; } = 0.25f;

        /// <summary>How much larger the ball is for sticks than it looks, in metres.</summary>
        public float stickReach { get; set; } = 0.1f;

        /// <summary>A ball that hits the netting overhead is out.</summary>
        public bool ceilingIsOut { get; set; } = true;

        /// <summary>A ball that hits the back wall of the others is out, unless one of them has touched it before.</summary>
        public bool backWallIsOut { get; set; } = true;

        /// <summary>Players see a ring on the floor where the ball will come down.</summary>
        public bool showLanding { get; set; } = true;
    }
}
