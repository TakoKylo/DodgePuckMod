using System.Numerics;
using static Model;

/// <summary>The walls behind the goals: pads, doors with a corridor behind them, baskets, wall bars, and what a school hangs up.</summary>
sealed partial class Hall
{
    const float DoorR = 9.4f, DoorHalf = 1.3f, BarsR = 15.9f, BarsHalf = 1.9f;

    /// <summary>Things on a wall around (r, u), a group of their own.</summary>
    void Hung(Wall w, string name, float r, float u, Action what) => In(Stand(w.At(r, u, 0f), -w.N), () => Group(name, P(0f, 0f, -0.3f), () => Twice(what)));

    void EndWall(int side)
    {
        // Its bare face is behind the pads, whose front is where the court ends.
        var w = new Wall(new Vector3(0f, 0f, side * (HL + 0.12f)), new Vector3(side, 0f, 0f), new Vector3(0f, 0f, -side)); string at = side > 0 ? "blue" : "red";
        var bare = m.NewChart("end wall " + side, w.At(-HX, 0f, 0f), w.R * 2f * HX, new Vector3(0f, Gallery, 0f), w.N, 12f);
        void Band(Vector4 color, float u0, float u1, float r0 = -HX, float r1 = HX) { Use(Mat.Block, color, bare); Panel(w, r0, u0, r1, u1); }
        foreach (var (r0, r1) in new[] { (-HX, -DoorR - 1.2f), (-DoorR + 1.2f, DoorR - 1.2f), (DoorR + 1.2f, HX) }) Band(Slate, 0f, 2.2f, r0, r1);
        Band(Team(side), 2.2f, 2.6f); Band(WallCream, 2.6f, 2.8f); Band(Gold, 2.8f, 3f); Band(WallCream, 3f, Gallery);
        // Where the boards end, right into the corners
        const float over = HW + 0.21f; Use(Mat.Rubber, Rgb(40, 42, 46), null, 0f); m.Flat(w.At(-over, FloorY - 0.002f, 0f), w.At(-over, FloorY - 0.002f, 0.13f), w.At(over, FloorY - 0.002f, 0.13f), w.At(over, FloorY - 0.002f, 0f), Y);

        // Kick board, pads, a lath over them
        var face = m.NewChart("end pads " + side, w.At(-HW, 0f, 0.12f), w.R * 2f * HW, new Vector3(0f, PadsY + 0.12f, 0f), w.N, 14f); int kick = 0;
        foreach (var (r0, r1) in new[] { (-HW, -DoorR - DoorHalf), (-DoorR + DoorHalf, DoorR - DoorHalf), (DoorR + DoorHalf, HW) })
        {
            int boards = (int)MathF.Round((r1 - r0) / 2.4f); float long_ = (r1 - r0) / boards;
            for (int i = 0; i < boards; i++) { Use(Mat.Paint, Vary(Gold, kick++, 21 + side, 0.05f), face); On(w, r0 + i * long_ + 0.002f, 0f, 0f, r0 + (i + 1) * long_ - 0.002f, 0.2f, 0.12f, 0.006f); }
        }
        const int pads = 49;     // odd: one in the middle
        float width = 2f * HW / pads;
        bool Free(float r, float half) => (MathF.Abs(MathF.Abs(r) - DoorR) > DoorHalf + half - 0.05f) && (MathF.Abs(MathF.Abs(r) - BarsR) > BarsHalf + half - 0.05f) && !(side > 0 && r > 18.6f - half && r < 21.4f + half);
        for (int i = 0; i < pads; i++)
        {
            float r = -HW + i * width; if (!Free(r + width / 2f, width / 2f)) continue;
            Use(Mat.Vinyl, Vary(Team(side), i, 51 + side, 0.05f), face); Pad(w with { O = w.O + w.N * 0.12f }, r + 0.006f, 0.212f, r + width - 0.006f, PadsY, 0.12f, i * 5 + side);
            Use(Mat.Timber, Vary(Dim(Maple, 0.85f), i, 57 + side, 0.06f), face); On(w, r + 0.001f, PadsY + 0.002f, 0f, r + width - 0.001f, PadsY + 0.062f, 0.07f, 0.005f);
        }
        // One letter to a pad, behind the goal
        const string word = "DODGEBALL"; const float high = 1.16f;
        for (int i = 0; i < word.Length; i++)
        {
            string letter = word[i].ToString();
            float wide = high * art.SignAspect(letter), middle = (i - word.Length / 2) * width;
            foreach (var (tint, edge, n) in new[] { (Gold, 0.16f, 0.1225f), (Chalk, 0.4f, 0.1235f) })
            {
                Use(Mat.Stencil, tint with { W = edge }, face);
                m.Picture(w.At(middle - wide / 2f, 1.12f - high / 2f, n), w.R * wide, new Vector3(0f, high, 0f), art.Sign(letter));
            }
        }
        m.Chart = null;
        // What holds all that: screws in the lath and the kick board
        for (int k = -2; k <= 2; k++)
        {
            float from = (k - 0.5f) * 9f, to = from + 9f; int n = k; In(Stand(w.At(k * 9f, 0f, 0f), -w.N), () => Group($"screws {at} {n + 3}", P(0f, 1f, -0.2f), () => Fine(() =>
            {
                On(Mat.Steel, Plated); for (int i = 0; i < pads; i++) { float r = -HW + (i + 0.5f) * width; if (r < from || r >= to || !Free(r, width / 2f)) continue; foreach (int s in Two) Screw(r + s * 0.3f - n * 9f, PadsY + 0.032f, -0.07f, -Z, 0.0065f, 8); }
                for (int i = 0; i < 38; i++) { float r = -HW + 0.6f + i * 1.18f; if (r < from || r >= to || MathF.Abs(MathF.Abs(r) - DoorR) < DoorHalf + 0.08f) continue; foreach (float y in new[] { 0.05f, 0.15f }) Screw(r - n * 9f, y, -0.12f, -Z, 0.0065f, 8); }
            })));
        }

        foreach (int end in Two)
        {
            int e = end; string hand = at + (end > 0 ? " right" : " left");
            In(Stand(w.At(end * DoorR, 0f, 0f), -w.N), () =>
            {
                Group("door " + hand, P(0f, 1.4f, -0.3f), () => Twice(() =>
                {
                    In(Move(0f, FloorY, 0f), () => DoubleDoor(side * 4 + e, Rgb(84, 106, 134, 1.1f))); In(Move(0f, 3.29f, 0f), ExitSign); In(Move(0f, 2.56f, 0f), () => SignPlate(side < 0 && e < 0 ? "equipment" : "lockers", 0.86f));
                    // Between the frame and the first pad: light, alarm, the pipe their wires come down in
                    In(Move(e * 1.68f, 0f, 0f), Switches); On(Mat.Paint, Pale); Bar(V(e * 1.68f, 1.77f, -0.012f), V(e * 1.68f, 3.66f, -0.012f), 0.0105f, 10); Fine(() => { On(Mat.Steel, Plated); foreach (float y in new[] { 1.95f, 2.5f, 3.1f, 3.55f }) Pipe(0.0035f, 6, false, V(e * 1.68f - 0.022f, y, -0.001f), V(e * 1.68f - 0.012f, y, -0.02f), V(e * 1.68f + 0.012f, y, -0.02f), V(e * 1.68f + 0.022f, y, -0.001f)); });
                    if (e == side) In(Move(-e * 1.455f, 1.5f, 0f), Thermostat);
                }));
                Corridor(hand, side * 2 + e + 4);
            });
            Hung(w, "bars " + hand, end * BarsR, 0f, () =>
            {
                WallBars(4, side * 3 + e, 3.05f); In(Move(-e * 2.24f, 0f, 0f), Extinguisher); In(Move(-e * 2.2f, 3.32f, 0f), () => { if (e == side) Horn(); else WallFan(e * 24f); });
            });
        }
        Hung(w, "basket " + at, 0f, 0f, () => Basket(side > 0));
        Hung(w, "bell " + at, side * -7.3f, 3.22f, Bell);
        In(Stand(w.At(side > 0 ? 12.3f : -20.6f, 3.2f, 0f), -w.N), () => Clock(side > 0 ? 1 : 2));
        if (side > 0)
        {
            Hung(w, "records", -4.3f, 2.9f, () => { In(Move(-1f, 0f, 0f), () => RecordBoard(1.5f)); In(Move(0.6f, 0.05f, 0f), () => Photo("photo 1994", 0.6f, 1)); In(Move(1.45f, 0.02f, 0f), () => Photo("photo 2008", 0.6f, 2)); });
            Hung(w, "heroes", 3.6f, 2.9f, () => { In(Move(-1f, 0.03f, 0f), () => Photo("photo 2016", 0.6f, 3)); In(Move(0.1f, 0.02f, 0f), () => FramedShirt("7", Blue)); });
            Hung(w, "no skates blue", 6.3f, 3.05f, () => SignPlate("skates", 0.9f)); Hung(w, "rules", -12.4f, 2.93f, () => SignPlate("rules", 0.68f));
            Hung(w, "notices", 19.8f, 1.5f, () => { In(Move(-0.95f, 0f, 0f), NoticeBoard); In(Move(0.35f, 0.05f, 0f), () => Poster("fixtures")); In(Move(1.08f, 0.05f, 0f), () => Poster("dance")); });
            Hung(w, "five d's", -19.6f, 2.92f, () => { In(Move(-0.4f, 0f, 0f), () => Poster("five")); In(Move(0.35f, 0f, 0f), () => Poster("ball")); });
        }
        else
        {
            Hung(w, "finalists", -3.4f, 2.92f, () => { In(Move(-0.9f, 0f, 0f), () => FramedShirt("12", Rgb(168, 34, 36))); In(Move(0.35f, 0.03f, 0f), () => Photo("photo 1999", 0.6f, 4)); In(Move(1.2f, 0.01f, 0f), () => Photo("photo 2016", 0.6f, 6)); });
            Hung(w, "poster red", 3.5f, 2.92f, () => { In(Move(-0.4f, 0f, 0f), () => Poster("duck")); In(Move(0.35f, 0f, 0f), () => Poster("play")); });
            Hung(w, "no skates red", -6.4f, 3.05f, () => In(Roll(0.7f), () => SignPlate("skates", 0.9f))); Hung(w, "tally", -12.5f, 2.94f, () => Whiteboard("tally", 1.16f));
            Hung(w, "tryouts", 12.4f, 2.95f, () => In(Roll(-1.7f), () => Taped("tryouts", 0.72f))); Hung(w, "fixtures red", 19.6f, 2.92f, () => Poster("fixtures"));
        }
        Balcony(w, side);
    }

