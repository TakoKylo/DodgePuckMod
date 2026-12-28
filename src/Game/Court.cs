using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Where the lines are. Each team owns the half its goal is in: from the centre line (z = 0) to its
    /// back line. Sudden death closes the court in two steps. First the back lines come up to the dotted
    /// lines and stop there, then they and the sides go in to the centre circle together. The server
    /// decides the numbers and sends them to the clients, which paint them.
    /// </summary>
    internal struct Court
    {
        /// <summary>From the middle to the walls.</summary>
        public const float HalfWidth = 22.5f, HalfLength = 45.75f;

        /// <summary>The painted circle in the middle.</summary>
        public const float CircleRadius = 6.65f;

        public float BackLine;
        public float BallRadius;
        public float MinimumHitSpeed;

        // Sudden death, in seconds: up to the dotted lines, waiting there, and on to the circle.
        public float DottedSeconds;
        public float HoldSeconds;
        public float CircleSeconds;

        /// <summary>Halfway between the centre line and a back line.</summary>
        public float DottedLine => Mathf.Max(BackLine / 2f, CircleRadius);

        /// <summary>How long into sudden death the sides leave the walls.</summary>
        public float SidesAfter => DottedSeconds + HoldSeconds;

        /// <summary>The team's side of the centre line: Blue has +z and Red has -z.</summary>
        public static int Side(PlayerTeam team) => team == PlayerTeam.Blue ? 1 : -1;

        /// <summary>What is in play this long into sudden death, or before it with 0.</summary>
        public Area AreaAt(float elapsed)
        {
            float first = Progress(elapsed, 0f, DottedSeconds), second = Progress(elapsed, SidesAfter, CircleSeconds);
            return new Area
            {
                Side = Mathf.Lerp(HalfWidth, CircleRadius, second),
                Back = Mathf.Lerp(Mathf.Lerp(BackLine, DottedLine, first), CircleRadius, second),
                Corner = CircleRadius * second,
            };
        }

        private static float Progress(float elapsed, float after, float seconds) =>
            elapsed <= after ? 0f : seconds <= 0f ? 1f : Mathf.Clamp01((elapsed - after) / seconds);

        public static Court From(DodgeballConfig config) => new Court
        {
            BackLine = config.backLine,
            BallRadius = config.ballRadius,
            MinimumHitSpeed = config.minimumHitSpeed,
            DottedSeconds = Mathf.Max(0, config.dottedLineSeconds),
            HoldSeconds = Mathf.Max(0, config.dottedLineHoldSeconds),
            CircleSeconds = Mathf.Max(0, config.circleSeconds),
        };
    }
}
