using System.Numerics;
using static Model;

sealed partial class Hall
{
    // ---- the long walls ----

    void LongWall(int side)
    {
        var w = new Wall(new Vector3(side * HX, 0f, 0f), new Vector3(0f, 0f, -side), new Vector3(-side, 0f, 0f));
        var chart = m.NewChart("long wall " + side, w.At(-HZ, 0f, 0f), w.R * 2f * HZ, new Vector3(0f, Roof, 0f), w.N, 9f);
        void Band(Vector4 color, float u0, float u1, float r0 = -HZ, float r1 = HZ) { Use(Mat.Block, color, chart); Panel(w, r0, u0, r1, u1); }
        if (side < 0) Band(Slate, 0f, 3.6f); else { Band(Slate, 0f, 3.6f, -HZ, StoreZ - StoreHalf); Band(Slate, StoreHigh, 3.6f, StoreZ - StoreHalf, StoreZ + StoreHalf); Band(Slate, 0f, 3.6f, StoreZ + StoreHalf, HZ); }
        // The stripe changes colour at the middle of the court, like the pads.
        foreach (int half in new[] { 1, -1 }) { float r0 = half * side > 0 ? -HZ : 0f; Band(Team(half), 3.6f, 4f, r0, r0 + HZ); }
        Band(WallCream, 4f, 4.2f); Band(Gold, 4.2f, 4.4f); Band(WallCream, 4.4f, Sill); Band(WallCream, Head, Roof);
        var columns = Enumerable.Range(0, Rows).Select(i => -side * LampZ(i)).OrderBy(r => r).ToArray();
        for (int i = 0; i <= Rows; i++)
        {
            if (i == 0) Band(WallCream, Sill, Head, -HZ, columns[0] + WindowGap);
            else if (i == Rows) Band(WallCream, Sill, Head, columns[^1] - WindowGap, HZ);
            else Band(WallCream, Sill, Head, columns[i] - WindowGap, columns[i] + WindowGap);
        }
        for (int i = 0; i < Rows; i++)
        {
            float r = columns[i];
            Column(w, r, i, side);
            if (i < Rows - 1) Window(w, r + WindowGap, columns[i + 1] - WindowGap, i, side);
        }
        // The team's name on its half of the wall, between the stripe and the windows
        foreach (int half in new[] { 1, -1 })
        {
            string word = half > 0 ? "blue" : "red";
            float high = 1.15f, wide = high * art.SignAspect(word);
            foreach (int bay in new[] { half * side > 0 ? 1 : 5, half * side > 0 ? 3 : 7 })
            {
                float r = (columns[bay] + columns[bay + 1]) / 2f;
                Use(Mat.Lettering, Dim(Team(half), 1.05f) with { W = 0.38f }, chart);
                m.Picture(w.At(r - wide / 2f, 5.32f - high / 2f, 0.004f), w.R * wide, new Vector3(0f, high, 0f), art.Sign(word));
            }
        }
        // A pipe for cables under the windows, down from the roof at both ends
        Use(Mat.Paint, Pale, null, 2.6f);
        Bend(0.024f, w.At(-HZ + 1f, 12.4f, 0.05f), w.At(-HZ + 1f, 6.02f, 0.05f), w.At(HZ - 1f, 6.02f, 0.05f), w.At(HZ - 1f, 12.4f, 0.05f));
        // Rubber along the floor
        Use(Mat.Rubber, Rgb(34, 36, 40), null, 0f); foreach (var (r0, r1) in side < 0 ? new[] { (-HL, HL) } : new[] { (-HL, StoreZ - StoreHalf - 0.1f), (StoreZ + StoreHalf + 0.1f, HL) }) On(w, r0, Under, 0f, r1, Under + 0.1f, 0.012f, 0.004f);
        if (side > 0) In(Stand(w.At(StoreZ, 0f, 0f), -w.N), Store);
    }

