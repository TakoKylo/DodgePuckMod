using System.Numerics;
using static Model;

/// <summary>What a school plays, vaults and climbs with.</summary>
sealed partial class Hall
{
    // ---- balls ----

    /// <summary>A ball around the origin.</summary>
    void Globe(Ball.Kind kind, float r, Vector4? tint = null)
    {
        On(Mat.Balls, tint ?? Vector4.One); int around = Few(r > 0.2f ? 36 : 28), rows = Few(r > 0.2f ? 20 : 16); Model.Corner C(int i, int j) { float u = i / (float)around, v = Math.Clamp(j / (float)rows, 0.0004f, 0.9996f); var d = Ball.Globe(u, v); return new(P(d * r), D(d), Ball.Place(kind, u, v)); }
        for (int j = 0; j < rows; j++) for (int i = 0; i < around; i++) { Model.Corner a = C(i, j), b = C(i + 1, j), c = C(i + 1, j + 1), d = C(i, j + 1); m.Quad(a, b, c, d, a.N + c.N); }
    }
    /// <summary>A ball that lies on something, turned any way.</summary>
    void Loose(Ball.Kind kind, float x, float y, float z, int seed, Vector4? tint = null, float r = 0f) { if (r <= 0f) r = Ball.Size(kind); In(Tip(360f * R(seed, 71)) * Roll(360f * R(seed, 72)) * Turn(360f * R(seed, 73)) * Move(x, y + r, z), () => Globe(kind, r, tint)); }

    static readonly int[] Two = { -1, 1 };
    static readonly Vector4 Lacquer = Rgb(214, 162, 100, 1.25f), Hide = Rgb(126, 72, 38, 1.2f), SchoolBlue = Rgb(52, 74, 132, 1.1f), MatBlue = Rgb(38, 78, 160, 1f);

    /// <summary>Wires crossing each other in a field between four corners, a way apart from the frame around it.</summary>
    void Wires(Vector3 o, Vector3 right, Vector3 up, int across, int high, float r, float off = 0f)
    {
        if (Rough) { across = Math.Max(2, across / 3); high = Math.Max(2, high / 2); r *= 1.5f; } var n = Vector3.Normalize(Vector3.Cross(up, right)) * off; int sides = Rough ? 3 : 5;
        for (int i = 1; i < across; i++) { var a = o + right * (i / (float)across); m.Rod(P(a), P(a + up), r, sides); } for (int j = 1; j < high; j++) { var a = o + up * (j / (float)high) + n; m.Rod(P(a), P(a + right), r, sides); }
    }

