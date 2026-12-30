using System.Numerics;
using static Model;

/// <summary>
/// Under the roof: trusses with their bolts, what the lamps hang from, spiral ducts, sprinklers, four hoops folded up out of
/// the way, a curtain that can part the hall, and everything that was ever thrown too high.
/// </summary>
sealed partial class Hall
{
    const float ChordLow = 12.02f, ChordHigh = 12.86f, PurlinY = ChordHigh + 0.08f, DuctX = 15f, DuctY = 11.35f, DuctR = 0.42f; const int Webs = 28;
    static float Node(int i) => -HX + i * 2f * HX / Webs;
    static float PurlinX(int i) => -HX + 0.05f + i * (2f * HX - 0.1f) / 24f;

    void Ceiling()
    {
        Use(Mat.Deck, Rgb(212, 227, 244), m.NewChart("roof", new Vector3(-HX, Roof, -HZ), new Vector3(0f, 0f, 2f * HZ), new Vector3(2f * HX, 0f, 0f), -Vector3.UnitY, 5f));
        m.Flat(new(-HX, Roof, -HZ), new(HX, Roof, -HZ), new(HX, Roof, HZ), new(-HX, Roof, HZ), -Vector3.UnitY);
        // Purlins across the trusses: folded channels
        Vector2[] channel = [new(-0.035f, 0f), new(0.035f, 0f), new(0.035f, 0.012f), new(-0.023f, 0.012f), new(-0.023f, 0.26f), new(-0.035f, 0.26f)];
        for (int i = 0; i < 25; i++) { Use(Mat.Paint, Rgb(190, 197, 204), null, 3.5f); m.Extrude(new(PurlinX(i), PurlinY, -HZ), new(PurlinX(i), PurlinY, HZ), Vector3.UnitX, Vector3.UnitY, channel); }
        for (int row = 0; row < Rows; row++) RoofTruss(row);
        // The arena's speakers hang from this
        Use(Mat.Paint, Steel, null, 3f); m.Beam(new(0f, 12.68f, -HZ), new(0f, 12.68f, HZ), 0.14f, 0.18f); Use(Mat.Steel, Plated, null, 3f); m.Rod(new(0.085f, 12.63f, -HZ), new(0.085f, 12.63f, HZ), 0.012f, 5);
        WindBracing(); foreach (int side in Two) { AirDuct(side); Tray(side); } Sprinklers(); Curtain(); Heaters();
        int number = 0; foreach (int s in Two) foreach (int e in Two) In(Stand(new(s * PurlinX(18), 0f, e * 20.85f), X * s), () => Group("hoop up " + ++number, P(0f, 11.7f, 2.4f), () => Twice(HoopUp)));
        LostUpThere();
    }

    /// <summary>Angles for the chords, bars between them, and a lamp for every quarter of it.</summary>
    void RoofTruss(int row)
    {
        float z = LampZ(row); Vector2[] chord = [new(-0.075f, 0f), new(0.075f, 0f), new(0.075f, 0.011f), new(0.008f, 0.011f), new(0.008f, 0.08f), new(-0.008f, 0.08f), new(-0.008f, 0.011f), new(-0.075f, 0.011f)];
        Use(Mat.Paint, Steel, null, 2.5f); m.Extrude(new(-HX, ChordLow, z), new(HX, ChordLow, z), Vector3.UnitZ, Vector3.UnitY, chord); m.Extrude(new(-HX, PurlinY, z), new(HX, PurlinY, z), Vector3.UnitZ, -Vector3.UnitY, chord);
        for (int i = 0; i < Webs; i++)
        {
            float x0 = Node(i), x1 = Node(i + 1); m.Beam(new(x0, i % 2 == 0 ? ChordLow + 0.05f : ChordHigh + 0.03f, z), new(x1, i % 2 == 0 ? ChordHigh + 0.03f : ChordLow + 0.05f, z), 0.045f, 0.045f, 0f, false);
            if (i % 2 == 1) { m.Beam(new(x0, ChordLow + 0.05f, z), new(x0, ChordHigh + 0.03f, z), 0.03f, 0.03f, 0f, false); m.Oriented(new(x0, ChordHigh - 0.03f, z), X, Y, Z, new(0.16f, 0.075f, 0.007f), 0f, Side.All & ~Side.Top); }
            else if (i > 0) m.Oriented(new(x0, ChordLow + 0.1f, z), X, Y, Z, new(0.16f, 0.075f, 0.007f), 0f, Side.All & ~Side.Bottom);
        }
        // The lamps' cable comes in a pipe along the lower chord
        Use(Mat.Steel, Plated, null, 3f); foreach (int s in Two) foreach (var (a, b) in new[] { (24.84f, OuterLamp + 0.09f), (OuterLamp - 0.09f, InnerLamp + 0.09f) }) m.Rod(new(s * a, ChordLow - 0.025f, z + 0.03f), new(s * b, ChordLow - 0.025f, z + 0.03f), 0.012f, 6);
        for (int part = 0; part < 4; part++)
        {
            int k = part; bool outer = part is 0 or 3; float x = (outer ? OuterLamp : InnerLamp) * (part < 2 ? -1f : 1f);
            In(Move(0f, 0f, z), () => Group($"truss {row + 1} {k + 1}", P((Node(7 * k) + Node(7 * k + 7)) / 2f, 12f, 0f), () =>
            {
                Twice(() => { In(Move(x, 0f, 0f), () => Hanger(outer ? 9f : 11.68f)); if (!outer && row % 2 == 1) In(Move(MathF.Sign(x) * 11.6f, ChordLow, -0.02f), () => Detector(row * 4 + k)); }); Fine(() => Bolts(7 * k, 7 * k + 7));
            }));
        }
    }

