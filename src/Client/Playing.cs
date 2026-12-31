using UnityEngine;

namespace Dodgeball
{
    internal enum Game { None, Dodgeball, Volleyball }

    /// <summary>Which of the games in the gym is on, as far as the server has told, and what is different about its ball.</summary>
    internal static class Playing
    {
        /// <summary>What a volleyball looks like, for where only a dot stands for one.</summary>
        public static readonly Color Yellow = new Color(0.96f, 0.78f, 0.2f);

        public static Game Now => Volleyball ? Game.Volleyball : Dodgeball ? Game.Dodgeball : Game.None;

        // From the one to the other a server says that the new one is on before it says that the old one is over.
        public static bool Dodgeball => Wire.State.Active && !Volleyball;
        public static bool Volleyball => VolleyWire.State.Active;
        public static bool Either => Dodgeball || Volleyball;

        public static float BallRadius => Volleyball ? VolleyWire.State.Court.BallRadius : Wire.State.Court.BallRadius;
        public static Color BallColor => Volleyball ? Yellow : Look.Rubber;

        /// <summary>What a second of flight adds to a ball's speed.</summary>
        public static Vector3 Fall => Volleyball ? Arena.WayInWorld(Vector3.down * VolleyWire.State.Court.Fall) : Physics.gravity;
    }
}