    /// <summary>A cage on wheels with dodgeballs in it, its lid thrown open. 1.64 wide, 1.1 deep.</summary>
    void BallCage(int seed)
    {
        const float w = 0.8f, d = 0.53f, y0 = 0.21f, y1 = 1.1f; foreach (int a in Two) foreach (int b in Two) Castor(a * (w - 0.07f), b * (d - 0.07f), 150f * R(seed + a * 3 + b, 11), b < 0);
        On(Mat.Paint, SchoolBlue); foreach (int a in Two) foreach (int b in Two) Bar(V(a * w, 0.145f, b * d), V(a * w, y1, b * d), 0.017f, 12); foreach (float y in new[] { 0.16f, y1 }) { foreach (int s in Two) { Bar(V(-w, y, s * d), V(w, y, s * d), 0.0165f, 12); Bar(V(s * w, y, -d), V(s * w, y, d), 0.0165f, 12); } }
        Fine(() => { On(Mat.Paint, SchoolBlue); foreach (int a in Two) foreach (int b in Two) { Turned(V(a * w, y1 + 0.012f, b * d), Y, 14, V(0.0185f, 0f), V(0.0185f, 0.012f), V(0.012f, 0.02f), V(0f, 0.021f)); Block(a * (w - 0.07f) - 0.055f, 0.142f, b * (d - 0.07f) - 0.05f, a * (w - 0.07f) + 0.055f, 0.147f, b * (d - 0.07f) + 0.05f, 0.001f); } });
        On(Mat.Wood, Ply); Block(-w + 0.012f, y0 - 0.034f, -d + 0.012f, w - 0.012f, y0, d - 0.012f, 0.002f); On(Mat.Steel, Alu); float h = y1 - y0; foreach (int s in Two) { Wires(V(-w, y0, s * d), X * (2f * w), Y * h, 20, 9, 0.0023f, 0.0044f); Wires(V(s * w, y0, -d), Z * (2f * d), Y * h, 13, 9, 0.0023f, 0.0044f); }
        // The lid leans back against nothing much: two chains hold it
        In(Tip(18f) * Move(0f, y1 + 0.02f, d + 0.012f), () => { On(Mat.Paint, SchoolBlue); foreach (int s in Two) Bar(V(s * w, 0f, 0f), V(s * w, 2f * d - 0.03f, 0f), 0.0125f, 10); foreach (float y in new[] { 0f, 2f * d - 0.03f }) Bar(V(-w, y, 0f), V(w, y, 0f), 0.0125f, 10); On(Mat.Steel, Alu); Wires(V(-w, 0f, 0f), X * (2f * w), Y * (2f * d - 0.03f), 20, 10, 0.0023f, 0.0044f); On(Mat.Steel, Plated); Panel(0f, 2f * d - 0.045f, 0.05f, 0.08f, 0.008f, -0.02f, -0.014f, 0.001f); });
        Fine(() =>
        {
            On(Mat.Steel, Plated); foreach (int s in Two) Pipe(0.0022f, 5, false, Smooth(7, V(s * (w - 0.01f), y1 + 0.55f, d + 0.19f), V(s * (w - 0.02f), y1 + 0.13f, d - 0.12f), V(s * w, y1 + 0.02f, 0.05f))); foreach (float x in new[] { -0.5f, 0.5f }) Turned(V(x - 0.045f, y1 + 0.02f, d + 0.012f), X, 14, V(0.0165f, 0f), V(0.0165f, 0.09f));
            // Its name, a padlock that hangs open, a sticker
            On(Mat.Paint, White); Panel(-0.36f, y1 - 0.12f, 0.42f, 0.1f, 0.006f, -d - 0.0115f, -d - 0.0085f, 0.0008f); Front("shelf 0", -0.36f, y1 - 0.12f, -d - 0.0118f, 0.4f); foreach (float x in new[] { -0.55f, -0.17f }) { On(Mat.Steel, Plated); Screw(x, y1 - 0.12f, -d - 0.0118f, -Z, 0.0045f, 8); } On(Mat.Steel, Brass); Panel(0.05f, y1 - 0.075f, 0.045f, 0.04f, 0.006f, -d - 0.034f, -d - 0.018f, 0.002f); On(Mat.Steel, Chrome); Pipe(0.0036f, 7, false, V(0.038f, y1 - 0.055f, -d - 0.026f), V(0.038f, y1 - 0.02f, -d - 0.026f), V(0.045f, y1 - 0.006f, -d - 0.026f), V(0.056f, y1 - 0.006f, -d - 0.026f), V(0.063f, y1 - 0.02f, -d - 0.026f), V(0.063f, y1 - 0.036f, -d - 0.026f));
        });
        Ball.Kind[] kind = [Ball.Kind.Dodge, Ball.Kind.Dodge, Ball.Kind.Blue, Ball.Kind.Dodge, Ball.Kind.Blue, Ball.Kind.Dodge, Ball.Kind.Dodge, Ball.Kind.Dodge]; for (int k = 0; k < 6; k++) Loose(kind[(k + seed) % 8], (k % 3 - 1) * 0.527f, y0, (k / 3 - 0.5f) * 0.52f, seed + k); foreach (int s in Two) Loose(s < 0 == (seed % 2 == 0) ? Ball.Kind.Duck : Ball.Kind.Dodge, s * 0.265f, y0 + 0.335f, 0f, seed + 9 + s);
    }