    /// <summary>A lamp hangs from a box under the truss: on a rod, with a wire in case the rod ever breaks, its cable wound like a spring. y: the lamp's top.</summary>
    void Hanger(float y)
    {
        const float top = ChordLow; bool far = top - y > 1f; On(Mat.Paint, Dark); Block(-0.09f, top - 0.1f, -0.07f, 0.09f, top, 0.07f, 0.008f); On(Mat.Steel, Plated); Bar(V(0f, y, 0f), V(0f, top - 0.1f, 0f), 0.012f, 8, false); On(Mat.Rubber, Black);
        if (!far) Cable(0.0065f, 6, V(0.05f, y + 0.02f, 0.01f), V(0.13f, y + 0.09f, 0.03f), V(0.12f, (y + top) / 2f, 0.03f), V(0.05f, top - 0.1f, 0.02f)); else if (Rough) Bar(V(0.045f, y + 0.1f, 0.02f), V(0.05f, top - 0.1f, 0.02f), 0.011f, 5, false); else { Coil(0.03f, 0.0062f, 17, V(0.045f, y + 0.1f, 0.02f), V(0.05f, y + 1.0f, 0.025f)); Cable(0.0062f, 6, V(0.05f, y + 1.0f, 0.025f), V(0.03f, y + 1.32f, 0.02f), V(0.06f, y + 1.9f, 0.02f), V(0.032f, y + 2.4f, 0.02f), V(0.05f, top - 0.1f, 0.02f)); }
        Fine(() =>
        {
            // Two hooks grip the chord
            On(Mat.Steel, Plated); foreach (int s in Two) { Block(s * 0.055f - 0.02f, top + 0.011f, -0.1f, s * 0.055f + 0.02f, top + 0.024f, 0.1f, 0.002f); foreach (int e in Two) { Bar(V(s * 0.055f, top - 0.03f, e * 0.088f), V(s * 0.055f, top + 0.05f, e * 0.088f), 0.006f, 8); Turned(s * 0.055f, top + 0.024f, e * 0.088f, 6, V(0.0125f, 0f), V(0.0125f, 0f), V(0.0125f, 0.01f), V(0f, 0.0105f)); } Block(s * 0.055f - 0.02f, top - 0.012f, -0.1f, s * 0.055f + 0.02f, top, 0.1f, 0.002f); }
            foreach (int a in Two) foreach (int b in Two) Screw(a * 0.074f, top - 0.05f + b * 0.034f, -0.07f, -Z, 0.005f); Turned(V(0f, y + 0.02f, 0f), Y, 6, V(0f, 0f), V(0.021f, 0f), V(0.021f, 0f), V(0.021f, 0.018f), V(0.021f, 0.018f), V(0f, 0.018f));
            // A turnbuckle, to hang it level
            if (far) { float c = y + 1.62f; On(Mat.Steel, Rgb(186, 190, 196)); foreach (int s in Two) { Strip(V(s * 0.019f, c - 0.11f, 0f), V(s * 0.019f, c + 0.11f, 0f), 0.009f, 0.016f, 0.002f); Turned(0f, c + s * 0.12f - 0.013f, 0f, 6, V(0f, 0f), V(0.024f, 0f), V(0.024f, 0f), V(0.024f, 0.026f), V(0.024f, 0.026f), V(0f, 0.026f)); } On(Mat.Rubber, Coal); foreach (float h in new[] { 1.32f, 2.4f }) Turned(0.012f, y + h, 0.008f, 10, V(0.024f, 0f), V(0.026f, 0.002f), V(0.026f, 0.008f), V(0.024f, 0.01f)); }
            On(Mat.Steel, Silver); Cable(0.0032f, 5, V(-0.07f, top + 0.04f, 0.09f), V(-0.12f, top - 0.12f, 0.05f), V(-0.075f, y + (top - y) * 0.5f, 0.02f), V(-0.035f, y + 0.05f, 0.012f)); On(Mat.Rubber, Coal); Turned(V(0.05f, top - 0.1f, 0.02f), -Y, 10, V(0.015f, 0f), V(0.015f, 0.014f), V(0.009f, 0.022f), V(0f, 0.022f));
        });
    }

    /// <summary>White, round, awake all night.</summary>
    void Detector(int seed)
    {
        On(Mat.Paint, White); Turned(V(0f, 0f, 0f), -Y, 20, V(0.062f, 0f), V(0.062f, 0.02f), V(0.046f, 0.034f), V(0.036f, 0.052f), V(0f, 0.056f)); Led(0.03f, -0.04f, -0.022f, V(0.3f, -1f, -0.2f), 0.004f, Rgb(255, 50, 40), Shine.Blink, seed * 0.29f, 0.12f); Fine(() => { On(Mat.Paint, Dark); for (int k = 0; k < 10; k++) In(Turn(36f * k), () => Block(-0.005f, -0.031f, 0.044f, 0.005f, -0.024f, 0.0505f)); });
    }

    /// <summary>Two bolts through every end of every bar, and plates where two lengths of the chords meet.</summary>
    void Bolts(int from, int to)
    {
        void Hex(Vector3 at, Vector3 way, float r = 0.0135f) => Turned(at, way, 6, V(r, 0f), V(r, 0f), V(r, r * 0.75f), V(0f, r * 0.8f)); float pitch = 2f * HX / Webs;
        for (int i = Math.Max(1, from); i < Math.Min(Webs, to); i++)
        {
            bool up = i % 2 == 1; float y0 = up ? ChordHigh + 0.03f : ChordLow + 0.05f, y1 = up ? ChordLow + 0.05f : ChordHigh + 0.03f; On(Mat.Steel, Plated); foreach (int e in Two) { var d = Vector3.Normalize(V(e * pitch, y1 - y0, 0f)); foreach (float t in new[] { 0.075f, 0.135f }) foreach (int s in Two) Hex(V(Node(i), y0, s * 0.0225f) + d * t, Z * s); }
            if (up) foreach (int s in Two) foreach (float y in new[] { ChordHigh - 0.075f, ChordLow + 0.1f }) Hex(V(Node(i), y, s * 0.015f), Z * s, 0.011f);
        }
        float joint = Node(from) + 0.75f; foreach (var (y, w) in new[] { (ChordLow, 1f), (PurlinY, -1f) }) foreach (int s in Two) { On(Mat.Paint, Rgb(84, 90, 98)); Block(joint - 0.24f, MathF.Min(y + w * 0.016f, y + w * 0.076f), s * 0.014f - 0.0055f, joint + 0.24f, MathF.Max(y + w * 0.016f, y + w * 0.076f), s * 0.014f + 0.0055f, 0.002f); On(Mat.Steel, Plated); foreach (float x in new[] { -0.19f, -0.08f, 0.08f, 0.19f }) Hex(V(joint + x, y + w * 0.046f, s * 0.0195f), Z * s); }
    }

