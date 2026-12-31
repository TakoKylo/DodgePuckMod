using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dodgeball
{
    /// <summary>The volleyball court on the minimap: both halves in their colours, its lines and the net. <see cref="CourtMap"/> puts it there.</summary>
    internal static class VolleyMap
    {
        private const float Margin = 1.08f;
        private static readonly Color White = new Color(0.95f, 0.95f, 0.92f, 0.9f);

        private static VolleyCourt Field => VolleyWire.State.Court;

        public static Vector3 Corner => Arena.OnFloor(Field.HalfWidth, Field.HalfLength);

        /// <summary>What the map has to show for the court to fill it, instead of the whole rink. As wide for its length as that.</summary>
        public static Bounds Around(Bounds rink)
        {
            var half = Corner - Arena.OnFloor(0f, 0f);
            float share = Mathf.Max(half.x / rink.extents.x, half.z / rink.extents.z) * Margin;
            return new Bounds(rink.center, rink.size * Mathf.Min(1f, share));
        }

        public static void DrawFloor(Painter2D painter, Rect rect)
        {
            float x = Field.HalfWidth, z = Field.HalfLength;
            foreach (int side in new[] { 1, -1 })
            {
                // The third in front of the net is another shade, as on the floor. Both are dark, or the players would hardly show on them.
                var team = PlayerUtils.GetTeamColor(side > 0 ? PlayerTeam.Blue : PlayerTeam.Red);
                foreach (var (to, light) in new[] { (z, 0.42f), (z / 3f, 0.58f) })
                {
                    CourtMap.Trace(painter, rect, true, CourtMap.Box(-x, 0f, x, side * to));
                    painter.fillColor = new Color(team.r * light, team.g * light, team.b * light);
                    painter.Fill();
                }
            }
        }

        public static List<CourtMap.Line> Lines()
        {
            float x = Field.HalfWidth, z = Field.HalfLength;
            CourtMap.Line Across(float at, float width) => new CourtMap.Line { Color = White, Width = width, Points = CourtMap.Across(at, -x, x) };
            return new List<CourtMap.Line>
            {
                Across(z / 3f, 1.5f),
                Across(-z / 3f, 1.5f),
                new CourtMap.Line { Color = White, Width = 2.5f, Closed = true, Points = CourtMap.Box(-x, -z, x, z) },
                Across(0f, 4f),
            };
        }
    }
}
