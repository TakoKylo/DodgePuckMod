using System.Numerics;
using static Model;

/// <summary>What has gathered at the far ends of the galleries: a piano and the scenery of an older play, a corner to lift things in, what the band never carried down again, and a sofa to lose at chess on.</summary>
sealed partial class Hall
{
    static readonly Vector4 Walnut = Rgb(98, 54, 32, 1.3f), Rosewood = Rgb(124, 54, 36, 1.35f), Copper = Rgb(202, 116, 70, 1.5f), Leather_ = Rgb(134, 78, 44, 1.1f);

    void FarEnds(int side)
    {
        if (side > 0) { BandStore(); SofaCorner(); } else { OldPlay(); LiftingCorner(); }
    }

    // ---- what several of them need ----

    /// <summary>A strip of wood around a field, standing out a little from what is at z.</summary>
    void Moulding(float x0, float y0, float x1, float y1, float z, float wide = 0.016f, float proud = 0.008f)
    {
        float w = wide / 2f; foreach (float y in new[] { y0, y1 }) Block(x0 - w, y - w, z - proud, x1 + w, y + w, z, 0.003f); foreach (float x in new[] { x0, x1 }) Block(x - w, y0 + w, z - proud, x + w, y1 - w, z, 0.003f);
    }

    /// <summary>Something stuffed: half its size each way, thickest in its middle, with a cord along the seam.</summary>
    void Cushion(float x, float y, float z, float hx, float hy, float hz, float round = 0.22f, bool cord = true)
    {
        Loft(Rounded(1f, 1f, round, 5), 16, t => { float b = MathF.Abs(2f * t - 1f), s = 1f - MathF.Pow(b, 1.5f); return (V(x, y + (t < 0.5f ? -hy : hy) * (0.93f * MathF.Sqrt(MathF.Max(0f, 1f - MathF.Pow(s, 5.5f))) + 0.07f * (1f - s * s)), z), X * (2f * hx * s), Z * (2f * hz * s)); }, false);
        if (cord) Fine(() => Pipe(0.0055f, 6, true, Rounded(2f * hx, 2f * hz, round * 2f * MathF.Min(hx, hz), 5).Select(q => V(x + q.X * 1.004f, y, z + q.Y * 1.004f)).ToArray()));
    }

    /// <summary>Something flat that lies on the floor and has its own light map, so that what stands on it throws a shadow.</summary>
    void Laid(string name, float w, float d, float high, Mat mat, params (float to, Vector4 color)[] stripes)
    {
        var chart = m.NewChart(name, P(-w / 2f, high, -d / 2f), D(X) * w, D(Z) * d, D(Y), 40f); float from = 0f, tile = 1f / Model.Tile[mat];
        foreach (var (to, color) in stripes)
        {
            On(mat, color); float a = -w / 2f + w * from, b = -w / 2f + w * to; Corner C(float x, float z) => new(P(x, high, z), D(Y), new Vector2(x, z) * tile);
            m.Chart = chart; m.Quad(C(a, -d / 2f), C(b, -d / 2f), C(b, d / 2f), C(a, d / 2f), D(Y)); m.Chart = null; Block(a, 0f, -d / 2f, b, high, d / 2f, 0f, Side.Front | Side.Back); from = to;
        }
        On(mat, stripes[0].color); Block(-w / 2f, 0f, -d / 2f, w / 2f, high, d / 2f, 0f, Side.Left | Side.Right);
    }

    // ---- red, left: the piano, and a play before the last ----

    void OldPlay()
    {
        Up("piano", -23.6f, -52.2f, -Z, 0f, 0.7f, () => { Piano(); In(Turn(17f) * Move(0.1f, 0f, -0.78f), PianoStool); });
        Up("castle", -31.2f, -51.7f, -Z, 0f, 1.4f, Castle); Up("pines", -29.0f, -50.3f, -Z, 8f, 1.1f, () => { In(Move(-0.55f, 0f, 0.1f), () => Pine_(2.5f, 1.25f, 4)); In(Turn(-9f) * Move(0.75f, 0f, -0.35f), () => Pine_(1.95f, 1.05f, 2)); In(Turn(20f) * Move(0.55f, 0f, -0.95f), () => PaintCans(3)); });
        Up("trunk", -32.1f, -49.2f, -X, -7f, 0.4f, Trunk);
        Up("play photos", -HX, -50.4f, -X, 0f, 1.6f, () => { In(Move(0.62f, 1.5f, 0f), () => Poster("dance")); In(Move(-0.15f, 1.6f, 0f), () => Photo("photo 1994", 0.62f, 21)); });
    }

    /// <summary>The school's piano: 1.5 wide, its keys towards whoever plays.</summary>
    void Piano()
    {
        const float w = 0.745f, top = 1.2f, i = w - 0.034f; var dark = Dim(Walnut, 0.66f);
        On(Mat.Wood, Walnut); foreach (int s in Two)
        {
            Block(s * i, 0.1f, -0.012f, s * w, top, 0.3f, 0.004f); Block(s * (w - 0.075f), 0.044f, -0.31f, s * w, 0.1f, 0.3f, 0.012f);
            Turned(s * (w - 0.038f), 0.1f, -0.265f, 20, Soft(0.003f, V(0.03f, 0f), V(0.034f, 0.012f), V(0.034f, 0.03f), V(0.021f, 0.05f), V(0.024f, 0.12f), V(0.034f, 0.3f), V(0.034f, 0.38f), V(0.021f, 0.42f), V(0.033f, 0.44f), V(0.033f, 0.5f)));
            In(Turn(90f) * Move(s * (w - 0.02f), 0f, 0f), () => Upright([V(0f, 0.65f), V(0.31f, 0.65f), V(0.31f, 0.7f), V(0.295f, 0.722f), V(0.26f, 0.73f), V(0.12f, 0.735f), V(0.07f, 0.748f), V(0.035f, 0.785f), V(0.02f, 0.84f), V(0f, 0.84f)], -0.02f, 0.02f, 0.004f));
        }
        Block(-w, 0.6f, -0.31f, w, 0.65f, 0f, 0.005f); Block(-i, 0.1f, 0f, i, 0.6f, 0.02f); Block(-i, 0.84f, -0.02f, i, top, 0.02f, 0.002f); Block(-w - 0.02f, top, -0.05f, w + 0.02f, top + 0.022f, 0.31f, 0.007f);
        foreach (int s in Two) { Moulding(s * 0.55f - 0.135f, 0.9f, s * 0.55f + 0.135f, 1.15f, -0.02f); Moulding(s * 0.465f - 0.205f, 0.18f, s * 0.465f + 0.205f, 0.53f, 0f); } Moulding(-0.2f, 0.18f, 0.2f, 0.53f, 0f);
        On(Mat.Wood, dark); Block(-i, 0.1f, 0.26f, i, top, 0.285f); Block(-i + 0.007f, 0.65f, -0.305f, i - 0.007f, 0.684f, -0.288f, 0.002f); foreach (int s in Two) Block(s * 0.613f, 0.65f, -0.287f, s * (w - 0.041f), 0.712f, -0.1f, 0.004f);
        // 52 white keys and 36 black ones, from the lowest A. One has lost its ivory
        const int white = 52; const float p = 1.222f / white; var ivory = Rgb(240, 232, 208, 1.35f); if (Rough) { On(Mat.Paint, ivory); Block(-0.611f, 0.655f, -0.285f, 0.611f, 0.694f, -0.128f); }
        else for (int k = 0; k < white; k++) { float x = -0.611f + (k + 0.5f) * p, sag = 0.0012f * R(k, 71); bool bare = k == 33; On(bare ? Mat.Wood : Mat.Paint, bare ? Rgb(202, 172, 124, 0.6f) : Vary(ivory, k, 72, 0.05f)); Block(x - p / 2f + 0.0005f, 0.655f, -0.285f, x + p / 2f - 0.0005f, (bare ? 0.6918f : 0.694f) - sag, -0.128f, 0.0012f, Side.Top | Side.Back | Side.Left | Side.Right); }
        On(Mat.Paint, Rgb(18, 18, 20, 1.5f)); for (int k = 0; k + 1 < white; k++) if (k % 7 is 0 or 2 or 3 or 5 or 6) { float x = -0.611f + (k + 1f) * p; Block(x - 0.0054f, 0.688f, -0.223f, x + 0.0054f, 0.7065f, -0.128f, 0.0022f, Side.All & ~Side.Bottom); }
        On(Mat.Cloth, Rgb(150, 24, 34)); Block(-0.613f, 0.69f, -0.13f, 0.613f, 0.701f, -0.12f, 0.002f);
        In(Tip(13f) * Move(0f, 0.695f, -0.122f), () => { On(Mat.Wood, Walnut); Block(-i + 0.008f, 0f, 0f, i - 0.008f, 0.16f, 0.014f, 0.004f); Front("piano", 0f, 0.085f, -0.0008f, 0.26f); });
        // The music on its desk
        In(Tip(15f) * Move(0f, 0.905f, -0.1f), () => { On(Mat.Wood, Walnut); Block(-0.36f, 0f, 0f, 0.36f, 0.235f, 0.012f, 0.005f); Block(-0.36f, -0.012f, -0.046f, 0.36f, 0f, 0.012f, 0.003f); Block(-0.36f, 0f, -0.046f, 0.36f, 0.008f, -0.04f, 0.002f); foreach (int s in Two) Block(s * 0.25f - 0.01f, -0.012f, 0.01f, s * 0.25f + 0.01f, 0f, 0.085f, 0.002f); Fine(() => { In(Roll(1.5f) * Move(-0.115f, 0.146f, -0.003f), () => Front("music", 0f, 0f, 0f, 0.22f, 0f, 0.28f)); In(Roll(-2.5f) * Move(0.113f, 0.146f, -0.004f), () => Front("music", 0f, 0f, 0f, 0.22f, 0f, 0.28f)); }); });
        // Two candles that swing out, burnt down unevenly
        foreach (int s in Two) In(Move(s * 0.55f, 1.02f, -0.02f), () =>
        {
            float high = s < 0 ? 0.082f : 0.051f; On(Mat.Steel, Brass); Turned(V(0f, 0f, 0f), -Z, 22, V(0.036f, 0f), V(0.034f, 0.005f), V(0.02f, 0.008f), V(0.012f, 0.016f), V(0f, 0.018f)); Cable(0.0048f, 8, V(0f, 0f, -0.012f), V(s * 0.014f, -0.026f, -0.052f), V(s * 0.02f, -0.02f, -0.1f), V(s * 0.02f, 0f, -0.118f));
            Turned(s * 0.02f, 0f, -0.118f, 22, V(0f, 0f), V(0.012f, 0f), V(0.031f, 0.006f), V(0.034f, 0.013f), V(0.03f, 0.01f), V(0.0125f, 0.004f), V(0.0125f, 0.024f), V(0.0145f, 0.026f), V(0.0102f, 0.027f)); On(Mat.Paint, Rgb(244, 236, 214, 0.9f)); Turned(s * 0.02f, 0.014f, -0.118f, 12, V(0.0098f, 0f), V(0.0098f, high), V(0.0082f, high + 0.006f), V(0f, high + 0.003f)); Fine(() => { On(Mat.Paint, Coal); Bar(V(s * 0.02f, 0.014f + high, -0.118f), V(s * 0.02f + 0.0016f, 0.027f + high, -0.118f), 0.0008f, 5); On(Mat.Paint, Rgb(244, 236, 214, 0.9f)); for (int k = 0; k < 4; k++) { float a = k * 1.7f + s, l = 0.012f + 0.03f * R(k, 73 + s); var o = V(s * 0.02f + 0.0098f * MathF.Cos(a), 0f, -0.118f + 0.0098f * MathF.Sin(a)); Bar(o + V(0f, 0.018f + high, 0f), o + V(0f, 0.018f + high - l, 0f), 0.0016f, 6); m.Ball(P(o + V(0f, 0.018f + high - l, 0f)), 0.0021f, 6, 5); } });
        });
        // Pedals and wheels
        On(Mat.Paint, Coal); Block(-0.12f, 0.052f, -0.003f, 0.12f, 0.094f, 0.004f); On(Mat.Steel, Brass); foreach (float x in new[] { -0.07f, 0f, 0.07f }) { Plate(x, -0.052f, 0.026f, 0.1f, 0.0125f, 0.06f, 0.068f, 0.0025f); Bar(V(x, 0.064f, -0.03f), V(x, 0.064f, 0.02f), 0.005f, 8); } foreach (int s in Two) foreach (float z in new[] { -0.25f, 0.24f }) { Disc(V(s * (w - 0.049f), 0.022f, z), X * s, 0.022f, 0.022f, 0.003f, 16); Block(s * (w - 0.058f), 0.022f, z - 0.012f, s * (w - 0.053f), 0.046f, z + 0.012f, 0.002f); Block(s * (w - 0.018f), 0.022f, z - 0.012f, s * (w - 0.023f), 0.046f, z + 0.012f, 0.002f); }
        // On top: what beats time, whoever wrote the music, more music
        In(Turn(-12f) * Move(0.5f, top + 0.022f, 0.12f), () => { On(Mat.Wood, Rgb(150, 84, 44, 1.3f)); Block(-0.064f, 0f, -0.064f, 0.064f, 0.0125f, 0.064f, 0.002f); Leaning(0.012f, 0.205f, 0.056f, 0.056f, 0.024f, 0.024f); Leaning(0.205f, 0.222f, 0.027f, 0.027f, 0.004f, 0.004f); Fine(() => In(Tip(9.4f) * Move(0f, 0.012f, -0.0565f), () => { On(Mat.Paint, Rgb(236, 226, 196)); Block(-0.012f, 0.03f, -0.0012f, 0.012f, 0.18f, 0.001f); On(Mat.Paint, Coal); for (int k = 0; k < 14; k++) Block(-0.01f, 0.04f + k * 0.01f, -0.0015f, -0.003f + 0.004f * (k % 2), 0.0412f + k * 0.01f, -0.001f, 0f, Side.Back); On(Mat.Steel, Brass); In(Roll(16f) * Move(0f, 0.022f, -0.006f), () => { Bar(V(0f, 0f, 0f), V(0f, 0.178f, 0f), 0.0012f, 6); Block(-0.0085f, 0.1f, -0.003f, 0.0085f, 0.118f, 0.003f, 0.0015f); }); })); });
        In(Turn(11f) * Move(-0.52f, top + 0.022f, 0.13f), () => { var plaster = Rgb(242, 240, 234, 0.6f); On(Mat.Paint, plaster); Turned(0f, 0f, 0f, 28, Soft(0.002f, V(0f, 0f), V(0.06f, 0f), V(0.06f, 0.014f), V(0.045f, 0.022f), V(0.034f, 0.05f), V(0.046f, 0.068f), V(0.06f, 0.078f), V(0.05f, 0.1f), V(0.036f, 0.12f), V(0f, 0.122f))); In(Move(0f, 0.17f, 0f), () => DuckHead(0.066f, plaster, plaster)); });
        Fine(() => { Put_(0.04f, top + 0.022f, 0.1f, 8f, () => Papers("music", 7, 31)); Put_(-0.2f, top + 0.022f, 0.14f, -15f, () => Papers("music", 4, 32)); Put_(0.3f, top + 0.022f, 0.02f, 40f, () => Mug("mug rock", Navy)); });
    }