    /// <summary>Rods crossed between the first and the last trusses, a plate where they meet, turnbuckles to draw them tight.</summary>
    void WindBracing()
    {
        foreach (int row in new[] { 0, 8 }) for (int i = -3; i < 3; i++)
        {
            Vector3 a = new(i * 11.2f, ChordHigh, LampZ(row)), b = new(i * 11.2f + 11.2f, ChordHigh, LampZ(row + 1)), c = new(b.X, ChordHigh - 0.03f, a.Z), d = new(a.X, ChordHigh - 0.03f, b.Z); Use(Mat.Steel, Rgb(120, 125, 132, 0.8f), null, 3f); m.Rod(a, b, 0.012f, 5); m.Rod(c, d, 0.012f, 5); var middle = (a + b) / 2f; int n = i;
            Group($"bracing {row + 1} {i + 4}", middle, () => Fine(() => { m.Split = 0f; On(Mat.Steel, Plated); m.Lathe(middle - Y * 0.052f, Y, [new(0f, 0f), new(0.09f, 0f), new(0.09f, 0f), new(0.09f, 0.008f), new(0.09f, 0.008f), new(0f, 0.008f)], 18, true); foreach (var (p, q) in new[] { (a, b), (b, a), (c, d), (d, c) }) { var way = Vector3.Normalize(q - p); var at = p + way * 0.9f; var side = Vector3.Normalize(Vector3.Cross(way, Y)); foreach (int s in Two) { m.Beam(at + side * (s * 0.02f), at + way * 0.26f + side * (s * 0.02f), 0.009f, 0.016f, 0.002f); m.Rod(at + way * (0.13f + s * 0.14f) - way * 0.014f, at + way * (0.13f + s * 0.14f) + way * 0.014f, 0.026f, 6, true); } } }));
        }
    }

    // ---- air ----

    /// <summary>A round duct along the hall, wound from a strip of tin. Every bay has a register in it.</summary>
    void AirDuct(int side)
    {
        float from = side > 0 ? -HZ : -44f, to = side > 0 ? 44f : HZ, x = side * DuctX; var tin = Rgb(190, 196, 202, 0.75f); const float joint = 2.9f, piece = 10.425f; const int round = 26;
        for (float z = from; z < to - 0.01f; z += joint) { float end = MathF.Min(to, z + joint); Use(Mat.Steel, tin, null, 1.5f); m.Tube([new(x, DuctY, z), new(x, DuctY, end)], DuctR, round); if (z > from) m.Lathe(new(x, DuctY, z), Z, [new(DuctR, -0.026f), new(DuctR + 0.03f, -0.024f), new(DuctR + 0.03f, 0.024f), new(DuctR, 0.026f)], round); }
        float cap = side > 0 ? to : from; m.Lathe(new(x, DuctY, cap), new Vector3(0f, 0f, side), [new(DuctR + 0.012f, -0.05f), new(DuctR + 0.012f, 0f), new(DuctR * 0.97f, 0.02f), new(DuctR * 0.9f, 0.02f), new(DuctR * 0.88f, 0.008f), new(0f, 0.008f)], round); float wall = side > 0 ? from : to; m.Lathe(new(x, DuctY, wall), new Vector3(0f, 0f, side), [new(DuctR + 0.13f, 0.001f), new(DuctR + 0.13f, 0.012f), new(DuctR + 0.02f, 0.014f), new(DuctR + 0.02f, 0.05f), new(DuctR, 0.052f)], round);
        for (int row = 0; row < Rows; row++)
        {
            float z = LampZ(row); if (z < from + 0.5f || z > to - 0.5f) continue; Use(Mat.Steel, Plated); var strap = new Vector3[19]; for (int k = 0; k < strap.Length; k++) { float a = MathF.PI * k / 18f; strap[k] = new(x + MathF.Cos(a) * (DuctR + 0.012f), DuctY - MathF.Sin(a) * (DuctR + 0.012f), z); }
            for (int k = 0; k + 1 < strap.Length; k++) m.Beam(strap[k], strap[k + 1], 0.05f, 0.006f, 0f, false); foreach (int s in Two) m.Rod(new(x + s * (DuctR + 0.03f), DuctY - 0.02f, z), new(x + s * (DuctR + 0.03f), ChordLow, z), 0.008f, 6);
        }
        int part = 0; for (float a = from; a < to - 0.1f; a += piece)
        {
            float z0 = a, z1 = MathF.Min(to, a + piece); part++; Group($"duct {(side > 0 ? "east" : "west")} {part}", new(x, DuctY, (z0 + z1) / 2f), () =>
            {
                Fine(() =>
                {
                    On(Mat.Steel, Dim(tin, 1.04f)); m.Split = 0f; Seam(x, z0 + 0.02f, z1 - 0.02f, 0.145f);
                    for (float z = from + joint; z < to - 0.01f; z += joint) if (z >= z0 && z < z1) { On(Mat.Steel, Plated); for (int k = 0; k < 12; k++) { float t = (k + 0.5f) * MathF.Tau / 12f; var d = new Vector3(MathF.Cos(t), MathF.Sin(t), 0f); foreach (int s in Two) m.Lathe(new Vector3(x, DuctY, z + s * 0.025f) + d * (DuctR + 0.017f), Z * s, [new(0.008f, 0f), new(0.008f, 0f), new(0.008f, 0.007f), new(0f, 0.0075f)], 6); } }
                    for (int row = 0; row < Rows; row++) { float z = LampZ(row); if (z < z0 || z >= z1 || z < from + 0.5f || z > to - 0.5f) continue; On(Mat.Steel, Plated); foreach (int s in Two) { m.Oriented(new(x + s * (DuctR + 0.024f), DuctY + 0.012f, z), X, Y, Z, new(0.022f, 0.004f, 0.026f), 0.001f); foreach (float y in new[] { -0.012f, 0.016f, 0.6f }) m.Lathe(new(x + s * (DuctR + 0.03f), DuctY + y, z), Y, [new(0f, 0f), new(0.015f, 0f), new(0.015f, 0f), new(0.015f, 0.011f), new(0.015f, 0.011f), new(0f, 0.011f)], 6); } }
                });
                for (int row = 0; row + 1 < Rows; row++) { float z = (LampZ(row) + LampZ(row + 1)) / 2f; if (z < z0 || z >= z1 || z < from + 1f || z > to - 1f) continue; var n = Vector3.Normalize(new Vector3(-side * 0.8f, -1f, 0f)); Twice(() => In(Stand(new Vector3(x, DuctY, z) + n * (DuctR - 0.02f), -n), Register)); }
            });
        }
    }

