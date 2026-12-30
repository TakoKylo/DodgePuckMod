using System.Numerics;
using static Model;

/// <summary>What is behind the walls: the corridors, as far as one can see through a door's window, and the equipment room with its shutter half up.</summary>
sealed partial class Hall
{
    /// <summary>A flat piece of a room in the measure of what is being built, its light in the map.</summary>
    void Face(string name, Vector3 lowerLeft, Vector3 right, Vector3 up, float w, float h, float density, params Vector4[] holes) => Clad(name, P(lowerLeft), D(right) * w, D(up) * h, density, holes);

    /// <summary>Two tubes under a white tray, h high, its middle at z, along z.</summary>
    void TubeLamp(float x, float h, float z, float length, float strength)
    {
        float a = length / 2f; On(Mat.Paint, White); Plate(x, z, 0.2f, length + 0.08f, 0.01f, h - 0.055f, h - 0.001f, 0.008f); foreach (int s in Two) { m.Shining(Rgb(240, 247, 255), 2.4f); Bar(V(x + s * 0.05f, h - 0.078f, z - a + 0.03f), V(x + s * 0.05f, h - 0.078f, z + a - 0.03f), 0.013f, 10); Fine(() => { On(Mat.Paint, White); foreach (int e in Two) Block(x + s * 0.05f - 0.014f, h - 0.095f, z + e * (a - 0.018f) - 0.012f, x + s * 0.05f + 0.014f, h - 0.05f, z + e * (a - 0.018f) + 0.012f, 0.003f); }); }
        Light(Lamp.Tube(zone, P(x, h - 0.12f, z - a), P(x, h - 0.12f, z + a), 0.04f, L(Rgb(238, 245, 255), strength)));
    }

    // ---- the corridors ----

    /// <summary>Behind a pair of doors, in the doors' own measure: z goes on into it.</summary>
    void Corridor(string at, int seed)
    {
        const float half = 1.5f, high = 2.7f, z0 = 0.045f, z1 = 6.5f, y = FloorY, line = 1.28f; const float deep = z1 - z0, dense = 14f; string name = "corridor " + at + " ";
        On(Mat.Tiles, Rgb(158, 150, 134)); Face(name + "floor", V(-half, y, z0), X, Z, 2f * half, deep, dense); On(Mat.Paint, Rgb(226, 224, 216, 0.4f)); Face(name + "ceiling", V(-half, high, z1), X, -Z, 2f * half, deep, dense);
        foreach (var (color, u0, u1, part) in new[] { (Dim(seed % 2 == 0 ? Rgb(84, 126, 118) : Slate, 0.95f), y, line, "low"), (WallCream, line, high, "high") })
        {
            On(Mat.Block, color); Face(name + part + " left", V(-half, u0, z0), Z, Y, deep, u1 - u0, dense); Face(name + part + " right", V(half, u0, z1), -Z, Y, deep, u1 - u0, dense); Face(name + part + " end", V(-half, u0, z1), X, Y, 2f * half, u1 - u0, dense);
            Face(name + part + " front", V(half, u0, z0), -X, Y, 2f * half, u1 - u0, dense, new Vector4(half - 1.18f, 0f, half + 1.18f, 2.13f - u0));
        }
        Group("corridor " + at, P(0f, 1.3f, 3f), () => Twice(() =>
        {
            // A dark line between the colours, a skirting, two lamps, the pipe they hang on to
            On(Mat.Paint, Dim(Slate, 0.45f)); foreach (int s in Two) { Block(s * half - (s > 0 ? 0.008f : 0f), line - 0.02f, z0, s * half + (s > 0 ? 0f : 0.008f), line + 0.02f, z1); Block(s * half - (s > 0 ? 0.014f : 0f), y, z0, s * half + (s > 0 ? 0f : 0.014f), y + 0.1f, z1); }
            Block(-half, line - 0.02f, z1 - 0.008f, half, line + 0.02f, z1); Block(-half, y, z1 - 0.014f, half, y + 0.1f, z1); foreach (float z in new[] { 1.75f, 4.75f }) TubeLamp(0f, high, z, 1.5f, 13f); On(Mat.Paint, Pale); Bar(V(0.16f, high - 0.012f, z0), V(0.16f, high - 0.012f, z1), 0.0105f, 8);
            In(Move(0f, y, z1), () => ExitDoor(seed % 2 == 0, high - y));
            In(Turn(-90f) * Move(-half, y, 2.55f), () => Lockers(10, seed * 3, seed % 3 == 0 ? Rgb(190, 146, 40) : seed % 2 == 0 ? Rgb(52, 74, 132) : Rgb(150, 44, 42)));
            In(Turn(90f) * Move(half, y, 3.1f), () =>
            {
                // A bench under the pictures, and what somebody left on it
                In(Move(0.4f, 0f, -0.32f), () => GymBench(2.4f)); string[] all = ["play", "duck", "dance", "five", "fixtures", "ball"]; for (int k = 0; k < 3; k++) In(Move(-1.35f + 0.95f * k, 1.78f, 0f), () => Poster(all[(seed + k * 2) % 6]));
                Fine(() => { In(Move(-0.35f, 0.33f, -0.33f), () => Rucksack(seed % 2 == 0 ? Rgb(196, 90, 30) : Rgb(40, 110, 90), seed)); In(Turn(14f) * Move(0.75f, 0f, -0.62f), () => { Sneaker(Rgb(230, 230, 226), Rgb(200, 30, 40), 1); In(Turn(-22f) * Move(0.13f, 0f, 0.03f), () => Sneaker(Rgb(230, 230, 226), Rgb(200, 30, 40), -1)); }); });
                In(Move(2.35f, 0f, 0f), Extinguisher);
            });
            Fine(() => { In(Turn(-90f) * Move(-half, y, 5.1f), () => { In(Move(0f, 1.6f, 0f), () => Photo("photo 1999", 0.5f, seed)); }); In(Move(0.98f, y, z1 - 0.55f), () => Bin(seed % 2 == 0, seed)); Put_(-0.72f, y, 4.75f, 0f, () => Crumpled(V(0f, 0.03f, 0f), 0.035f, seed, Snowy)); });
        }));
    }

