using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// The court's numbers (<see cref="Court"/>, <see cref="Area"/>) are those of the game's own rink. A server can
    /// have Competitive Adjustments make its arena larger or smaller, or move it, and change that during a game. It
    /// does so to the level, with the walls and the gym in it, and the lines have to go along. So wherever something
    /// is compared with them, this first says where on the court it is.
    /// </summary>
    internal static class Arena
    {
        private const float Ice = 0.03f, SinksIn = 0.002f;

        private static Transform level;

        public static void Is(Level now) => level = now ? now.transform : null;

        /// <summary>The place on the court of something in the world.</summary>
        public static Vector3 ToCourt(Vector3 world) => level ? level.InverseTransformPoint(world) : world;

        /// <summary>And the other way around.</summary>
        public static Vector3 ToWorld(Vector3 court) => level ? level.TransformPoint(court) : court;

        /// <summary>A way in the world, as it is on the court. Longer or shorter there, if the arena is another size.</summary>
        public static Vector3 WayOnCourt(Vector3 way) => level ? level.InverseTransformVector(way) : way;

        /// <summary>And the other way around.</summary>
        public static Vector3 WayInWorld(Vector3 way) => level ? level.TransformVector(way) : way;

        /// <summary>That place on the floor, in the world.</summary>
        public static Vector3 OnFloor(float x, float z)
        {
            var at = ToWorld(new Vector3(x, Ice, z));
            at.y -= SinksIn;
            return at;
        }

        /// <summary>How high things lie that lie on the floor. They sink in a little.</summary>
        public static float FloorY => OnFloor(0f, 0f).y;
    }
}