    /// <summary>Three shelves of two rails each on wheels, a different ball on every one. 1.5 wide.</summary>
    void BallRack(int seed)
    {
        const float w = 0.75f, d = 0.24f; foreach (int a in Two) foreach (int b in Two) Castor(a * (w - 0.04f), b * (d - 0.02f), 150f * R(seed + a * 3 + b, 12), b < 0, 0.8f);
        On(Mat.Paint, Rgb(196, 40, 40, 1.2f)); foreach (int a in Two) { Pipe(0.0165f, 12, false, Smooth(5, V(a * w, 0.115f, -d), V(a * w, 0.7f, -d + 0.01f), V(a * w, 1.38f, -0.1f), V(a * w, 1.46f, -0.06f), V(a * w, 1.48f, 0f), V(a * w, 1.46f, 0.06f), V(a * w, 1.38f, 0.1f), V(a * w, 0.7f, d - 0.01f), V(a * w, 0.115f, d))); Bar(V(a * w, 0.135f, -d), V(a * w, 0.135f, d), 0.013f, 10); } Bar(V(-w, 0.135f, d), V(w, 0.135f, d), 0.013f, 10);
        foreach (var (y, kind, count, gap) in new[] { (0.36f, Ball.Kind.Foot, 6, 0.085f), (0.76f, Ball.Kind.Volley, 6, 0.08f), (1.14f, Ball.Kind.Basket, 5, 0.09f) })
        {
            float r = Ball.Size(kind), lean = 0.03f; On(Mat.Paint, Rgb(196, 40, 40, 1.2f)); foreach (int s in Two) { float z = s * gap, yy = y + s * lean; Bar(V(-w, yy, z), V(w, yy, z), 0.0085f, 10); foreach (int a in Two) { float leg = MathF.Max(0.1f, d - (y > 0.7f ? (y - 0.7f) * 0.2f : 0f)); Bar(V(a * w, yy, z), V(a * w, yy, s * (leg - 0.012f)), 0.0075f, 8); } }
            // On both rods, the back one higher than the front one
            float apart = MathF.Sqrt(gap * gap + lean * lean), high = MathF.Sqrt(MathF.Max(0.0001f, (r + 0.0085f) * (r + 0.0085f) - apart * apart)), up = gap / apart * high; for (int k = 0; k < count; k++) { if (R(seed * 7 + k, (int)(y * 100f)) < 0.12f) continue; Loose(kind, -w + 0.02f + r + k * (2f * w - 0.04f - 2f * r) / (count - 1), y + up - r, -lean / apart * high, seed * 11 + k + (int)(y * 50f), null, r); }
        }
        Fine(() => { On(Mat.Paint, White); /* above the balls */ Panel(0f, 1.375f, 0.4f, 0.09f, 0.006f, -0.112f, -0.108f, 0.001f); Front("shelf 1", 0f, 1.375f, -0.1124f, 0.38f); On(Mat.Paint, Rgb(196, 40, 40, 1.2f)); Bar(V(-w, 1.37f, -0.1f), V(w, 1.37f, -0.1f), 0.0075f, 8); On(Mat.Rubber, Coal); foreach (int a in Two) for (int k = 0; k < 6; k++) Turned(V(a * w, 1.482f, 0f), Y, 12, V(0.018f, 0f), V(0.018f, 0f)); });
    }