    /// <summary>The seam that winds around a spiral duct.</summary>
    void Seam(float x, float z0, float z1, float pitch)
    {
        const int around = 20; const float wide = 0.011f, high = 0.005f; int n = (int)((z1 - z0) / pitch * around);
        Corner C(int k, int row) { float a = k * MathF.Tau / around, z = z0 + k * pitch / around; var d = new Vector3(MathF.Cos(a), MathF.Sin(a), 0f); return new(new Vector3(x, DuctY, z + row * wide) + d * (DuctR + (row == 0 ? high : 0f)), Vector3.Normalize(d + Z * (row * 0.9f)), new(k * 0.13f, row * wide)); }
        for (int k = 0; k < n; k++) { m.Quad(C(k, -1), C(k + 1, -1), C(k + 1, 0), C(k, 0), C(k, 0).N); m.Quad(C(k, 0), C(k + 1, 0), C(k + 1, 1), C(k, 1), C(k, 0).N); }
    }

    /// <summary>Where the air comes out: two sets of blades in a frame.</summary>
    void Register()
    {
        On(Mat.Paint, Pale); Board(-0.5f, -0.2f, 0.5f, 0.2f, -0.11f, new Vector4(-0.45f, -0.15f, 0.45f, 0.15f)); Block(-0.5f, -0.2f, -0.11f, 0.5f, 0.2f, -0.098f, 0f, Side.Left | Side.Right | Side.Top | Side.Bottom); Block(-0.46f, -0.16f, -0.098f, 0.46f, 0.16f, 0.09f, 0f, Side.Left | Side.Right | Side.Top | Side.Bottom); Hollow(-0.45f, -0.15f, 0.45f, 0.15f, -0.11f, -0.05f, false); On(Mat.Paint, Rgb(16, 17, 19)); Block(-0.45f, -0.15f, -0.05f, 0.45f, 0.15f, -0.048f, 0f, Side.Back);
        int n = Rough ? 5 : 10; On(Mat.Paint, Rgb(196, 198, 194)); for (int k = 0; k < n; k++) { float y = -0.15f + 0.3f * (k + 0.5f) / n; In(Tip(-32f) * Move(0f, y, -0.094f), () => Block(-0.45f, -0.0014f, -0.015f * 10f / n, 0.45f, 0.0014f, 0.015f * 10f / n)); }
        Fine(() => { for (int k = 0; k < 24; k++) { float x = -0.435f + 0.0378f * k; Block(x - 0.0009f, -0.15f, -0.075f, x + 0.0009f, 0.15f, -0.053f); } On(Mat.Steel, Plated); foreach (int a in Two) foreach (int b in Two) Screw(a * 0.476f, b * 0.176f, -0.11f, -Z, 0.006f); });
    }

    /// <summary>A ladder of tin along the hall: all its cables lie in it.</summary>
    void Tray(int side)
    {
        const float y = 11.86f, half = 0.16f, end = 50f; float x = side * 25f; Use(Mat.Steel, Rgb(168, 173, 180, 0.8f), null, 3f); foreach (int s in Two) m.Box(new(x + s * half - 0.0025f, y, -end), new(x + s * half + 0.0025f, y + 0.065f, end));
        var tones = new[] { Rgb(28, 29, 32), Rgb(28, 29, 32), Rgb(190, 192, 190), Rgb(36, 72, 150), Rgb(176, 96, 30) }; for (int c = 0; c < 5; c++) { int k = c; float r = c < 2 ? 0.015f : 0.0095f; Use(Mat.Rubber, tones[c], null, 0f); m.Tube(Enumerable.Range(0, 51).Select(i => new Vector3(x - 0.105f + 0.052f * k + 0.013f * MathF.Sin(i * 1.7f + k * 2f), y + 0.012f + r, -end + i * 2f * end / 50f)).ToArray(), r, 6); }
        for (int k = 0; k < Rows; k++)
        {
            float z = LampZ(k), a = k == 0 ? -end : z - 5.2125f, b = k == Rows - 1 ? end : z + 5.2125f; Group($"tray {(side > 0 ? "east" : "west")} {k + 1}", new(x, y, z), () => Twice(() => Within(Move(x, 0f, 0f), () =>
            {
                m.Split = 0f; On(Mat.Steel, Rgb(168, 173, 180, 0.8f)); int n = (int)((b - a) / (Rough ? 0.9f : 0.3f)); for (int i = 0; i < n; i++) { float q = a + (i + 0.5f) * (b - a) / n; Block(-half, y, q - 0.012f, half, y + 0.012f, q + 0.012f); }
                // Held at the truss, and down from there into its pipe
                On(Mat.Steel, Plated); foreach (int s in Two) Bar(V(s * (half + 0.03f), y - 0.02f, z), V(s * (half + 0.03f), ChordLow + 0.02f, z), 0.006f, 6); Block(-half - 0.06f, y - 0.03f, z - 0.02f, half + 0.06f, y - 0.002f, z + 0.02f, 0.003f); On(Mat.Paint, Rgb(150, 154, 158)); Block(-side * half - 0.05f, ChordLow - 0.075f, z - 0.03f, -side * half + 0.05f, ChordLow - 0.001f, z + 0.09f, 0.006f);
                Fine(() => { On(Mat.Steel, Plated); foreach (int s in Two) foreach (float h in new[] { y - 0.045f, y + 0.002f }) Turned(s * (half + 0.03f), h, z, 6, V(0f, 0f), V(0.012f, 0f), V(0.012f, 0f), V(0.012f, 0.01f), V(0.012f, 0.01f), V(0f, 0.01f)); On(Mat.Rubber, Snowy); for (float q = a + 0.8f; q < b; q += 1.7f) Block(-0.125f, y + 0.036f, q - 0.0025f, 0.125f, y + 0.0385f, q + 0.0025f); On(Mat.Rubber, Black); Cable(0.0095f, 6, V(-side * 0.08f, y + 0.03f, z + 0.5f), V(-side * 0.09f, y + 0.09f, z + 0.3f), V(-side * (half - 0.02f), y + 0.11f, z + 0.16f), V(-side * half, ChordLow - 0.04f, z + 0.085f)); });
            })));
        }
    }

    // ---- fire ----