    /// <summary>Rolled steel on a plate that is bolted down. Where children run past them they are wrapped in pads.</summary>
    void Column(Wall w, float r, int number, int side)
    {
        Use(Mat.Paint, Steel); Section(w.At(r, 0.03f, 0.18f), w.At(r, 12.3f, 0.18f), w.N, 0.36f, 0.30f, 0.024f, 0.014f);
        On(w, r - 0.24f, 0f, 0f, r + 0.24f, 0.03f, 0.46f, 0.004f); On(w, r - 0.2f, 12.28f, 0f, r + 0.2f, 12.3f, 0.42f, 0f, Side.All);
        bool wrapped = number is 1 or 8, lamp = number is 2 or 4 or 5 or 7; string name = $"column {(side > 0 ? "east" : "west")} {number + 1}"; int k = number;
        In(Stand(w.At(r, 0f, 0f), -w.N), () => Group(name, P(0f, wrapped ? 1.1f : lamp ? 2.4f : 0.2f, -0.2f), () =>
        {
            Fine(() =>
            {
                foreach (int a in Two) foreach (float z in new[] { -0.06f, -0.4f }) { On(Mat.Steel, Plated); Turned(a * 0.19f, 0.03f, z, 12, V(0.03f, 0f), V(0.03f, 0.004f), V(0f, 0.004f)); Turned(a * 0.19f, 0.034f, z, 6, V(0.02f, 0f), V(0.02f, 0f), V(0.02f, 0.016f), V(0f, 0.0165f)); Bar(V(a * 0.19f, 0.05f, z), V(a * 0.19f, 0.075f, z), 0.0105f, 8); }
                // The number it had in the drawings
                if (!wrapped) { On(Mat.Paint, Chalk); Panel(0f, 2.2f, 0.09f, 0.06f, 0.004f, -0.3625f, -0.3602f, 0f, false); }
            });
            if (wrapped) Twice(() =>
            {
                On(Mat.Vinyl, Team((int)w.R.Z * (r > 0f ? 1 : -1))); m.Split = 0.7f; Cut(Rounded(0.42f, 0.42f, 0.05f, 3), P(0f, 0f, -0.215f), D(X), D(Z), D(Y), 0.05f, 2.1f, 0.012f, false, true); m.Split = 0f;
                Fine(() => { On(Mat.Rubber, Coal); foreach (float y in new[] { 0.35f, 1.08f, 1.8f }) { Block(-0.212f, y - 0.025f, -0.427f, 0.212f, y + 0.025f, -0.4245f, 0.001f); foreach (int a in Two) Block(a * 0.212f - 0.0015f, y - 0.025f, -0.425f, a * 0.212f + 0.0015f, y + 0.025f, -0.02f); On(Mat.Steel, Plated); Pipe(0.003f, 6, true, V(0.06f, y - 0.03f, -0.43f), V(0.06f, y + 0.03f, -0.43f), V(0.11f, y + 0.03f, -0.43f), V(0.11f, y - 0.03f, -0.43f)); On(Mat.Rubber, Coal); } });
            });
            if (lamp) Twice(() => In(Move(0f, 4.72f, -0.36f), () => EmergencyLamp(k)));
        }));
    }

    /// <summary>Two small lamps on a box that wake up when the lights go out.</summary>
    void EmergencyLamp(int seed)
    {
        On(Mat.Paint, Rgb(230, 230, 224)); Panel(0f, 0f, 0.3f, 0.17f, 0.012f, -0.075f, -0.001f, 0.006f); foreach (int s in Two) In(Turn(s * 24f) * Move(s * 0.09f, 0.115f, -0.045f), () => { On(Mat.Paint, Rgb(230, 230, 224)); Bar(V(0f, -0.04f, 0f), V(0f, 0f, 0f), 0.012f, 8, false); Turned(V(0f, 0f, 0.045f), -Z, Few(18), Soft(0.006f, V(0f, 0f), V(0.03f, 0f), V(0.056f, 0.04f), V(0.056f, 0.088f), V(0.05f, 0.088f))); On(Mat.Paint, Rgb(196, 204, 214, 1.7f)); Turned(V(0f, 0f, -0.038f), -Z, Few(18), V(0.051f, 0f), V(0.03f, 0.005f), V(0f, 0.007f)); });
        Fine(() => { On(Mat.Paint, Rgb(170, 172, 170)); Block(-0.15f, -0.012f, -0.0765f, 0.15f, -0.008f, -0.075f); Led(0.11f, -0.045f, -0.0755f, -Z, 0.005f, Rgb(90, 255, 120)); On(Mat.Paint, Coal); Turned(V(0.085f, -0.045f, -0.075f), -Z, 10, V(0.006f, 0f), V(0.006f, 0.004f), V(0f, 0.0045f)); Slits(-0.12f, -0.07f, 0.02f, -0.025f, -0.0752f, 6); _ = seed; });
    }