    void PianoStool()
    {
        On(Mat.Wood, Walnut); Turned(0f, 0.12f, 0f, 22, Soft(0.003f, V(0f, 0f), V(0.026f, 0.004f), V(0.044f, 0.035f), V(0.036f, 0.08f), V(0.026f, 0.1f), V(0.026f, 0.13f), V(0.04f, 0.2f), V(0.034f, 0.27f), V(0.024f, 0.29f), V(0f, 0.29f)));
        for (int k = 0; k < 3; k++) { float a = k * MathF.Tau / 3f + 0.4f, c = MathF.Cos(a), s = MathF.Sin(a); var way = Smooth(5, V(0.02f * c, 0.19f, 0.02f * s), V(0.1f * c, 0.2f, 0.1f * s), V(0.17f * c, 0.12f, 0.17f * s), V(0.21f * c, 0.03f, 0.21f * s), V(0.245f * c, 0.016f, 0.245f * s)); m.Tube(way.Select(q => P(q)).ToArray(), 0.02f, Few(12), false, true, j => 1f - 0.28f * j / (way.Length - 1f)); }
        On(Mat.Steel, Plated); Ridged(V(0f, 0.4f, 0f), Y, 0.0115f, 0.075f, 12); On(Mat.Wood, Walnut); Disc(V(0f, 0.47f, 0f), Y, 0.168f, 0.024f, 0.005f, 32); On(Mat.Cloth, Rgb(146, 26, 38)); Turned(0f, 0.493f, 0f, 32, V(0.164f, 0f), V(0.17f, 0.012f), V(0.166f, 0.028f), V(0.14f, 0.042f), V(0.08f, 0.049f), V(0.006f, 0.046f), V(0f, 0.044f)); Fine(() => { On(Mat.Steel, Brass); for (int k = 0; k < 28; k++) { float a = k * MathF.Tau / 28f; m.Ball(P(0.168f * MathF.Cos(a), 0.5f, 0.168f * MathF.Sin(a)), 0.0042f, 6, 5); } Turned(0f, 0.536f, 0f, 10, V(0.009f, 0f), V(0.007f, 0.004f), V(0f, 0.0055f)); });
    }

    /// <summary>Painted stones on a board that faces the front at z, row on row, but not where there is a window.</summary>
    void Stones(float x0, float x1, float y0, float y1, float z, int seed, params Vector4[] but)
    {
        const float row = 0.19f; for (int j = 0; y0 + j * row < y1 - 0.03f; j++)
        {
            float a = y0 + j * row, b = MathF.Min(y1, a + row), x = x0 - 0.24f * R(seed, j); for (int k = 0; x < x1; k++)
            {
                float w = 0.27f + 0.16f * R(seed * 31 + j, k), l = MathF.Max(x0, x) + 0.008f, r = MathF.Min(x1, x + w) - 0.008f; x += w; foreach (var o in but) if (b > o.Y && a < o.W) { if (l < o.X && r > o.X) r = o.X - 0.008f; else if (r > o.Z && l < o.Z) l = o.Z + 0.008f; else if (l >= o.X && r <= o.Z) r = l; }
                if (r - l < 0.04f) continue; On(Mat.Paint, Vary(Rgb(166, 168, 176, 0.5f), seed * 7 + j * 13 + k, 3, 0.14f)); Panel((l + r) / 2f, (a + b) / 2f, r - l, b - a - 0.015f, 0.026f, z - 0.0014f, z, 0f, false);
            }
        }
    }

    /// <summary>The stones around an arch whose circle has its middle at (x, y): nine wedges, and one on the other down to its foot.</summary>
    void ArchStones(float x, float y, float r0, float r1, float foot, float z, int seed)
    {
        for (int k = 0; k < 9; k++) { float a = MathF.PI * k / 9f + 0.018f, b = MathF.PI * (k + 1) / 9f - 0.018f, mid = (a + b) / 2f; Vector2 Q(float r, float t) => V(x + r * MathF.Cos(t), y + r * MathF.Sin(t)); On(Mat.Paint, Vary(Rgb(188, 186, 180, 0.5f), seed + k, 3, 0.1f)); float r2 = k == 4 ? r1 + 0.03f : r1; Upright([Q(r0, b), Q(r0, mid), Q(r0, a), Q(r2, a), Q(r2, mid), Q(r2, b)], z - 0.0034f, z, 0f, false); }
        int rows = (int)MathF.Round((y - foot) / 0.17f); float high = (y - foot) / rows; foreach (int s in Two) for (int k = 0; k < rows; k++) { float wide = r1 - r0 + (k % 2 == 0 ? 0f : 0.03f); On(Mat.Paint, Vary(Rgb(188, 186, 180, 0.5f), seed + 20 + k * 2 + s, 3, 0.1f)); Panel(x + s * (r0 + wide / 2f), foot + high * (k + 0.5f), wide, high - 0.013f, 0.012f, z - 0.0034f, z, 0f, false); }
    }

    /// <summary>An arch: straight up to y1 - r, half a circle on top.</summary>
    static Vector2[] Arch(float x, float y0, float y1, float r, int n) => [V(x - r, y0), V(x + r, y0), .. Enumerable.Range(0, n + 1).Select(k => { float a = MathF.PI * k / n; return V(x + r * MathF.Cos(a), y1 - r + r * MathF.Sin(a)); })];

    /// <summary>A tower with a window and what hangs out of it, a wall with a gate: plywood, painted on the side that faces the audience.</summary>
    void Castle()
    {
        var joint = Rgb(118, 121, 130, 0.5f); int round = Rough ? 6 : 16;
        void Brace(float x, float high, float z) { On(Mat.Wood, Maple); Block(x - 0.022f, 0f, z + 0.001f, x + 0.022f, high, z + 0.024f, 0.002f); Block(x - 0.022f, 0f, z + 0.024f, x + 0.022f, 0.024f, z + 0.52f, 0.002f); Strip(V(x, 0.02f, z + 0.5f), V(x, high * 0.62f, z + 0.03f), 0.04f, 0.022f, 0.002f); }
        // The wall stands a little behind the tower
        const float back = 0.12f; Vector2[] wall = [V(0.35f, 0f), V(2.45f, 0f), V(2.45f, 1.72f), V(2.17f, 1.72f), V(2.17f, 1.5f), V(1.87f, 1.5f), V(1.87f, 1.72f), V(1.57f, 1.72f), V(1.57f, 1.5f), V(1.27f, 1.5f), V(1.27f, 1.72f), V(0.97f, 1.72f), V(0.97f, 1.5f), V(0.35f, 1.5f)];
        On(Mat.Wood, Ply); Upright(wall, back + 0.0006f, back + 0.012f); On(Mat.Paint, joint); Upright(wall, back, back + 0.0008f, 0f, false); Brace(0.9f, 1.4f, back + 0.011f); Brace(2.3f, 1.4f, back + 0.011f);
        Fine(() => { Stones(0.45f, 2.45f, 0f, 1.5f, back - 0.0002f, 5, new Vector4(1.08f, 0f, 2.02f, 1.27f)); foreach (float x in new[] { 1.12f, 1.72f, 2.31f }) Stones(x - 0.14f, x + 0.14f, 1.5f, 1.72f, back - 0.0002f, (int)(x * 10f)); });
        In(Move(0f, 0f, back - 0.002f), () =>
        {
            Fine(() => ArchStones(1.55f, 0.78f, 0.392f, 0.49f, 0f, 0f, 41));
            On(Mat.Paint, Rgb(84, 86, 96, 0.5f)); Upright(Arch(1.55f, 0f, 1.22f, 0.44f, round), -0.001f, 0f, 0f, false); On(Mat.Paint, Rgb(118, 74, 40, 0.6f)); Upright(Arch(1.55f, 0f, 1.16f, 0.38f, round), -0.002f, -0.001f, 0f, false);
            Fine(() => { On(Mat.Paint, Rgb(80, 48, 26, 0.6f)); for (int k = -3; k <= 3; k++) { float x = 0.095f * k, high = 0.78f + MathF.Sqrt(MathF.Max(0f, 0.38f * 0.38f - x * x)); Block(1.55f + x - 0.004f, 0f, -0.0026f, 1.55f + x + 0.004f, high - 0.01f, -0.002f, 0f, Side.Back); } On(Mat.Paint, Rgb(44, 46, 52, 0.8f)); foreach (float y in new[] { 0.24f, 0.72f }) { Block(1.18f, y - 0.03f, -0.0034f, 1.92f, y + 0.03f, -0.0024f, 0f, Side.Back); for (int k = 0; k < 8; k++) Turned(V(1.23f + k * 0.0915f, y, -0.0034f), -Z, 8, V(0.011f, 0f), V(0.007f, 0.004f), V(0f, 0.005f)); } Pipe(0.008f, 8, true, Enumerable.Range(0, 18).Select(k => V(1.8f + 0.055f * MathF.Cos(k * MathF.Tau / 18f), 0.5f + 0.055f * MathF.Sin(k * MathF.Tau / 18f), -0.011f)).ToArray()); });
        });
        // The tower
        Vector2[] tower = [V(-0.55f, 0f), V(0.55f, 0f), V(0.55f, 2.3f), V(0.68f, 2.46f), V(0.68f, 2.98f), V(0.41f, 2.98f), V(0.41f, 2.74f), V(0.135f, 2.74f), V(0.135f, 2.98f), V(-0.135f, 2.98f), V(-0.135f, 2.74f), V(-0.41f, 2.74f), V(-0.41f, 2.98f), V(-0.68f, 2.98f), V(-0.68f, 2.46f), V(-0.55f, 2.3f)];
        On(Mat.Wood, Ply); Upright(tower, 0.0006f, 0.012f); On(Mat.Paint, joint); Upright(tower, 0f, 0.0008f, 0f, false); foreach (int s in Two) Brace(s * 0.4f, 2.6f, 0.011f);
        Fine(() => { Stones(-0.55f, 0.55f, 0f, 2.28f, -0.0002f, 11, new Vector4(-0.24f, 1.4f, 0.24f, 2.08f)); Stones(-0.68f, 0.68f, 2.47f, 2.74f, -0.0002f, 12); foreach (float x in new[] { -0.545f, 0f, 0.545f }) Stones(x - 0.135f, x + 0.135f, 2.74f, 2.98f, -0.0002f, 13 + (int)(x * 10f)); });
        On(Mat.Paint, Rgb(92, 94, 104, 0.5f)); Upright(Arch(0f, 1.42f, 2.06f, 0.22f, round), -0.0024f, -0.0002f, 0f, false); On(Mat.Paint, Rgb(26, 34, 66, 0.7f)); Upright(Arch(0f, 1.46f, 2.01f, 0.17f, round), -0.0034f, -0.0022f, 0f, false); On(Mat.Paint, Rgb(120, 122, 132, 0.5f)); Block(-0.27f, 1.37f, -0.05f, 0.27f, 1.43f, 0f, 0.006f);
        Fine(() =>
        {
            ArchStones(0f, 1.84f, 0.178f, 0.25f, 1.43f, -0.001f, 71); On(Mat.Paint, Rgb(250, 214, 110, 0.7f)); foreach (var (x, y, r) in new[] { (-0.07f, 1.88f, 0.012f), (0.09f, 1.78f, 0.009f), (0.03f, 1.94f, 0.007f), (-0.11f, 1.7f, 0.008f) }) Turned(V(x, y, -0.0036f), -Z, 5, V(r, 0f), V(0f, 0.0006f));
            // Ivy on its left side
            for (int k = 0; k < 74; k++) { float t = k / 74f, x = -0.5f + 0.13f * MathF.Sin(t * 9f) * (1f - t * 0.6f) + 0.07f * (R(k, 81) - 0.5f), y = 0.05f + 1.75f * t + 0.05f * R(k, 82), r = 0.03f + 0.02f * R(k, 83); On(Mat.Paint, Vary(Rgb(70, 124, 58, 0.5f), k, 84, 0.2f)); In(Roll(360f * R(k, 85)) * Move(x, y, -0.003f - 0.0004f * (k % 4)), () => Upright([V(0f, -r), V(r * 0.8f, -r * 0.2f), V(r * 0.45f, r * 0.2f), V(0f, r), V(-r * 0.45f, r * 0.2f), V(-r * 0.8f, -r * 0.2f)], -0.0004f, 0f, 0f, false)); }
        });
        // Somebody's hair, down to the floor. Rope, dyed: three strands over each other, a ribbon
        On(Mat.Cloth, Rgb(232, 186, 84)); for (int strand = 0; strand < 3; strand++) { int n = Rough ? 26 : 120; float q = strand * MathF.Tau / 3f; m.Tube(Enumerable.Range(0, n + 1).Select(k => { float t = k / (float)n, a = t * 46f + q; var o = t < 0.05f ? V(0.02f, 1.4f + 0.05f * (1f - t / 0.05f), 0.02f - 0.09f * t / 0.05f) : t < 0.9f ? V(0.02f + 0.05f * t, 1.4f - 1.34f * (t - 0.05f) / 0.85f, -0.075f - 0.05f * t) : V(0.065f + 1.9f * (t - 0.9f), 0.035f, -0.12f - 0.5f * (t - 0.9f)); return P(o + V(0.026f * MathF.Sin(a), 0f, 0.013f * MathF.Sin(2f * a))); }).ToArray(), 0.0165f, Few(8), false, true); }
        On(Mat.Cloth, Crimson); Turned(V(0.235f, 0.035f, -0.165f), X, 14, V(0.02f, 0f), V(0.036f, 0.004f), V(0.036f, 0.024f), V(0.02f, 0.028f)); foreach (int s in Two) Loft(Rounded(1f, 1f, 0.45f, 3), 6, t => (V(0.25f + 0.01f * t, 0.05f + 0.045f * MathF.Sin(t * 2.6f), -0.165f + s * (0.01f + 0.075f * t)), X * (0.012f + 0.03f * MathF.Sin(t * 3f)), Y * 0.014f));
        // A pennant on a broomstick
        On(Mat.Wood, Maple); Bar(V(0f, 2.55f, 0.026f), V(0f, 3.62f, 0.026f), 0.012f, 10); On(Mat.Cloth, Rgb(196, 40, 52)); m.BothSides(() => m.Sheet(Few(16), Few(6), (u, v) => P(0.012f + 0.52f * u, 3.42f + (v - 0.5f) * 0.3f * (1f - 0.94f * u) - 0.05f * u * u, 0.026f + 0.03f * MathF.Sin(u * 7f) * u), new Vector2(1.4f, 0.8f)));
    }