    void Sprinklers()
    {
        int line = 0; foreach (float x in new[] { -3.7f, 11.6f, -26.4f })
        {
            line++; Use(Mat.Paint, Sprinkler, null, 2.6f); Bend(0.03f, new(x, 4f, -HZ + 0.08f), new(x, 12.5f, -HZ + 0.08f), new(x, 12.5f, HZ - 1.4f)); var heads = new List<float>(); for (float z = -HZ + 3f; z < HZ - 2f; z += 5.2f) heads.Add(z);
            for (int k = 0; k * 2 < heads.Count; k++)
            {
                var two = heads.Skip(k * 2).Take(2).ToArray(); Group($"sprinklers {line} {k + 1}", new(x, 12.4f, two.Average()), () => Twice(() =>
                {
                    foreach (float z in two) In(Turn(90f * (z * 3f % 4f)) * Move(x, 12.5f, z), SprinklerHead);
                    foreach (float z in two) if (z + 2.6f < HZ - 1.5f) In(Move(x, 12.5f, z + 2.6f), () => { On(Mat.Paint, Dim(Sprinkler, 0.86f)); Turned(V(0f, 0f, -0.026f), Z, 16, V(0.031f, 0f), V(0.046f, 0.003f), V(0.046f, 0.049f), V(0.031f, 0.052f)); Fine(() => { foreach (int s in Two) { Block(s * 0.055f - 0.014f, -0.013f, -0.02f, s * 0.055f + 0.014f, 0.013f, 0.02f, 0.003f); On(Mat.Steel, Plated); Bar(V(s * 0.056f, -0.027f, 0f), V(s * 0.056f, 0.027f, 0f), 0.0055f, 8); Turned(s * 0.056f, 0.013f, 0f, 6, V(0.011f, 0f), V(0.011f, 0f), V(0.011f, 0.009f), V(0f, 0.0095f)); On(Mat.Paint, Dim(Sprinkler, 0.86f)); } }); });
                    for (int row = 0; row < Rows; row++) if (MathF.Abs(LampZ(row) - two.Average()) < 5.2f) In(Move(x, 12.5f, LampZ(row) + 0.06f), () => { On(Mat.Steel, Plated); Band(Z, 0.026f, 0.003f, true, Enumerable.Range(0, Rough ? 7 : 16).Select(i => { float a = i * MathF.Tau / (Rough ? 7f : 16f); return V(MathF.Cos(a) * 0.0325f, MathF.Sin(a) * 0.0325f, 0f); }).ToArray()); Bar(V(0f, 0.033f, 0f), V(0f, PurlinY - 12.5f, 0f), 0.006f, 6, false); Fine(() => Turned(0f, 0.034f, 0f, 6, V(0f, 0f), V(0.012f, 0f), V(0.012f, 0f), V(0.012f, 0.01f), V(0.012f, 0.01f), V(0f, 0.01f))); });
                }));
            }
        }
    }

    /// <summary>It hangs from a pipe whose middle is at 0: two arms around a bulb that bursts when it gets hot, and a plate to spread the water.</summary>
    void SprinklerHead()
    {
        On(Mat.Paint, Sprinkler); Turned(V(0f, 0f, -0.05f), Z, 16, V(0.03f, 0f), V(0.04f, 0.004f), V(0.04f, 0.096f), V(0.03f, 0.1f)); Bar(V(0f, -0.03f, 0f), V(0f, -0.13f, 0f), 0.0145f, 10); On(Mat.Steel, Brass); Turned(V(0f, -0.13f, 0f), -Y, 6, V(0.019f, 0f), V(0.019f, 0f), V(0.019f, 0.014f), V(0.019f, 0.014f), V(0f, 0.014f)); Turned(V(0f, -0.196f, 0f), -Y, 18, V(0.012f, -0.004f), V(0.026f, 0f), V(0.0265f, 0.0018f), V(0f, 0.004f));
        Fine(() => { foreach (int s in Two) Pipe(0.0028f, 6, false, Smooth(3, V(s * 0.012f, -0.142f, 0f), V(s * 0.0195f, -0.16f, 0f), V(s * 0.0165f, -0.18f, 0f), V(0f, -0.194f, 0f))); On(Mat.Paint, Rgb(226, 40, 30, 1.8f)); Turned(V(0f, -0.146f, 0f), -Y, 10, V(0f, 0f), V(0.0042f, 0.003f), V(0.0042f, 0.032f), V(0.0015f, 0.038f), V(0f, 0.039f)); On(Mat.Steel, Brass); for (int k = 0; k < 12; k++) In(Turn(30f * k), () => Block(-0.003f, -0.1985f, 0.025f, 0.003f, -0.1965f, 0.032f)); });
    }

    // ---- warmth ----

    /// <summary>Four fans with gas in them, on arms high on the columns. They come on with a bang.</summary>
    void Heaters()
    {
        foreach (int side in Two) foreach (int row in new[] { 2, 7 }) In(Stand(new(side * HX, 10.62f, LampZ(row)), X * side), () => Group($"heater {(side > 0 ? "east" : "west")} {row}", P(0f, 0f, -1f), () => Twice(() =>
        {
            On(Mat.Paint, Steel); Panel(0f, -0.62f, 0.34f, 0.5f, 0.01f, -0.374f, -0.36f, 0.003f); foreach (int s in Two) { Strip(V(s * 0.3f, -0.47f, -0.37f), V(s * 0.3f, -0.47f, -1.52f), 0.05f, 0.05f, 0.004f); Strip(V(s * 0.14f, -0.84f, -0.38f), V(s * 0.3f, -0.5f, -1.15f), 0.04f, 0.04f, 0.004f); } Strip(V(-0.3f, -0.47f, -0.4f), V(0.3f, -0.47f, -0.4f), 0.05f, 0.05f, 0.004f); Strip(V(-0.3f, -0.47f, -1.5f), V(0.3f, -0.47f, -1.5f), 0.05f, 0.05f, 0.004f); In(Tip(-7f) * Move(0f, 0f, -1.06f), Heater);
            // What it burns comes in a yellow pipe, what is left goes out through the roof
            On(Mat.Steel, Rgb(186, 190, 194, 0.8f)); Pipe(0.065f, 14, false, Smooth(3, V(0.24f, 0.38f, -0.86f), V(0.24f, 0.62f, -0.86f), V(0.24f, 0.8f, -0.8f), V(0.24f, 0.98f, -0.68f), V(0.24f, 1.2f, -0.62f), V(0.24f, Roof - 10.62f, -0.62f))); Turned(V(0.24f, Roof - 10.62f, -0.62f), -Y, 16, V(0.12f, 0.001f), V(0.12f, 0.01f), V(0.066f, 0.05f)); On(Mat.Paint, Rgb(226, 178, 28)); Pipe(0.016f, 8, false, V(-0.36f, -0.12f, -0.72f), V(-0.36f, -0.12f, -0.45f), V(-0.24f, -0.12f, -0.4f), V(-0.24f, -4.35f, -0.4f), V(-0.24f, -4.4f, -0.38f), V(-0.24f, -4.4f, -0.02f));
            Fine(() => { On(Mat.Steel, Plated); foreach (int a in Two) foreach (int b in Two) Turned(V(a * 0.125f, -0.62f + b * 0.2f, -0.374f), -Z, 6, V(0.015f, 0f), V(0.015f, 0f), V(0.015f, 0.012f), V(0f, 0.0125f)); On(Mat.Paint, Rgb(226, 178, 28)); for (int k = 0; k < 4; k++) Block(-0.262f, -1f - k * 0.95f, -0.424f, -0.218f, -0.985f - k * 0.95f, -0.36f, 0.002f); On(Mat.Steel, Brass); Turned(V(-0.24f, -0.55f, -0.4f), Y, 10, V(0.017f, 0f), V(0.026f, 0.004f), V(0.026f, 0.05f), V(0.017f, 0.054f)); On(Mat.Paint, Crimson); Strip(V(-0.24f, -0.525f, -0.428f), V(-0.24f, -0.43f, -0.446f), 0.018f, 0.005f, 0.002f); });
        })));
    }

