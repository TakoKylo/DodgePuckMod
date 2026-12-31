using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// The volleyball court: walls all around, up to the hall's roof, and a net across the middle. Blue has the half
    /// with +z, as in dodgeball. The server decides the numbers and sends them to the clients, which build from them
    /// what there is to see.
    /// </summary>
    internal struct VolleyCourt
    {
        /// <summary>How high the ball can go: the netting over the court is there, right under the hall's loudspeakers.</summary>
        public const float Roof = 10.3f;

        /// <summary>From the middle to the walls.</summary>
        public float HalfWidth, HalfLength;

        public float NetHeight;
        public float BallRadius;

        /// <summary>
        /// How the ball flies: how fast it falls (m/s²), the share of its speed along the floor that the air takes
        /// in a second, and the share that a wall gives back.
        /// </summary>
        public float Fall, Drag, Bounce;

        /// <summary>How often a team may touch the ball before it has to be over the net.</summary>
        public int Touches;

        /// <summary>What is out, see <see cref="Course"/>.</summary>
        public bool CeilingIsOut, BackWallIsOut;

        /// <summary>Whether everybody sees where the ball will come down.</summary>
        public bool ShowsLanding;

        /// <summary>How high the middle of a ball is that lies on the floor.</summary>
        public float Lying => BallRadius + 0.03f;

        /// <summary>How high it has to be to get over the net.</summary>
        public float OverNet => NetHeight + BallRadius;

        /// <summary>How far from the net the last of a team start, as a share of their half.</summary>
        public const float LastRow = 0.72f;

        /// <summary>Two at the net and three behind them, the way the positions are named in hockey.</summary>
        public Vector3 StartOf(string name, PlayerTeam team, Vector3 inHockey)
        {
            float x, z;
            switch (name)
            {
                case "LW": case "RW": (x, z) = (0.5f, 0.28f); break;
                case "LD": case "RD": (x, z) = (0.5f, LastRow); break;
                case "C": (x, z) = (0f, 0.5f); break;
                default: (x, z) = (0f, 0.85f); break;
            }
            return new Vector3(Mathf.Sign(inHockey.x) * x * HalfWidth, inHockey.y, Court.Side(team) * z * HalfLength);
        }

        public static VolleyCourt From(VolleyballConfig config) => new VolleyCourt
        {
            HalfWidth = Mathf.Clamp(config.courtWidth, 8f, 2f * (Court.HalfWidth - 0.5f)) / 2f,
            HalfLength = Mathf.Clamp(config.courtLength, 12f, 2f * (Court.HalfLength - 0.75f)) / 2f,
            NetHeight = Mathf.Clamp(config.netHeight, 0.5f, 5f),
            BallRadius = Mathf.Clamp(config.ballRadius, 0.1f, 1f),
            Fall = Mathf.Clamp(config.ballFall, 0.1f, 2f) * -Physics.gravity.y,
            Drag = Mathf.Clamp(config.ballDrag, 0f, 3f),
            Bounce = Mathf.Clamp01(config.ballBounciness),
            Touches = Mathf.Clamp(config.touchesPerSide, 1, 20),
            CeilingIsOut = config.ceilingIsOut,
            BackWallIsOut = config.backWallIsOut,
            ShowsLanding = config.showLanding,
        };
    }
}