    /// <summary>A pump with its foot plate, a dial, and a hose with a needle on it.</summary>
    void Pump() => Fine(() =>
    {
        On(Mat.Paint, Coal); Block(-0.1f, 0f, -0.035f, 0.1f, 0.014f, 0.035f, 0.004f); Turned(0f, 0.014f, 0f, 20, Soft(0.004f, V(0.034f, 0f), V(0.03f, 0.03f), V(0.022f, 0.05f))); On(Mat.Steel, Rgb(60, 120, 190, 1.2f)); Turned(0f, 0.03f, 0f, 22, V(0.0185f, 0f), V(0.0185f, 0.42f)); On(Mat.Paint, Coal); Turned(0f, 0.445f, 0f, 20, Soft(0.002f, V(0f, 0f), V(0.023f, 0f), V(0.023f, 0.03f), V(0f, 0.03f))); On(Mat.Steel, Chrome); Bar(V(0f, 0.47f, 0f), V(0f, 0.61f, 0f), 0.006f, 10); On(Mat.Wood, Rgb(150, 92, 48, 1.3f)); Turned(V(-0.12f, 0.62f, 0f), X, 16, Soft(0.004f, V(0f, 0f), V(0.012f, 0f), V(0.0155f, 0.05f), V(0.013f, 0.12f), V(0.0155f, 0.19f), V(0.012f, 0.24f), V(0f, 0.24f)));
        In(Tip(28f) * Move(0f, 0.07f, -0.04f), () => { On(Mat.Paint, Coal); Turned(V(0f, 0f, 0.02f), -Z, 24, Soft(0.002f, V(0f, 0f), V(0.029f, 0f), V(0.029f, 0.02f), V(0.026f, 0.021f))); Coin("gauge", V(0f, 0f, -0.0005f), X, Y, 0.0262f); }); On(Mat.Rubber, Coal); Cable(0.0042f, 8, V(0.02f, 0.05f, 0f), V(0.08f, 0.09f, 0.01f), V(0.17f, 0.03f, -0.03f), V(0.22f, 0.0045f, -0.13f), V(0.16f, 0.0045f, -0.24f), V(0.03f, 0.0045f, -0.22f)); On(Mat.Steel, Brass); Bar(V(0.03f, 0.0055f, -0.22f), V(-0.005f, 0.0055f, -0.212f), 0.0055f, 8); Bar(V(-0.005f, 0.0055f, -0.212f), V(-0.04f, 0.0045f, -0.204f), 0.0013f, 6);
    });

    /// <summary>Four boards that lean in, as the sides of a box without a lid: half its width and depth below and above.</summary>
    void Leaning(float y0, float y1, float hx0, float hz0, float hx1, float hz1)
    {
        Vector3 A(float x, float z) => P(x * hx0, y0, z * hz0); Vector3 B(float x, float z) => P(x * hx1, y1, z * hz1);
        m.Flat(A(-1, -1), B(-1, -1), B(1, -1), A(1, -1), D(V(0f, hz0 - hz1, -(y1 - y0)))); m.Flat(A(1, 1), B(1, 1), B(-1, 1), A(-1, 1), D(V(0f, hz0 - hz1, y1 - y0))); m.Flat(A(-1, 1), B(-1, 1), B(-1, -1), A(-1, -1), D(V(-(y1 - y0), hx0 - hx1, 0f))); m.Flat(A(1, -1), B(1, -1), B(1, 1), A(1, 1), D(V(y1 - y0, hx0 - hx1, 0f)));
    }