    // ---- the equipment room ----

    const float StoreHalf = 1.95f, StoreHigh = 3.05f, StoreZ = 38.9f;

    /// <summary>Its opening in the wall at z = 0, 3.9 wide: the shutter stopped where somebody could just get under it.</summary>
    void Store()
    {
        const float half = 4.1f, high = 3.16f, z0 = 0.2f, z1 = 4.3f, y = Under, dense = 14f, low = 2.32f; const float deep = z1 - z0;
        // The wall is thick
        On(Mat.Block, Slate); foreach (int s in Two) m.Flat(P(s * StoreHalf, 0f, 0f), P(s * StoreHalf, StoreHigh, 0f), P(s * StoreHalf, StoreHigh, z0), P(s * StoreHalf, 0f, z0), D(X * -s)); m.Flat(P(-StoreHalf, StoreHigh, 0f), P(StoreHalf, StoreHigh, 0f), P(StoreHalf, StoreHigh, z0), P(-StoreHalf, StoreHigh, z0), D(-Y));
        On(Mat.Concrete, Rgb(128, 126, 122)); Face("store floor", V(-half, y, z0), X, Z, 2f * half, deep, dense); Face("store sill", V(-StoreHalf, y, 0f), X, Z, 2f * StoreHalf, z0, dense); On(Mat.Concrete, Rgb(196, 194, 188)); Face("store ceiling", V(-half, high, z1), X, -Z, 2f * half, deep, dense);
        On(Mat.Block, Rgb(204, 200, 188)); Face("store left", V(-half, y, z0), Z, Y, deep, high - y, dense); Face("store right", V(half, y, z1), -Z, Y, deep, high - y, dense); Face("store back", V(-half, y, z1), X, Y, 2f * half, high - y, dense); Face("store front", V(half, y, z0), -X, Y, 2f * half, high - y, dense, new Vector4(half - StoreHalf, 0f, half + StoreHalf, StoreHigh - y));
        Group("shutter", P(0f, 2.7f, 0f), () => Twice(() =>
        {
            On(Mat.Paint, Dark); foreach (int s in Two) { float a = s * StoreHalf; Block(MathF.Min(a, a + s * 0.1f), 0f, -0.11f, MathF.Max(a, a + s * 0.1f), StoreHigh, -0.075f, 0.004f); Block(MathF.Min(a, a + s * 0.1f), 0f, -0.035f, MathF.Max(a, a + s * 0.1f), StoreHigh, -0.0005f, 0.004f); Block(a + s * 0.085f - 0.015f, 0f, -0.08f, a + s * 0.085f + 0.015f, StoreHigh, -0.03f); Fine(() => { On(Mat.Steel, Plated); for (int k = 0; k < 6; k++) Turned(V(a + s * 0.05f, 0.3f + k * 0.5f, -0.11f), -Z, 6, V(0.012f, 0f), V(0.012f, 0f), V(0.012f, 0.008f), V(0f, 0.0085f)); On(Mat.Paint, Dark); }); }
            // The box it rolls up in, its motor
            On(Mat.Paint, Rgb(150, 154, 158)); Block(-StoreHalf - 0.14f, StoreHigh, -0.4f, StoreHalf + 0.14f, StoreHigh + 0.44f, -0.001f, 0.02f); On(Mat.Paint, Dark); foreach (int s in Two) Block(s * (StoreHalf + 0.14f) - 0.012f, StoreHigh - 0.02f, -0.415f, s * (StoreHalf + 0.14f) + 0.012f, StoreHigh + 0.455f, -0.001f, 0.004f); On(Mat.Paint, Rgb(40, 74, 130)); Turned(V(StoreHalf + 0.15f, StoreHigh + 0.2f, -0.2f), X, 18, V(0.1f, 0f), V(0.1f, 0.2f), V(0.07f, 0.22f), V(0f, 0.22f));
            Fine(() => { On(Mat.Paint, Rgb(120, 124, 128)); foreach (float x in new[] { -1.3f, 0f, 1.3f }) Block(x - 0.003f, StoreHigh + 0.004f, -0.4015f, x + 0.003f, StoreHigh + 0.436f, -0.399f); On(Mat.Steel, Plated); for (int k = 0; k < 9; k++) foreach (float dy in new[] { 0.025f, 0.415f }) Screw(-2f + k * 0.5f, StoreHigh + dy, -0.4f, -Z, 0.0055f, 8); });
            // Its slats: each a flat curve, hooked into the one above
            On(Mat.Steel, Rgb(176, 180, 184, 0.9f)); const float slat = 0.095f; for (float u = low + 0.07f; u < StoreHigh; u += slat) { float a = u; Vector2[] line = Rough ? [V(-0.045f, a), V(-0.072f, a + slat * 0.5f), V(-0.045f, a + slat)] : [V(-0.047f, a), V(-0.058f, a + 0.012f), V(-0.07f, a + 0.03f), V(-0.073f, a + 0.048f), V(-0.07f, a + 0.066f), V(-0.058f, a + 0.082f), V(-0.047f, a + 0.088f), V(-0.052f, a + slat)];
                // Smooth over its curve, inside and outside, and closed where it is hooked in
                foreach (int face in Two) for (int i = 0; i + 1 < line.Length; i++) for (int k = 0; k < 3; k++)
                {
                    Model.Corner C(int j, int l) { Vector2 along = line[Math.Min(l + 1, line.Length - 1)] - line[Math.Max(l - 1, 0)]; float x = -StoreHalf + 2f * StoreHalf * j / 3f; return new(P(x, line[l].Y, line[l].X + (face > 0 ? 0f : 0.002f)), D(Vector3.Normalize(V(0f, -along.X, -along.Y)) * face), new(2f * x, 2f * line[l].Y + u * 7.3f)); }
                    m.Quad(C(k, i), C(k + 1, i), C(k + 1, i + 1), C(k, i + 1), D(-Z) * face);
                }
                if (!Rough) foreach (var up in new[] { -Y, Y }) m.Flat(P(-StoreHalf, a + slat, -0.052f), P(StoreHalf, a + slat, -0.052f), P(StoreHalf, a + slat, -0.045f), P(-StoreHalf, a + slat, -0.045f), D(up));
            }
            On(Mat.Paint, Yellow); Block(-StoreHalf + 0.004f, low, -0.078f, StoreHalf - 0.004f, low + 0.075f, -0.036f, 0.005f); On(Mat.Rubber, Coal); Block(-StoreHalf + 0.01f, low - 0.03f, -0.07f, StoreHalf - 0.01f, low, -0.044f, 0.006f); Fine(() => { On(Mat.Paint, Coal); for (int k = 0; k < 19; k++) { float x = -1.86f + k * 0.205f; m.Flat(P(x, low + 0.004f, -0.0784f), P(x + 0.07f, low + 0.071f, -0.0784f), P(x + 0.15f, low + 0.071f, -0.0784f), P(x + 0.08f, low + 0.004f, -0.0784f), D(-Z)); } });
            In(Move(0f, StoreHigh + 0.72f, 0f), () => SignPlate("equipment", 1.2f)); In(Move(StoreHalf + 0.5f, 0f, 0f), ShutterBox);
        }));
        In(Move(0f, 0f, z1), () =>
        {
            // Four racks along the back, and what the school owns
            foreach (var (x, k) in new[] { (-3.05f, 0), (-1.02f, 1), (1.02f, 2), (3.05f, 3) }) { int n = k; float at = x; Group("rack " + (k + 1), P(at, 1.2f, -0.4f), () => Twice(() => In(Move(at, y, -0.01f), () => Shelves(n)))); }
        });
        Group("store", P(0f, 1.2f, 1.6f), () => Twice(() =>
        {
            foreach (int s in Two) In(Turn(90f) * Move(s * 1.7f, 0f, 1.7f), () => TubeLamp(0f, high, 0f, 1.5f, 64f));
            // Left: hoops and rackets on the wall, benches on end. Right: rolled mats, a cage of balls
            In(Turn(-90f) * Move(-half, y, 1.7f), () => { In(Move(-0.55f, 1.95f, 0f), () => Hoops(6, 4)); for (int k = 0; k < 5; k++) { float x = 0.3f + 0.27f * k; int n = k; On(Mat.Steel, Plated); Bar(V(x, 2.02f, 0f), V(x, 2.05f, -0.06f), 0.004f, 6); In(Roll(3f * (R(n, 7) - 0.5f)) * Move(x, 2.05f - 0.65f, -0.035f), () => Racket(n % 2 == 0 ? Rgb(30, 80, 180) : Rgb(190, 30, 40))); } });
            In(Move(-3.3f, y, 1.2f), () => MatPile(5, 8)); In(Turn(90f) * Move(half - 0.35f, y, 1.5f), () => { for (int k = 0; k < 4; k++) { int n = k; In(Move(-0.75f + 0.46f * k, 0f, -0.05f * (k % 2)), () => { MatRollUp(n % 2 == 0 ? MatBlue : Rgb(176, 40, 44)); }); } });
        }));
    }