    /// <summary>A plywood tree. tiers: how many of its four somebody has painted so far.</summary>
    void Pine_(float high, float wide, int tiers)
    {
        float trunk = 0.13f * high, step = (high - trunk) / 4.3f; Vector2[] Tier(int k, float less) { float y0 = trunk + step * k * 0.93f, y1 = MathF.Min(high, y0 + step * 1.55f), w = wide / 2f * (1f - 0.21f * k) - less, top = k == 3 ? 0f : w * 0.3f; List<Vector2> line = [V(-w, y0 + less)]; int teeth = 5 - k / 2; for (int i = 1; i < teeth * 2; i++) { float x = -w + 2f * w * i / (teeth * 2f); line.Add(V(x, y0 + less + (i % 2 == 1 ? 0.07f : -0.02f))); } line.Add(V(w, y0 + less)); if (k == 3) line.Add(V(0f, y1 - less)); else { line.Add(V(top, y1)); line.Add(V(-top, y1)); } return line.ToArray(); }
        On(Mat.Wood, Ply); Block(-0.045f * high / 2f, 0f, 0.0004f, 0.045f * high / 2f, trunk + 0.1f, 0.012f); for (int k = 0; k < 4; k++) Upright(Tier(k, 0f), 0.0004f + 0.0002f * k, 0.012f); On(Mat.Paint, Rgb(104, 70, 44, 0.5f)); Block(-0.045f * high / 2f, 0f, -0.0006f, 0.045f * high / 2f, trunk + 0.1f, 0.0004f, 0f, Side.Back);
        for (int k = 0; k < tiers; k++) { On(Mat.Paint, Rgb(38 + 10 * k, 98 + 12 * k, 58 + 6 * k, 0.6f)); Upright(Tier(k, 0.008f), -0.001f - 0.0008f * k, 0.0002f, 0f, false); }
        Fine(() =>
        {
            for (int k = 0; k < tiers; k++) for (int i = 0; i < 9; i++) { float y = trunk + step * k * 0.93f + step * (0.25f + 0.8f * R(k * 9 + i, 91)), w = wide / 2f * (1f - 0.21f * k) * (0.72f - 0.5f * (y - trunk - step * k * 0.93f) / step), x = w * (2f * R(k * 9 + i, 92) - 1f) * 0.86f; On(Mat.Paint, i % 3 == 0 ? Rgb(214, 228, 232, 0.6f) : Rgb(92, 158, 92, 0.6f)); float z = -0.0013f - 0.0008f * k; Pipe(0.0045f, 4, false, Enumerable.Range(0, 5).Select(q => { float t = q / 4f - 0.5f; return V(x + 0.13f * t, y + 0.03f * t * t * 4f, z); }).ToArray()); }
            // Where the brush stopped, and the pencil line for the rest
            if (tiers < 4) { float y = trunk + step * tiers * 0.93f + step * 0.62f; On(Mat.Paint, Rgb(58, 122, 70, 0.6f)); for (int i = 0; i < 9; i++) { float x = -0.2f + 0.05f * i, l = 0.12f + 0.16f * R(i, 93); int n = i; In(Roll(26f * (R(i, 94) - 0.5f)) * Move(x * (wide / 1.05f), y - 0.1f, 0f), () => Panel(0f, l / 2f, 0.062f, l, 0.026f, -0.0026f - 0.0002f * n, 0.0002f, 0f, false)); } }
        });
        On(Mat.Wood, Maple); foreach (int s in Two) { Block(s * 0.13f - 0.02f, 0f, 0.012f, s * 0.13f + 0.02f, high * 0.5f, 0.034f, 0.002f); Block(s * 0.13f - 0.02f, 0f, 0.034f, s * 0.13f + 0.02f, 0.022f, 0.42f, 0.002f); Strip(V(s * 0.13f, 0.02f, 0.4f), V(s * 0.13f, high * 0.34f, 0.04f), 0.036f, 0.02f, 0.002f); }
    }

    /// <summary>The costume trunk, open: wood with iron corners, half of a wardrobe hanging out of it.</summary>
    void Trunk()
    {
        const float w = 0.5f, d = 0.29f, h = 0.44f, t = 0.016f; var wood = Rgb(120, 78, 46, 0.9f); On(Mat.Wood, wood); Block(-w, 0.02f, -d, w, h, -d + t, 0.002f); Block(-w, 0.02f, d - t, w, h, d, 0.002f); foreach (int s in Two) Block(s * w, 0.02f, -d + t, s * (w - t), h, d - t, 0.002f); Block(-w + t, 0.02f, -d + t, w - t, 0.036f, d - t); On(Mat.Wood, Dim(wood, 0.7f)); foreach (int s in Two) Block(s * 0.4f - 0.03f, 0f, -d + 0.012f, s * 0.4f + 0.03f, 0.02f, d - 0.012f, 0.002f);
        void Bands(float y0, float y1, float z0, float z1) { On(Mat.Paint, Rgb(52, 50, 50, 1.1f)); foreach (float x in new[] { -0.32f, 0.32f }) { Block(x - 0.018f, y0, z0 - 0.003f, x + 0.018f, y1, z0 + 0.001f, 0.001f); } foreach (int s in Two) { Block(s * (w + 0.003f), y0, z0 - 0.003f, s * (w - 0.04f), y1, z0 + 0.001f, 0.001f); Block(s * (w + 0.003f), y0, z0 - 0.003f, s * (w - 0.001f), y1, z0 + 0.04f, 0.001f); Block(s * (w + 0.003f), y0, z1 - 0.04f, s * (w - 0.001f), y1, z1 + 0.003f, 0.001f); } }
        Bands(0.018f, h, -d, d); Fine(() => { On(Mat.Steel, Brass); foreach (float x in new[] { -0.32f, 0.32f }) for (int k = 0; k < 5; k++) Screw(x, 0.05f + k * 0.085f, -d - 0.003f, -Z, 0.006f, 8); foreach (int s in Two) for (int k = 0; k < 5; k++) Screw(s * (w - 0.018f), 0.05f + k * 0.085f, -d - 0.003f, -Z, 0.006f, 8); Panel(0f, h - 0.055f, 0.075f, 0.085f, 0.01f, -d - 0.006f, -d, 0.002f); On(Mat.Paint, Coal); Block(-0.004f, h - 0.07f, -d - 0.0066f, 0.004f, h - 0.05f, -d - 0.006f, 0f, Side.Back); });
        // A handle of rope at each end
        On(Mat.Cloth, Rgb(196, 170, 122)); foreach (int s in Two) Cable(0.009f, 8, V(s * w, 0.3f, -0.09f), V(s * (w + 0.03f), 0.29f, -0.09f), V(s * (w + 0.045f), 0.22f, -0.05f), V(s * (w + 0.045f), 0.21f, 0.05f), V(s * (w + 0.03f), 0.29f, 0.09f), V(s * w, 0.3f, 0.09f));
        // The lid leans back on two chains
        In(Tip(17f) * Move(0f, h, d), () => { On(Mat.Wood, wood); Block(-w, 0f, 0.1f - t, w, 2f * d, 0.1f, 0.002f); Block(-w, 0f, 0f, w, t, 0.1f - t, 0.002f); Block(-w, 2f * d - t, 0f, w, 2f * d, 0.1f - t, 0.002f); foreach (int s in Two) Block(s * w, t, 0f, s * (w - t), 2f * d - t, 0.1f - t, 0.002f); On(Mat.Cloth, Rgb(150, 60, 62)); Board(-w + t, t, w - t, 2f * d - t, 0.1f - t - 0.001f); Fine(() => { On(Mat.Paint, Rgb(206, 170, 104)); foreach (int s in Two) Strip(V(s * 0.44f, 0.04f, 0.08f), V(-s * 0.44f, 2f * d - 0.04f, 0.08f), 0.02f, 0.002f); Front("s knees", 0.2f, 0.43f, 0.0795f, 0.2f); On(Mat.Paint, Rgb(52, 50, 50, 1.1f)); foreach (float x in new[] { -0.32f, 0.32f }) Block(x - 0.018f, 2f * d - t, -0.002f, x + 0.018f, 2f * d + 0.003f, 0.102f, 0.001f); }); });
        Fine(() => { On(Mat.Steel, Plated); foreach (int s in Two) for (int k = 0; k < 9; k++) { var a = V(s * 0.47f, h - 0.02f, d - 0.19f); var b = V(s * 0.47f, h + 0.27f, d + 0.1f); var at = Vector3.Lerp(a, b, (k + 0.5f) / 9f) - V(0f, 0.05f * MathF.Sin((k + 0.5f) / 9f * MathF.PI), 0f); Link(at, V(0f, 0.7f, 0.7f), k % 2 == 0); } });
        // What is in it
        On(Mat.Cloth, Rgb(46, 62, 138)); Heap(-0.26f, 0.36f, 0f, 0.21f, 0.14f, 0.23f, 1); On(Mat.Cloth, Rgb(176, 36, 48)); Heap(0.11f, 0.37f, 0.03f, 0.23f, 0.14f, 0.22f, 2); On(Mat.Cloth, Rgb(232, 190, 70)); Heap(0.345f, 0.37f, -0.06f, 0.13f, 0.12f, 0.17f, 3); On(Mat.Cloth, Rgb(238, 236, 228)); Heap(-0.08f, 0.4f, 0.13f, 0.17f, 0.11f, 0.12f, 4); On(Mat.Cloth, Rgb(110, 60, 130)); Heap(0.32f, 0.38f, 0.16f, 0.14f, 0.12f, 0.1f, 5);
        On(Mat.Cloth, Rgb(52, 118, 84)); m.BothSides(() => m.Sheet(Few(26), Few(18), (u, v) => { float x = 0.02f + 0.34f * (u - 0.5f) * (1f + 0.25f * v), f = 0.012f * MathF.Sin(u * 21f + v * 2f), s = v * 0.62f; return s < 0.16f ? P(x, h + 0.055f - 0.25f * s + f * 0.6f, -d + 0.13f - s) : P(x + 0.02f * (s - 0.16f), h + 0.012f - (s - 0.16f), -d - 0.034f - f - 0.02f * MathF.Sin((s - 0.16f) * 6f)); }, new Vector2(1f, 1.8f)));
        In(Tip(-14f) * Turn(24f) * Move(-0.25f, 0.488f, -0.04f), Crown); In(Tip(91.1f) * Turn(63f) * Move(0.62f, 0.022f, -0.5f), WoodenSword);
    }

    /// <summary>Clothes in a heap: a lump with folds that run every way.</summary>
    void Heap(float x, float y, float z, float hx, float hy, float hz, int seed) => m.Sheet(Few(40), Few(20), (u, v) => { float a = u * MathF.Tau, b = v * MathF.PI, s = MathF.Sin(b) + 1e-4f, f = 1f + s * (0.075f * MathF.Sin(a * 3f + b * 4f + seed) + 0.06f * MathF.Sin(a * 7f - b * 6f + seed * 2.3f) + 0.035f * MathF.Sin(a * 12f + b * 9f + seed * 1.7f)); return P(x + MathF.Cos(a) * s * hx * f, y - MathF.Cos(b) * hy * f, z + MathF.Sin(a) * s * hz * f); }, new(hx * 4f, hy * 3f));

    /// <summary>Cardboard, gold paint, glass stones.</summary>
    void Crown()
    {
        const float r = 0.092f; On(Mat.Paint, Rgb(232, 180, 58, 1.5f)); int n = Few(40); m.BothSides(() => m.Sheet(n, 1, (u, v) => { float a = u * MathF.Tau; return P(r * MathF.Cos(a) * (1f + 0.08f * v), 0.045f * v, r * MathF.Sin(a) * (1f + 0.08f * v)); }, new Vector2(2f, 0.2f)));
        for (int k = 0; k < 8; k++) { float a = k * MathF.Tau / 8f, b = MathF.Tau / 16f; Vector3 Q(float q, float y) => V(r * (1.08f + 1.4f * (y - 0.045f)) * MathF.Cos(q), y, r * (1.08f + 1.4f * (y - 0.045f)) * MathF.Sin(q)); Vector3 p0 = Q(a - b, 0.045f), p1 = Q(a + b, 0.045f), p2 = Q(a, 0.11f), o = V(MathF.Cos(a), 0f, MathF.Sin(a)); On(Mat.Paint, Rgb(232, 180, 58, 1.5f)); foreach (int s in Two) m.Three(new(P(p0), D(o * s), default), new(P(p1), D(o * s), default), new(P(p2), D(o * s), default), D(o * s)); Fine(() => { m.Ball(P(p2 + V(0f, 0.004f, 0f)), 0.0085f, 10, 7); On(Mat.Paint, k % 2 == 0 ? Rgb(190, 24, 40, 1.8f) : Rgb(34, 84, 190, 1.8f)); m.Ball(P(o * (r * 1.03f) + V(0f, 0.022f, 0f)), 0.0095f, 8, 6); }); }
        On(Mat.Cloth, Rgb(240, 238, 232)); Pipe(0.012f, 9, true, Enumerable.Range(0, 30).Select(k => { float a = k * MathF.Tau / 30f; return V(r * 1.01f * MathF.Cos(a), 0.004f, r * 1.01f * MathF.Sin(a)); }).ToArray());
    }

    void WoodenSword() { On(Mat.Paint, Rgb(196, 200, 204, 1.2f)); Upright([V(-0.024f, 0.16f), V(0.024f, 0.16f), V(0.02f, 0.78f), V(0f, 0.86f), V(-0.02f, 0.78f)], -0.006f, 0.006f, 0.003f); On(Mat.Wood, Maple); Panel(0f, 0.145f, 0.2f, 0.034f, 0.014f, -0.011f, 0.011f, 0.004f); Bar(V(0f, 0.02f, 0f), V(0f, 0.13f, 0f), 0.0125f, 12); m.Ball(P(0f, 0.012f, 0f), 0.022f, 14, 9); Fine(() => { On(Mat.Cloth, Crimson); for (int k = 0; k < 9; k++) Turned(0f, 0.026f + 0.0112f * k, 0f, 12, V(0.0128f, 0f), V(0.0148f, 0.0035f), V(0.0148f, 0.0075f), V(0.0128f, 0.011f)); }); }

    // ---- red, right: things that are heavy on purpose ----

    void LiftingCorner()
    {
        In(Stand(V(31.2f, Foot_, -50.45f), -Z), () => Laid("lifting floor", 4.6f, 3.6f, 0.012f, Mat.Rubber, (1f, Rgb(58, 60, 66, 0.7f))));
        Up("bench press", 30.4f, -50.6f, -Z, 0f, 0.6f, () => In(Move(0f, 0.012f, 0f), BenchPress)); Up("dumbbells", 33.2f, -50.7f, X, 0f, 0.4f, () => In(Move(0f, 0.012f, 0f), Dumbbells)); Up("bike", 31.6f, -47.6f, Z, 64f, 0.6f, () => Bike(Rgb(226, 170, 24, 1.2f))); Up("punch bag", 32.5f, -51.85f, -Z, 0f, 0.9f, () => { In(Move(0f, 0.012f, 0f), PunchBag); });
        Up("lifting wall", HX, -49.0f, X, 0f, 1.6f, () => { In(Move(0f, 1.5f, 0f), () => Poster("five")); In(Move(0.82f, 1.62f, 0f), () => Photo("photo 2008", 0.6f, 22)); });
    }

    /// <summary>A disc of iron, its face to -z.</summary>
    void Weight(float r, float thick, Vector4 color, string print)
    {
        On(Mat.Paint, color); Turned(V(0f, 0f, thick), -Z, 40, V(0.026f, 0f), V(r - 0.005f, 0f), V(r - 0.005f, 0f), V(r, 0.006f), V(r, 0.006f), V(r, thick - 0.006f), V(r, thick - 0.006f), V(r - 0.005f, thick), V(r - 0.005f, thick), V(r * 0.84f, thick), V(r * 0.84f, thick), V(r * 0.8f, thick - 0.0085f), V(r * 0.78f, thick - 0.0085f)); Coin(print, V(0f, 0f, 0.0076f), X, Y, r * 0.795f, null, 36); On(Mat.Steel, Plated); Turned(V(0f, 0f, 0.012f), -Z, 24, V(0.052f, 0f), V(0.05f, 0.0125f), V(0.03f, 0.0125f), V(0.026f, 0.004f));
    }

