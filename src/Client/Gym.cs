using System;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// The model of the gym: a school sports hall around the playing area. Made like the game's own
    /// arena, from simple modelled parts in flat, slightly washed-out colours. The arena's bleachers,
    /// crowd, lamps, speakers, scoreboards and goals stay, and so does the snow outside. Everything here is
    /// placed around them.
    /// The floor's wood and markings are from the ice skin the first dodgeball servers used,
    /// "Ponce's Dodgeball Court".
    /// </summary>
    internal static class Gym
    {
        // The playing area. Its walls are where the server's are.
        private const float HalfWidth = Court.HalfWidth;
        private const float HalfLength = Court.HalfLength;

        // The hall around it, just inside where the arena's shell was.
        private const float HallX = 33.7f;
        private const float HallZ = 52.55f;     // the scoreboards hang here
        private const float RoofY = 13.2f;

        private const float FloorY = 0.03f;     // the top of the ice
        private const float PaintY = 0.036f;
        public const float SideWallY = 1.25f;
        public const float NetTopY = 3.6f;
        public const float NetBack = 0.13f;     // from the face of the wall
        private const float GalleryY = 3.7f;
        private const float PadsY = 2f;
        private const float SillY = 6.2f, HeadY = 9f, WindowGap = 1.1f;   // the windows, and the wall from each to the next column

        // Rows of the arena's lamps.
        private const float LampRowZ = 46.91f;
        private const float LampSpacing = 10.425f;
        private const int LampRows = 10;
        private const float LampOuterX = 22.5f, LampInnerX = 7.58f;

        private static readonly Color Wood = Rgb(172, 128, 82);
        private static readonly Color Navy = Rgb(44, 66, 122);
        private static readonly Color Brick = Rgb(146, 50, 48);
        private static readonly Color Mustard = Rgb(176, 136, 34);
        private static readonly Color Cream = Rgb(190, 185, 170);
        private static readonly Color Slate = Rgb(104, 116, 130);
        private static readonly Color Steel = Rgb(74, 76, 82);
        private static readonly Color Deck = Rgb(148, 150, 152);
        private static readonly Color Dark = Rgb(38, 39, 44);
        private static readonly Color White = Rgb(226, 226, 220);
        private static readonly Color Rubber = Rgb(84, 88, 94);
        private static readonly Color Pane = Rgb(150, 178, 200);

        private static Color Team(int side) => side > 0 ? Navy : Brick;

        // ---- the floor ----

        // One repeat of the wood picture, and its average colour.
        private const float WoodLength = 2f * HalfLength / 5f;
        private const float WoodWidth = WoodLength / 1.502f;
        private static readonly Color WoodAverage = Rgb(184, 127, 80);

        private static readonly Color LineBlue = Rgb(20, 58, 150);
        private static readonly Color LineRed = Rgb(176, 14, 36);
        private static readonly Color LinePurple = Rgb(110, 14, 160);

        /// <summary>The planks. Its colours multiply the wood picture: light, and the stain of the painted areas.</summary>
        public static Solid Planks(Court court)
        {
            var planks = new Solid { Cell = 3f };
            var bare = new Color(1f, 1f, 1f, 1f);
            planks.Paint(bare, FloorY, -HalfWidth, -court.BackLine, HalfWidth, court.BackLine);
            foreach (int side in new[] { 1, -1 })
            {
                var stain = Over(Team(side), WoodAverage);
                planks.Paint(Mix(bare, stain, side > 0 ? 0.8f : 0.6f), FloorY, -HalfWidth, side * court.BackLine, HalfWidth, side * HalfLength);
                // The crease in front of the goal, which is wider away from it.
                Vector3 At(float x, float z) => new Vector3(side * x, PaintY, side * z);
                planks.Quad(stain, At(-4f, 35.6f), At(-2f, 39.9f), At(2f, 39.9f), At(4f, 35.6f));
            }
            Shade(planks);
            foreach (var p in planks.Vertices) planks.Uvs.Add(new Vector2(p.z / WoodLength, p.x / WoodWidth));
            return planks;
        }

        /// <summary>The painted lines, where the server has them.</summary>
        public static Solid Lines(Court court)
        {
            var lines = new Solid { Cell = 3f };
            const float y = PaintY + 0.004f, half = 0.17f;
            foreach (int side in new[] { 1, -1 })
            {
                var color = side > 0 ? LineBlue : LineRed;
                lines.Paint(color, y, -HalfWidth, side * court.BackLine - half, HalfWidth, side * court.BackLine + half);
                const int dashes = 11;
                float step = 2f * HalfWidth / dashes, z = side * court.DottedLine;
                for (int i = 0; i < dashes; i++)
                {
                    float x = -HalfWidth + (i + 0.5f) * step;
                    lines.Paint(color, y, x - step * 0.37f, z - half, x + step * 0.37f, z + half);
                }
            }
            lines.PaintRing(LinePurple, y, 6.45f, 6.65f, 72);
            lines.Paint(LinePurple, y + 0.002f, -HalfWidth, -half, HalfWidth, half);
            Shade(lines);
            return lines;
        }

        /// <summary>The warning signs behind the back lines, to be read by someone about to step over.</summary>
        public static Solid Signs(Court court)
        {
            var signs = new Solid { Cell = 3f };
            const float y = PaintY + 0.004f, halfLength = 4.6f, halfDepth = 2.14f;
            float middle = court.BackLine + (35.6f - court.BackLine) / 2f;
            foreach (int side in new[] { 1, -1 })
            foreach (float x in new[] { -14.8f, 0f, 14.8f })
            {
                int first = signs.Vertices.Count;
                signs.Paint(new Color(0.94f, 0.94f, 0.94f, 1f), y, x - halfLength, side * middle - halfDepth, x + halfLength, side * middle + halfDepth);
                for (int i = first; i < signs.Vertices.Count; i++)
                {
                    var p = signs.Vertices[i];
                    signs.Uvs.Add(new Vector2(0.5f + side * (p.x - x) / (2f * halfLength), 0.5f + (side * p.z - middle) / (2f * halfDepth)));
                }
            }
            Shade(signs);
            return signs;
        }

        // ---- the hall ----

        public static Solid Hall()
        {
            var hall = new Solid();
            foreach (int side in new[] { 1, -1 })
            {
                SideWall(hall, side);
                EndWall(hall, side);
                OuterWall(hall, side);
                Surroundings(hall, side);
            }
            Roof(hall);
            Shade(hall);
            return hall;
        }

        /// <summary>The low padded wall along the length, with the net posts on it. The net itself is hung by <see cref="CourtView"/>.</summary>
        private static void SideWall(Solid hall, int side)
        {
            float face = side * HalfWidth, back = side * (HalfWidth + 0.12f);
            var inwards = new Vector3(-side, 0f, 0f);
            hall.Block(Slate, back, 0f, -HalfLength, side * (HalfWidth + 0.26f), SideWallY, HalfLength);
            hall.Block(Mustard, face, FloorY, -HalfLength, back, 0.2f, HalfLength);
            hall.Block(Dark, face - side * 0.02f, SideWallY, -HalfLength, side * (HalfWidth + 0.28f), SideWallY + 0.07f, HalfLength);
            const int pads = 48;
            float width = 2f * HalfLength / pads;
            for (int i = 0; i < pads; i++)
            {
                float z = -HalfLength + (i + 0.5f) * width;
                hall.Pad(Team(z > 0f ? 1 : -1), new Vector3(back, 0.725f, z), inwards, width - 0.04f, 1.03f, 0.12f, 0.035f);
            }
            float netX = side * (HalfWidth + NetBack);
            for (int i = 0; i <= 16; i++)
            {
                float z = -HalfLength + i * 2f * HalfLength / 16;
                hall.Beam(Steel, new Vector3(netX, SideWallY, z), new Vector3(netX, NetTopY, z), 0.08f, 0.08f);
            }
            hall.Beam(Steel, new Vector3(netX, NetTopY, -HalfLength), new Vector3(netX, NetTopY, HalfLength), 0.08f, 0.08f);
        }

        /// <summary>The wall behind a goal: pads, doors and wall bars, a hoop above, and a gallery on top of it.</summary>
        private static void EndWall(Solid hall, int side)
        {
            const float doorX = 9.4f, doorHalf = 1.3f, barsX = 15.9f, barsHalf = 1.88f;
            float face = side * HalfLength, back = side * (HalfLength + 0.12f), behind = side * HallZ;
            var inwards = new Vector3(0f, 0f, -side);

            hall.Block(Cream, -HallX, 0f, back, HallX, GalleryY, behind);
            hall.Block(Mustard, -HalfWidth, FloorY, face, HalfWidth, 0.2f, back);
            hall.Block(Team(side), -HalfWidth, 2.3f, face + side * 0.1f, HalfWidth, 2.55f, back);
            const int pads = 24;
            float width = 2f * HalfWidth / pads;
            for (int i = 0; i < pads; i++)
            {
                float x = -HalfWidth + (i + 0.5f) * width;
                float ax = Math.Abs(x);
                if (Math.Abs(ax - doorX) < doorHalf || Math.Abs(ax - barsX) < barsHalf) continue;
                hall.Pad(Team(side), new Vector3(x, (0.21f + PadsY) / 2f, back), inwards, width - 0.04f, PadsY - 0.21f, 0.12f, 0.04f);
            }
            foreach (int end in new[] { 1, -1 })
            {
                Door(hall, end * doorX, doorHalf, back, side);
                Bars(hall, end * barsX, barsHalf - 0.1f, back, side);
            }
            Basket(hall, side);
            Gallery(hall, side, back, behind);
        }

        private static void Door(Solid hall, float x, float half, float wall, int side)
        {
            float outer = wall - side * 0.1f, leaf = wall - side * 0.05f;
            hall.Block(Dark, x - half, FloorY, wall, x - half + 0.12f, 2.25f, outer);
            hall.Block(Dark, x + half - 0.12f, FloorY, wall, x + half, 2.25f, outer);
            hall.Block(Dark, x - half, 2.13f, wall, x + half, 2.25f, outer);
            foreach (int hand in new[] { 1, -1 })
            {
                float near = x + hand * 0.015f, far = x + hand * (half - 0.12f), middle = (near + far) / 2f;
                hall.Block(Slate, near, FloorY, wall, far, 2.13f, leaf);
                hall.Block(Steel, near + hand * 0.12f, 1.0f, leaf, far - hand * 0.12f, 1.09f, leaf - side * 0.07f);
                hall.Block(Dark, middle - 0.2f, 1.35f, leaf, middle + 0.2f, 1.9f, leaf - side * 0.012f);
                hall.Block(Pane, middle - 0.16f, 1.39f, leaf, middle + 0.16f, 1.86f, leaf - side * 0.018f);
            }
        }

        private static void Bars(Solid hall, float x, float half, float wall, int side)
        {
            float rail = wall - side * 0.16f;
            for (int i = 0; i <= 3; i++)
            {
                float u = x - half + i * 2f * half / 3f;
                hall.Block(Wood * 0.8f, u - 0.04f, FloorY, wall, u + 0.04f, 3.1f, rail);
            }
            for (int i = 0; i < 14; i++)
            {
                float y = 0.3f + i * 0.21f;
                hall.Rod(Wood * 1.08f, new Vector3(x - half, y, rail + side * 0.04f), new Vector3(x + half, y, rail + side * 0.04f), 0.024f, 6);
            }
        }

        private static void Basket(Solid hall, int side)
        {
            const float bottom = 2.95f, top = 4.02f, half = 0.9f;
            float board = side * (HalfLength - 1.2f), front = board - side * 0.05f, wall = side * (HalfLength + 0.1f);
            foreach (int hand in new[] { 1, -1 })
            {
                hall.Beam(Steel, new Vector3(hand * 0.5f, 3.2f, wall), new Vector3(hand * 0.5f, 3.2f, board), 0.07f, 0.07f);
                hall.Beam(Steel, new Vector3(hand * 0.5f, 2.6f, wall), new Vector3(hand * 0.5f, 3.2f, board), 0.05f, 0.05f);
            }
            hall.Block(White, -half, bottom, front, half, top, board);
            // The frame and the shooter's square, as strips standing just proud of the board.
            float strip = front - side * 0.012f;
            Frame(hall, Team(side), 0f, bottom, half, top - bottom, 0.06f, front, strip);
            Frame(hall, Team(side), 0f, bottom + 0.16f, 0.3f, 0.46f, 0.045f, front, strip);
            var hoop = new Vector3(0f, bottom + 0.1f, front - side * 0.42f);
            hall.Block(Brick, -0.09f, bottom + 0.05f, front, 0.09f, bottom + 0.15f, front - side * 0.2f);
            hall.Hoop(Brick, hoop, 0.24f, 0.018f);
            for (int i = 0; i < 10; i++)
            {
                double a = 2.0 * Math.PI * i / 10, b = 2.0 * Math.PI * (i + 1) / 10;
                Vector3 On(double angle, float radius, float drop) => hoop + new Vector3((float)Math.Cos(angle) * radius, -drop, (float)Math.Sin(angle) * radius);
                hall.Rod(White, On(a, 0.23f, 0f), On(b, 0.17f, 0.22f), 0.008f, 3);
                hall.Rod(White, On(b, 0.23f, 0f), On(a, 0.17f, 0.22f), 0.008f, 3);
                hall.Rod(White, On(a, 0.17f, 0.22f), On(b, 0.13f, 0.42f), 0.008f, 3);
                hall.Rod(White, On(b, 0.17f, 0.22f), On(a, 0.13f, 0.42f), 0.008f, 3);
            }
        }

        private static void Frame(Solid hall, Color color, float x, float y, float half, float height, float thickness, float z0, float z1)
        {
            hall.Block(color, x - half, y, z0, x + half, y + thickness, z1);
            hall.Block(color, x - half, y + height - thickness, z0, x + half, y + height, z1);
            hall.Block(color, x - half, y + thickness, z0, x - half + thickness, y + height - thickness, z1);
            hall.Block(color, x + half - thickness, y + thickness, z0, x + half, y + height - thickness, z1);
        }

        private static void Gallery(Solid hall, int side, float front, float behind)
        {
            hall.Block(Dark, -HallX, GalleryY, front - side * 0.16f, HallX, GalleryY + 0.16f, behind);
            float rail = front + side * 0.06f;
            const int posts = 30;
            for (int i = 0; i <= posts; i++)
            {
                float x = -HallX + 0.1f + i * (2f * HallX - 0.2f) / posts;
                hall.Beam(Steel, new Vector3(x, GalleryY, rail), new Vector3(x, GalleryY + 1.15f, rail), 0.05f, 0.05f);
            }
            foreach (float y in new[] { 0.45f, 0.8f, 1.15f })
                hall.Beam(y > 1f ? Mustard : Steel, new Vector3(-HallX, GalleryY + y, rail), new Vector3(HallX, GalleryY + y, rail), 0.05f, 0.05f);

            hall.Block(Slate, -HallX, GalleryY, behind, HallX, GalleryY + 2.2f, behind + side * 0.2f);
            hall.Block(Cream, -HallX, GalleryY + 2.2f, behind, HallX, RoofY, behind + side * 0.2f);
            hall.Block(Team(side), -HallX, GalleryY + 2.1f, behind - side * 0.03f, HallX, GalleryY + 2.35f, behind);
        }

        /// <summary>The hall's long wall behind the bleachers: columns, and a row of windows up high.</summary>
        private static void OuterWall(Solid hall, int side)
        {
            float wall = side * HallX, inner = wall - side * 0.03f;
            hall.Block(Slate, wall, 0f, -HallZ, wall + side * 0.2f, 4.2f, HallZ);
            hall.Block(Cream, wall, 4.2f, -HallZ, wall + side * 0.2f, SillY, HallZ);
            hall.Block(Cream, wall, HeadY, -HallZ, wall + side * 0.2f, RoofY, HallZ);
            // The wall between the windows, which are open: the glass in them is WindowPanes.
            for (int i = 0; i < LampRows; i++)
                hall.Block(Cream, wall, SillY, i == 0 ? -HallZ : LampZ(i) - WindowGap, wall + side * 0.2f, HeadY, i == LampRows - 1 ? HallZ : LampZ(i) + WindowGap);
            hall.Block(Mustard, wall, 4.1f, -HallZ, inner, 4.3f, HallZ);
            for (int i = 0; i < LampRows; i++)
            {
                float z = LampZ(i);
                hall.Block(Steel, wall, 0f, z - 0.2f, wall - side * 0.35f, 12f, z + 0.2f);
                if (i == LampRows - 1) break;
                float z0 = z + WindowGap, z1 = LampZ(i + 1) - WindowGap;
                hall.Block(Dark, wall + side * 0.2f, SillY - 0.12f, z0 - 0.12f, wall - side * 0.12f, SillY, z1 + 0.12f);
                hall.Block(Dark, wall + side * 0.2f, HeadY, z0 - 0.12f, wall - side * 0.12f, HeadY + 0.12f, z1 + 0.12f);
                for (int m = 0; m <= 5; m++)
                {
                    float u = z0 + m * (z1 - z0) / 5f;
                    hall.Block(Dark, wall + side * 0.05f, SillY, u - 0.05f, wall - side * 0.08f, HeadY, u + 0.05f);
                }
                hall.Block(Dark, wall + side * 0.05f, (SillY + HeadY) / 2f - 0.04f, z0, wall - side * 0.06f, (SillY + HeadY) / 2f + 0.04f, z1);
            }
        }

        /// <summary>The glass in the windows, to be drawn see-through: it is snowing out there.</summary>
        public static Solid WindowPanes()
        {
            var panes = new Solid { Cell = 100f };
            var tint = new Color(Linear(Pane.r), Linear(Pane.g), Linear(Pane.b), 0.16f);
            foreach (int side in new[] { 1, -1 })
                for (int i = 0; i + 1 < LampRows; i++)
                {
                    float x = side * (HallX + 0.1f), z0 = LampZ(i) + WindowGap, z1 = LampZ(i + 1) - WindowGap;
                    if (side < 0) (z0, z1) = (z1, z0);
                    panes.Quad(tint, new Vector3(x, SillY, z1), new Vector3(x, SillY, z0), new Vector3(x, HeadY, z0), new Vector3(x, HeadY, z1));
                }
            return panes;
        }

        /// <summary>What stands on the floor outside the court. The bleachers take |z| under 32.</summary>
        private static void Surroundings(Solid hall, int side)
        {
            hall.Paint(Rubber, 0.012f, side * HalfWidth, -HallZ, side * HallX, HallZ);
            for (int i = -2; i <= 2; i++) Bench(hall, side * 24.6f, i * 12.72f);
            foreach (int end in new[] { 1, -1 })
            {
                Mats(hall, side * 30.6f, end * 36.6f);
                BallCage(hall, side * 26.2f, end * 40.6f);
                VaultingBox(hall, side * 31f, end * 42f);
            }
        }

        private static void Bench(Solid hall, float x, float z)
        {
            const float length = 4.6f;
            foreach (float plank in new[] { -0.12f, 0.12f })
                hall.Block(Wood, x + plank - 0.105f, 0.4f, z - length / 2f, x + plank + 0.105f, 0.45f, z + length / 2f);
            for (int i = -1; i <= 1; i++)
            {
                float u = z + i * (length / 2f - 0.35f);
                hall.Block(Steel, x - 0.2f, 0.34f, u - 0.04f, x + 0.2f, 0.4f, u + 0.04f);
                foreach (int leg in new[] { 1, -1 }) hall.Block(Steel, x + leg * 0.17f - 0.025f, 0f, u - 0.025f, x + leg * 0.17f + 0.025f, 0.34f, u + 0.025f);
            }
        }

        private static void Mats(Solid hall, float x, float z)
        {
            for (int i = 0; i < 5; i++)
            {
                // Stacked by hand: none of them quite square.
                float dx = (Random01((int)z + i, 11) - 0.5f) * 0.22f, dz = (Random01((int)z + i, 12) - 0.5f) * 0.3f;
                hall.Block(i % 2 == 0 ? Navy : Mustard, x - 1f + dx, 0.012f + i * 0.21f, z - 1.8f + dz, x + 1f + dx, 0.2f + i * 0.21f, z + 1.8f + dz);
            }
        }

        private static void VaultingBox(Solid hall, float x, float z)
        {
            for (int i = 0; i < 4; i++)
            {
                float half = 0.62f - i * 0.07f;
                hall.Block(Wood * (i % 2 == 0 ? 0.95f : 1.05f), x - half, 0.02f + i * 0.26f, z - half - 0.5f, x + half, 0.27f + i * 0.26f, z + half + 0.5f);
            }
            hall.Block(Brick, x - 0.4f, 1.06f, z - 0.9f, x + 0.4f, 1.2f, z + 0.9f);
        }

        private static void BallCage(Solid hall, float x, float z)
        {
            const float w = 0.55f, l = 1f, bottom = 0.25f, top = 1.1f;
            foreach (int a in new[] { 1, -1 })
            {
                foreach (int b in new[] { 1, -1 })
                    hall.Beam(Steel, new Vector3(x + a * w, 0.08f, z + b * l), new Vector3(x + a * w, top, z + b * l), 0.05f, 0.05f);
                foreach (float y in new[] { bottom, 0.55f, 0.83f, top })
                {
                    hall.Beam(Steel, new Vector3(x + a * w, y, z - l), new Vector3(x + a * w, y, z + l), 0.03f, 0.03f);
                    hall.Beam(Steel, new Vector3(x - w, y, z + a * l), new Vector3(x + w, y, z + a * l), 0.03f, 0.03f);
                }
            }
            hall.Block(Dark, x - w, bottom - 0.03f, z - l, x + w, bottom, z + l);
            for (int i = 0; i < 12; i++)
            {
                int layer = i / 8, column = i % 8 % 2, row = i % 8 / 2;
                hall.Ball(i % 5 == 3 ? Mustard : i % 5 == 1 ? Navy : Brick,
                    new Vector3(x - 0.26f + column * 0.52f, 0.5f + layer * 0.42f, z - 0.72f + row * 0.48f + layer * 0.24f), 0.24f, 10, 6);
            }
        }

        // ---- the roof: a truss over every row of lamps ----

        private static float LampZ(int row) => -LampRowZ + row * LampSpacing;

        private static void Roof(Solid hall)
        {
            const float low = 12.05f, high = 13f, ridge = 12.66f;
            hall.Quad(Deck, new Vector3(-HallX, RoofY, -HallZ), new Vector3(HallX, RoofY, -HallZ), new Vector3(HallX, RoofY, HallZ), new Vector3(-HallX, RoofY, HallZ));
            for (float z = -HallZ + 1f; z < HallZ; z += 1.75f)
                hall.Block(Deck * 0.8f, -HallX, RoofY - 0.07f, z - 0.07f, HallX, RoofY, z + 0.07f);
            // The speakers hang from the middle one.
            hall.Beam(Steel, new Vector3(0f, ridge, -HallZ), new Vector3(0f, ridge, HallZ), 0.16f, 0.18f);
            foreach (float x in new[] { 11.2f, 22.5f })
                foreach (int side in new[] { 1, -1 })
                    hall.Beam(Steel, new Vector3(side * x, high, -HallZ), new Vector3(side * x, high, HallZ), 0.12f, 0.16f);

            for (int row = 0; row < LampRows; row++)
            {
                float z = LampZ(row);
                hall.Beam(Steel, new Vector3(-HallX, low, z), new Vector3(HallX, low, z), 0.2f, 0.16f);
                hall.Beam(Steel, new Vector3(-HallX, high, z), new Vector3(HallX, high, z), 0.2f, 0.16f);
                const int bays = 24;
                for (int i = 0; i < bays; i++)
                {
                    float x0 = -HallX + i * 2f * HallX / bays, x1 = -HallX + (i + 1) * 2f * HallX / bays;
                    hall.Beam(Steel, new Vector3(x0, i % 2 == 0 ? low : high, z), new Vector3(x1, i % 2 == 0 ? high : low, z), 0.09f, 0.09f);
                }
                foreach (int side in new[] { 1, -1 })
                {
                    hall.Rod(Dark, new Vector3(side * LampOuterX, 9f, z), new Vector3(side * LampOuterX, low, z), 0.035f, 5);
                    hall.Rod(Dark, new Vector3(side * LampInnerX, 11.7f, z), new Vector3(side * LampInnerX, low, z), 0.035f, 5);
                }
            }
        }

        // ---- light ----

        /// <summary>
        /// The arena's lamps are baked into its own objects and light nothing new, so their light is worked
        /// out here and stored in the vertex colours, along with some darkening where surfaces meet.
        /// </summary>
        private static void Shade(Solid solid)
        {
            for (int i = 0; i < solid.Vertices.Count; i++)
            {
                var p = solid.Vertices[i];
                var n = solid.Normals[i];
                float light = 0f;
                for (int row = 0; row < LampRows; row++)
                {
                    light += Lamp(p, n, LampOuterX, 7.9f, LampZ(row)) + Lamp(p, n, -LampOuterX, 7.9f, LampZ(row));
                    light += Lamp(p, n, LampInnerX, 10.6f, LampZ(row)) + Lamp(p, n, -LampInnerX, 10.6f, LampZ(row));
                }
                float sky = 0.24f + 0.08f * n.y;
                float bounce = 0.3f * Math.Max(0f, 0.45f - 0.55f * n.y) * Math.Max(0.35f, 1f - p.y / 26f);     // off the wooden floor
                float corner = Corner(p, n);
                var albedo = solid.Colors[i];
                solid.Colors[i] = new Color(
                    Linear(albedo.r) * (light * 1.00f + sky * 0.96f + bounce * 1.20f) * corner,
                    Linear(albedo.g) * (light * 0.98f + sky * 1.00f + bounce * 0.95f) * corner,
                    Linear(albedo.b) * (light * 0.93f + sky * 1.08f + bounce * 0.70f) * corner, 1f);
            }
        }

        private static float Lamp(Vector3 p, Vector3 n, float x, float y, float z)
        {
            float dx = x - p.x, dy = y - p.y, dz = z - p.z;
            if (dy < 0.2f) return 0f;   // they shine down
            float squared = dx * dx + dy * dy + dz * dz;
            if (squared > 1600f) return 0f;
            float distance = (float)Math.Sqrt(squared);
            float facing = (dx * n.x + dy * n.y + dz * n.z) / distance;
            if (facing <= 0f) return 0f;
            float down = dy / distance;     // widest straight below
            return 34f * facing * down / (squared + 12f);
        }

        /// <summary>1 in the open, less near the floor and in the corners between walls and floor.</summary>
        private static float Corner(Vector3 p, Vector3 n)
        {
            float shade = 1f;
            if (n.y < 0.5f && p.y < 1f) shade *= 0.72f + 0.28f * p.y;
            if (n.y > 0.5f && p.y < 0.1f)
            {
                float ax = Math.Abs(p.x), az = Math.Abs(p.z);
                float toWall = Math.Min(Math.Abs(ax - HalfWidth), Math.Min(Math.Abs(HallX - ax), Math.Abs(HalfLength - az)));
                shade *= 0.74f + 0.26f * Math.Min(1f, toWall / 2.2f);
            }
            return shade;
        }

        // ---- small things ----

        /// <summary>What to multiply a picture of colour <paramref name="under"/> by to get <paramref name="wanted"/>.</summary>
        private static Color Over(Color wanted, Color under) => new Color(wanted.r / under.r, wanted.g / under.g, wanted.b / under.b, 1f);

        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1f);
        private static Color Mix(Color a, Color b, float amount) => new Color(a.r + (b.r - a.r) * amount, a.g + (b.g - a.g) * amount, a.b + (b.b - a.b) * amount, 1f);
        private static float Linear(float v) => (float)Math.Pow(Math.Max(0f, v), 2.2);

        private static float Random01(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
            }
        }
    }
}