    /// <summary>A vaulting box: five storeys that fit into each other, the top one under leather. It is 1.5 long, along x.</summary>
    void VaultingBox(int seed)
    {
        const float step = 0.21f; float Half(float y) => 0.385f - 0.2f * y / 1.1f; float Long(float y) => 0.78f - 0.09f * y / 1.1f; foreach (int a in Two) foreach (int b in Two) { On(Mat.Rubber, Coal); Disc(V(a * 0.7f, 0f, b * 0.31f), Y, 0.024f, 0.014f, 0.003f, 14); }
        for (int k = 0; k < 4; k++)
        {
            float y0 = 0.014f + k * step + (k > 0 ? 0.003f : 0f), y1 = 0.014f + (k + 1) * step; On(Mat.Wood, Vary(Lacquer, seed * 5 + k, 15, 0.07f)); Leaning(y0, y1, Long(y0), Half(y0), Long(y1), Half(y1)); On(Mat.Rubber, Rgb(20, 14, 10)); if (k > 0) Leaning(y0 - 0.003f, y0, Long(y0) - 0.004f, Half(y0) - 0.004f, Long(y0) - 0.004f, Half(y0) - 0.004f);
            On(Mat.Wood, Dim(Lacquer, 0.8f)); Block(-Long(y1), y1 - 0.001f, -Half(y1), Long(y1), y1, Half(y1), 0f, Model.Side.Top); if (k == 0) Block(-Long(y0), y0, -Half(y0), Long(y0), y0 + 0.001f, Half(y0), 0f, Model.Side.Bottom); int n = k;
            Fine(() =>
            {
                float mid = (y0 + y1) / 2f, lean = MathF.Atan2(Long(y0) - Long(y1), y1 - y0) * 180f / MathF.PI, tilt = MathF.Atan2(Half(y0) - Half(y1), y1 - y0) * 180f / MathF.PI;
                // A hole to lift it by at both ends, finger joints at the corners, its number
                foreach (int s in Two) In(Tip(lean) * Turn(s < 0 ? 90f : -90f) * Move(s * Long(mid), mid, 0f), () => { On(Mat.Rubber, Rgb(12, 9, 7)); Panel(0f, 0.012f, 0.15f, 0.042f, 0.021f, -0.0006f, 0f, 0f, false); On(Mat.Wood, Dim(Lacquer, 0.72f)); Pipe(0.0035f, 6, true, Rounded(0.15f, 0.042f, 0.021f, 5).Select(q => V(q.X, q.Y + 0.012f, -0.0006f)).ToArray()); foreach (int e in Two) for (int j = 0; j < 5; j++) if (j % 2 == 0) { On(Mat.Wood, Dim(Lacquer, 0.66f)); float yy = -step / 2f + 0.012f + j * step / 5f; Block(e * (Half(mid) - 0.022f) - (e > 0 ? 0f : 0.016f), yy, -0.0005f, e * (Half(mid) - 0.022f) + (e > 0 ? 0.016f : 0f), yy + step / 5f - 0.003f, 0f, 0f, Model.Side.Back); } });
                foreach (int s in Two) In(Tip(tilt) * Turn(s < 0 ? 0f : 180f) * Move(0f, mid, s * Half(mid)), () => { Number(n + 1, V(-0.6f, 0f, -0.0009f), X, Y, 0.1f); On(Mat.Steel, Plated); foreach (float x in new[] { -0.71f, 0.71f }) foreach (float y in new[] { -0.06f, 0.06f }) Screw(x, y, 0f, -Z, 0.0055f, 8); });
            });
        }
        // The top: a frame, padded, its leather held by a row of nails
        float top = 0.014f + 4f * step; On(Mat.Wood, Lacquer); Leaning(top + 0.003f, top + 0.1f, Long(top), Half(top), Long(top + 0.1f), Half(top + 0.1f)); float hx = Long(top + 0.1f) + 0.004f, hz = Half(top + 0.1f) + 0.004f; On(Mat.Paint, Hide with { W = 1.55f }); Loft(Rounded(2f * hz, 0.16f, 0.07f, 6), 14, t => { float e = MathF.Abs(2f * t - 1f), k = e > 0.86f ? MathF.Sqrt(MathF.Max(0.02f, 1f - MathF.Pow((e - 0.86f) / 0.14f, 2f))) : 1f; return (V(hx * (2f * t - 1f), top + 0.145f - 0.006f * MathF.Cos(e * 2f) - 0.03f * (1f - k), 0f), Z * (0.9f + 0.1f * k), Y * (0.55f + 0.45f * k)); });
        Fine(() => { On(Mat.Steel, Brass); foreach (int s in Two) { for (int k = 0; k < 30; k++) Turned(V(-hx + 0.02f + k * (2f * hx - 0.04f) / 29f, top + 0.085f, s * (Half(top + 0.085f) + 0.0005f)), V(0f, 0.2f, s), 6, V(0.0052f, 0f), V(0.004f, 0.0026f), V(0f, 0.0034f)); for (int k = 0; k < 7; k++) Turned(V(s * (Long(top + 0.085f) + 0.0005f), top + 0.085f, -0.15f + k * 0.05f), V(s, 0.2f, 0f), 6, V(0.0052f, 0f), V(0.004f, 0.0026f), V(0f, 0.0034f)); } On(Mat.Paint, Dim(Hide, 0.6f)); foreach (int s in Two) Band(Y, 0.02f, 0.002f, false, V(-hx, top + 0.085f, s * (Half(top + 0.085f) + 0.0004f)), V(hx, top + 0.085f, s * (Half(top + 0.085f) + 0.0004f))); Small("s mat", V(0.45f, top + 0.045f, -Half(top + 0.045f) - 0.001f), X, V(0f, 1f, 0.18f), 0.14f); });
    }