    void BenchPress()
    {
        var frame = Rgb(210, 160, 26, 1.1f); On(Mat.Paint, frame); Strip(V(0f, 0.34f, -0.62f), V(0f, 0.34f, 0.5f), 0.06f, 0.06f, 0.005f); Strip(V(0f, 0.34f, -0.56f), V(0f, 0.03f, -0.62f), 0.06f, 0.05f, 0.005f); Strip(V(-0.24f, 0.028f, -0.62f), V(0.24f, 0.028f, -0.62f), 0.05f, 0.05f, 0.005f); Strip(V(-0.6f, 0.028f, 0.5f), V(0.6f, 0.028f, 0.5f), 0.05f, 0.05f, 0.005f); Strip(V(-0.53f, 0.34f, 0.5f), V(0.53f, 0.34f, 0.5f), 0.05f, 0.05f, 0.005f);
        foreach (int s in Two) { Strip(V(s * 0.5f, 0.03f, 0.5f), V(s * 0.5f, 1.12f, 0.5f), 0.06f, 0.05f, 0.005f); Strip(V(s * 0.5f, 0.03f, 0.1f), V(s * 0.5f, 0.03f, 0.9f), 0.05f, 0.05f, 0.005f); foreach (var (y0, z) in new[] { (0.86f, 0f), (1.0f, 0f) }) { On(Mat.Steel, Plated); Block(s * 0.5f - 0.02f, y0, 0.38f, s * 0.5f + 0.02f, y0 + 0.012f, 0.475f, 0.002f); Block(s * 0.5f - 0.02f, y0, 0.375f, s * 0.5f + 0.02f, y0 + 0.055f, 0.387f, 0.003f); On(Mat.Paint, frame); } Fine(() => { On(Mat.Paint, Coal); for (int k = 0; k < 9; k++) Turned(V(s * 0.5f, 0.42f + 0.05f * k, 0.4745f), -Z, 10, V(0.0075f, 0f), V(0f, 0.0004f)); On(Mat.Rubber, Coal); foreach (float z in new[] { 0.095f, 0.905f }) Block(s * 0.5f - 0.027f, 0.001f, z - 0.02f, s * 0.5f + 0.027f, 0.057f, z + 0.02f, 0.003f); foreach (float x in new[] { 0.24f }) Block(s * x - 0.02f, 0.001f, -0.647f, s * x + 0.02f, 0.057f, -0.593f, 0.003f); On(Mat.Paint, frame); }); }
        // The bench has been sat on for years
        On(Mat.Paint, Rgb(34, 36, 42, 0.95f)); Plate(0f, -0.1f, 0.29f, 1.22f, 0.05f, 0.372f, 0.45f, 0.02f); Fine(() => { On(Mat.Paint, Rgb(90, 94, 102, 0.7f)); Pipe(0.0022f, 5, true, Rounded(0.255f, 1.185f, 0.036f, 4).Select(q => V(q.X, 0.4502f, q.Y - 0.1f)).ToArray()); On(Mat.Cloth, Rgb(150, 152, 156)); In(Turn(28f) * Move(0.05f, 0.4512f, -0.5f), () => { Block(-0.045f, 0f, -0.004f, 0.045f, 0.0012f, 0.02f); Block(-0.045f, 0f, 0.026f, 0.045f, 0.0012f, 0.05f); }); });
        // The bar, with more on it than anybody here can lift
        const float y = 1.028f, z0 = 0.43f; On(Mat.Steel, Chrome); Bar(V(-0.66f, y, z0), V(0.66f, y, z0), 0.0142f, 16); On(Mat.Steel, Rgb(120, 124, 130, 0.6f)); foreach (int s in Two) Bar(V(s * 0.2f, y, z0), V(s * 0.42f, y, z0), 0.0146f, 16, false);
        foreach (int s in Two) In(Turn(s * -90f) * Move(s * 0.66f, y, z0), () =>
        {
            // From here on -z points outwards
            On(Mat.Steel, Chrome); Turned(V(0f, 0f, 0f), -Z, 22, Soft(0.002f, V(0.0142f, 0f), V(0.039f, 0f), V(0.039f, 0.018f), V(0.0252f, 0.02f), V(0.0252f, 0.4f), V(0.022f, 0.404f), V(0f, 0.404f))); In(Roll(s * 23f) * Move(0f, 0f, -0.062f), () => Weight(0.225f, 0.042f, Rgb(170, 30, 36, 0.9f), "kg 25")); In(Roll(s * -57f) * Move(0f, 0f, -0.098f), () => Weight(0.225f, 0.034f, Rgb(30, 68, 150, 0.9f), "kg 20")); In(Roll(s * 100f) * Move(0f, 0f, -0.122f), () => Weight(0.15f, 0.022f, Rgb(44, 120, 66, 0.9f), "kg 10"));
            On(Mat.Steel, Plated); Fine(() => { for (int k = 0; k < 4; k++) Pipe(0.0024f, 6, true, Enumerable.Range(0, 20).Select(q => V(0.0272f * MathF.Cos(q * MathF.Tau / 20f), 0.0272f * MathF.Sin(q * MathF.Tau / 20f), -0.128f - 0.005f * k)).ToArray()); foreach (int e in Two) Cable(0.0024f, 6, V(e * 0.012f, 0.0245f, -0.13f), V(e * 0.02f, 0.05f, -0.132f), V(e * 0.026f, 0.078f, -0.136f)); On(Mat.Rubber, Rgb(190, 34, 36)); foreach (int e in Two) Bar(V(e * 0.02f, 0.052f, -0.132f), V(e * 0.0265f, 0.081f, -0.1365f), 0.0042f, 8); });
        });
        // One more leans on the frame, chalk in a bowl
        In(Tip(16f) * Turn(90f) * Move(-0.6238f, 0.2257f, 0.5f), () => Weight(0.225f, 0.034f, Rgb(30, 68, 150, 0.9f), "kg 20")); Fine(() => { In(Move(0.34f, 0f, -0.2f), () => SportsBottle(Rgb(200, 40, 40), "s club")); });
    }

    /// <summary>Six-sided heads and a chromed grip. Lies along z, on y = 0.</summary>
    void Dumbbell(float r, float half)
    {
        Vector2[] six = Enumerable.Range(0, 6).Select(k => V(r * MathF.Cos((k + 0.5f) * MathF.Tau / 6f), r * 0.866f + r * MathF.Sin((k + 0.5f) * MathF.Tau / 6f) + r * 0.134f)).ToArray(); float mid = r; On(Mat.Rubber, Rgb(46, 48, 54, 0.8f)); foreach (int s in Two) { float a = s * half, b = s * (half + r * 1.15f); Upright(six, MathF.Min(a, b), MathF.Max(a, b), r * 0.16f); } On(Mat.Steel, Chrome); Turned(V(0f, mid, -half), Z, 14, V(0.0125f, 0f), V(0.0125f, half * 0.25f), V(0.0158f, half), V(0.0125f, half * 1.75f), V(0.0125f, half * 2f)); Fine(() => { foreach (int s in Two) Turned(V(0f, mid, s * (half + r * 1.15f)), Z * s, 18, V(r * 0.52f, 0f), V(r * 0.5f, 0.0012f), V(0f, 0.0012f)); });
    }

    void Dumbbells()
    {
        const float w = 0.62f; On(Mat.Paint, Rgb(40, 42, 48, 1.1f)); foreach (int s in Two) { Strip(V(s * w, 0.02f, -0.3f), V(s * w, 0.02f, 0.26f), 0.05f, 0.04f, 0.004f); Strip(V(s * w, 0.03f, 0.2f), V(s * w, 0.86f, 0.1f), 0.05f, 0.05f, 0.004f); Strip(V(s * w, 0.03f, -0.22f), V(s * w, 0.52f, 0.12f), 0.04f, 0.04f, 0.004f); On(Mat.Rubber, Coal); foreach (float z in new[] { -0.29f, 0.25f }) Turned(s * w, 0f, z, 12, V(0f, 0f), V(0.024f, 0f), V(0.022f, 0.006f)); On(Mat.Paint, Rgb(40, 42, 48, 1.1f)); }
        // Two shelves that slope to the front, each of two angle irons. The heavy ones lie below
        foreach (var (y, z, r, half, count) in new[] { (0.34f, -0.04f, 0.066f, 0.066f, 5), (0.76f, 0.06f, 0.047f, 0.062f, 6) }) In(Tip(-14f) * Move(0f, y, z), () =>
        {
            On(Mat.Paint, Rgb(40, 42, 48, 1.1f)); foreach (int s in Two) { Block(-w, -0.006f, s * 0.115f - 0.037f, w, 0f, s * 0.115f + 0.037f, 0.001f); Block(-w, -0.03f, s * 0.153f - 0.003f, w, s < 0 ? 0.018f : 0f, s * 0.153f + 0.003f, 0.001f); Block(s * w - 0.004f, -0.03f, -0.156f, s * w + 0.004f, 0f, y < 0.5f ? 0.2f : 0.156f, 0.001f); }
            for (int k = 0; k < count; k++) { if (count == 6 && k == 3) continue; float x = (k - (count - 1) / 2f) * (2f * w - 0.12f) / count, size = r * (0.8f + 0.07f * k); int n = k; In(Turn(4f * (R(k, 95 + count) - 0.5f)) * Move(x, 0f, 0f), () => Dumbbell(size, half)); }
        });
        // Bells with a handle stand beside it, the odd one of the upper shelf lies in front
        foreach (var (x, z, k, color) in new[] { (-0.92f, 0.08f, 1f, Rgb(30, 68, 150, 0.9f)), (-0.94f, -0.2f, 0.86f, Rgb(190, 40, 44, 0.9f)), (-0.72f, -0.36f, 0.74f, Rgb(226, 170, 24, 0.9f)) }) In(Turn(x * 40f) * Move(x, 0f, z), () => { On(Mat.Paint, color); Turned(0f, 0f, 0f, 28, V(0f, 0f), V(0.058f * k, 0f), V(0.07f * k, 0.008f * k), V(0.096f * k, 0.06f * k), V(0.1f * k, 0.095f * k), V(0.092f * k, 0.135f * k), V(0.066f * k, 0.168f * k), V(0.03f * k, 0.182f * k), V(0f, 0.184f * k)); Pipe(0.0155f * k, 12, false, Smooth(5, V(-0.05f * k, 0.15f * k, 0f), V(-0.068f * k, 0.2f * k, 0f), V(-0.05f * k, 0.252f * k, 0f), V(0f, 0.264f * k, 0f), V(0.05f * k, 0.252f * k, 0f), V(0.068f * k, 0.2f * k, 0f), V(0.05f * k, 0.15f * k, 0f))); }); In(Turn(63f) * Move(0.3f, 0f, -0.5f), () => Dumbbell(0.048f, 0.062f));
    }

    /// <summary>A bicycle that never arrives. Its front is at +x.</summary>
    void Bike(Vector4 color)
    {
        On(Mat.Paint, Rgb(40, 42, 48, 1.1f)); foreach (var (x, half) in new[] { (-0.5f, 0.25f), (0.54f, 0.28f) }) { Bar(V(x, 0.05f, -half), V(x, 0.05f, half), 0.028f, 16); On(Mat.Rubber, Coal); foreach (int s in Two) { Turned(V(x, 0.05f, s * half), Z * s, 16, Soft(0.004f, V(0.0305f, -0.03f), V(0.0305f, 0.012f), V(0f, 0.014f))); Turned(x, 0f, s * (half - 0.04f), 12, V(0f, 0f), V(0.022f, 0f), V(0.02f, 0.01f), V(0.008f, 0.012f), V(0.008f, 0.03f)); } On(Mat.Paint, Rgb(40, 42, 48, 1.1f)); }
        Pipe(0.03f, 14, false, Smooth(4, V(-0.5f, 0.055f, 0f), V(-0.2f, 0.11f, 0f), V(0.16f, 0.11f, 0f), V(0.54f, 0.055f, 0f)));
        On(Mat.Paint, color); Bar(V(-0.05f, 0.12f, 0f), V(-0.23f, 0.66f, 0f), 0.032f, 16); Pipe(0.03f, 14, false, Smooth(4, V(-0.17f, 0.46f, 0f), V(0.1f, 0.5f, 0f), V(0.3f, 0.6f, 0f), V(0.4f, 0.66f, 0f))); Bar(V(0.405f, 0.56f, 0f), V(0.37f, 0.76f, 0f), 0.034f, 16); foreach (int s in Two) Pipe(0.014f, 10, false, V(0.4f, 0.6f, s * 0.03f), V(0.42f, 0.55f, s * 0.062f), V(0.47f, 0.3f, s * 0.062f), V(0.535f, 0.07f, s * 0.062f));
        // The wheel with its mass at the rim, a felt brake on top of it
        On(Mat.Steel, Chrome); Turned(V(0.47f, 0.3f, -0.02f), Z, 56, Soft(0.003f, V(0.18f, 0.006f), V(0.186f, 0f), V(0.236f, 0f), V(0.236f, 0.04f), V(0.186f, 0.04f), V(0.18f, 0.034f))); On(Mat.Paint, Rgb(54, 56, 62, 1f)); foreach (int s in Two) Turned(V(0.47f, 0.3f, 0f), Z * s, 48, V(0.182f, 0.012f), V(0.05f, 0.012f), V(0.045f, 0.03f), V(0.02f, 0.034f), V(0f, 0.034f)); On(Mat.Steel, Plated); Bar(V(0.47f, 0.3f, -0.075f), V(0.47f, 0.3f, 0.075f), 0.0085f, 12); On(Mat.Rubber, Coal); Block(0.4f, 0.535f, -0.022f, 0.5f, 0.555f, 0.022f, 0.004f); On(Mat.Paint, Crimson); Turned(V(0.31f, 0.63f, 0f), V(-0.35f, 1f, 0f), 18, V(0f, 0f), V(0.009f, 0f), V(0.009f, 0.05f), V(0.021f, 0.056f), V(0.023f, 0.07f), V(0.019f, 0.082f), V(0f, 0.084f));
        // The chain runs in a case
        On(Mat.Paint, Rgb(30, 32, 38, 1.2f)); In(Move(0.235f, 0.3f, 0f), () => { Panel(0f, 0f, 0.66f, 0.19f, 0.0945f, -0.082f, -0.05f, 0.008f); Front("s club", -0.02f, 0f, -0.0826f, 0.16f); });
        foreach (int s in Two) In(Roll(s < 0 ? 34f : 214f) * Move(0f, 0.3f, s * 0.1f), () => { On(Mat.Steel, Plated); Strip(V(0f, 0f, 0f), V(0.17f, 0f, s * 0.012f), 0.012f, 0.026f, 0.003f); Turned(V(0f, 0f, -0.012f), Z, 16, V(0f, 0f), V(0.019f, 0f), V(0.019f, 0.024f), V(0f, 0.024f)); In(Roll(s < 0 ? -34f : -214f) * Move(0.17f, 0f, s * 0.064f), () => { On(Mat.Steel, Plated); Bar(V(0f, 0f, -s * 0.055f), V(0f, 0f, 0f), 0.006f, 8); On(Mat.Paint, Coal); Block(-0.048f, -0.011f, -0.042f, 0.048f, 0.011f, 0.042f, 0.004f); Fine(() => { On(Mat.Cloth, Rgb(60, 62, 70)); Band(Z, 0.032f, 0.0022f, false, Smooth(4, V(-0.03f, 0.011f, 0f), V(-0.034f, 0.05f, 0f), V(0.01f, 0.075f, 0f), V(0.056f, 0.05f, 0f), V(0.05f, 0.011f, 0f))); }); }); }); On(Mat.Steel, Plated); Bar(V(0f, 0.3f, -0.11f), V(0f, 0.3f, 0.11f), 0.0095f, 12); On(Mat.Paint, color); Bar(V(0f, 0.3f, -0.05f), V(0f, 0.3f, 0.05f), 0.028f, 16);
        // Saddle, bars, and what it counts
        On(Mat.Steel, Chrome); Bar(V(-0.225f, 0.64f, 0f), V(-0.297f, 0.86f, 0f), 0.0185f, 16); On(Mat.Paint, Coal); Turned(V(-0.23f, 0.655f, 0f), V(-0.32f, 1f, 0f), 18, V(0.034f, -0.03f), V(0.036f, 0.01f), V(0.02f, 0.014f)); Turned(V(-0.2f, 0.64f, -0.03f), -Z, 14, V(0.007f, 0f), V(0.007f, 0.03f), V(0.018f, 0.032f), V(0.018f, 0.046f), V(0f, 0.048f)); On(Mat.Cloth, Rgb(30, 32, 38)); Loft(Rounded(1f, 1f, 0.42f, 5), 18, t => { float wide = t < 0.12f ? 0.1f + 0.5f * t : 0.17f - 0.13f * MathF.Pow((t - 0.12f) / 0.88f, 0.7f), thick = 0.058f - 0.02f * t; if (t > 0.9f) { float e = MathF.Sqrt(MathF.Max(0.02f, 1f - MathF.Pow((t - 0.9f) / 0.1f, 2f))); wide *= e; thick *= e; } if (t < 0.08f) { float e = MathF.Sqrt(MathF.Max(0.05f, 1f - MathF.Pow(1f - t / 0.08f, 2f))); wide *= e; thick *= e; } return (V(-0.43f + 0.28f * t, 0.895f - 0.012f * MathF.Sin(t * 3f), 0f), Z * wide, Y * thick); }); On(Mat.Steel, Plated); foreach (int s in Two) Pipe(0.0035f, 7, false, V(-0.39f, 0.872f, s * 0.03f), V(-0.32f, 0.858f, s * 0.022f), V(-0.26f, 0.858f, s * 0.022f), V(-0.2f, 0.874f, s * 0.012f));
        On(Mat.Steel, Chrome); Bar(V(0.375f, 0.74f, 0f), V(0.33f, 1.03f, 0f), 0.0175f, 16); On(Mat.Paint, Rgb(40, 42, 48, 1.1f)); Pipe(0.0125f, 12, false, Smooth(5, V(0.29f, 1.13f, -0.2f), V(0.42f, 1.07f, -0.21f), V(0.4f, 1.04f, -0.17f), V(0.33f, 1.035f, -0.08f), V(0.33f, 1.035f, 0.08f), V(0.4f, 1.04f, 0.17f), V(0.42f, 1.07f, 0.21f), V(0.29f, 1.13f, 0.2f))); On(Mat.Rubber, Coal); foreach (int s in Two) Bar(V(0.295f, 1.1282f, s * 0.2003f), V(0.385f, 1.089f, s * 0.2075f), 0.0165f, 14);
        In(Tip(28f) * Turn(90f) * Move(0.343f, 1.041f, 0f), () => { On(Mat.Paint, Coal); Panel(0f, 0.06f, 0.15f, 0.1f, 0.016f, -0.012f, 0.012f, 0.005f); Front("lcd bike", 0f, 0.066f, -0.0126f, 0.115f); Fine(() => { On(Mat.Rubber, Rgb(200, 204, 210)); foreach (float x in new[] { -0.03f, 0f, 0.03f }) Turned(V(x, 0.0205f, -0.012f), -Z, 10, V(0.0065f, 0f), V(0.006f, 0.003f), V(0f, 0.0036f)); }); }); In(Turn(90f) * Move(0.365f, 1.052f, 0.115f), () => HangingTowel(0f, Rgb(232, 236, 240), 41, 0.1f));
    }