    // ---- what is only let down when it is wanted ----

    /// <summary>A hoop for playing across the hall. It hangs from the purlins on a mast that has been folded up: x along the hall, z towards its wall, y from the floor.</summary>
    void HoopUp()
    {
        const float axle = 12.27f, reach = 4.2f, lean = 79.5f; var blue = Rgb(70, 82, 104); float at = PurlinX(19) - PurlinX(18);
        On(Mat.Paint, blue); foreach (int s in Two) { foreach (float z in new[] { 0f, at }) Bar(V(s * 0.7f, axle + 0.08f, z), V(s * 0.7f, PurlinY + 0.02f, z), 0.024f, 10, false); Bar(V(s * 0.7f, axle + 0.08f, -0.22f), V(s * 0.7f, axle + 0.08f, 3.95f), 0.036f, 12); Strip(V(s * 0.7f, axle + 0.12f, 0.1f), V(s * 0.7f, PurlinY - 0.02f, at - 0.1f), 0.03f, 0.03f, 0f); } Bar(V(-0.84f, axle, 0f), V(0.84f, axle, 0f), 0.03f, 12); foreach (float z in new[] { at, 3.86f }) Bar(V(-0.8f, axle + 0.135f, z), V(0.8f, axle + 0.135f, z), 0.024f, 10);
        In(Tip(-lean) * Move(0f, axle, 0f), () =>
        {
            On(Mat.Paint, blue); Strip(V(0f, 0.04f, 0f), V(0f, -reach, 0f), 0.1f, 0.1f, 0.01f); foreach (int s in Two) { Strip(V(s * 0.6f, 0f, 0f), V(s * 0.045f, -reach * 0.6f, 0f), 0.05f, 0.05f, 0.006f); Strip(V(s * 0.05f, -reach + 0.5f, -0.04f), V(s * 0.5f, -reach + 0.44f, -0.24f), 0.045f, 0.045f, 0.005f); Strip(V(s * 0.05f, -reach + 0.05f, -0.04f), V(s * 0.5f, -reach - 0.34f, -0.24f), 0.045f, 0.045f, 0.005f); Turned(V(s * 0.6f - 0.05f, 0f, 0f), X, 14, V(0f, 0f), V(0.05f, 0f), V(0.05f, 0.1f), V(0f, 0.1f)); }
            In(Move(0f, -reach - 3.44f, 1.06f), () => { On(Mat.Paint, blue); foreach (int s in Two) Strip(V(s * 0.52f, 2.98f, -1.3f), V(s * 0.52f, 3.99f, -1.3f), 0.05f, 0.05f, 0.005f); foreach (float y in new[] { 3.02f, 3.93f }) Strip(V(-0.545f, y, -1.3f), V(0.545f, y, -1.3f), 0.05f, 0.05f, 0.005f); Backboard(true); });
        });
        // Drawn up by a wire that runs over a wheel to a drum with a motor
        var eye = V(0f, axle - 3.7f * MathF.Cos(lean * MathF.PI / 180f) + 0.05f, 3.7f * MathF.Sin(lean * MathF.PI / 180f)); On(Mat.Steel, Silver); Bar(eye, V(0f, axle + 0.12f, 3.79f), 0.004f, 5, false); Bar(V(0f, axle + 0.19f, 3.86f), V(0.1f, axle + 0.18f, 0.62f), 0.004f, 5, false); On(Mat.Paint, Rgb(196, 150, 28)); Block(-0.06f, axle + 0.03f, 0.34f, 0.3f, axle + 0.25f, 0.6f, 0.014f); On(Mat.Steel, Plated); Turned(V(-0.02f, axle + 0.13f, 3.86f), X, 18, V(0f, 0f), V(0.065f, 0f), V(0.065f, 0.006f), V(0.052f, 0.02f), V(0.065f, 0.034f), V(0.065f, 0.04f), V(0f, 0.04f));
        Fine(() =>
        {
            On(Mat.Paint, Coal); Turned(V(0.3f, axle + 0.14f, 0.47f), X, 20, Soft(0.008f, V(0.078f, 0f), V(0.078f, 0.2f), V(0.06f, 0.215f), V(0f, 0.215f))); for (int k = 0; k < 12; k++) { float a = k * MathF.Tau / 12f; Strip(V(0.31f, axle + 0.14f + MathF.Sin(a) * 0.08f, 0.47f + MathF.Cos(a) * 0.08f), V(0.49f, axle + 0.14f + MathF.Sin(a) * 0.08f, 0.47f + MathF.Cos(a) * 0.08f), 0.004f, 0.008f); } On(Mat.Rubber, Black); Cable(0.007f, 6, V(0.42f, axle + 0.22f, 0.47f), V(0.45f, axle + 0.32f, 0.44f), V(0.62f, axle + 0.36f, 0.25f), V(0.69f, axle + 0.42f, 0.03f), V(0.7f, PurlinY + 0.02f, 0.03f));
            On(Mat.Steel, Plated); Pipe(0.005f, 7, true, Enumerable.Range(0, 12).Select(k => eye + V(0f, 0.018f + 0.022f * MathF.Sin(k * MathF.Tau / 12f), 0.022f * MathF.Cos(k * MathF.Tau / 12f))).ToArray()); foreach (int s in Two) foreach (float z in new[] { 0f, at }) { Block(s * 0.7f - 0.05f, PurlinY - 0.012f, z - 0.055f, s * 0.7f + 0.05f, PurlinY, z + 0.055f, 0.002f); foreach (int e in Two) Turned(V(s * 0.7f + e * 0.034f, PurlinY - 0.012f, z), -Y, 6, V(0.011f, 0f), V(0.011f, 0f), V(0.011f, 0.009f), V(0f, 0.0095f)); Turned(V(s * 0.7f, axle + 0.11f, z), Y, 12, V(0.045f, -0.03f), V(0.045f, 0.012f), V(0.026f, 0.016f)); }
        });
    }

