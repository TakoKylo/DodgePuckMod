using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Where the lines are. Each team owns the half its goal is in: from the centre line (z = 0) to its
    /// back line. The server decides the numbers and sends them to the clients, which paint them.
    /// </summary>
    internal struct Court
    {
        /// <summary>From the middle to the walls.</summary>
        public const float HalfWidth = 22.5f, HalfLength = 45.75f;

        public float BackLine;
        public float SuddenDeathBackLine;
        public float SuddenDeathSeconds;
        public float BallRadius;
        public float MinimumHitSpeed;

        /// <summary>The team's side of the centre line: Blue has +z and Red has -z.</summary>
        public static int Side(PlayerTeam team) => team == PlayerTeam.Blue ? 1 : -1;

        /// <summary>The back line now, given how much of sudden death is left.</summary>
        public float BackLineAt(bool suddenDeath, float secondsLeft)
        {
            if (!suddenDeath || SuddenDeathSeconds <= 0f) return BackLine;
            return Mathf.Lerp(SuddenDeathBackLine, BackLine, secondsLeft / SuddenDeathSeconds);
        }

        public static Court From(DodgeballConfig config) => new Court
        {
            BackLine = config.backLine,
            SuddenDeathBackLine = Mathf.Min(config.suddenDeathBackLine, config.backLine),
            SuddenDeathSeconds = config.suddenDeathSeconds,
            BallRadius = config.ballRadius,
            MinimumHitSpeed = config.minimumHitSpeed,
        };
    }
}