    /// <summary>A rolled mat that stands on its end.</summary>
    void MatRollUp(Vector4 color) => In(Roll(90f) * Move(0f, 0.5f, 0f), () => In(Move(0f, -0.2f, 0f), () => MatRoll(color, 0.2f, 1f)));

    /// <summary>One of the racks: 1.9 wide, 0.55 deep, four boards, each with its label. Its back at z = 0.</summary>
    void Shelves(int which)
    {
        const float w = 0.95f, d = 0.55f, high = 2.3f; float[] at = [0.14f, 0.7f, 1.26f, 1.82f]; var blue = Rgb(58, 84, 126, 1f); On(Mat.Paint, blue); foreach (int s in Two) foreach (float z in new[] { -d + 0.022f, -0.022f }) { Block(s * (w - 0.02f) - 0.02f, 0f, z - 0.02f, s * (w - 0.02f) + 0.02f, high, z + 0.02f, 0.003f); float a = z; int e = s; Fine(() => { if (a > -0.1f) return; On(Mat.Rubber, Rgb(12, 13, 15)); for (int k = 0; k < 30; k++) Block(e * (w - 0.02f) - 0.004f, 0.06f + k * 0.075f, a - 0.0204f, e * (w - 0.02f) + 0.004f, 0.075f + k * 0.075f, a - 0.02f, 0f, Side.Back); On(Mat.Paint, blue); }); }
        Strip(V(-w + 0.03f, 0.2f, -0.008f), V(w - 0.03f, 2.2f, -0.008f), 0.03f, 0.003f); Strip(V(w - 0.03f, 0.2f, -0.004f), V(-w + 0.03f, 2.2f, -0.004f), 0.03f, 0.003f);
        for (int k = 0; k < 4; k++)
        {
            float y = at[k]; On(Mat.Paint, Rgb(222, 112, 30, 1.1f)); foreach (float z in new[] { -d + 0.012f, -0.052f }) Block(-w + 0.04f, y - 0.075f, z - 0.012f, w - 0.04f, y - 0.018f, z + 0.012f, 0.004f); On(Mat.Wood, Vary(Rgb(202, 164, 112), which * 4 + k, 31, 0.08f)); Block(-w + 0.04f, y - 0.018f, -d + 0.026f, w - 0.04f, y, -0.005f, 0.002f);
        }
        Fine(() => { for (int k = 0; k < 2; k++) { float y = at[k == 0 ? 2 : 1]; Front($"shelf {which * 2 + k}", k == 0 ? -0.3f : 0.32f, y - 0.0465f, -d - 0.0006f, 0.24f); } });
        void On_(int k, Action what) => In(Move(0f, at[k], -0.27f), what); int seed = which * 100;
        switch (which)
        {
            case 0:
                // Balls (good), balls (flat)
                On_(2, () => { for (int i = 0; i < 4; i++) Loose(i == 2 ? Ball.Kind.Volley : Ball.Kind.Dodge, -0.66f + 0.44f * i, 0f, 0.01f, seed + i, null, 0.205f); }); On_(1, () => { for (int i = 0; i < 4; i++) { int n = i; In(Turn(80f * R(seed, i)) * Move(-0.64f + 0.42f * i, 0f, 0.02f * i), () => FlatBall(n == 1 ? Rgb(40, 70, 160) : n == 3 ? Rgb(196, 110, 44) : Rgb(180, 36, 34))); } In(Turn(20f) * Move(0.1f, 0.088f, 0.02f), () => FlatBall(Rgb(170, 34, 34))); });
                On_(0, () => { foreach (var (x, kind) in new[] { (-0.6f, Ball.Kind.Medicine), (-0.2f, Ball.Kind.Medicine), (0.2f, Ball.Kind.Basket), (0.52f, Ball.Kind.Basket) }) Loose(kind, x, 0f, 0.02f, seed + (int)(x * 10f), null, kind == Ball.Kind.Medicine ? 0.15f : 0.12f); }); On_(3, () => { for (int i = 0; i < 6; i++) Loose(i % 2 == 0 ? Ball.Kind.Foot : Ball.Kind.Volley, -0.7f + 0.27f * i, 0f, 0.05f * (i % 2), seed + 30 + i, null, 0.108f); });
                break;
            case 1:
                // Cones and bibs, nets and ropes
                On_(2, () => { In(Move(-0.62f, 0f, 0f), () => ConeStack(7, 3)); In(Move(-0.28f, 0f, 0.02f), () => ConeStack(5, 4)); Vector4[] c = [Rgb(226, 190, 30), Rgb(30, 86, 190), Rgb(200, 36, 40), Rgb(40, 150, 80)]; for (int i = 0; i < 3; i++) for (int k = 0; k < 5; k++) Cloth_(0.12f + 0.3f * i, 0.012f + 0.024f * k, 0f, 0.25f, 0.3f, c[(i + (k > 3 ? 1 : 0)) % 4], seed + i * 9 + k); });
                On_(1, () => { foreach (var (x, c, k) in new[] { (-0.55f, Rgb(206, 178, 120), 1), (0.05f, Rgb(228, 226, 216), 2), (0.6f, Rgb(40, 90, 180), 3) }) { On(Mat.Cloth, c); Loops(x, 0f, 0.01f, 0.17f, 0.011f, 7, seed + k); } }); On_(0, () => { In(Move(-0.45f, 0f, 0f), () => Markers(12, 3)); In(Turn(90f) * Move(0.45f, 0.005f, 0f), () => MatRoll(Rgb(60, 140, 90), 0.16f, 0.5f)); });
                On_(3, () => { for (int i = 0; i < 4; i++) { int n = i; In(Move(-0.62f + 0.42f * i, 0f, 0f), () => Tub(n % 2 == 0 ? Rgb(40, 90, 170, 1.2f) : Rgb(190, 44, 40, 1.2f), n)); } });
                break;
            case 2:
                // Left shoes. What nobody may open
                On_(2, () => { Vector4[] c = [Rgb(230, 230, 226), Rgb(40, 60, 130), Rgb(190, 40, 40), Rgb(40, 42, 48), Rgb(226, 180, 40), Rgb(70, 150, 90)]; for (int i = 0; i < 6; i++) { int n = i; In(Turn(6f * (R(seed, i) - 0.5f)) * Move(-0.68f + 0.27f * i, 0f, -0.06f), () => Sneaker(c[n], c[(n + 2) % 6], -1)); } });
                On_(1, ForbiddenBox); On_(0, () => { In(Move(-0.45f, 0f, 0f), Toolbox); In(Move(0.42f, 0f, 0.02f), () => Bucket(Rgb(60, 66, 74))); }); On_(3, () => { In(Turn(5f) * Move(-0.45f, 0f, 0f), LostBox); In(Turn(-12f) * Move(0.4f, 0f, 0f), Boombox); });
                break;
            default:
                // Whistles (wet), hoops
                On_(2, () => { for (int i = 0; i < 2; i++) { int n = i; In(Move(-0.62f + 0.24f * i, 0f, -0.05f), () => { Jar(n == 0 ? Rgb(120, 170, 200, 0.6f) : Rgb(160, 190, 206, 0.6f)); }); } for (int i = 0; i < 5; i++) { int n = i; In(Turn(70f * R(seed, 20 + i)) * Move(-0.05f + 0.19f * i, 0f, -0.08f + 0.12f * R(seed, 30 + i)), Whistle); } });
                On_(1, () => { Vector4[] c = [Rgb(226, 60, 50), Rgb(246, 196, 40), Rgb(40, 130, 210), Rgb(60, 170, 90)]; for (int i = 0; i < 6; i++) { int n = i; In(Tip(90f) * Move(0.02f * (i % 3), 0.012f + 0.024f * i, 0.01f * (i % 2)), () => Hoop(0.3f, c[n % 4])); } }); On_(0, () => ScooterBoards(4, 5)); On_(3, () => { foreach (int s in Two) In(Turn(s * 7f) * Move(s * 0.44f, 0f, 0f), () => { CardBox(0.6f, 0.32f, 0.42f, s > 0 ? "s fragile" : "s a", seed + s); }); });
                break;
        }
    }