    /// <summary>A bag to hit, on a foot full of water. Somebody has given it a face.</summary>
    void PunchBag()
    {
        On(Mat.Paint, Rgb(34, 36, 42, 0.9f)); Turned(0f, 0f, 0f, 44, Soft(0.012f, V(0f, 0f), V(0.29f, 0f), V(0.31f, 0.03f), V(0.31f, 0.13f), V(0.25f, 0.2f), V(0.11f, 0.24f), V(0.1f, 0.27f), V(0f, 0.27f))); On(Mat.Rubber, Rgb(28, 30, 34)); Ridged(V(0f, 0.26f, 0f), Y, 0.075f, 0.16f, 14, 0.004f); Fine(() => { On(Mat.Rubber, Crimson); Turned(0.2f, 0.212f, -0.06f, 16, V(0.026f, 0f), V(0.026f, 0.016f), V(0.02f, 0.02f), V(0f, 0.02f)); });
        On(Mat.Paint, Rgb(178, 34, 38, 1.05f)); Turned(0f, 0.41f, 0f, 48, Soft(0.02f, V(0f, 0f), V(0.1f, 0f), V(0.168f, 0.03f), V(0.172f, 0.12f), V(0.172f, 1.28f), V(0.166f, 1.33f), V(0.12f, 1.36f), V(0f, 1.365f))); On(Mat.Paint, Rgb(236, 236, 232, 1f)); foreach (float y in new[] { 0.6f, 1.52f }) Turned(0f, y, 0f, 48, V(0.1722f, 0f), V(0.1732f, 0.002f), V(0.1732f, 0.058f), V(0.1722f, 0.06f));
        Wrap("bag face", 0f, 0f, 1.1f, 1.42f, 0.1729f, 0.1729f, -52f, 52f, 22); Fine(() => { On(Mat.Cloth, Rgb(232, 224, 206)); for (int k = 0; k < 30; k++) { float y = 0.68f + 0.027f * k; Bar(V(-0.0045f, y, 0.1722f), V(0.0045f, y + 0.007f, 0.1722f), 0.0011f, 4); } On(Mat.Paint, Rgb(140, 24, 28)); foreach (float y in new[] { 0.45f, 1.7f }) Pipe(0.0022f, 5, true, Enumerable.Range(0, 44).Select(k => V(0.1715f * MathF.Cos(k * MathF.Tau / 44f), y, 0.1715f * MathF.Sin(k * MathF.Tau / 44f))).ToArray()); });
    }

    // ---- blue, left: what nobody carries down the stairs twice ----

    void BandStore()
    {
        Up("timpani", -25.0f, 50.6f, Z, -8f, 0.5f, () => { In(Turn(12f) * Move(-0.45f, 0f, 0f), () => Kettledrum(0.36f, true)); In(Turn(-22f) * Move(0.42f, 0f, 0.1f), () => Kettledrum(0.315f, false)); In(Move(0.02f, 0f, 0.86f), () => Stool(Rgb(40, 42, 48))); });
        Up("marimba", -28.8f, 50.7f, Z, 6f, 0.5f, Marimba); Up("choir steps", -32.2f, 48.4f, -X, 0f, 0.5f, ChoirSteps); In(Stand(V(-30.5f, Foot_, 48.4f), -X), () => Group("conductor", P(0f, 0.5f, 0f), () => Twice(() => { Podium(); In(Turn(180f) * Move(0f, 0.2f, -0.24f), () => MusicStand(0f)); Fine(() => In(Turn(35f) * Move(0.2f, 0.2f, 0.2f), () => { On(Mat.Paint, Snowy); Bar(V(-0.17f, 0.006f, 0f), V(0.14f, 0.0024f, 0f), 0.0022f, 6); On(Mat.Wood, Maple); Turned(V(-0.17f, 0.008f, 0f), X, 10, V(0f, 0f), V(0.008f, 0.004f), V(0.009f, 0.018f), V(0.004f, 0.044f), V(0.002f, 0.05f)); })); })));
        Up("cello", -32.7f, 52.05f, Z, 4f, 0.7f, () => { In(Move(0f, 0f, -0.12f), CelloBag); In(Move(0.72f, 0f, 0f), DrumCases); });
        Up("choir photos", -HX, 48.4f, -X, 0f, 1.9f, () => { In(Move(-0.85f, 2.5f, 0f), () => Photo("photo 1999", 0.62f, 23)); In(Move(0f, 2.53f, 0f), () => Photo("photo 1994", 0.62f, 24)); In(Move(0.86f, 2.49f, 0f), () => Photo("photo 2016", 0.62f, 25)); });
    }

    /// <summary>A copper kettle with a skin over it: its foot, six screws, a pedal.</summary>
    void Kettledrum(float r, bool sticks)
    {
        const float rim = 0.8f; float deep = r * 0.92f; On(Mat.Steel, Copper); Turned(0f, rim - deep, 0f, 48, [.. Enumerable.Range(0, Rough ? 6 : 13).Select(k => { float a = k / (Rough ? 5f : 12f) * MathF.PI / 2f; return V(r * MathF.Sin(a), deep * (1f - MathF.Cos(a))); })]); On(Mat.Paint, Rgb(240, 232, 212, 0.8f)); Turned(0f, rim + 0.006f, 0f, 48, V(r, -0.004f), V(r * 0.985f, 0f), V(r * 0.8f, 0.0001f), V(r * 0.6f, 0.0002f), V(r * 0.4f, 0.0003f), V(r * 0.2f, 0.0004f), V(0f, 0.0005f)); On(Mat.Steel, Chrome); Turned(0f, rim - 0.012f, 0f, 48, Soft(0.002f, V(r, 0f), V(r + 0.017f, 0f), V(r + 0.017f, 0.02f), V(r + 0.002f, 0.022f), V(r - 0.002f, 0.018f)));
        for (int k = 0; k < 6; k++) { float a = k * MathF.Tau / 6f + 0.26f; var o = V(MathF.Cos(a), 0f, MathF.Sin(a)); var side = V(-o.Z, 0f, o.X); var c = o * (r + 0.014f); On(Mat.Steel, Chrome); Bar(c + Y * (rim - 0.13f), c + Y * (rim + 0.045f), 0.0048f, 9); Fine(() => { Bar(c + Y * (rim + 0.045f) - side * 0.024f, c + Y * (rim + 0.045f) + side * 0.024f, 0.0046f, 8); m.Oriented(P(o * (r + 0.004f) + Y * (rim - 0.12f)), D(side), D(Y), D(o), new(0.013f, 0.03f, 0.014f), 0.004f); }); }
        // Three struts carry it from outside down to a ring on wheels
        for (int k = 0; k < 3; k++) { float a = k * MathF.Tau / 3f + 0.8f, c = MathF.Cos(a), s = MathF.Sin(a); On(Mat.Steel, Rgb(70, 74, 82, 1.1f)); Pipe(0.0125f, 12, false, Smooth(5, V((r + 0.004f) * c, rim - 0.05f, (r + 0.004f) * s), V((r + 0.012f) * c, rim - 0.2f, (r + 0.012f) * s), V(r * 0.72f * c, rim - deep - 0.06f, r * 0.72f * s), V(r * 0.72f * c, 0.13f, r * 0.72f * s))); In(Turn(-a * 180f / MathF.PI) * Move(0f, 0f, 0f), () => Castor(r * 0.72f, 0f, 60f * k + 20f, k == 0, 0.62f)); } On(Mat.Steel, Rgb(70, 74, 82, 1.1f)); foreach (float y in new[] { 0.125f, rim - deep - 0.045f }) Pipe(0.011f, 10, true, Enumerable.Range(0, 32).Select(k => V(r * 0.72f * MathF.Cos(k * MathF.Tau / 32f), y, r * 0.72f * MathF.Sin(k * MathF.Tau / 32f))).ToArray());
        Bar(V(0f, 0.12f, 0f), V(0f, rim - deep + 0.01f, 0f), 0.016f, 14); for (int k = 0; k < 3; k++) { float a = k * MathF.Tau / 3f + 0.8f; Bar(V(0f, 0.125f, 0f), V(r * 0.72f * MathF.Cos(a), 0.125f, r * 0.72f * MathF.Sin(a)), 0.009f, 8); } Bar(V(0f, 0.122f, 0f), V(0f, 0.094f, 0.22f), 0.0095f, 8); In(Tip(-13f) * Move(0f, 0.09f, 0.22f), () => { On(Mat.Steel, Alu); Plate(0f, 0.05f, 0.085f, 0.24f, 0.02f, 0f, 0.013f, 0.004f); Fine(() => { On(Mat.Rubber, Coal); for (int k = 0; k < 7; k++) Block(-0.032f, 0.013f, -0.04f + k * 0.028f, 0.032f, 0.0155f, -0.029f + k * 0.028f, 0.001f); }); });
        Fine(() => { On(Mat.Paint, Rgb(120, 116, 104, 0.6f)); Turned(0.07f, rim + 0.0064f, 0.2f, 18, V(0.05f, 0f), V(0f, 0.0003f)); if (!sticks) return; foreach (int s in Two) In(Turn(s * 14f + 60f) * Move(s * 0.05f, rim + 0.028f, 0.02f), () => { On(Mat.Wood, Maple); Bar(V(-0.2f, -0.012f, 0f), V(0.17f, 0f, 0f), 0.0062f, 9); On(Mat.Cloth, Rgb(238, 234, 222)); Turned(V(0.155f, 0f, 0f), X, 16, V(0.006f, 0f), V(0.019f, 0.006f), V(0.022f, 0.02f), V(0.018f, 0.034f), V(0f, 0.04f)); }); });
    }

