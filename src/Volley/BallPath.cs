using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Where a volleyball is and how it goes on from there, in the court's own coordinates. The air only holds it back
    /// along the floor, so up and down it is a plain throw. The server and its bots plan with this, and clients work out
    /// where a ball will come down.
    /// </summary>
    internal struct BallPath
    {
        /// <summary>How much a ball should have to spare above the net, in metres.</summary>
        public const float Spare = 0.12f;

        private const float StepSeconds = 0.01f;

        // It isn't thrown higher than this far below the ceiling.
        private const float BelowRoof = 0.4f;

        private static readonly Wall[] Around = { Wall.Side, Wall.Back, Wall.Roof };

        // What friction takes of the speed along a wall, and what the net gives back.
        private const float AlongWall = 0.9f, OffNet = 0.1f;

        public Vector3 At, Speed;

        public BallPath(Vector3 at, Vector3 speed)
        {
            At = at;
            Speed = speed;
        }

        /// <summary>A little later, off the walls, the roof and the net if it gets to them. The floor doesn't stop it.</summary>
        /// <returns>What it has met on the way.</returns>
        public Wall Go(in VolleyCourt court, float seconds)
        {
            float before = At.z;
            var met = Wall.None;
            At += Speed * seconds + Vector3.down * (0.5f * court.Fall * seconds * seconds);
            Speed.y -= court.Fall * seconds;
            float keeps = Mathf.Exp(-court.Drag * seconds);
            Speed.x *= keeps;
            Speed.z *= keeps;

            if (Turn(ref At.x, ref Speed.x, court.HalfWidth - court.BallRadius, court.Bounce)) (Speed.y, Speed.z, met) = (Speed.y * AlongWall, Speed.z * AlongWall, met | Wall.Side);
            if (Turn(ref At.z, ref Speed.z, court.HalfLength - court.BallRadius, court.Bounce)) (Speed.x, Speed.y, met) = (Speed.x * AlongWall, Speed.y * AlongWall, met | Wall.Back);
            float roof = VolleyCourt.Roof - court.BallRadius;
            if (At.y > roof && Speed.y > 0f) (At.y, Speed.y, met) = (roof, -court.Bounce * Speed.y, met | Wall.Roof);

            float side = Mathf.Sign(before), near = court.BallRadius + Cage.NetThickness / 2f;
            if (At.y < court.NetHeight && At.z * side < near && Speed.z * side < 0f) (At.z, Speed.z) = (side * near, -OffNet * Speed.z);
            return met;
        }

        private static bool Turn(ref float at, ref float speed, float wall, float bounce)
        {
            float side = Mathf.Sign(at);
            if (at * side < wall || speed * side <= 0f) return false;
            at = side * wall;
            speed *= -bounce;
            return true;
        }

        /// <summary>When and where it comes down to this height. False if it doesn't get there for a while.</summary>
        public bool ComesDown(in VolleyCourt court, float height, out Vector3 where, out float seconds) =>
            Ends(court, height, default, out where, out seconds, out _);

        /// <summary>The same for a ball that is played for: it may be out before that. Then this is where, and when.</summary>
        public bool Ends(in VolleyCourt court, float height, Course course, out Vector3 where, out float seconds, out bool isOut, float atMost = 8f)
        {
            var path = this;
            isOut = false;
            for (seconds = 0f; seconds < atMost; seconds += StepSeconds)
            {
                if (path.At.y <= height && path.Speed.y <= 0f)
                {
                    where = path.At;
                    return true;
                }
                float side = path.At.z;
                var met = path.Go(court, StepSeconds);
                if (side * path.At.z < 0f) isOut = course.Crosses(path.At.z, out _);
                foreach (var wall in Around)
                    if ((met & wall) != 0 && !isOut) isOut = course.Meets(court, wall, path.At.z, out _);
                if (!isOut) continue;
                where = path.At;
                return true;
            }
            where = path.At;
            return false;
        }

        // ---- throws ----

        /// <summary>How fast it has to go up to get this much higher.</summary>
        public static float Up(in VolleyCourt court, float higher) => Mathf.Sqrt(2f * court.Fall * Mathf.Max(0f, higher));

        /// <summary>How far 1 m/s along the floor gets it in this time.</summary>
        public static float Worth(in VolleyCourt court, float seconds) =>
            court.Drag * seconds < 0.001f ? seconds : (1f - Mathf.Exp(-court.Drag * seconds)) / court.Drag;

        /// <summary>And in what time it gets that far.</summary>
        public static float Seconds(in VolleyCourt court, float worth) =>
            court.Drag * worth < 0.001f ? worth : -Mathf.Log(Mathf.Max(0.001f, 1f - court.Drag * worth)) / court.Drag;

        /// <summary>The throw that comes down over there, by way of this height.</summary>
        public static Vector3 Throw(in VolleyCourt court, Vector3 from, Vector3 to, float top)
        {
            top = Mathf.Max(top, from.y + 0.05f, to.y + 0.05f);
            float up = Up(court, top - from.y), seconds = up / court.Fall + Mathf.Sqrt(2f * (top - to.y) / court.Fall), worth = Worth(court, seconds);
            return new Vector3((to.x - from.x) / worth, up, (to.z - from.z) / worth);
        }

        /// <summary>The same, but higher if it takes that to get over the net on the way.</summary>
        public static Vector3 Over(in VolleyCourt court, Vector3 from, Vector3 to, float top)
        {
            for (; ; top += 0.25f)
            {
                var speed = Throw(court, from, to, top);
                float seconds = Seconds(court, -from.z / speed.z);
                if (from.y + speed.y * seconds - court.Fall * seconds * seconds / 2f > court.OverNet + Spare || top + 0.25f > VolleyCourt.Roof - court.BallRadius - BelowRoof) return speed;
            }
        }
    }
}