    /// <summary>A springboard: bent plywood with carpet on it over a flat board, springs between the two. One runs onto it from -z.</summary>
    void Springboard()
    {
        const float w = 0.6f; float At(float t) => 0.034f + 0.19f * MathF.Pow(MathF.Max(t, 0f), 1.45f) + 0.012f * MathF.Sin(t * 3.1f); Vector3 Way(float t) => V(0f, At(t), -0.6f + 1.2f * t); Vector3 Up(float t) { var d = Vector3.Normalize(Way(t + 0.01f) - Way(t - 0.01f)); return V(0f, d.Z, -d.Y); }
        On(Mat.Wood, Lacquer); Block(-w / 2f, 0.008f, -0.56f, w / 2f, 0.026f, 0.6f, 0.004f); Loft(Rounded(w, 0.02f, 0.006f, 2), 16, t => (Way(t), X, Up(t))); On(Mat.Cloth, Rgb(30, 74, 150)); Loft(Rounded(w - 0.05f, 0.007f, 0.003f, 2), 16, t => (Way(0.03f + 0.93f * t) + Up(t) * 0.0125f, X, Up(0.03f + 0.93f * t))); foreach (int a in Two) foreach (float z in new[] { -0.5f, 0.05f, 0.54f }) { On(Mat.Rubber, Coal); Block(a * 0.24f - 0.03f, 0f, z - 0.025f, a * 0.24f + 0.03f, 0.009f, z + 0.025f, 0.002f); }
        On(Mat.Wood, Lacquer); In(Turn(180f) * Move(0f, 0f, 0.6f), () => Panel(0f, 0.1195f, w - 0.02f, 0.187f, 0.008f, -0.006f, 0.006f, 0.003f));
        On(Mat.Steel, Chrome); foreach (float x in new[] { -0.22f, -0.075f, 0.075f, 0.22f }) foreach (float t in new[] { 0.62f, 0.84f }) { var p = Way(t); if (Rough) Bar(V(x, 0.026f, p.Z), V(x, p.Y - 0.01f, p.Z), 0.02f, 8); else Coil(0.021f, 0.0036f, 6, V(x, 0.03f, p.Z), V(x, (p.Y + 0.02f) / 2f, p.Z), V(x, p.Y - 0.013f, p.Z)); }
        Fine(() => { foreach (float t in new[] { 0.35f, 0.62f, 0.9f }) foreach (float x in new[] { -0.265f, 0.265f }) { On(Mat.Steel, Plated); var p = Way(t) + Up(t) * 0.0165f; Turned(V(x * 1.0f, p.Y, p.Z), Up(t), 12, V(0.011f, 0f), V(0.01f, 0.0022f), V(0f, 0.003f)); } On(Mat.Cloth, Snowy); Band(X, w - 0.055f, 0.0012f, false, Enumerable.Range(0, 3).Select(k => Way(0.82f + 0.02f * k) + Up(0.82f) * 0.0172f).ToArray()); In(Turn(180f) * Move(0f, 0f, 0.6f), () => { Front("s mat", -0.16f, 0.135f, -0.0065f, 0.14f); Number(5, V(0.18f, 0.135f, -0.0065f), X, Y, 0.075f); }); });
    }