    /// <summary>
    /// Between two columns: a steel frame of six fields with three panes each. The ones in the middle hang on hinges and are
    /// opened with a crank further down. x along it from its middle, y up from its sill, z out through the wall.
    /// </summary>
    void Window(Wall w, float r0, float r1, int bay, int side)
    {
        const int fields = 6; const float front = 0.07f, back = 0.14f, thick = Outside.Wall, rim = 0.06f, low = 0.009f, row1 = 0.98f, row2 = 1.86f; float half = (r1 - r0) / 2f, high = Head - Sill, field = (2f * half - 2f * rim) / fields; int seed = bay * 9 + (side > 0 ? 300 : 500);
        float Open(int k) => R(seed + k, 71) < 0.13f ? 14f + 9f * R(seed + k, 72) : 0f; float X0(int k) => -half + rim + field * k + (k == 0 ? 0f : 0.024f); float X1(int k) => -half + rim + field * (k + 1) - (k == fields - 1 ? 0f : 0.024f);
        In(Stand(w.At((r0 + r1) / 2f, Sill, 0f), -w.N), () =>
        {
            // The wall is thick: its edges, a slab inside, a bent sheet outside that lets the water off, and a seal between slab and frame
            m.Split = 1.4f; On(Mat.Block, WallCream); foreach (int s in Two) m.Flat(P(s * half, 0f, 0f), P(s * half, high, 0f), P(s * half, high, thick), P(s * half, 0f, thick), D(X) * -s); m.Flat(P(-half, high, 0f), P(half, high, 0f), P(half, high, thick), P(-half, high, thick), -Y);
            On(Mat.Paint, Pale); Block(-half - 0.08f, -0.05f, -0.09f, half + 0.08f, 0.01f, front, 0.008f); On(Mat.Paint, Frame); m.Flat(P(-half, 0.03f, back), P(half, 0.03f, back), P(half, -0.02f, thick + 0.07f), P(-half, -0.02f, thick + 0.07f), Y); Block(-half, -0.06f, thick + 0.062f, half, -0.018f, thick + 0.07f); m.Flat(P(-half - 0.01f, 0.002f, front - 0.004f), P(half + 0.01f, 0.002f, front - 0.004f), P(half + 0.01f, 0.014f, front + 0.008f), P(-half - 0.01f, 0.014f, front + 0.008f), D(Vector3.Normalize(Y - Z))); m.Split = 0f;
            Group($"window {(side > 0 ? "east" : "west")} {bay + 1}", P(0f, high / 2f, 0f), () => Twice(() =>
            {
                m.Split = 1.4f; On(Mat.Paint, Frame); foreach (int s in Two) Block(MathF.Min(s * half, s * (half - rim)), low, front, MathF.Max(s * half, s * (half - rim)), high, back, 0.006f); foreach (var (y0, y1) in new[] { (low, low + rim), (high - rim, high) }) Block(-half + rim, y0, front, half - rim, y1, back, 0.006f);
                for (int k = 1; k < fields; k++) { float x = -half + rim + field * k; Block(x - 0.024f, low + rim, front, x + 0.024f, high - rim, back, 0.005f, Side.All & ~(Side.Top | Side.Bottom)); Block(x - 0.009f, low + rim, front - 0.02f, x + 0.009f, high - rim, front, 0.003f, Side.All & ~(Side.Top | Side.Bottom)); }
                for (int k = 0; k < fields; k++) foreach (float y in new[] { row1, row2 }) Block(X0(k), y - 0.02f, front + 0.006f, X1(k), y + 0.02f, back - 0.006f, 0.004f, Side.All & ~(Side.Left | Side.Right));
                m.Split = 0f;
                for (int k = 0; k < fields; k++)
                {
                    float a = (X0(k) + X1(k)) / 2f, hw = (X1(k) - X0(k)) / 2f, open = Open(k); if (!Rough) foreach (var (y0, y1) in new[] { (low + rim, row1 - 0.02f), (row2 + 0.02f, high - rim) }) Beads(a, (y0 + y1) / 2f, hw, (y1 - y0) / 2f, 0.105f);
                    In(Tip(-open) * Move(a, row1 + 0.022f, 0.1f), () => Vent(hw - 0.004f, row2 - row1 - 0.044f)); if (open > 0f) { float tall = row2 - row1 - 0.044f, lean = open * MathF.PI / 180f; On(Mat.Steel, Plated); foreach (int s in Two) Strip(V(a + s * (hw - 0.008f), row1 + tall * 0.72f, 0.09f), V(a + s * (hw - 0.008f), row1 + 0.022f + MathF.Cos(lean) * tall * 0.94f, 0.09f - MathF.Sin(lean) * tall * 0.94f), 0.012f, 0.003f); }
                }
                // The shaft that opens them, and the crank at its end where one reaches it: beside the door of the equipment room, above the wall bars
                bool doors = side > 0 && bay == 8; float shaft = doors ? 0.99f : -half + 0.42f, foot = (bay == 0 || doors ? 1.5f : 3.35f) - Sill; m.Split = 1.4f; On(Mat.Steel, Rgb(170, 174, 178, 0.8f)); Bar(V(-half + 0.1f, row1 + 0.006f, 0.034f), V(half - 0.1f, row1 + 0.006f, 0.034f), 0.011f, 8); Bar(V(shaft, row1, 0.03f), V(shaft, 0.18f, -0.115f), 0.009f, 8); Bar(V(shaft, 0.18f, -0.115f), V(shaft, foot + 0.05f, -0.055f), 0.009f, 8); m.Split = 0f;
                Fine(() => { for (int k = 0; k < fields; k++) foreach (int s in Two) { float x = (X0(k) + X1(k)) / 2f + s * 0.4f; On(Mat.Paint, Frame); Block(x - 0.014f, row1 - 0.014f, 0.02f, x + 0.014f, row1 + 0.026f, front, 0.002f); On(Mat.Steel, Plated); Strip(V(x + 0.02f, row1 + 0.006f, 0.034f), V(x + 0.02f, row1 + 0.12f, 0.062f), 0.016f, 0.004f); } });
                In(Move(shaft, foot, 0f), Crank);
                if (bay is 2 or 6) In(Move(0f, 11.1f - Sill, 0f), () => BigFan(seed)); if (bay is 0 or 4 or 8) In(Move(0f, 11.2f - Sill, 0f), () => Louvre(1.7f, 0.9f));
                Fine(() => OnTheSill(bay + (side > 0 ? 0 : 9), half));
            }));
            // Its panes, each a piece of its own: ice grows in from their edges
            for (int k = 0; k < fields; k++)
            {
                float a = (X0(k) + X1(k)) / 2f, hw = (X1(k) - X0(k)) / 2f; int one = seed * 3 + k * 5; Pane(V(a, (low + rim + row1 - 0.02f) / 2f, 0.105f), hw, (row1 - 0.02f - low - rim) / 2f, one); Pane(V(a, (row2 + 0.02f + high - rim) / 2f, 0.105f), hw, (high - rim - row2 - 0.02f) / 2f, one + 1);
                In(Tip(-Open(k)) * Move(a, row1 + 0.022f, 0.1f), () => { float tall = row2 - row1 - 0.044f; Pane(V(0f, tall / 2f, 0.004f), hw - 0.036f, tall / 2f - 0.032f, one + 2); });
            }
        });
    }