    /// <summary>To part the hall in two for two classes: rolled up under the roof, in straps, a motor for the lot.</summary>
    void Curtain()
    {
        const float half = 23f, part = 2f * half / 5f; for (int k = 0; k < 5; k++) { float x0 = -half + k * part; int n = k; Group($"curtain {k + 1}", new(x0 + part / 2f, 12.1f, 0f), () => Twice(() => CurtainPart(x0, x0 + part, n))); }
    }

    void CurtainPart(float x0, float x1, int part)
    {
        const float y = 12.1f, pipe = 12.42f, shaft = 12.565f; float length = x1 - x0; m.Split = 2.4f; On(Mat.Steel, Rgb(168, 173, 180, 0.8f)); Bar(V(x0, pipe, 0f), V(x1, pipe, 0f), 0.024f, 10, part is 0 or 4); Bar(V(x0, shaft, 0.17f), V(x1, shaft, 0.17f), 0.02f, 10, part is 0 or 4); m.Split = 0f; var straps = Enumerable.Range(0, 4).Select(i => x0 + length * (i + 0.5f) / 4f).ToArray();
        // Net above, vinyl below: rolled from the foot, the net lies outside
        var ring = Enumerable.Range(0, Rough ? 9 : 22).Select(i => { float a = i * MathF.Tau / (Rough ? 9f : 22f), r = 1f + 0.025f * MathF.Sin(a * 3f + 1f) + (a < 0.6f ? 0.06f * (0.6f - a) : 0f); return V(MathF.Cos(a) * r, MathF.Sin(a) * r); }).ToArray(); float Tight(float x) { float near = straps.Min(s => MathF.Abs(s - x)); return MathF.Min(1f, near / 0.5f); }
        On(Mat.Vinyl, Rgb(38, 66, 146)); Loft(ring, 40, t => { float x = x0 + length * t, k = Tight(x), r = 0.142f + 0.016f * k + 0.004f * MathF.Sin(x * 5.3f); return (V(x, y - 0.018f * k, 0.006f * MathF.Sin(x * 1.9f)), Y * r, Z * r); }, part is 0 or 4);
        On(Mat.Cloth, Rgb(206, 211, 216)); foreach (int s in Two) m.Sheet(Rough ? 6 : 24, 1, (u, v) => { float x = x0 + length * u; return P(x, y + 0.13f + (pipe - y - 0.13f) * v, s * (0.024f - 0.012f * v) + 0.012f * MathF.Sin(x * 3.1f) * (1f - v)); }, new(length / 1.2f, 0.2f), Z * s);
        foreach (float x in straps) { On(Mat.Cloth, Rgb(236, 184, 34)); Band(X, 0.05f, 0.004f, true, Smooth(Rough ? 2 : 4, V(x, pipe + 0.03f, 0f), V(x, pipe - 0.03f, 0.07f), V(x, y + 0.06f, 0.148f), V(x, y - 0.08f, 0.128f), V(x, y - 0.155f, 0f), V(x, y - 0.08f, -0.128f), V(x, y + 0.06f, -0.148f), V(x, pipe - 0.03f, -0.07f))); On(Mat.Steel, Plated); Turned(V(x - 0.035f, shaft, 0.17f), X, 16, V(0.02f, 0f), V(0.058f, 0f), V(0.058f, 0.006f), V(0.036f, 0.008f), V(0.036f, 0.062f), V(0.058f, 0.064f), V(0.058f, 0.07f), V(0.02f, 0.07f)); }
        for (int i = 0; i < 25; i++) { float x = PurlinX(i); if (x < x0 || x >= x1 || MathF.Abs(x) < 0.4f) continue; On(Mat.Steel, Plated); foreach (var (z, foot) in new[] { (0f, pipe + 0.02f), (0.17f, shaft + 0.016f) }) Bar(V(x, foot, z), V(x, PurlinY + 0.01f, z), 0.007f, 6, false); Fine(() => { Block(x - 0.03f, PurlinY - 0.008f, -0.03f, x + 0.03f, PurlinY, 0.2f, 0.002f); foreach (var (z, h, r) in new[] { (0f, pipe, 0.026f), (0.17f, shaft, 0.022f) }) Turned(V(x - 0.014f, h, z), X, 14, V(r - 0.002f, 0f), V(r + 0.005f, 0.001f), V(r + 0.005f, 0.027f), V(r - 0.002f, 0.028f)); }); }
        if (part == 2) { On(Mat.Paint, Rgb(196, 150, 28)); Block(1.7f, shaft - 0.1f, 0.05f, 2.02f, shaft + 0.12f, 0.3f, 0.014f); On(Mat.Paint, Coal); Turned(V(1.86f, shaft - 0.02f, 0.3f), Z, 18, V(0.085f, 0f), V(0.085f, 0.24f), V(0.066f, 0.26f), V(0f, 0.26f)); Fine(() => { On(Mat.Paint, White); Panel(1.86f, shaft - 0.01f, 0.13f, 0.08f, 0.006f, 0.0475f, 0.05f, 0f, false); Front("load", 1.86f, shaft - 0.01f, 0.0468f, 0.11f); On(Mat.Rubber, Black); Cable(0.0075f, 6, V(1.95f, shaft + 0.11f, 0.2f), V(2.0f, shaft + 0.2f, 0.2f), V(2.4f, shaft + 0.24f, 0.14f), V(PurlinX(13), PurlinY - 0.02f, 0.1f), V(PurlinX(13), PurlinY + 0.04f, 0.4f)); }); }
    }

    // ---- what was thrown too high ----

