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
                { GamePhase.Play, 60 },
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

        /// <summary>How fast a ball must be, in m/s, to put someone out: when it leaves the stick, or when it hits them.</summary>
        public float minimumHitSpeed { get; set; } = 5f;

        public bool friendlyFire { get; set; } = false;

        /// <summary>How far everyone's start is moved back from its hockey position, in metres.</summary>
        public float spawnSetback { get; set; } = 11.5f;

        /// <summary>Distance of each back line from the centre line. The goals are at 40.</summary>
        public float backLine { get; set; } = 29f;

        /// <summary>How far past a line someone can be before they are out.</summary>
        public float lineMargin { get; set; } = 0.25f;

        /// <summary>How long someone who is out lies on the floor before they get to watch their team.</summary>
        public float spectateAfterSeconds { get; set; } = 1.5f;

        /// <summary>Seconds a revived player can't be put out.</summary>
        public float reviveProtection { get; set; } = 2f;

        /// <summary>
        /// A shot you get a stick on, and that then goes into your own net, puts out whoever shot it. This
        /// is how many seconds it has to get there; 0 turns the rule off.
        /// </summary>
        public float tipSeconds { get; set; } = 2f;

        /// <summary>
        /// When the round clock runs out with both teams standing: no more revivals, and the court closes in
        /// on the centre circle. There is no clock any more, it goes on until one team has nobody left.
        /// </summary>
        public bool suddenDeath { get; set; } = true;

        /// <summary>First the back lines come up to the dotted lines. This is how long that takes.</summary>
        public int dottedLineSeconds { get; set; } = 20;

        /// <summary>Then nothing moves for this long.</summary>
        public int dottedLineHoldSeconds { get; set; } = 10;

        /// <summary>Then the back lines and the sides go in to the centre circle together, which takes this long.</summary>
        public int circleSeconds { get; set; } = 25;
    }
}