    void Pane(Vector3 centre, float hw, float hh, int seed)
    {
        On(Mat.Clear, new Vector4(hw / 2f, hh / 2f, R(seed, 300), 2f)); Corner C(float a, float b) => new(P(centre + V(a * hw, b * hh, 0f)), D(-Z), new(a * hw, b * hh)); m.Quad(C(-1f, -1f), C(1f, -1f), C(1f, 1f), C(-1f, 1f), D(-Z));
    }

    /// <summary>Around a pane: rubber, and the strips that hold it.</summary>
    void Beads(float x, float y, float hw, float hh, float z)
    {
        foreach (var (tint, mat, wide, z0, z1) in new[] { (Vary(Frame, 1, 1, 0f), Mat.Paint, 0.016f, z - 0.03f, z - 0.009f), (Black, Mat.Rubber, 0.024f, z - 0.009f, z + 0.009f) })
        {
            On(mat, tint); foreach (int e in Two) { Block(x - hw, MathF.Min(y + e * hh, y + e * (hh - wide)), z0, x + hw, MathF.Max(y + e * hh, y + e * (hh - wide)), z1, 0f, Side.All & ~(Side.Left | Side.Right)); Block(MathF.Min(x + e * hw, x + e * (hw - wide)), y - hh + wide, z0, MathF.Max(x + e * hw, x + e * (hw - wide)), y + hh - wide, z1, 0f, Side.All & ~(Side.Top | Side.Bottom)); }
        }
    }