    /// <summary>A ball without air: a dish with a fold in it.</summary>
    void FlatBall(Vector4 color) { On(Mat.Paint, color); int n = Few(26); m.Sheet(n, 8, (u, v) => { float a = u * MathF.Tau, r, y; if (v < 0.5f) { float t = v * 2f; r = 0.13f + 0.075f * MathF.Sin(t * MathF.PI / 2f); y = 0.055f * t; } else { float t = (v - 0.5f) * 2f; r = 0.205f * (1f - t * t); y = 0.055f + 0.05f * MathF.Sin(MathF.Min(1f, t * 1.6f) * MathF.PI / 2f) - 0.075f * t * t; } r *= 1f + 0.06f * MathF.Sin(a * 2f + 0.6f) + 0.03f * MathF.Sin(a * 5f); return P(r * MathF.Cos(a), MathF.Max(0f, y + 0.008f * MathF.Sin(a * 3f) * v), r * MathF.Sin(a)); }, Vector2.One); }

    /// <summary>Folded cloth, one piece of a pile.</summary>
    void Cloth_(float x, float y, float z, float w, float d, Vector4 color, int seed) { On(Mat.Cloth, Vary(color, seed, 5, 0.06f)); In(Turn(5f * (R(seed, 6) - 0.5f)) * Move(x + 0.01f * (R(seed, 7) - 0.5f), y, z), () => Plate(0f, 0f, w, d, 0.02f, -0.0115f, 0.0115f, 0.009f)); }