    /// <summary>37 bars of rosewood over 37 pipes: the player stands at -z, the low notes on the left.</summary>
    void Marimba()
    {
        const int plain = 22; const float w = 0.98f, y = 0.86f; float gap = 0f; var x = new float[plain]; var wide = new float[plain]; for (int k = 0; k < plain; k++) { wide[k] = 1.25f - 0.5f * k / (plain - 1f); gap += wide[k]; } float at = -w + 0.05f, one = (2f * w - 0.1f) / gap; for (int k = 0; k < plain; k++) { wide[k] *= one; x[k] = at + wide[k] / 2f; at += wide[k]; }
        void One(float bx, float bw, float t, bool upper)
        {
            float length = 0.4f - 0.2f * t, mid = upper ? 0.02f + length / 2f : 0.03f - length / 2f, high = upper ? y + 0.034f : y, pipe = (upper ? 0.47f : 0.5f) - 0.36f * MathF.Pow(t, 0.8f), r = bw * 0.36f; On(Mat.Wood, Vary(Rosewood, (int)(bx * 100f) + 200, 61, 0.14f)); Block(bx - bw / 2f + 0.003f, high, mid - length / 2f, bx + bw / 2f - 0.003f, high + 0.021f, mid + length / 2f, 0.004f);
            On(Mat.Steel, Rgb(214, 186, 116, 1.3f)); Turned(bx, high - 0.02f - pipe, mid, 14, V(0f, 0.004f), V(r * 0.7f, 0f), V(r, 0.008f), V(r, pipe)); Fine(() => { On(Mat.Cloth, Rgb(60, 26, 22)); foreach (int s in Two) Turned(bx, high + 0.0208f, mid + s * length * 0.28f, 8, V(0.0042f, 0f), V(0f, 0.0004f)); });
        }
        for (int k = 0; k < plain; k++) { float t = k / (plain - 1f); One(x[k], wide[k], t, false); if (k + 1 < plain && k % 7 is 0 or 1 or 3 or 4 or 5 && k + 1 < plain) One((x[k] + wide[k] / 2f), wide[k] * 0.94f, t + 0.02f, true); }
        // Rails that come together towards the high notes, two trestles on wheels
        On(Mat.Wood, Rgb(66, 40, 30, 1.2f)); foreach (var (z0, z1, dy) in new[] { (-0.3f, -0.13f, -0.024f), (-0.06f, -0.03f, -0.024f), (0.11f, 0.075f, 0.01f), (0.35f, 0.2f, 0.01f) }) Strip(V(-w, y + dy, z0), V(w, y + dy, z1), 0.018f, 0.03f, 0.003f); foreach (var (s, a, b) in new[] { (-1, -0.36f, 0.42f), (1, -0.2f, 0.27f) }) { Block(s * w - 0.016f, 0.76f, a, s * w + 0.016f, 0.885f, b, 0.006f); On(Mat.Paint, Rgb(36, 38, 44, 1.1f)); float mid = (a + b) / 2f; Block(s * w - 0.02f, 0.12f, mid - 0.05f, s * w + 0.02f, 0.78f, mid + 0.05f, 0.006f); Block(s * w - 0.025f, 0.088f, a, s * w + 0.025f, 0.135f, b, 0.008f); foreach (float z in new[] { a + 0.05f, b - 0.05f }) Castor(s * w, z, s * 30f + z * 90f, z < 0f, 0.62f); On(Mat.Wood, Rgb(66, 40, 30, 1.2f)); }
        On(Mat.Paint, Rgb(36, 38, 44, 1.1f)); Bar(V(-w, 0.24f, 0.03f), V(w, 0.24f, 0.035f), 0.014f, 12);
        // The mallets are where the last piece ended
        Fine(() => { foreach (var (mx, mz, turn, color) in new[] { (-0.35f, -0.1f, 74f, Rgb(40, 80, 170)), (-0.28f, -0.12f, 82f, Rgb(40, 80, 170)), (0.34f, -0.08f, 102f, Rgb(190, 40, 46)), (0.41f, -0.1f, 96f, Rgb(190, 40, 46)) }) In(Turn(turn) * Move(mx, y + 0.036f, mz), () => { On(Mat.Wood, Rgb(226, 190, 128)); Bar(V(0.21f, -0.011f, 0f), V(-0.16f, 0.002f, 0f), 0.0034f, 7); On(Mat.Cloth, color); m.Ball(P(-0.17f, 0.002f, 0f), 0.0165f, 14, 9); }); });
    }

    /// <summary>Three steps to sing from: carpet, an edge of metal, a rail behind the last.</summary>
    void ChoirSteps()
    {
        const float w = 1.2f, rise = 0.2f, deep = 0.42f; for (int k = 0; k < 3; k++)
        {
            float z = -0.63f + deep * k, y = rise * (k + 1); On(Mat.Wood, Ply); Block(-w, y - 0.022f, z, w, y - 0.004f, z + deep - 0.006f, 0f, Side.All & ~Side.Top); On(Mat.Cloth, Rgb(66, 70, 84)); Block(-w + 0.002f, y - 0.004f, z + 0.03f, w - 0.002f, y + 0.003f, z + deep - 0.008f, 0.002f, Side.All & ~Side.Bottom); On(Mat.Steel, Alu); Block(-w, y - 0.026f, z - 0.003f, w, y + 0.0045f, z + 0.001f, 0.001f); Block(-w, y + 0.0005f, z - 0.003f, w, y + 0.0045f, z + 0.034f, 0.001f); Fine(() => { On(Mat.Rubber, Coal); for (int q = 0; q < 3; q++) Block(-w + 0.004f, y + 0.0045f, z + 0.004f + 0.009f * q, w - 0.004f, y + 0.0058f, z + 0.009f + 0.009f * q, 0f, Side.Top | Side.Back); });
            On(Mat.Paint, Rgb(38, 40, 46, 1.1f)); foreach (float x in new[] { -w + 0.03f, 0f, w - 0.03f }) { foreach (float e in new[] { 0.03f, deep - 0.035f }) { Bar(V(x, 0.012f, z + e), V(x, y - 0.022f, z + e), 0.0125f, 10); On(Mat.Rubber, Coal); Turned(x, 0f, z + e, 10, V(0f, 0f), V(0.018f, 0f), V(0.0165f, 0.024f), V(0.0125f, 0.026f)); On(Mat.Paint, Rgb(38, 40, 46, 1.1f)); } Bar(V(x, y - 0.04f, z + 0.03f), V(x, y - 0.04f, z + deep - 0.035f), 0.009f, 8); if (k > 0) Bar(V(x, 0.07f, z + 0.03f), V(x, y - 0.05f, z + deep - 0.035f), 0.0065f, 8); }
            foreach (float e in new[] { 0.03f, deep - 0.035f }) Bar(V(-w + 0.03f, y - 0.04f, z + e), V(w - 0.03f, y - 0.04f, z + e), 0.009f, 8);
        }
        On(Mat.Paint, Rgb(38, 40, 46, 1.1f)); foreach (float x in new[] { -w + 0.03f, -0.4f, 0.4f, w - 0.03f }) Bar(V(x, 0.5f, 0.64f), V(x, 1.5f, 0.64f), 0.0145f, 12); foreach (float y in new[] { 1.08f, 1.5f }) Bar(V(-w + 0.03f, y, 0.64f), V(w - 0.03f, y, 0.64f), 0.0145f, 12);
        // Whoever sang last
        Fine(() => { Put_(-0.7f, 0.203f, -0.38f, 14f, () => Papers("music", 3, 51)); Put_(0.25f, 0.403f, 0.04f, -22f, () => Papers("music", 2, 52)); Put_(0.9f, 0.603f, 0.44f, 9f, () => Papers("music", 4, 53)); In(Move(-0.32f, 0.403f, 0.02f), () => SportsBottle(Rgb(40, 90, 170), "s club")); }); In(Turn(24f) * Move(0.62f, 0.603f, 0.4f), () => Rucksack(Rgb(40, 110, 90), 26)); In(Move(-0.62f, 1.515f, 0.64f), () => HangingTowel(0f, Rgb(34, 72, 176), 3, 0.17f)); In(Move(0.74f, 1.515f, 0.64f), () => HangingTowel(0f, Rgb(214, 60, 52), 8, 0.36f));
    }

    void Podium() { On(Mat.Wood, Rgb(58, 60, 68, 0.9f)); Block(-0.45f, 0f, -0.45f, 0.45f, 0.19f, 0.45f, 0.008f); On(Mat.Cloth, Rgb(66, 70, 84)); Block(-0.435f, 0.188f, -0.435f, 0.435f, 0.2f, 0.435f, 0.004f, Side.All & ~Side.Bottom); On(Mat.Steel, Alu); foreach (int s in Two) { Block(s * 0.452f, 0.168f, -0.452f, s * 0.43f, 0.202f, 0.452f, 0.002f); Block(-0.452f, 0.168f, s * 0.452f, 0.452f, 0.202f, s * 0.43f, 0.002f); } Fine(() => { On(Mat.Paint, Coal); foreach (int s in Two) Panel(s * 0f, 0.1f, 0.13f, 0.035f, 0.017f, -0.4512f, -0.4495f); }); }

    /// <summary>A cello in its bag, leaning at the wall behind it.</summary>
    void CelloBag()
    {
        (float y, float w, float d)[] form = [(0f, 0.12f, 0.1f), (0.03f, 0.3f, 0.16f), (0.12f, 0.435f, 0.215f), (0.24f, 0.465f, 0.23f), (0.38f, 0.38f, 0.22f), (0.48f, 0.315f, 0.21f), (0.58f, 0.335f, 0.205f), (0.69f, 0.36f, 0.19f), (0.78f, 0.3f, 0.165f), (0.86f, 0.17f, 0.125f), (0.95f, 0.115f, 0.1f), (1.12f, 0.108f, 0.095f), (1.24f, 0.128f, 0.11f), (1.32f, 0.12f, 0.105f), (1.37f, 0.05f, 0.05f)];
        (float y, float w, float d) At(float t) { float f = t * (form.Length - 1); int i = Math.Min(form.Length - 2, (int)f); f -= i; var (a, b, c, e) = (form[Math.Max(0, i - 1)], form[i], form[i + 1], form[Math.Min(form.Length - 1, i + 2)]); float S(float p, float q, float r, float s) => 0.5f * (2f * q + (r - p) * f + (2f * p - 5f * q + 4f * r - s) * f * f + (3f * q - p - 3f * r + s) * f * f * f); return (S(a.y, b.y, c.y, e.y), MathF.Max(0.02f, S(a.w, b.w, c.w, e.w)), MathF.Max(0.02f, S(a.d, b.d, c.d, e.d))); }
        In(Tip(9f), () =>
        {
            On(Mat.Cloth, Rgb(34, 44, 78)); Loft(Rounded(1f, 1f, 0.42f, 6), 44, t => { var (y, w, d) = At(t); return (V(0f, y, 0f), X * w, Z * d); }); On(Mat.Rubber, Coal); Turned(0f, -0.02f, 0f, 16, V(0f, 0f), V(0.05f, 0f), V(0.055f, 0.02f), V(0.05f, 0.03f));
            Fine(() =>
            {
                // The zip all the way round, a pocket for the bow, straps, a grip
                On(Mat.Paint, Rgb(20, 22, 28)); foreach (int s in Two) Pipe(0.0048f, 6, false, Enumerable.Range(1, 58).Select(k => { var (y, w, d) = At(k / 60f); return V(s * w * 0.499f, y, 0f); }).ToArray()); On(Mat.Steel, Plated); Panel(0.158f, 0.5f, 0.012f, 0.03f, 0.004f, -0.004f, 0.004f, 0.001f);
                On(Mat.Cloth, Rgb(28, 36, 66)); Loft(Rounded(1f, 1f, 0.3f, 4), 10, t => { float y = 0.12f + 0.62f * t; var (_, _, d) = At((y < 0.24f ? 2f + (y - 0.12f) / 0.12f : y < 0.38f ? 3f + (y - 0.24f) / 0.14f : y < 0.48f ? 4f + (y - 0.38f) / 0.1f : y < 0.58f ? 5f + (y - 0.48f) / 0.1f : y < 0.69f ? 6f + (y - 0.58f) / 0.11f : 7f + (y - 0.69f) / 0.09f) / (form.Length - 1)); return (V(-0.02f, y, -d / 2f - 0.004f), X * 0.17f, Z * 0.03f); }); Front("s fragile", -0.02f, 0.3f, -0.1365f, 0.12f);
                On(Mat.Cloth, Rgb(20, 22, 28)); foreach (int s in Two) { Cable(0.0075f, 8, V(s * 0.2f, 0.16f, 0.06f), V(s * 0.225f, 0.2f, 0.075f), V(s * 0.2f, 0.4f, 0.125f), V(s * 0.16f, 0.65f, 0.125f), V(s * 0.1f, 0.8f, 0.09f), V(s * 0.06f, 0.85f, 0.05f)); } Cable(0.009f, 8, V(0.185f, 0.33f, -0.02f), V(0.235f, 0.355f, -0.02f), V(0.215f, 0.46f, -0.02f), V(0.145f, 0.485f, -0.02f));
            });
        });
    }

    /// <summary>Round cases, the largest at the bottom, each with a strap.</summary>
    void DrumCases()
    {
        float y = 0f; foreach (var (r, h, turn) in new[] { (0.31f, 0.3f, 20f), (0.25f, 0.24f, 95f), (0.205f, 0.19f, -40f) }) { float foot = y; In(Turn(turn) * Move(0.03f * MathF.Sin(turn), foot, 0.02f * MathF.Cos(turn)), () => { On(Mat.Paint, Rgb(32, 34, 40, 0.8f)); Turned(0f, 0f, 0f, 40, Soft(0.006f, V(0f, 0f), V(r, 0f), V(r, h * 0.68f), V(0f, h * 0.68f))); Turned(0f, h * 0.56f, 0f, 40, Soft(0.008f, V(r, 0f), V(r + 0.006f, 0f), V(r + 0.006f, h * 0.44f), V(r * 0.9f, h * 0.44f), V(r * 0.88f, h * 0.44f - 0.006f), V(0f, h * 0.44f - 0.006f))); On(Mat.Cloth, Rgb(96, 100, 110)); Band(Z, 0.032f, 0.003f, true, V(-r - 0.0012f, 0.001f, 0f), V(-r - 0.0012f, h * 0.54f, 0f), V(-r - 0.0074f, h * 0.565f, 0f), V(-r - 0.0074f, h + 0.0005f, 0f), V(r + 0.0074f, h + 0.0005f, 0f), V(r + 0.0074f, h * 0.565f, 0f), V(r + 0.0012f, h * 0.54f, 0f), V(r + 0.0012f, 0.001f, 0f)); Fine(() => { On(Mat.Steel, Plated); Pipe(0.0025f, 6, true, V(r + 0.011f, h * 0.45f, -0.021f), V(r + 0.011f, h * 0.45f, 0.021f), V(r + 0.011f, h * 0.45f + 0.03f, 0.021f), V(r + 0.011f, h * 0.45f + 0.03f, -0.021f)); for (int k = 0; k < 18; k++) { float a = k * MathF.Tau / 18f; Screw((r + 0.006f) * MathF.Cos(a), h * 0.62f, (r + 0.006f) * MathF.Sin(a), V(MathF.Cos(a), 0f, MathF.Sin(a)), 0.004f, 6); } On(Mat.Cloth, Rgb(30, 32, 38)); Cable(0.008f, 8, V(-0.06f, h + 0.002f, 0f), V(-0.045f, h + 0.026f, 0f), V(0.045f, h + 0.026f, 0f), V(0.06f, h + 0.002f, 0f)); }); }); y += h + 0.004f; }
    }

    // ---- blue, right: where one waits for the others ----