    /// <summary>A pane in its own frame, hinged at the foot, a catch at its top.</summary>
    void Vent(float hw, float tall)
    {
        On(Mat.Paint, Rgb(68, 77, 91)); foreach (int s in Two) Block(MathF.Min(s * hw, s * (hw - 0.034f)), 0f, -0.034f, MathF.Max(s * hw, s * (hw - 0.034f)), tall, 0.026f, 0.003f); Block(-hw + 0.034f, 0f, -0.034f, hw - 0.034f, 0.034f, 0.026f, 0.003f); Block(-hw + 0.034f, tall - 0.034f, -0.034f, hw - 0.034f, tall, 0.026f, 0.003f);
        Fine(() => { Beads(0f, tall / 2f, hw - 0.034f, tall / 2f - 0.034f, 0.004f); On(Mat.Steel, Plated); Block(-0.045f, tall - 0.03f, -0.042f, 0.045f, tall - 0.006f, -0.034f, 0.002f); Strip(V(0f, tall - 0.018f, -0.05f), V(0.075f, tall - 0.018f, -0.056f), 0.012f, 0.007f, 0.003f); Turned(V(0f, tall - 0.018f, -0.042f), -Z, 12, V(0.01f, 0f), V(0.01f, 0.012f), V(0f, 0.013f)); foreach (int s in Two) Bar(V(s * hw * 0.7f - 0.04f, 0.002f, -0.04f), V(s * hw * 0.7f + 0.04f, 0.002f, -0.04f), 0.008f, 8); });
    }

    /// <summary>A gear in a box on the wall, and the handle that turns the shaft above it.</summary>
    void Crank()
    {
        On(Mat.Paint, Rgb(120, 126, 132)); Panel(0f, 0f, 0.09f, 0.13f, 0.01f, -0.085f, -0.001f, 0.005f); On(Mat.Steel, Plated); Bar(V(0f, 0f, -0.085f), V(0f, 0f, -0.12f), 0.011f, 10); Strip(V(0f, 0f, -0.12f), V(0.1f, -0.1f, -0.125f), 0.02f, 0.007f, 0.002f); On(Mat.Paint, Coal); Bar(V(0.1f, -0.1f, -0.125f), V(0.1f, -0.1f, -0.215f), 0.0145f, 12);
        Fine(() => { On(Mat.Steel, Plated); foreach (int a in Two) foreach (int b in Two) Screw(a * 0.034f, b * 0.054f, -0.085f, -Z, 0.0045f); });
    }