    /// <summary>A plastic tub without a lid, full of small things.</summary>
    void Tub(Vector4 color, int seed)
    {
        On(Mat.Paint, color); Loft(Rounded(1f, 1f, 0.12f, 3), 2, t => (V(0f, 0.0005f + 0.2035f * t, 0f), X * (0.29f + 0.05f * t), Z * -(0.34f + 0.05f * t))); foreach (int s in Two) { Block(s * 0.17f - 0.012f, 0.196f, -0.2f, s * 0.17f + 0.012f, 0.208f, 0.2f, 0.003f); Block(-0.17f, 0.196f, s * 0.195f - 0.012f, 0.17f, 0.208f, s * 0.195f + 0.012f, 0.003f); }
        On(Mat.Paint, Dim(color, 0.5f)); Plate(0f, 0f, 0.32f, 0.37f, 0.03f, 0.2f, 0.2015f, 0f, false); Fine(() => { for (int k = 0; k < 9; k++) { float x = -0.1f + 0.1f * (k % 3), z = -0.12f + 0.12f * (k / 3); int n = seed * 10 + k; if (seed % 2 != 0 && k % 2 == 1) continue; if (seed % 2 == 0) Loose(Ball.Kind.Foam, x, 0.17f, z, n, null, 0.045f); else In(Tip(60f * R(n, 1)) * Turn(360f * R(n, 2)) * Move(x, 0.205f, z), Shuttle); } });
    }

