using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// What the mod models itself: the ball, and flat paint for the floor. Colours are per vertex. Plain
    /// numbers only, so it also runs outside the game.
    /// </summary>
    internal sealed class Solid
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<int> Triangles = new List<int>();

        /// <summary>Only for the few things with a picture on them: empty, or one for every vertex.</summary>
        public readonly List<Vector2> Uvs = new List<Vector2>();

        /// <summary>A flat rectangle facing up, between two corners given in any order.</summary>
        public void Paint(Color color, float y, float x0, float z0, float x1, float z1)
        {
            if (x0 > x1) (x0, x1) = (x1, x0);
            if (z0 > z1) (z0, z1) = (z1, z0);
            Facet(color, new Vector3(0f, 1f, 0f), new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0));
        }

        /// <summary>A sheet standing between two places on the floor, from one height to another, to be seen from both sides.</summary>
        public void Sheet(Color color, Vector2 from, Vector2 to, float low, float high)
        {
            var normal = new Vector3(from.y - to.y, 0f, to.x - from.x).normalized;
            Facet(color, normal, new Vector3(from.x, low, from.y), new Vector3(from.x, high, from.y), new Vector3(to.x, high, to.y), new Vector3(to.x, low, to.y));
        }

        /// <summary>A flat ring facing up; an inner radius of 0 makes a disc.</summary>
        public void PaintRing(Color color, float y, float inner, float outer, int sides)
        {
            for (int i = 0; i < sides; i++)
            {
                var a = Around(i, sides);
                var b = Around(i + 1, sides);
                Facet(color, new Vector3(0f, 1f, 0f), new Vector3(a.x * inner, y, a.y * inner), new Vector3(b.x * inner, y, b.y * inner),
                    new Vector3(b.x * outer, y, b.y * outer), new Vector3(a.x * outer, y, a.y * outer));
            }
        }

        /// <summary>Four corners, clockwise seen from the front. Some may coincide.</summary>
        private void Facet(Color color, Vector3 normal, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = Vertices.Count;
            foreach (var corner in new[] { a, b, c, d })
            {
                Vertices.Add(corner);
                Normals.Add(normal);
                Colors.Add(color);
            }
            if (a != b && b != c) Triangles.AddRange(new[] { i, i + 1, i + 2 });
            if (c != d && d != a) Triangles.AddRange(new[] { i, i + 2, i + 3 });
        }

        /// <summary>
        /// A ball whose picture is laid on like the six sides of a cube, so it never pinches at a pole. The
        /// seam runs around the middle: a strip in its own colour, seamHalfWidth being a share of the radius.
        /// </summary>
        public void WrappedBall(Color color, float radius, int cells, float repeats, Color seam, float seamHalfWidth)
        {
            // The strip takes the place of the middle grid line, so the number of cells has to be even.
            float half = (float)(Math.Asin(seamHalfWidth) * 2.0 / Math.PI);
            var even = new List<float>();
            var split = new List<float>();
            for (int i = 0; i <= cells; i++)
            {
                float at = i / (float)cells;
                even.Add(at);
                if (i * 2 != cells) split.Add(at);
                else split.AddRange(new[] { 0.5f - half, 0.5f + half });
            }
            foreach (int side in new[] { 1, -1 })
            for (int axis = 0; axis < 3; axis++)
            {
                Vector3 n = Unit(axis) * side, u = Unit((axis + 1) % 3) * side, v = Unit((axis + 2) % 3);
                // The strip crosses the four upright sides: along v on one pair, along u on the other.
                var across = axis == 0 ? split : even;
                var along = axis == 2 ? split : even;
                for (int j = 0; j + 1 < along.Count; j++)
                for (int i = 0; i + 1 < across.Count; i++)
                {
                    bool inSeam = axis == 0 && i == cells / 2 || axis == 2 && j == cells / 2;
                    int first = Vertices.Count;
                    for (int corner = 0; corner < 4; corner++)
                    {
                        float s = across[i + corner % 2], t = along[j + corner / 2];
                        var direction = (n + u * Spread(s) + v * Spread(t)).normalized;
                        Vertices.Add(direction * radius);
                        Normals.Add(direction);
                        Colors.Add(inSeam ? seam : color);
                        Uvs.Add(new Vector2(s, t) * repeats);
                    }
                    Triangles.AddRange(new[] { first, first + 1, first + 3, first, first + 3, first + 2 });
                }
            }
        }

        private static Vector3 Unit(int axis) => new Vector3(axis == 0 ? 1f : 0f, axis == 1 ? 1f : 0f, axis == 2 ? 1f : 0f);

        // Even steps on the ball rather than on the cube.
        private static float Spread(float s) => (float)Math.Tan((s - 0.5) * Math.PI / 2.0);

        private static Vector2 Around(int i, int sides)
        {
            double angle = 2.0 * Math.PI * i / sides;
            return new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
        }
    }
}