    /// <summary>A fan as wide as a door that blows the smell of sport outside.</summary>
    void BigFan(int seed)
    {
        const float r = 0.52f; On(Mat.Paint, Rgb(150, 154, 156)); Panel(0f, 0f, 1.3f, 1.3f, 0.02f, -0.03f, -0.001f, 0.006f); On(Mat.Paint, Rgb(120, 124, 128)); Turned(V(0f, 0f, -0.03f), -Z, Few(36), V(r + 0.05f, 0f), V(r + 0.035f, 0.10f), V(r + 0.015f, 0.12f), V(r, 0.11f), V(r, 0.002f)); On(Mat.Paint, Rgb(14, 15, 17)); Turned(V(0f, 0f, -0.032f), -Z, Few(36), V(r, 0f), V(0f, 0f));
        for (int k = 0; k < 5; k++) In(Roll(72f * k + seed * 13f), () => { On(Mat.Paint, Rgb(96, 100, 106)); m.BothSides(() => m.Sheet(3, 6, (u, v) => { float at = 0.1f + 0.39f * v, a = (u - 0.5f) * (0.95f - 0.25f * v); return P(MathF.Sin(a) * at, MathF.Cos(a) * at, -0.05f - 0.055f * (u - 0.5f) * (1.2f - 0.5f * v)); }, new(0.3f, 0.4f))); });
        On(Mat.Paint, Rgb(70, 74, 80)); Turned(V(0f, 0f, -0.03f), -Z, Few(20), Soft(0.01f, V(0.11f, 0f), V(0.11f, 0.05f), V(0.075f, 0.085f), V(0f, 0.09f)));
        // Its guard: rings on four stays
        On(Mat.Steel, Rgb(190, 194, 198, 0.9f)); for (int k = 0; k < (Rough ? 4 : 11); k++) { float at = r * (k + 1f) / (Rough ? 4f : 11f); m.Lathe(P(0f, 0f, -0.158f), D(-Z), [new(at - 0.0035f, 0f), new(at, 0.004f), new(at + 0.0035f, 0f)], Few(36)); } for (int k = 0; k < 4; k++) In(Roll(45f + 90f * k), () => Strip(V(0f, 0.03f, -0.156f), V(0f, r + 0.035f, -0.15f), 0.01f, 0.006f)); Fine(() => { On(Mat.Steel, Plated); foreach (int a in Two) foreach (int b in Two) Screw(a * 0.6f, b * 0.6f, -0.03f, -Z, 0.011f); });
        On(Mat.Rubber, Coal); Cable(0.009f, 7, V(0f, -0.1f, -0.07f), V(0.2f, -0.42f, -0.16f), V(0.52f, -0.62f, -0.05f), V(0.58f, -0.9f, -0.03f), V(0.58f, -1.35f, -0.02f));
    }

    /// <summary>Slats at a slant in a frame, for the air.</summary>
    void Louvre(float w, float h)
    {
        On(Mat.Paint, Rgb(186, 188, 184)); foreach (int s in Two) { Block(s * w / 2f - 0.035f, -h / 2f - 0.035f, -0.05f, s * w / 2f + 0.035f, h / 2f + 0.035f, -0.001f, 0.006f); Block(-w / 2f + 0.035f, s * h / 2f - 0.035f, -0.05f, w / 2f - 0.035f, s * h / 2f + 0.035f, -0.001f, 0.006f); } On(Mat.Paint, Rgb(16, 17, 19)); Block(-w / 2f, -h / 2f, -0.004f, w / 2f, h / 2f, -0.002f, 0f, Side.Back);
        int slats = Rough ? 7 : 13; for (int k = 0; k < slats; k++) { float y = -h / 2f + 0.05f + (h - 0.08f) * k / slats, tall = 0.075f * 13f / slats; On(Mat.Paint, Rgb(176, 178, 174)); m.BothSides(() => m.Flat(P(-w / 2f + 0.03f, y, -0.045f), P(w / 2f - 0.03f, y, -0.045f), P(w / 2f - 0.03f, y + tall, -0.008f), P(-w / 2f + 0.03f, y + tall, -0.008f), D(V(0f, 0.4f, -1f)))); }
        Fine(() => { On(Mat.Paint, Rgb(186, 188, 184)); foreach (float x in new[] { -w / 6f, w / 6f }) Block(x - 0.012f, -h / 2f + 0.035f, -0.05f, x + 0.012f, h / 2f - 0.035f, -0.043f, 0.002f); On(Mat.Steel, Plated); foreach (int a in Two) foreach (int b in Two) Screw(a * w / 2f, b * h / 2f, -0.05f, -Z, 0.008f); });
    }

