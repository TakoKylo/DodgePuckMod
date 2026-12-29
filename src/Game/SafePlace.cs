using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Server: where someone who comes back in is put down. On their own half and clear of its lines, with
    /// nobody and nothing in the way, out of the path of every ball, and well away from the other team.
    /// </summary>
    internal static class SafePlace
    {
        private const float Step = 1.5f;
        private const float FromLines = 3f;
        private const float FromBodies = 2f, FromBalls = 1.2f, FromFlight = 3f;
        private const float LookAhead = 1.5f;       // s, how far ahead a ball's path counts
        private const float Slow = 2f;              // m/s. Below this a ball is as good as lying there.
        private const float FarEnough = 16f;        // m from the other team. Further away is no safer.
        private const float Radius = 0.6f, Height = 1.9f;

        /// <param name="start">Their place in the line-up, which they get as near to as is safe.</param>
        public static Vector3 Find(Player player, Vector3 start, Area area)
        {
            int side = Court.Side(player.Team);
            var inside = area.Inset(FromLines);
            var bodies = PlayerRegistry.GetPlayerBodies().Where(b => b.Player && !b.Player.IsReplay && b.Player != player).ToList();
            var balls = PuckRegistry.GetPucks().Where(p => p && !p.IsReplay).ToList();

            Vector3 best = start, second = start;
            float bestScore = float.MinValue, secondScore = float.MinValue;
            for (float z = FromLines; z <= inside.Back; z += Step)
            for (float x = -inside.Side; x <= inside.Side; x += Step)
            {
                if (inside.Outside(new Vector3(x, 0f, side * z)) > 0.01f) continue;
                var at = Arena.OnFloor(x, side * z);
                at.y = start.y;
                float score = Score(at, start, player.Team, bodies, balls, out bool clear);
                if (score <= (clear ? bestScore : secondScore) || !IsFree(at)) continue;
                if (clear) (best, bestScore) = (at, score);
                else (second, secondScore) = (at, score);
            }
            // With balls everywhere nothing may be clear. Then it is the best of what there is.
            return bestScore > float.MinValue ? best : second;
        }

        private static float Score(Vector3 at, Vector3 start, PlayerTeam team, List<PlayerBody> bodies, List<Puck> balls, out bool clear)
        {
            float body = 10f, opponent = FarEnough, ball = 10f, flight = 10f;
            foreach (var other in bodies)
            {
                float distance = Flat(other.transform.position - at).magnitude;
                body = Mathf.Min(body, distance);
                if (other.Player.Team != team) opponent = Mathf.Min(opponent, distance);
            }
            foreach (var other in balls)
            {
                var from = other.transform.position;
                var velocity = Flat(other.Rigidbody.linearVelocity);
                if (velocity.magnitude < Slow) ball = Mathf.Min(ball, Flat(from - at).magnitude);
                else flight = Mathf.Min(flight, ToPath(at, from, velocity * LookAhead));
            }
            clear = body >= FromBodies && ball >= FromBalls && flight >= FromFlight;
            return opponent + flight + Mathf.Min(body, 5f) + Mathf.Min(ball, 2f) - 0.25f * Flat(start - at).magnitude;
        }

        private static float ToPath(Vector3 at, Vector3 from, Vector3 way)
        {
            var to = Flat(at - from);
            return (to - way * Mathf.Clamp01(Vector3.Dot(to, way) / way.sqrMagnitude)).magnitude;
        }

        /// <summary>Room for a skater to stand, with only the floor under them.</summary>
        private static bool IsFree(Vector3 at) => !Physics.CheckCapsule(at + Vector3.up * (Radius + 0.1f), at + Vector3.up * (Height - Radius), Radius,
            ~LayerMask.GetMask("Ice"), QueryTriggerInteraction.Ignore);

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