    /// <summary>A sign from the large sheet on a plate of its own, w wide.</summary>
    void SignPlate(string name, float w) { float h = w / art.PrintAspect(name); On(Mat.Paint, Chalk); Panel(0f, 0f, w + 0.012f, h + 0.012f, 0.012f, -0.014f, -0.001f, 0.002f, false); Big(name, 0f, 0f, -0.0144f, w); }

    /// <summary>Paper on a wall, four strips of tape at its corners.</summary>
    void Taped(string name, float w)
    {
        float h = w / art.PrintAspect(name); var uv = art.Print(name); const int nx = 6, ny = 8; Vector3 At(int i, int j) { float s = i / (float)nx - 0.5f, t = j / (float)ny - 0.5f; float off = 0.003f + 0.011f * MathF.Max(0f, MathF.Sin((s + 0.5f) * MathF.PI)) * (0.6f + 0.4f * MathF.Sin(t * 5f + 1f)) + 0.016f * MathF.Max(0f, -t - 0.3f) * MathF.Abs(s) * 4f; return V(s * w, t * h, -off); }
        On(Mat.Print, Vector4.One); m.Split = 0f; for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) { Corner C(int a, int b) { Vector3 du = At(Math.Min(nx, a + 1), b) - At(Math.Max(0, a - 1), b), dv = At(a, Math.Min(ny, b + 1)) - At(a, Math.Max(0, b - 1)); return new(P(At(a, b)), D(Vector3.Normalize(Vector3.Cross(dv, du))), new(uv.X + (uv.Z - uv.X) * a / nx, uv.Y + (uv.W - uv.Y) * b / ny)); } m.Quad(C(i, j), C(i + 1, j), C(i + 1, j + 1), C(i, j + 1), D(-Z)); }
        Fine(() => { foreach (int a in Two) foreach (int b in Two) In(Roll(a * b * -44f) * Move(a * (w / 2f - 0.012f), b * (h / 2f - 0.012f), -0.0055f), () => Big("tape", 0f, 0f, 0f, 0.12f)); });
    }

    /// <summary>A white board in a frame of aluminium, with its tray, two pens and a sponge.</summary>
    void Whiteboard(string name, float w)
    {
        float h = w / art.PrintAspect(name), a = w / 2f + 0.012f, b = h / 2f + 0.012f; On(Mat.Paint, Snowy); Block(-a, -b, -0.014f, a, b, -0.001f, 0f, Side.Back); Big(name, 0f, 0f, -0.0145f, w); On(Mat.Steel, Alu); foreach (int s in Two) { Block(s * a - 0.012f, -b - 0.012f, -0.024f, s * a + 0.012f, b + 0.012f, -0.001f, 0.003f); Block(-a + 0.012f, s * b - 0.012f, -0.024f, a - 0.012f, s * b + 0.012f, -0.001f, 0.003f); }
        Block(-a * 0.7f, -b - 0.018f, -0.085f, a * 0.7f, -b - 0.012f, -0.02f, 0.002f); Block(-a * 0.7f, -b - 0.018f, -0.087f, a * 0.7f, -b + 0.002f, -0.083f, 0.001f);
        Fine(() => { foreach (var (x, c) in new[] { (-0.2f, Rgb(28, 60, 180, 1.3f)), (-0.04f, Rgb(200, 26, 32, 1.3f)) }) { On(Mat.Paint, c); Bar(V(x, -b - 0.003f, -0.05f), V(x + 0.1f, -b - 0.003f, -0.056f), 0.0085f, 10); On(Mat.Paint, White); Bar(V(x + 0.1f, -b - 0.003f, -0.056f), V(x + 0.14f, -b - 0.003f, -0.0585f), 0.0088f, 10); } On(Mat.Cloth, Rgb(60, 66, 76)); Block(0.18f, -b - 0.012f, -0.074f, 0.29f, -b + 0.002f, -0.034f, 0.003f); On(Mat.Wood, Maple); Block(0.18f, -b + 0.002f, -0.074f, 0.29f, -b + 0.022f, -0.034f, 0.005f); });
    }

    /// <summary>A pipe with bends.</summary>
    void Bend(float radius, params Vector3[] corners)
    {
        var path = new List<Vector3> { corners[0] };
        for (int i = 1; i + 1 < corners.Length; i++)
        {
            Vector3 before = Vector3.Normalize(corners[i - 1] - corners[i]), after = Vector3.Normalize(corners[i + 1] - corners[i]);
            float bend = radius * 3f;
            for (int k = 0; k <= 4; k++) { float t = k / 4f; path.Add(corners[i] + before * bend * (1f - t) * (1f - t) + after * bend * t * t); }
        }
        path.Add(corners[^1]);
        m.Tube(path, radius, 8);
    }
}