    void SofaCorner()
    {
        var rug = new[] { Rgb(150, 44, 44), Rgb(226, 206, 168), Rgb(38, 74, 104), Rgb(226, 206, 168), Rgb(198, 134, 42), Rgb(38, 74, 104), Rgb(198, 134, 42), Rgb(226, 206, 168), Rgb(38, 74, 104), Rgb(226, 206, 168), Rgb(150, 44, 44) }; float[] to = [0.12f, 0.15f, 0.28f, 0.31f, 0.42f, 0.58f, 0.69f, 0.72f, 0.85f, 0.88f, 1f];
        In(Turn(3f) * Stand(V(31.55f, Foot_, 49.3f), X), () => { Laid("rug", 2.9f, 1.9f, 0.007f, Mat.Cloth, rug.Select((c, k) => (to[k], c with { W = 0.4f })).ToArray()); Group("rug", P(0f, 0f, 0f), () => Fine(() => { On(Mat.Cloth, Rgb(226, 206, 168)); foreach (int s in Two) for (int k = 0; k < 76; k++) { float z = -0.94f + 1.88f * k / 75f; Strip(V(s * 1.45f, 0.003f, z), V(s * (1.505f + 0.02f * R(k, 97 + s)), 0.0015f, z + 0.016f * (R(k, 98) - 0.5f)), 0.004f, 0.002f); } })); });
        Up("sofa", 33.05f, 49.3f, X, 0f, 0.4f, () => { Couch(3, Rgb(44, 104, 104, 0.6f)); In(Tip(-68f) * Turn(24f) * Move(-0.62f, 0.62f, -0.12f), () => { On(Mat.Cloth, Rgb(226, 170, 46)); Cushion(0f, 0f, 0f, 0.2f, 0.07f, 0.2f, 0.12f); }); In(Turn(96f) * Move(1.03f, 0.622f, -0.05f), Blanket); });
        Up("armchair", 31.2f, 51.6f, Z, 14f, 0.4f, () => { Couch(1, Rgb(168, 92, 40, 0.8f)); Fine(() => In(Turn(-12f) * Move(0.02f, 0.4525f, -0.14f), () => Programmes(1, 61))); });
        Up("chess", 31.5f, 49.35f, X, 0f, 0.4f, ChessTable); Up("floor lamp", 33.1f, 51.85f, Z, 0f, 0.9f, FloorLamp); Up("bookcase", 29.55f, HZ - 0.02f, Z, 0f, 0.6f, Bookcase); Up("table football", 28.3f, 48.6f, Z, 90f, 0.6f, TableFootball);
        Up("sofa photos", HX, 49.3f, X, 0f, 1.7f, () => { In(Move(-0.62f, 1.5f, 0f), () => Poster("duck")); In(Move(0.12f, 1.62f, 0f), () => Photo("photo 2016", 0.62f, 26)); In(Move(0.88f, 1.57f, 0f), () => Photo("photo 1999", 0.62f, 27)); });
    }

    /// <summary>A sofa for so many, or an armchair for one: seats 0.6 wide, thick arms.</summary>
    void Couch(int seats, Vector4 color)
    {
        const float seat = 0.6f; float w = seats * seat / 2f, arm = w + 0.2f; On(Mat.Cloth, color); Block(-arm + 0.02f, 0.1f, -0.33f, arm - 0.02f, 0.27f, 0.36f, 0f, Side.All & ~Side.Top); for (int k = 0; k < seats; k++) Block(-w + seat * k + 0.006f, 0.102f, -0.37f, -w + seat * (k + 1) - 0.006f, 0.254f, -0.325f, 0.012f); foreach (int s in Two) { Panel(s * (w + 0.1f), 0.35f, 0.2f, 0.5f, 0.09f, -0.42f, 0.38f, 0.026f); Fine(() => { On(Mat.Cloth, Dim(color, 0.72f)); Pipe(0.005f, 6, true, Rounded(0.165f, 0.465f, 0.075f, 5).Select(q => V(s * (w + 0.1f) + q.X, 0.35f + q.Y, -0.4195f)).ToArray()); On(Mat.Cloth, color); }); }
        In(Tip(11f) * Move(0f, 0.26f, 0.2f), () => Panel(0f, 0.27f, 2f * w + 0.3f, 0.6f, 0.08f, 0f, 0.17f, 0.045f)); for (int k = 0; k < seats; k++) { float x = -w + seat * (k + 0.5f); On(Mat.Cloth, Vary(color, k + seats, 62, 0.06f)); Cushion(x, 0.352f, -0.1f, seat / 2f - 0.004f, 0.1f, 0.33f, 0.12f); In(Tip(-75f) * Move(x, 0.62f, 0.155f), () => Cushion(0f, 0f, 0f, seat / 2f - 0.006f, 0.085f, 0.22f, 0.14f)); }
        On(Mat.Wood, Walnut); foreach (int s in Two) foreach (float z in new[] { -0.32f, 0.3f }) Turned(s * (arm - 0.08f), 0f, z, 16, V(0f, 0f), V(0.016f, 0f), V(0.026f, 0.1f), V(0.028f, 0.105f));
        // Where it has been mended
        Fine(() => { On(Mat.Cloth, Rgb(190, 60, 56)); In(Turn(90f) * Move(-arm - 0.001f, 0.38f, -0.1f), () => { Block(-0.045f, -0.045f, -0.002f, 0.045f, 0.045f, 0.002f, 0.001f); On(Mat.Cloth, Snowy); foreach (int s in Two) for (int k = 0; k < 6; k++) { float q = -0.0375f + 0.015f * k; Bar(V(q, s * 0.04f, -0.0024f), V(q + 0.004f, s * 0.05f, -0.0024f), 0.001f, 4); Bar(V(s * 0.04f, q, -0.0024f), V(s * 0.05f, q + 0.004f, -0.0024f), 0.001f, 4); } }); });
    }

    /// <summary>Knitted, in stripes, thrown over an arm that runs along x.</summary>
    void Blanket()
    {
        Vector4[] c = [Rgb(222, 208, 176), Rgb(176, 62, 54), Rgb(222, 208, 176), Rgb(54, 84, 120), Rgb(222, 208, 176), Rgb(200, 140, 50), Rgb(222, 208, 176)]; const float w = 0.62f; Vector3 At(float x, float t) { float q = (t - 0.45f) * 0.9f, a = MathF.Abs(q), e = MathF.Sign(q), f = 0.008f * MathF.Sin(x * 17f + t * 3f) * MathF.Min(1f, a * 5f); return a < 0.08f ? V(x, 0.012f - 0.018f * (a / 0.08f) * (a / 0.08f), q) : V(x + 0.03f * (a - 0.08f) * MathF.Sin(t * 9f), -0.006f - (a - 0.08f), e * (0.112f + f + 0.01f * MathF.Min(1f, (a - 0.08f) * 8f))); }
        for (int k = 0; k < c.Length; k++) { float a = -w / 2f + w * k / c.Length, b = -w / 2f + w * (k + 1) / c.Length; On(Mat.Cloth, c[k]); m.BothSides(() => m.Sheet(Few(4), Few(30), (u, v) => P(At(a + (b - a) * u, v)), new Vector2(0.3f, 2.6f))); }
        Fine(() => { On(Mat.Cloth, c[0]); for (int k = 0; k < 40; k++) foreach (float t in new[] { 0f, 1f }) { var p = At(-w / 2f + w * (k + 0.5f) / 40f, t); Bar(p, p + V(0.006f * (R(k, 99) - 0.5f), -0.035f, 0f), 0.0024f, 4); } });
    }

    /// <summary>A round table with the shortest game there is on it: white has lost in two moves.</summary>
    void ChessTable()
    {
        const float h = 0.44f; On(Mat.Wood, Oak); Flat(Enumerable.Range(0, Few(60)).Select(k => { float a = k * MathF.Tau / Few(60); return V(0.43f * MathF.Cos(a), 0.43f * MathF.Sin(a)); }).ToArray(), h - 0.026f, h, 0.006f); Turned(0f, h - 0.07f, 0f, 40, V(0.3f, 0f), V(0.32f, 0.004f), V(0.32f, 0.045f)); for (int k = 0; k < 4; k++) { float a = (k + 0.5f) * MathF.PI / 2f, c = MathF.Cos(a), s = MathF.Sin(a); Bar(V(0.29f * c, h - 0.05f, 0.29f * s), V(0.35f * c, 0f, 0.35f * s), 0.017f, 12); }
        // White sits at -x, so that both sides have a seat: the sofa and whoever kneels
        const float q = 0.043f, foot = h + 0.014f; In(Turn(90f), () => { On(Mat.Wood, Rgb(96, 56, 34, 1.2f)); Block(-0.19f, h, -0.19f, 0.19f, h + 0.0136f, 0.19f, 0.003f); On(Mat.Paint, Rgb(232, 208, 160, 1.2f)); Block(-4f * q, h + 0.0125f, -4f * q, 4f * q, h + 0.0138f, 4f * q, 0f, Side.Top); });
        On(Mat.Paint, Rgb(112, 62, 38, 1.2f)); for (int i = 0; i < 8; i++) for (int j = 0; j < 8; j++) if ((i + j) % 2 == 0) Block((i - 4) * q, h + 0.013f, (j - 4) * q, (i - 3) * q, foot, (j - 3) * q, 0f, Side.Top);
        void Piece(char what, int file, int rank, bool white) => In(Move((file - 3.5f) * q + 0.004f * (R(file * 8 + rank, 63) - 0.5f), foot, (rank - 3.5f) * q + 0.004f * (R(file * 8 + rank, 64) - 0.5f)), () =>
        {
            On(Mat.Wood, white ? Rgb(236, 208, 156, 1.3f) : Rgb(52, 34, 28, 1.4f)); float k = what switch { 'p' => 0.62f, 'r' => 0.7f, 'n' => 0.78f, 'b' => 0.86f, 'q' => 1f, _ => 1.1f } * 0.062f; Turned(0f, 0f, 0f, 12, V(0.0148f, 0f), V(0.0152f, 0.003f), V(0.0125f, 0.006f), V(0.0098f, 0.0085f), V(what == 'n' ? 0.01f : 0.0062f, k * 0.42f), V(what == 'n' ? 0.0095f : 0.0052f, k * 0.66f), V(0.0088f, k * 0.7f), V(0.0088f, k * 0.735f), V(0.0045f, k * 0.76f)); float y = k * 0.75f;
            if (what == 'p') m.Ball(P(0f, y + 0.0045f, 0f), 0.0072f, 10, 6); if (what == 'r') { Turned(0f, y, 0f, 14, V(0f, 0f), V(0.0088f, 0f), V(0.0096f, 0.0095f), V(0.0066f, 0.0095f), V(0.0062f, 0.006f), V(0f, 0.006f)); } if (what == 'b') { Turned(0f, y, 0f, 14, V(0.004f, 0f), V(0.0075f, 0.005f), V(0.0062f, 0.011f), V(0.0018f, 0.0165f), V(0f, 0.017f)); m.Ball(P(0f, y + 0.0185f, 0f), 0.0023f, 8, 6); }
            if (what == 'q') { Turned(0f, y, 0f, 16, V(0.0045f, 0f), V(0.0068f, 0.006f), V(0.0098f, 0.0135f), V(0.007f, 0.0128f), V(0f, 0.0145f)); m.Ball(P(0f, y + 0.0165f, 0f), 0.003f, 8, 6); } if (what == 'k') { Turned(0f, y, 0f, 16, V(0.0045f, 0f), V(0.0085f, 0.0115f), V(0.0078f, 0.0135f), V(0f, 0.0155f)); Block(-0.0014f, y + 0.0145f, -0.0014f, 0.0014f, y + 0.0255f, 0.0014f); Block(-0.0045f, y + 0.0185f, -0.0014f, 0.0045f, y + 0.0213f, 0.0014f); }
            // The knights are ducks, of course
            if (what == 'n') In(Turn(white ? 180f : 0f) * Move(0f, y, 0f), () => { Lump(V(0f, 0.006f, 0f), V(0.0068f, 0.0085f, 0.0068f), 0f, 0f, 12); m.Ball(P(0f, 0.0165f, -0.0015f), 0.0066f, 12, 8); Lump(V(0f, 0.0152f, -0.0095f), V(0.0036f, 0.0014f, 0.0055f), 0f, 0f, 10); });
        });
        Fine(() =>
        {
            const string back = "rnbqkbnr"; for (int f = 0; f < 8; f++) { Piece(back[f], f, 0, true); if (f != 3) Piece(back[f], f, 7, false); Piece('p', f, f == 5 ? 2 : f == 6 ? 3 : 1, true); Piece('p', f, f == 4 ? 4 : 6, false); } Piece('q', 7, 3, false);
            Put_(0.31f, h, -0.13f, 20f, () => Mug("mug skip", Rgb(170, 40, 46))); Put_(-0.31f, h, 0.12f, 200f, () => PaperCup(false)); Put_(-0.27f, h, -0.22f, 31f, () => { On(Mat.Paint, Rgb(214, 170, 92)); Plate(0f, 0f, 0.16f, 0.16f, 0.078f, 0f, 0.006f, 0.003f); On(Mat.Cloth, Rgb(176, 116, 62)); foreach (var (x, z) in new[] { (-0.03f, 0.01f), (0.036f, -0.018f), (0.005f, 0.044f) }) Disc(V(x, 0.0058f, z), Y, 0.026f, 0.008f, 0.004f, 16); });
        }); In(Turn(-24f) * Move(0.03f, h, 0.3f), () => Papers("news", 1, 64, 0.2f));
    }

    /// <summary>The only lamp in the building that somebody chose.</summary>
    void FloorLamp()
    {
        On(Mat.Steel, Brass); Turned(0f, 0f, 0f, 36, Soft(0.003f, V(0f, 0f), V(0.15f, 0f), V(0.152f, 0.012f), V(0.12f, 0.022f), V(0.03f, 0.03f), V(0.014f, 0.05f))); Bar(V(0f, 0.04f, 0f), V(0f, 1.5f, 0f), 0.0105f, 14); Turned(0f, 0.74f, 0f, 16, V(0.0105f, 0f), V(0.019f, 0.012f), V(0.0105f, 0.024f)); Turned(0f, 1.47f, 0f, 16, V(0.0105f, 0f), V(0.02f, 0.01f), V(0.02f, 0.05f), V(0f, 0.055f)); foreach (int k in new[] { 0, 1, 2 }) { float a = k * MathF.Tau / 3f; Bar(V(0.018f * MathF.Cos(a), 1.5f, 0.018f * MathF.Sin(a)), V(0.142f * MathF.Cos(a), 1.7f, 0.142f * MathF.Sin(a)), 0.0022f, 6); }
        m.Shining(Rgb(255, 226, 178), 3.2f); m.Ball(P(0f, 1.555f, 0f), 0.03f, Few(16), Few(10)); m.Shining(Rgb(255, 214, 158), 1.16f); m.BothSides(() => m.Lathe(P(0f, 1.42f, 0f), D(Y), [V(0.225f, 0f), V(0.186f, 0.15f), V(0.148f, 0.3f)], Few(44))); m.Halo(P(0f, 1.57f, 0f), 0.62f, Rgb(255, 196, 120), 0.22f); On(Mat.Cloth, Rgb(120, 44, 40)); foreach (var (y, r) in new[] { (1.42f, 0.226f), (1.72f, 0.149f) }) Turned(0f, y - 0.006f, 0f, 44, V(r - 0.002f, 0f), V(r + 0.003f, 0.001f), V(r + 0.002f, 0.013f), V(r - 0.003f, 0.014f)); Fine(() => { for (int k = 0; k < 60; k++) { float a = k * MathF.Tau / 60f; Bar(V(0.227f * MathF.Cos(a), 1.416f, 0.227f * MathF.Sin(a)), V(0.228f * MathF.Cos(a), 1.386f, 0.228f * MathF.Sin(a)), 0.0026f, 5); } On(Mat.Steel, Brass); Bar(V(0f, 1.487f, 0f), V(0.07f, 1.412f, -0.05f), 0.0016f, 6); Bar(V(0.07f, 1.414f, -0.05f), V(0.07f, 1.29f, -0.05f), 0.0006f, 4); for (int k = 0; k < 14; k++) m.Ball(P(0.07f, 1.41f - 0.0085f * k, -0.05f), 0.0024f, 6, 5); m.Ball(P(0.07f, 1.284f, -0.05f), 0.0075f, 10, 7); On(Mat.Rubber, Coal); Cable(0.0034f, 7, V(0.02f, 0.012f, 0.13f), V(0.1f, 0.005f, 0.3f), V(0.02f, 0.005f, 0.46f), V(-0.12f, 0.012f, 0.61f), V(-0.14f, 0.1f, 0.655f), V(-0.14f, 0.25f, 0.655f)); Turned(V(-0.14f, 0.27f, 0.692f), -Z, 16, Soft(0.003f, V(0f, 0f), V(0.018f, 0f), V(0.016f, 0.03f), V(0f, 0.036f))); Block(-0.146f, 0.235f, 0.65f, -0.134f, 0.27f, 0.666f, 0.003f); On(Mat.Paint, Rgb(236, 234, 226, 1.1f)); Panel(-0.14f, 0.27f, 0.084f, 0.084f, 0.01f, 0.688f, 0.7f, 0.003f); });
        // Its light goes up to the wall and down to the floor, and a little through the shade
        Light(Lamp.Bulb(zone, P(0f, 1.755f, 0f), 0.05f, L(Rgb(255, 190, 112), 60f))); Light(Lamp.Bulb(zone, P(0f, 1.36f, 0f), 0.05f, L(Rgb(255, 190, 112), 60f)));
    }