    /// <summary>What one jumps over with straddled legs: leather on four legs that can be drawn out.</summary>
    void Buck()
    {
        const float h = 1.18f; On(Mat.Paint, Hide with { W = 1.55f }); Loft(Rounded(0.34f, 0.3f, 0.12f, 7), 16, t => { float e = 2f * t - 1f, k = MathF.Pow(MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(e), 5f)), 0.42f); return (V(0.31f * e, h - 0.01f * e * e, 0f), Z * (0.25f + 0.75f * k), Y * (0.25f + 0.75f * k)); });
        foreach (int a in Two) foreach (int b in Two)
        {
            Vector3 top = V(a * 0.2f, h - 0.13f, b * 0.09f), foot = V(a * 0.34f, 0.02f, b * 0.33f), way = Vector3.Normalize(foot - top); float all = (foot - top).Length(); On(Mat.Paint, SchoolBlue); Bar(top, top + way * 0.58f, 0.021f, 14); On(Mat.Steel, Chrome); Bar(top + way * 0.56f, foot, 0.0155f, 12); On(Mat.Rubber, Coal); Turned(foot + way * 0.018f, -way, 14, Soft(0.004f, V(0f, 0f), V(0.027f, 0f), V(0.024f, 0.05f), V(0.0165f, 0.058f)));
            Fine(() => { On(Mat.Paint, SchoolBlue); Turned(top + way * 0.55f, way, 16, V(0.021f, 0f), V(0.0265f, 0.003f), V(0.0265f, 0.036f), V(0.0165f, 0.04f)); On(Mat.Rubber, Coal); var side = Vector3.Normalize(V(a, 0f, 0f)); Bar(top + way * 0.57f, top + way * 0.57f + side * 0.045f, 0.0045f, 7); Ridged(top + way * 0.57f + side * 0.04f, side, 0.0165f, 0.02f, 12, 0.002f); On(Mat.Rubber, Rgb(14, 14, 16)); for (int k = 0; k < 6; k++) Turned(top + way * (0.64f + 0.055f * k) + Vector3.Normalize(Vector3.Cross(way, X)) * -0.0156f, -Vector3.Normalize(Vector3.Cross(way, X)), 10, V(0.0045f, 0f), V(0f, 0.0002f)); });
        }
        On(Mat.Paint, SchoolBlue); Block(-0.24f, h - 0.165f, -0.11f, 0.24f, h - 0.14f, 0.11f, 0.004f); Fine(() => { On(Mat.Paint, Dim(Hide, 0.55f)); foreach (float x in new[] { -0.17f, 0.17f }) Pipe(0.0032f, 6, true, Enumerable.Range(0, 28).Select(k => { var q = Rounded(0.346f, 0.306f, 0.122f, 6)[k]; return V(x, h + q.Y, q.X); }).ToArray()); On(Mat.Paint, Hide); foreach (int s in Two) Band(Y, 0.028f, 0.004f, false, V(s * 0.3f, h + 0.02f, -0.06f), V(s * 0.345f, h + 0.0f, -0.04f), V(s * 0.352f, h - 0.005f, 0f), V(s * 0.345f, h, 0.04f), V(s * 0.3f, h + 0.02f, 0.06f)); Small("s mat", V(0f, h - 0.06f, -0.1712f), X, Y, 0.12f); });
    }

    /// <summary>Two wooden rails on four posts, 3 long along x.</summary>
    void ParallelBars()
    {
        const float h = 1.62f, gap = 0.25f, post = 0.98f; foreach (int b in Two)
        {
            On(Mat.Wood, Lacquer with { W = 1.5f }); Cut(Rounded(0.042f, 0.052f, 0.0205f, 6), P(0f, h, b * gap), D(Z), D(Y), D(X), -1.5f, 1.5f, 0.008f, true, true); Fine(() => { On(Mat.Paint, Snowy); foreach (float x in new[] { -0.5f, 0.2f, 0.75f }) Cut(Rounded(0.0428f, 0.0528f, 0.021f, 6), P(x, h, b * gap), D(Z), D(Y), D(X), 0f, 0.07f, 0f, false, false); });
            On(Mat.Paint, SchoolBlue); Block(-post - 0.22f, 0.012f, b * 0.47f - 0.032f, post + 0.22f, 0.082f, b * 0.47f + 0.032f, 0.006f); foreach (int a in Two)
            {
                On(Mat.Rubber, Coal); Block(a * (post + 0.16f) - 0.045f, 0f, b * 0.47f - 0.034f, a * (post + 0.16f) + 0.045f, 0.013f, b * 0.47f + 0.034f, 0.003f); On(Mat.Paint, SchoolBlue); Turned(a * post, 0.08f, b * 0.47f, 18, V(0.052f, 0f), V(0.05f, 0.03f), V(0.031f, 0.05f), V(0.029f, 0.86f), V(0.034f, 0.87f), V(0.034f, 0.91f), V(0.024f, 0.915f)); On(Mat.Steel, Chrome); Bar(V(a * post, 0.99f, b * 0.47f), V(a * post, h - 0.17f, b * 0.47f), 0.021f, 14);
                // An arm carries the rail, on a joint so that it can give
                On(Mat.Paint, SchoolBlue); Pipe(0.0185f, 12, false, Smooth(5, V(a * post, h - 0.19f, b * 0.47f), V(a * post, h - 0.115f, b * 0.46f), V(a * post, h - 0.085f, b * 0.39f), V(a * post, h - 0.078f, b * 0.3f), V(a * post, h - 0.066f, b * gap))); Block(a * post - 0.045f, h - 0.072f, b * gap - 0.012f, a * post + 0.045f, h - 0.02f, b * gap + 0.012f, 0.003f);
                Fine(() => { On(Mat.Steel, Plated); foreach (int s in Two) Turned(V(a * post + s * 0.028f, h - 0.045f, b * gap - b * 0.012f), Z * -b, 6, V(0.0085f, 0f), V(0.0085f, 0f), V(0.0085f, 0.006f), V(0f, 0.0065f)); On(Mat.Rubber, Coal); Bar(V(a * post, 0.965f, b * 0.5f), V(a * post, 0.965f, b * 0.56f), 0.005f, 8); m.Ball(P(a * post, 0.965f, b * 0.57f), 0.017f, 12, 8); for (int k = 0; k < 7; k++) { On(Mat.Rubber, Rgb(14, 14, 16)); Turned(V(a * post, 1.02f + 0.05f * k, b * 0.4915f), Z * b, 8, V(0.0042f, 0f), V(0f, 0.0002f)); } });
            }
        }
        On(Mat.Paint, SchoolBlue); foreach (int a in Two) Block(a * post - 0.03f, 0.02f, -0.45f, a * post + 0.03f, 0.07f, 0.45f, 0.005f); Fine(() => { foreach (int a in Two) { On(Mat.Rubber, Coal); foreach (int b in Two) { Turned(V(a * (post + 0.1f) - 0.014f, 0.05f, b * 0.35f), X, 18, Soft(0.004f, V(0f, 0f), V(0.043f, 0f), V(0.043f, 0.028f), V(0f, 0.028f))); } } Small("s mat", V(0f, 0.047f, -0.5026f), X, Y, 0.15f); });
    }

    /// <summary>A low beam to keep one's balance on, 4 long along x.</summary>
    void LowBeam()
    {
        const float h = 0.36f; On(Mat.Cloth, Rgb(196, 160, 112)); Cut(Rounded(0.1f, 0.14f, 0.022f, 5), P(0f, h - 0.07f, 0f), D(Z), D(Y), D(X), -2f, 2f, 0.004f, false, false); foreach (int a in Two) { On(Mat.Paint, Hide); Cut(Rounded(0.104f, 0.144f, 0.023f, 5), P(a * 2f, h - 0.07f, 0f), D(Z), D(Y), D(X) * a, -0.05f, 0.008f, 0.004f, true, true); On(Mat.Paint, SchoolBlue); Block(a * 1.45f - 0.035f, 0.19f, -0.045f, a * 1.45f + 0.035f, h - 0.135f, 0.045f, 0.004f); foreach (int b in Two) { Strip(V(a * 1.45f, 0.2f, b * 0.02f), V(a * 1.45f, 0.03f, b * 0.27f), 0.045f, 0.045f, 0.005f); On(Mat.Rubber, Coal); Block(a * 1.45f - 0.035f, 0f, b * 0.27f - 0.04f, a * 1.45f + 0.035f, 0.02f, b * 0.27f + 0.04f, 0.004f); On(Mat.Paint, SchoolBlue); } }
        Fine(() => { On(Mat.Cloth, Rgb(120, 92, 60)); foreach (int s in Two) Pipe(0.0016f, 4, false, V(-1.95f, h - 0.125f, s * 0.0505f), V(1.95f, h - 0.125f, s * 0.0505f)); On(Mat.Cloth, Crimson); Block(-0.025f, h, -0.034f, 0.025f, h + 0.0008f, 0.034f, 0f, Model.Side.Top); foreach (int a in Two) { On(Mat.Steel, Plated); foreach (int s in Two) Turned(V(a * 1.45f + s * 0.018f, 0.21f, -0.045f), -Z, 6, V(0.007f, 0f), V(0.007f, 0f), V(0.007f, 0.005f), V(0f, 0.0055f)); } Small("s mat", V(1.1f, h - 0.07f, -0.0508f), X, Y, 0.13f); });
    }
}