    void LostUpThere()
    {
        int number = 0; void Up(float x, float y, float z, Action what) => In(Move(x, y, z), () => Group("lost up there " + ++number, P(0f, 0f, 0f), () => Twice(what)));
        // Balls: in a truss, on the ducts
        Up(Node(10), ChordLow + 0.175f + 0.22f, LampZ(6), () => In(Turn(40f) * Tip(70f), () => Globe(Ball.Kind.Dodge, 0.22f))); Up(DuctX, DuctY + DuctR + 0.21f, LampZ(3) + 3.1f, () => In(Turn(200f) * Tip(30f), () => Globe(Ball.Kind.Dodge, 0.21f))); Up(-DuctX, DuctY + DuctR + 0.105f, 19.2f, () => In(Turn(80f) * Tip(130f), () => Globe(Ball.Kind.Volley, 0.105f))); Up(Node(16) - 0.765f, ChordLow + 0.18f, LampZ(2), () => In(Tip(60f), () => Globe(Ball.Kind.Foam, 0.1f))); Up(Node(21) + 0.135f, ChordLow + 0.2f, LampZ(8), () => In(Tip(20f), () => Globe(Ball.Kind.Basket, 0.12f)));
        // Somebody has been up there, and left it a duck
        Up(-DuctX, DuctY + DuctR - 0.006f, -9.6f, () => In(Turn(-90f), () => Duck(0.34f, DuckYellow, Bill)));
        foreach (var (x, y, z, turn) in new[] { (OuterLamp - 0.3f, ChordLow + 0.011f, LampZ(4) + 0.043f, 80f), (-6.3f, ChordLow + 0.011f, LampZ(5) + 0.043f, 100f), (DuctX + 0.1f, DuctY + 0.409f, -31.4f, 240f), (-18.85f, ChordLow + 0.011f, LampZ(3) - 0.043f, 280f), (2.7f, ChordLow + 0.011f, LampZ(6) + 0.043f, 75f) }) Up(x, y, z, () => In(Turn(turn), ShuttleLying));
        Up(6.4f, ChordLow + 0.08f, LampZ(5), () => In(Move(0f, 0f, 0.036f) * Turn(64f), () => PlaneLying(0.27f))); Up(-12.6f, ChordLow + 0.08f, LampZ(4), () => In(Move(0f, 0f, 0.04f) * Turn(-28f), () => PlaneLying(0.24f)));
        // Shoes that were thrown by their laces, on the last day of some summer
        Up(9.9f, ChordLow, LampZ(6), HungShoes);
        // What the last party has left: balloons under the roof, paper that curls down from the trusses
        foreach (var (x, z, c, k) in new[] { (-6.1f, 18.7f, Rgb(214, 38, 44, 1.5f), 1), (-5.4f, 18.2f, Rgb(40, 84, 204, 1.5f), 2), (9.6f, -28.8f, Rgb(246, 190, 40, 1.5f), 3), (-17.9f, -20.4f, Rgb(40, 84, 204, 1.5f), 4), (4.2f, 39.6f, Rgb(246, 190, 40, 1.5f), 5) }) Up(x, Roof, z, () => Balloon(c, k));
        foreach (var (x, row, c) in new[] { (-2.0f, 7, Blue), (-1.2f, 7, Gold), (1.7f, 7, Red), (3.1f, 2, Gold), (3.9f, 2, Red), (-4.4f, 2, Blue) }) Up(x, ChordLow, LampZ(row), () => Streamer(1.2f + 0.7f * R((int)(x * 10f) + row, 5), c, (int)(x * 10f) + row));
    }

    /// <summary>Under the roof (0), a string hanging from its knot.</summary>
    void Balloon(Vector4 color, int seed)
    {
        float lean = 9f * (R(seed, 1) - 0.5f); In(Roll(lean) * Move(0f, -0.4f, 0f), () => { On(Mat.Paint, color); Turned(0f, 0f, 0f, 28, V(0.011f, -0.006f), V(0.016f, 0f), V(0.006f, 0.012f), V(0.03f, 0.035f), V(0.082f, 0.09f), V(0.122f, 0.155f), V(0.143f, 0.225f), V(0.143f, 0.285f), V(0.12f, 0.345f), V(0.07f, 0.387f), V(0f, 0.4f)); });
        On(Mat.Cloth, Snowy); float down = 1.1f + 0.7f * R(seed, 2); Pipe(0.0022f, 4, false, Enumerable.Range(0, Rough ? 8 : 40).Select(i => { float t = i / (Rough ? 7f : 39f), a = t * 16f; return V((0.012f + 0.028f * t) * MathF.Cos(a), -0.4f - down * t, (0.012f + 0.028f * t) * MathF.Sin(a)); }).ToArray());
    }

    /// <summary>Crepe paper, wound once around the chord, curling down from it.</summary>
    void Streamer(float length, Vector4 color, int seed)
    {
        On(Mat.Cloth, color with { W = 0.2f }); Band(X, 0.045f, 0.001f, true, V(0f, 0.095f, 0.02f), V(0f, 0.095f, -0.02f), V(0f, 0.01f, -0.085f), V(0f, -0.006f, -0.08f), V(0f, -0.006f, 0.08f), V(0f, 0.01f, 0.085f));
        int steps = Rough ? 14 : 90; float turns = length * 5.5f; Vector3 At(float t, float w) { float a = t * turns * MathF.Tau * 0.5f + seed, r = 0.012f + 0.03f * t; return V(MathF.Cos(a) * r + MathF.Cos(a) * w, -length * t, MathF.Sin(a) * r + MathF.Sin(a) * w); } m.BothSides(() => m.Sheet(1, steps, (u, v) => P(At(1f - v, (u - 0.5f) * 0.045f)), new(0.05f, length)));
    }

    /// <summary>A pair of trainers over the lower chord of a truss.</summary>
    void HungShoes()
    {
        foreach (int s in Two) { float drop = s > 0 ? 0.46f : 0.6f; On(Mat.Cloth, White); Pipe(0.0035f, 5, false, Smooth(3, V(0.02f * s, 0.1f, 0f), V(0.03f * s, 0.05f, s * 0.05f), V(0.03f * s, -0.004f, s * 0.082f), V(0.04f * s, -drop * 0.5f, s * 0.085f), V(0.04f * s, -drop - 0.05f, s * 0.085f))); In(Tip(62f) * Turn(s * 34f) * Move(0.04f * s, -drop - 0.16f, s * 0.085f), () => Sneaker(Rgb(196, 40, 44), Snowy, s)); }
    }
}