    /// <summary>Books that somebody finished, for whoever wants to begin.</summary>
    void Bookcase()
    {
        const float w = 0.6f, h = 1.0f, d = 0.29f, t = 0.02f; var wood = Rgb(190, 142, 92, 0.9f); On(Mat.Wood, wood); In(Move(0f, 0f, -d), () =>
        {
            foreach (int s in Two) Block(s * w, 0f, 0f, s * (w - t), h, d, 0.002f); foreach (float y in new[] { 0.06f, 0.37f, 0.68f }) Block(-w + t, y - t, 0.008f, w - t, y, d - 0.006f, 0.0015f); Block(-w - 0.012f, h, -0.012f, w + 0.012f, h + 0.022f, d, 0.004f); Block(-w + t, 0f, 0.03f, w - t, 0.04f, 0.045f); On(Mat.Paint, Dim(wood, 0.6f)); Block(-w + t, 0f, d - 0.006f, w - t, h, d);
            Vector4[] covers = [Rgb(150, 38, 42), Rgb(36, 62, 118), Rgb(44, 100, 66), Rgb(214, 168, 60), Rgb(70, 48, 90), Rgb(214, 204, 180), Rgb(40, 42, 50), Rgb(196, 96, 44), Rgb(60, 132, 146)]; int n = 0; foreach (float y in new[] { 0.06f, 0.37f, 0.68f })
            {
                float x = -w + t + 0.004f, last = 0.2f, end = y == 0.37f ? 0.115f : y == 0.06f ? w - t - 0.16f : 0.3f; while (x < end) { float thick = 0.016f + 0.03f * R(n, 101), high = 0.19f + 0.075f * R(n, 102), deep = 0.15f + 0.05f * R(n, 103); Book(x, y, 0.02f + 0.02f * R(n, 104), thick, high, deep, Vary(covers[(int)(R(n, 105) * 8.99f)], n, 106, 0.15f)); x += thick + 0.0012f; last = high; n++; }
                // The last one leans on the rest
                int k = n++; float lx = x; In(Roll(13f) * Move(lx - 0.001f + 0.2309f * MathF.Min(last, 0.2192f), y + 0.0005f, 0f), () => Book(0f, 0f, 0.024f, 0.024f, 0.225f, 0.17f, covers[k % 9]));
            }
            // Games: flat boxes, and what is left of a puzzle
            foreach (var (y, bw, bd, bh, turn, c) in new[] { (0.37f, 0.3f, 0.22f, 0.05f, 2f, Rgb(38, 84, 150)), (0.4215f, 0.29f, 0.21f, 0.042f, -3f, Rgb(196, 52, 44)), (0.465f, 0.24f, 0.2f, 0.036f, 6f, Rgb(228, 178, 48)) }) In(Turn(turn) * Move(0.395f, y, 0.14f), () => { On(Mat.Paint, c with { W = 1.2f }); Block(-bw / 2f, bh * 0.25f, -bd / 2f, bw / 2f, bh, bd / 2f, 0.0015f); On(Mat.Paint, Dim(c, 0.72f)); Block(-bw / 2f + 0.003f, 0f, -bd / 2f + 0.003f, bw / 2f - 0.003f, bh * 0.25f, bd / 2f - 0.003f); Fine(() => { On(Mat.Paint, Snowy); Block(-bw * 0.32f, bh * 0.42f, -bd / 2f - 0.0006f, bw * 0.12f, bh * 0.82f, -bd / 2f, 0f, Side.Back); }); });
            In(Turn(9f) * Move(0.46f, 0.68f, 0.15f), () => { On(Mat.Paint, Snowy); Prize(3, Golden, "trophy"); });
        });
        In(Move(-0.42f, h + 0.022f, -0.15f), Plant); In(Turn(80f) * Move(-0.27f, h + 0.022f, -0.19f), Plant); In(Turn(-10f) * Move(0.32f, h + 0.022f, -0.15f), () => Radio_()); Fine(() => { Put_(-0.05f, h + 0.022f, -0.17f, 24f, () => Mug("mug rock", Rgb(40, 90, 130))); });
    }

    /// <summary>An old wireless: a wooden box, cloth in front of its voice, a dial.</summary>
    void Radio_()
    {
        On(Mat.Wood, Rgb(132, 74, 40, 1.35f)); Panel(0f, 0.115f, 0.4f, 0.23f, 0.035f, -0.085f, 0.085f, 0.008f); On(Mat.Cloth, Rgb(206, 178, 122)); Panel(-0.055f, 0.13f, 0.25f, 0.155f, 0.02f, -0.0862f, -0.08f, 0f, false); Fine(() => { On(Mat.Steel, Brass); for (int k = 0; k < 6; k++) Bar(V(-0.17f, 0.072f + 0.023f * k, -0.087f), V(0.06f, 0.072f + 0.023f * k, -0.087f), 0.0014f, 5); Pipe(0.0025f, 6, true, Rounded(0.255f, 0.16f, 0.022f, 4).Select(q => V(-0.055f + q.X, 0.13f + q.Y, -0.0868f)).ToArray()); });
        Front("wireless", 0.13f, 0.15f, -0.0858f, 0.075f, 0f, 0.1f); On(Mat.Paint, Rgb(236, 224, 190, 1.3f)); foreach (float x in new[] { 0.108f, 0.152f }) Turned(V(x, 0.055f, -0.085f), -Z, 20, Soft(0.0015f, V(0.018f, 0f), V(0.0165f, 0.016f), V(0f, 0.017f))); On(Mat.Rubber, Coal); foreach (int s in Two) foreach (int e in Two) Turned(s * 0.16f, -0.0005f, e * 0.055f, 10, V(0f, 0f), V(0.012f, 0f), V(0.012f, 0.006f));
    }

    /// <summary>Table football: eight rods, twenty-two men, one of them injured. 1.45 along x, played from both long sides.</summary>
    void TableFootball()
    {
        const float hx = 0.72f, hz = 0.38f, field = 0.775f, rim = 0.9f, t = 0.03f, axis = 0.858f; var body = Rgb(36, 46, 70, 1.15f); On(Mat.Paint, body); foreach (int s in Two)
        {
            Block(-hx, 0.6f, s * hz, hx, rim, s * (hz - t), 0.005f); Block(s * hx, 0.6f, -hz + t, s * (hx - t), field, hz - t, 0.002f); Block(s * hx, field + 0.082f, -hz + t, s * (hx - t), rim, hz - t, 0.002f); foreach (int e in Two) Block(s * hx, field, e * 0.105f, s * (hx - t), field + 0.082f, e * (hz - t), 0.002f);
            On(Mat.Paint, Rgb(24, 26, 32, 1f)); Block(s * hx, field - 0.09f, -0.13f, s * (hx + 0.075f), field + 0.1f, 0.13f, 0.012f); On(Mat.Paint, body);
        }
        On(Mat.Paint, Rgb(40, 136, 70, 1.1f)); Block(-hx + t, field - 0.012f, -hz + t, hx - t, field, hz - t, 0f, Side.Top); On(Mat.Paint, body); Block(-hx + t, 0.6f, -hz + t, hx - t, 0.612f, hz - t, 0f, Side.Bottom); On(Mat.Paint, Snowy); void Line(float x0, float z0, float x1, float z1) => Block(x0, field, z0, x1, field + 0.0005f, z1, 0f, Side.Top); Line(-0.0025f, -hz + t, 0.0025f, hz - t); foreach (int s in Two) { float a = s * (hx - t), b = s * (hx - t - 0.17f); Line(MathF.Min(b, b + s * 0.005f), -0.19f, MathF.Max(b, b + s * 0.005f), 0.19f); foreach (int e in Two) Line(MathF.Min(a, b), e * 0.19f - 0.0025f, MathF.Max(a, b), e * 0.19f + 0.0025f); } m.Ring(P(0f, field + 0.0006f, 0f), D(X), D(Z), 0.0975f, 0.1025f, Few(40), D(Y)); m.Ring(P(0f, field + 0.0006f, 0f), D(X), D(Z), 0f, 0.008f, Few(12), D(Y));
        // Legs, feet, a shelf edge; corners of metal
        foreach (int s in Two) foreach (int e in Two) { float x = s * (hx - 0.075f), z = e * (hz - 0.065f); On(Mat.Paint, Rgb(24, 26, 32, 1f)); In(Move(x, 0f, z), () => Leaning(0.035f, 0.605f, 0.03f, 0.03f, 0.05f, 0.05f)); On(Mat.Steel, Plated); Turned(x, 0f, z, 16, V(0f, 0f), V(0.03f, 0f), V(0.03f, 0.008f), V(0.01f, 0.014f), V(0.01f, 0.04f)); Fine(() => { On(Mat.Steel, Chrome); Block(s * (hx + 0.0015f), rim - 0.03f, e * (hz + 0.0015f), s * (hx - 0.032f), rim + 0.0015f, e * (hz - 0.032f), 0.004f); }); } On(Mat.Paint, Rgb(24, 26, 32, 1f)); foreach (int e in Two) Block(-hx + 0.09f, 0.2f, e * (hz - 0.065f) - 0.012f, hx - 0.09f, 0.25f, e * (hz - 0.065f) + 0.012f, 0.003f); foreach (int s in Two) Block(s * (hx - 0.075f) - 0.012f, 0.2f, -hz + 0.08f, s * (hx - 0.075f) + 0.012f, 0.25f, hz - 0.08f, 0.003f);
        int[] team = [0, 0, 1, 0, 1, 0, 1, 1], men = [1, 2, 3, 5, 5, 3, 2, 1]; float[] apart = [0f, 0.25f, 0.19f, 0.116f, 0.116f, 0.19f, 0.25f, 0f]; Vector4[] shirt = [Rgb(200, 34, 40, 1.3f), Rgb(34, 74, 184, 1.3f)];
        for (int k = 0; k < 8; k++)
        {
            int s = team[k] == 0 ? -1 : 1, n = k; float free = MathF.Max(0.02f, (hz - t - 0.03f) - (men[k] - 1) / 2f * apart[k]) * 0.75f, slide = free * (2f * R(k, 111) - 1f); In(Roll(k == 5 ? 168f : 44f * (R(k, 112) - 0.5f)) * Move(-0.525f + 0.15f * k, axis, slide), () =>
            {
                On(Mat.Steel, Chrome); float near = s * (hz + 0.22f), far = -s * (hz + 0.17f); Bar(V(0f, 0f, near), V(0f, 0f, far), 0.0068f, 12); On(Mat.Rubber, Coal); Turned(V(0f, 0f, near - s * 0.02f), Z * s, 16, Soft(0.0015f, V(0.0068f, 0f), V(0.0145f, 0f), V(0.0165f, 0.012f), V(0.0145f, 0.034f), V(0.0165f, 0.058f), V(0.0145f, 0.082f), V(0.0165f, 0.104f), V(0.013f, 0.116f), V(0f, 0.117f))); Turned(V(0f, 0f, far + s * 0.004f), Z * -s, 12, V(0.0068f, -0.02f), V(0.0098f, -0.018f), V(0.0098f, 0.002f), V(0f, 0.004f));
                for (int i = 0; i < men[n]; i++) { float z = (i - (men[n] - 1) / 2f) * apart[n]; bool hurt = n == 4 && i == 2; On(Mat.Paint, shirt[team[n]]); Block(-0.0098f, -0.03f, z - 0.0138f, 0.0098f, 0.017f, z + 0.0138f, 0.0045f); On(Mat.Paint, Snowy); Block(-0.0085f, -0.052f, z - 0.0115f, 0.0085f, -0.029f, z + 0.0115f, 0.003f); if (!hurt) { On(Mat.Paint, Coal); Block(-0.012f, -0.077f, z - 0.0105f, 0.012f, -0.051f, z + 0.0105f, 0.004f); } On(Mat.Paint, Rgb(232, 188, 150, 1f)); m.Ball(P(0f, 0.0265f, z), 0.0112f, Few(12), Few(8)); Fine(() => { On(Mat.Paint, i % 2 == 0 ? Rgb(60, 40, 26) : Coal); Turned(0f, 0.0285f, z, 12, V(0.0118f, 0f), V(0.0108f, 0.0055f), V(0.006f, 0.0095f), V(0f, 0.0103f)); if (hurt) { On(Mat.Cloth, Snowy); Block(-0.0095f, -0.058f, z - 0.0125f, 0.0095f, -0.044f, z + 0.0125f, 0.002f); } }); }
            });
            // Bearings where the rod goes through the sides
            Fine(() => { On(Mat.Rubber, Rgb(30, 32, 38)); foreach (int e in Two) Turned(V(-0.525f + 0.15f * n, axis, e * hz), Z * e, 16, V(0.019f, 0f), V(0.017f, 0.007f), V(0.0068f, 0.009f)); });
        }
        // Beads to count with above each goal, a ball in play, whose it is
        Fine(() =>
        {
            foreach (int s in Two) { float x = s * (hx - t / 2f); On(Mat.Steel, Plated); Bar(V(x, rim + 0.03f, -0.17f), V(x, rim + 0.03f, 0.17f), 0.0024f, 7); foreach (int e in Two) Bar(V(x, rim - 0.002f, e * 0.17f), V(x, rim + 0.034f, e * 0.17f), 0.0038f, 8); On(Mat.Paint, shirt[s < 0 ? 0 : 1]); int scored = s < 0 ? 6 : 9; for (int k = 0; k < 10; k++) { float z = k < scored ? -0.158f + 0.0165f * k : 0.158f - 0.0165f * (9 - k); Turned(V(x, rim + 0.03f, z - 0.007f), Z, 14, V(0.003f, 0f), V(0.0105f, 0.0025f), V(0.012f, 0.007f), V(0.0105f, 0.0115f), V(0.003f, 0.014f)); } }
            On(Mat.Cloth, Rgb(244, 238, 222)); m.Ball(P(0.075f, field + 0.017f, -0.085f), 0.017f, 18, 11); Front("kicker", 0f, 0.7f, -hz - 0.0006f, 0.34f); Rear("kicker", 0f, 0.7f, hz + 0.0006f, 0.34f);
        });
    }
}