    /// <summary>Something in cardboard, taped shut.</summary>
    void CardBox(float w, float h, float d, string label, int seed)
    {
        On(Mat.Paint, Vary(Rgb(188, 148, 100, 0.5f), seed, 3, 0.07f)); Block(-w / 2f, 0f, -d / 2f, w / 2f, h, d / 2f, 0.004f); Fine(() => { On(Mat.Paint, Rgb(206, 182, 128, 1.3f)); Block(-w / 2f - 0.0006f, h - 0.09f, -0.03f, w / 2f + 0.0006f, h + 0.0006f, 0.03f); Block(-0.0006f + w / 2f, h - 0.09f, -0.03f, w / 2f + 0.0008f, h, 0.03f); On(Mat.Paint, Rgb(120, 90, 56)); Block(-w / 2f, h, -0.001f, w / 2f, h + 0.0009f, 0.001f); if (label != null) Front(label, -w * 0.18f, h * 0.5f, -d / 2f - 0.0008f, w * 0.34f); Front("s up", w * 0.34f, h * 0.55f, -d / 2f - 0.0008f, 0.07f); });
    }

    /// <summary>The same without its lid: one looks into it.</summary>
    void OpenBox(float w, float h, float d, int seed)
    {
        const float t = 0.004f; On(Mat.Paint, Vary(Rgb(188, 148, 100, 0.5f), seed, 3, 0.07f)); foreach (int s in Two) { Block(s * w / 2f - t, 0f, -d / 2f, s * w / 2f + t, h, d / 2f); Block(-w / 2f, 0f, s * d / 2f - t, w / 2f, h, s * d / 2f + t); } Block(-w / 2f, 0.006f, -d / 2f, w / 2f, 0.011f, d / 2f, 0f, Side.Top);
        Fine(() => { Front("s up", w * 0.34f, h * 0.5f, -d / 2f - t - 0.0008f, 0.07f); On(Mat.Paint, Rgb(206, 182, 128, 1.3f)); foreach (int s in Two) Block(MathF.Min(s * (w / 2f + t), s * (w / 2f + t + 0.0006f)), 0f, -0.03f, MathF.Max(s * (w / 2f + t), s * (w / 2f + t + 0.0006f)), 0.07f, 0.03f); });
    }