    /// <summary>What has been thrown up there over the years, and never came down.</summary>
    void OnTheSill(int which, float half)
    {
        const float y = 0.0105f; void Lay(float x, float z, float turn, Action what) => In(Turn(turn) * Move(x, y, z), what);
        switch (which)
        {
            case 0: Lay(half * 0.45f, -0.01f, 40f, () => Tennis(0f)); break;
            case 1: Lay(-half * 0.3f, -0.02f, 200f, ShuttleLying); Lay(-half * 0.18f, 0f, 70f, ShuttleLying); break;
            case 2: Lay(half * 0.2f, -0.036f, 80f, () => PlaneLying(0.24f)); break;
            case 3: Lay(-half * 0.55f, 0f, 0f, () => In(Tip(-75f) * Move(0f, 0.111f, 0.0776f), () => { On(Mat.Paint, Rgb(236, 96, 34, 1.2f)); Turned(0f, 0f, 0f, 26, V(0f, 0f), V(0.1f, 0f), V(0.1f, 0f), V(0.112f, 0.002f), V(0.118f, 0.012f), V(0.112f, 0.022f), V(0.095f, 0.03f), V(0f, 0.032f)); })); break;
            case 4: Lay(half * 0.1f, -0.01f, 14f, () => Duck(0.13f, DuckYellow, Bill)); break;
            case 5: Lay(-half * 0.1f, 0f, 0f, () => Tennis(1f)); Lay(half * 0.7f, -0.03f, 250f, ShuttleLying); break;
            case 7: Lay(half * 0.35f, -0.01f, 96f, () => Sneaker(Rgb(224, 224, 218), Rgb(190, 36, 34), 1)); break;
            case 8: Lay(-half * 0.6f, -0.052f, 99f, () => PlaneLying(0.22f)); break;
            case 9: Lay(-half * 0.2f, -0.02f, 120f, ShuttleLying); break;
            case 11: Lay(half * 0.5f, 0f, 0f, () => Tennis(2f)); break;
            case 12: Lay(-half * 0.4f, -0.036f, 84f, () => PlaneLying(0.26f)); Lay(-half * 0.31f, 0f, 10f, ShuttleLying); break;
            case 14: Lay(half * 0.05f, -0.01f, 0f, () => { Ball_(0f, 0.04f, 0f); }); break;
            case 15: Lay(half * 0.6f, -0.03f, 300f, ShuttleLying); break;
            case 17: Lay(-half * 0.5f, 0f, 0f, () => Tennis(3f)); break;
        }
        void Ball_(float x, float up, float z) { On(Mat.Paint, Rgb(244, 244, 238)); m.Ball(P(x, up, z), 0.04f, 16, 10); }
    }

    void Tennis(float turn) { On(Mat.Cloth, Rgb(196, 222, 60)); m.Ball(P(0f, 0.033f, 0f), 0.033f, 18, 12); On(Mat.Paint, Chalk); Pipe(0.0016f, 5, true, Enumerable.Range(0, 28).Select(i => { float a = i * MathF.Tau / 28f + turn, c = 0.44f, x = (1f - c) * MathF.Cos(a) + c * MathF.Cos(3f * a), y = (1f - c) * MathF.Sin(a) - c * MathF.Sin(3f * a), z = 2f * MathF.Sqrt(c * (1f - c)) * MathF.Sin(2f * a); var d = Vector3.Normalize(new Vector3(x, z, y)); return V(d.X * 0.0332f, 0.033f + d.Y * 0.0332f, d.Z * 0.0332f); }).ToArray()); }

    /// <summary>A sheet of somebody's homework, folded five times. Its nose points away.</summary>
    /// <summary>One that has landed: on its keel and on its left wing. That one points to the window on a sill, the other one is up in the air.</summary>
    void PlaneLying(float length) => In(Tip(9.1f) * Move(0f, -0.079f * length, 0f) * Roll(26f), () => PaperPlane(length));

    void PaperPlane(float length)
    {
        On(Mat.Paint, Rgb(240, 240, 234, 0.4f)); float w = length * 0.4f, h = length * 0.16f; Model.Corner C(Vector3 p, Vector3 n) => new(P(p), D(n), m.Project(P(p), D(n))); m.BothSides(() => { foreach (int s in Two) { m.Three(C(V(0f, h, length / 2f), Y), C(V(s * w, h * 1.25f, -length / 2f), Y), C(V(s * 0.006f, h, -length / 2f), Y), D(V(s * -0.2f, 1f, 0f))); m.Three(C(V(0f, h, length / 2f), X * s), C(V(s * 0.006f, h, -length / 2f), X * s), C(V(0f, 0f, -length / 2f), X * s), D(X) * s); } });
    }
}
