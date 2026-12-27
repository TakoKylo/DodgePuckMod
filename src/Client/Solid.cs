using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Hard-edged, single-colour geometry, the way the game's own arena is made: shapes carry most of the
    /// detail, not textures. Colours are per vertex so light can be baked into them. Plain numbers only,
    /// so it also runs outside the game.
    /// </summary>
    internal sealed class Solid
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<int> Triangles = new List<int>();

        /// <summary>Only for the few things with a picture on them: empty, or one for every vertex.</summary>
        public readonly List<Vector2> Uvs = new List<Vector2>();

        /// <summary>Big faces are split into cells of about this size, in metres, so light can vary across them.</summary>
        public float Cell = 2.5f;

        /// <summary>Four corners, clockwise seen from the front.</summary>
        public void Quad(Color color, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int columns = Steps(Vector3.Distance(a, b)), rows = Steps(Vector3.Distance(a, d));
            var normal = Vector3.Cross(b - a, c - a).normalized;
            int first = Vertices.Count;
            for (int row = 0; row <= rows; row++)
            for (int column = 0; column <= columns; column++)
            {
                float u = column / (float)columns, v = row / (float)rows;
                Vertices.Add((a * (1f - u) + b * u) * (1f - v) + (d * (1f - u) + c * u) * v);
                Normals.Add(normal);
                Colors.Add(color);
            }
            for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                int i = first + row * (columns + 1) + column, up = i + columns + 1;
                Triangles.AddRange(new[] { i, i + 1, up + 1, i, up + 1, up });
            }
        }

        private int Steps(float length) => Math.Max(1, (int)Math.Ceiling(length / Cell - 0.001f));

        /// <summary>A box from its centre and three half-axes, with x cross y along z.</summary>
        private void Box(Color color, Vector3 centre, Vector3 x, Vector3 y, Vector3 z)
        {
            Face(color, centre + z, x, y);
            Face(color, centre - z, y, x);
            Face(color, centre + x, y, z);
            Face(color, centre - x, z, y);
            Face(color, centre + y, z, x);
            Face(color, centre - y, x, z);
        }

        private void Face(Color color, Vector3 centre, Vector3 u, Vector3 v) =>
            Quad(color, centre - u - v, centre + u - v, centre + u + v, centre - u + v);

        /// <summary>An upright box between two corners, given in any order.</summary>
        public void Block(Color color, float x0, float y0, float z0, float x1, float y1, float z1)
        {
            var half = new Vector3(Math.Abs(x1 - x0), Math.Abs(y1 - y0), Math.Abs(z1 - z0)) / 2f;
            Box(color, new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2f, new Vector3(half.x, 0f, 0f), new Vector3(0f, half.y, 0f), new Vector3(0f, 0f, half.z));
        }

        public void Beam(Color color, Vector3 from, Vector3 to, float width, float height)
        {
            var along = to - from;
            var direction = along.normalized;
            var side = Vector3.Cross(Math.Abs(direction.y) > 0.99f ? new Vector3(0f, 0f, 1f) : new Vector3(0f, 1f, 0f), direction).normalized;
            Box(color, (from + to) / 2f, side * (width / 2f), Vector3.Cross(direction, side) * (height / 2f), along / 2f);
        }

        /// <summary>A flat rectangle facing up, between two corners given in any order.</summary>
        public void Paint(Color color, float y, float x0, float z0, float x1, float z1)
        {
            if (x0 > x1) (x0, x1) = (x1, x0);
            if (z0 > z1) (z0, z1) = (z1, z0);
            Quad(color, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0));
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

        /// <summary>Four corners like <see cref="Quad"/>, but not split up, and corners may coincide.</summary>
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
        /// A stuffed pad on a wall: a slab with its front edges cut off. The front faces along
        /// <paramref name="out"/>, and <paramref name="centre"/> is the middle of the back.
        /// </summary>
        public void Pad(Color color, Vector3 centre, Vector3 @out, float width, float height, float depth, float bevel)
        {
            var up = new Vector3(0f, height / 2f, 0f);
            var side = Vector3.Cross(up, @out).normalized * (width / 2f);
            var upCut = new Vector3(0f, bevel, 0f);
            var sideCut = side.normalized * bevel;
            Vector3 shoulder = @out * (depth - bevel), front = @out * depth;
            // Corners from the wall out: back, shoulder, front.
            Vector3[] Loop(Vector3 offset, Vector3 s, Vector3 u) => new[]
            {
                centre + offset - s - u, centre + offset + s - u, centre + offset + s + u, centre + offset - s + u,
            };
            var back = Loop(new Vector3(0f, 0f, 0f), side, up);
            var mid = Loop(shoulder, side, up);
            var face = Loop(front, side - sideCut, up - upCut);
            Quad(color, face[0], face[1], face[2], face[3]);
            for (int i = 0; i < 4; i++)
            {
                int n = (i + 1) % 4;
                Quad(color, mid[i], mid[n], face[n], face[i]);
                Quad(color, back[i], back[n], mid[n], mid[i]);
            }
        }

        public void Rod(Color color, Vector3 from, Vector3 to, float radius, int sides = 6)
        {
            var direction = (to - from).normalized;
            var x = Vector3.Cross(Math.Abs(direction.y) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 1f, 0f), direction).normalized;
            var y = Vector3.Cross(direction, x);
            for (int i = 0; i < sides; i++)
            {
                var a = Around(i, sides) * radius;
                var b = Around(i + 1, sides) * radius;
                Vector3 pa = x * a.x + y * a.y, pb = x * b.x + y * b.y;
                Quad(color, from + pa, from + pb, to + pb, to + pa);
            }
        }

        /// <summary>A level hoop.</summary>
        public void Hoop(Color color, Vector3 centre, float radius, float thickness, int sides = 14)
        {
            for (int i = 0; i < sides; i++)
            {
                var a = Around(i, sides) * radius;
                var b = Around(i + 1, sides) * radius;
                Rod(color, centre + new Vector3(a.x, 0f, a.y), centre + new Vector3(b.x, 0f, b.y), thickness, 4);
            }
        }

        public void Ball(Color color, Vector3 centre, float radius, int around = 10, int up = 6)
        {
            for (int j = 0; j < up; j++)
            for (int i = 0; i < around; i++)
            {
                Vector3 a = OnSphere(i, j, around, up), b = OnSphere(i + 1, j, around, up), c = OnSphere(i + 1, j + 1, around, up), d = OnSphere(i, j + 1, around, up);
                Facet(color, ((a + b + c + d) / 4f).normalized, centre + a * radius, centre + d * radius, centre + c * radius, centre + b * radius);
            }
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

        private static Vector3 OnSphere(int i, int j, int around, int up)
        {
            double latitude = Math.PI * j / up;
            var ring = Around(i, around);
            float r = (float)Math.Sin(latitude);
            return new Vector3(ring.x * r, -(float)Math.Cos(latitude), ring.y * r);
        }

        private static Vector2 Around(int i, int sides)
        {
            double angle = 2.0 * Math.PI * i / sides;
            return new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
        }
    }
}