    /// <summary>A crate with a chain around it. Something in there is looking back.</summary>
    void ForbiddenBox()
    {
        const float w = 0.34f, h = 0.4f, d = 0.2f; var plank = Rgb(150, 108, 66); m.Split = 0.1f; for (int k = 0; k < 4; k++) { float y0 = k == 0 ? 0f : 0.004f + k * h / 4f, y1 = 0.004f + (k + 1) * h / 4f - (k == 2 ? 0.022f : 0.004f); On(Mat.Wood, Vary(plank, k, 60, 0.12f)); Block(-w, y0, -d, w, y1, -d + 0.016f, 0.003f); foreach (int s in Two) Block(MathF.Min(s * w, s * (w - 0.016f)), y0, -d + 0.016f, MathF.Max(s * w, s * (w - 0.016f)), y1, d, 0.002f); }
        m.Split = 0f; On(Mat.Wood, Dim(plank, 0.9f)); Block(-w - 0.006f, h, -d - 0.006f, w + 0.006f, h + 0.018f, d + 0.006f, 0.003f); foreach (int s in Two) Block(s * (w - 0.03f) - 0.024f, 0f, -d - 0.014f, s * (w - 0.03f) + 0.024f, h, -d, 0.003f); On(Mat.Rubber, Rgb(4, 4, 5)); Block(-w + 0.02f, 0.01f, -d + 0.03f, w - 0.02f, h - 0.01f, -d + 0.034f, 0f, Side.Back);
        Fine(() =>
        {
            // Two eyes behind the gap
            foreach (int s in Two) { m.Shining(Rgb(255, 240, 170), 1.1f); Turned(V(-0.06f + s * 0.036f, 0.2885f, -d + 0.028f), -Z, 14, V(0.0125f, 0f), V(0.011f, 0.003f), V(0f, 0.004f)); On(Mat.Paint, Rgb(6, 6, 8)); Turned(V(-0.06f + s * 0.036f + 0.003f, 0.2885f, -d + 0.0238f), -Z, 10, V(0.0055f, 0f), V(0f, 0.0006f)); }
            On(Mat.Steel, Plated); for (int k = 0; k < 18; k++) Link(V(-w - 0.01f + 0.04f * k, 0.16f + 0.02f * MathF.Cos(k * 0.36f), -d - 0.021f), V(1f, -0.1f * MathF.Sin(k * 0.36f), 0f), k % 2 == 0); On(Mat.Steel, Brass); Panel(0.02f, 0.105f, 0.045f, 0.04f, 0.006f, -d - 0.034f, -d - 0.018f, 0.003f); On(Mat.Steel, Chrome); Pipe(0.0035f, 7, false, V(0.007f, 0.122f, -d - 0.026f), V(0.007f, 0.142f, -d - 0.026f), V(0.013f, 0.15f, -d - 0.026f), V(0.027f, 0.15f, -d - 0.026f), V(0.033f, 0.142f, -d - 0.026f), V(0.033f, 0.122f, -d - 0.026f)); In(Roll(-7f) * Move(0.16f, 0.32f, -d - 0.002f), () => Front("do not touch", 0f, 0f, 0f, 0.17f));
        });
    }
}
