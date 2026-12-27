using System.Collections.Generic;

namespace Dodgeball
{
    /// <summary>
    /// <c>dodgeball_game_mode_config.json</c> next to the server. The game writes the file with these
    /// defaults the first time, and fills in anything missing from it later.
    /// </summary>
    public class DodgeballConfig : PublicGameModeConfig
    {
        public DodgeballConfig()
        {
            phaseDurationMap = new Dictionary<GamePhase, int>
            {
                { GamePhase.None, 0 },
                { GamePhase.Warmup, 60 },
                { GamePhase.PreGame, 10 },
                { GamePhase.FaceOff, 4 },
                { GamePhase.Play, 180 },
                { GamePhase.BlueScore, 5 },
                { GamePhase.RedScore, 5 },
                { GamePhase.Replay, 0 },        // not used
                { GamePhase.Intermission, 5 },  // after a drawn round
                { GamePhase.GameOver, 15 },
                { GamePhase.PostGame, 10 },
            };
            goalieCreaseProtection = false;
        }

        /// <summary>Rounds a team has to win.</summary>
        public int pointsToWin { get; set; } = 10;

        public int ballCount { get; set; } = 9;
        public float ballRadius { get; set; } = 0.25f;
        public float ballBounciness { get; set; } = 0.8f;

        /// <summary>How fast a ball must be going, in m/s, to put someone out.</summary>
        public float minimumHitSpeed { get; set; } = 5f;

        public bool friendlyFire { get; set; } = false;

        /// <summary>How far everyone's start is moved back from its hockey position, in metres.</summary>
        public float spawnSetback { get; set; } = 11.5f;

        /// <summary>Distance of each back line from the centre line. The goals are at 40.</summary>
        public float backLine { get; set; } = 29f;

        /// <summary>How far past a line someone can be before they are out.</summary>
        public float lineMargin { get; set; } = 0.25f;

        /// <summary>Seconds a revived player can't be put out.</summary>
        public float reviveProtection { get; set; } = 2f;

        /// <summary>When the round clock runs out with both teams standing: no more revivals, and the back lines close in.</summary>
        public bool suddenDeath { get; set; } = true;
        public int suddenDeathSeconds { get; set; } = 45;
        public float suddenDeathBackLine { get; set; } = 10f;
    }
}
