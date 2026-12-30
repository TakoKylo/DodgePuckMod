using System.Numerics;

/// <summary>What lies on tables: screens, papers, bottles, pens, prizes.</summary>
sealed partial class Hall
{
    static readonly Vector4 Coal = Rgb(22, 23, 26, 0.8f), Soot = Rgb(34, 36, 40, 0.8f), Graphite = Rgb(58, 61, 66, 0.9f), Silver = Rgb(188, 192, 198, 1.1f), Chrome = Rgb(206, 210, 216, 1.35f), Lens = Rgb(8, 10, 16, 2f), Moss = Rgb(12, 74, 44), Skin = Rgb(246, 244, 236);

    /// <summary>The table that things are being put on: its frame, how high it is, and how far away its far edge.</summary>
    (Matrix4x4 frame, float high, float far)? desk;

    /// <summary>A cable from something on a table: it runs on to the far edge and down behind it.</summary>
    void Lead(float r, params Vector3[] through)
    {
        if (Rough) return; if (desk is not { } table) { Cable(r, 6, through); return; }
        Matrix4x4.Invert(table.frame, out var back); var line = through.Select(p => Vector3.Transform(P(p), back)).ToList(); Vector3 last = line[^1], way = last - line[^2]; float left = table.far - last.Z, top = table.high + r, x = last.X + Math.Clamp(way.X / MathF.Max(0.03f, MathF.Abs(way.Z)), -0.6f, 0.6f) * MathF.Min(0.2f, MathF.Max(0f, left)) * 0.5f;
        if (left > 0.16f) line.Add(V(last.X * 0.4f + x * 0.6f + 0.02f, top, last.Z + left * 0.5f)); if (left > 0.05f) line.Add(V(x, top, table.far - 0.03f)); line.AddRange([V(x, top - 0.001f, table.far + 0.001f), V(x + 0.002f, top - 0.022f, table.far + r + 0.003f), V(x + 0.001f, top - 0.05f, table.far - 0.006f), V(x, top - 0.085f, table.far - 0.045f)]);
        Within(table.frame, () => Cable(r, 6, line.ToArray()));
    }

    // ---- screens and keys ----

    /// <summary>Keys as raised caps. u: the size of one.</summary>
    void Keys((float x, float y, float w, float h, string text)[] keys, string picture, float wide, float high, float x0, float y0, float z0, float u, float up)
    {
        var uv = art.Small(picture); foreach (var (kx, ky, kw, kh, _) in keys)
        {
            const float gap = 0.0011f, lean = 0.0012f; float a = x0 + (kx - kw / 2f) * u + gap, b = x0 + (kx + kw / 2f) * u - gap, c = z0 + (ky - kh / 2f) * u + gap, d = z0 + (ky + kh / 2f) * u - gap, top = y0 + up; Vector3 A = P(a, y0, c), B = P(b, y0, c), C = P(b, y0, d), E = P(a, y0, d), a1 = P(a + lean, top, c + lean), b1 = P(b - lean, top, c + lean), c1 = P(b - lean, top, d - lean), e1 = P(a + lean, top, d - lean);
            On(Mat.Paint, Coal); m.Flat(A, B, b1, a1, D(V(0f, 0.6f, -1f))); m.Flat(B, C, c1, b1, D(V(1f, 0.6f, 0f))); m.Flat(C, E, e1, c1, D(V(0f, 0.6f, 1f))); m.Flat(E, A, a1, e1, D(V(-1f, 0.6f, 0f)));
            Vector2 T(float x, float z) => new(uv.X + (uv.Z - uv.X) * (x - x0) / (wide * u), uv.Y + (uv.W - uv.Y) * (z - z0) / (high * u)); var n = D(Y); On(Mat.Small); m.Quad(new(a1, n, T(a + lean, c + lean)), new(b1, n, T(b - lean, c + lean)), new(c1, n, T(b - lean, d - lean)), new(e1, n, T(a + lean, d - lean)), n);
        }
    }

    void Laptop(string screen, Vector4 color, string sticker = null, float lean = 18f)
    {
        const float w = 0.345f, d = 0.238f; On(Mat.Paint, color); Plate(0f, 0f, w, d, 0.012f, 0.003f, 0.0155f, 0.003f);
        Fine(() =>
        {
            Keys(Keyboard.Main, "keys", Keyboard.Wide, Keyboard.High, -0.1425f, 0.0152f, -0.016f, 0.019f, 0.0016f); On(Mat.Paint, Coal); Plate(0f, 0.0382f, 0.289f, 0.112f, 0.004f, 0.0150f, 0.01565f, 0f, false); Plate(0f, -0.069f, 0.1125f, 0.0725f, 0.006f, 0.0150f, 0.01560f, 0f, false); On(Mat.Paint, color * new Vector4(0.86f, 0.86f, 0.86f, 1.1f)); Plate(0f, -0.069f, 0.111f, 0.071f, 0.005f, 0.0150f, 0.01575f, 0f, false);
            On(Mat.Rubber, Coal); foreach (var (x, z, l) in new[] { (-1f, 0.085f, 0.009f), (-1f, 0.066f, 0.009f), (-1f, 0.04f, 0.0045f), (1f, 0.085f, 0.013f), (1f, 0.055f, 0.013f), (1f, 0.03f, 0.02f) }) Block(x * (w / 2f + 0.0003f), 0.0065f, z - l / 2f, x * (w / 2f - 0.002f), 0.0115f, z + l / 2f); foreach (float x in new[] { -0.15f, 0.15f }) foreach (float z in new[] { -0.1f, 0.1f }) Disc(V(x, 0f, z), Y, 0.007f, 0.004f, 0.001f, 10);
            Bar(V(-0.13f, 0.0165f, d / 2f - 0.004f), V(0.13f, 0.0165f, d / 2f - 0.004f), 0.0048f, 10); foreach (int s in new[] { -1, 1 }) OnTop(0.0155f, () => { for (int k = 0; k < 9; k++) Block(s * 0.1575f - 0.006f, -0.008f + k * 0.0115f, -0.0002f, s * 0.1575f + 0.006f, -0.0055f + k * 0.0115f, 0f, 0f, Model.Side.Back); }); if (sticker != null) { Lying(sticker, 0.118f, 0.0158f, -0.082f, 0.05f, -8f); }
            On(Mat.Rubber, Coal); Bar(V(-w / 2f - 0.0005f, 0.009f, 0.085f), V(-w / 2f - 0.02f, 0.009f, 0.085f), 0.0042f, 10); Lead(0.0019f, V(-w / 2f - 0.019f, 0.009f, 0.085f), V(-w / 2f - 0.04f, 0.0035f, 0.092f), V(-w / 2f - 0.055f, 0.0019f, 0.14f), V(-w / 2f - 0.03f, 0.0019f, 0.23f));
        });
        In(Tip(lean) * Move(0f, 0.0165f, d / 2f - 0.004f), () =>
        {
            On(Mat.Paint, color); Panel(0f, 0.118f, w, 0.23f, 0.012f, 0f, 0.0055f, 0.002f); On(Mat.Paint, Rgb(10, 11, 13, 1.7f)); Panel(0f, 0.118f, w - 0.006f, 0.224f, 0.01f, -0.0005f, 0.001f, 0f, false); Front(screen, 0f, 0.121f, -0.0008f, 0.326f, 0.85f);
            Fine(() => { On(Mat.Paint, Lens); Disc(V(0f, 0.2262f, -0.0005f), -Z, 0.0024f, 0.0004f, 0.0002f, 10); Led(0.012f, 0.2262f, -0.0005f, -Z, 0.0009f, Rgb(120, 255, 150)); On(Mat.Paint, Snowy); Coin("flag", V(0f, 0.125f, 0.0058f), -X, Y, 0.026f); if (sticker != null) { Rear("s tour", -0.09f, 0.06f, 0.0058f, 0.07f); Rear("s slide", 0.1f, 0.18f, 0.0058f, 0.075f); } });
        });
    }
    static readonly Vector4 Snowy = Rgb(244, 246, 248, 1.2f);

    /// <summary>A monitor on its foot. w: the width of its picture.</summary>
    void Monitor(string picture, float w = 0.55f, string note = null, float lean = 6f, float up = 0.13f)
    {
        float h = w / art.SmallAspect(picture), middle = up + h / 2f; On(Mat.Paint, Coal); Plate(0f, 0.03f, 0.25f, 0.19f, 0.03f, 0f, 0.013f, 0.005f); Block(-0.032f, 0.012f, 0.06f, 0.032f, middle + 0.05f, 0.078f, 0.006f);
        In(Tip(lean) * Move(0f, middle, 0.03f), () =>
        {
            On(Mat.Paint, Coal); Panel(0f, -0.004f, w + 0.018f, h + 0.026f, 0.006f, 0f, 0.014f, 0.003f); Panel(0f, 0f, w * 0.8f, h * 0.76f, 0.03f, 0.013f, 0.044f, 0.018f); Front(picture, 0f, 0.004f, -0.0006f, w, 0.9f);
            Fine(() =>
            {
                In(Turn(180f) * Move(0f, 0f, 0f), () => { Slits(-w * 0.32f, h * 0.2f, w * 0.32f, h * 0.31f, -0.0443f, 34); Slits(-w * 0.25f, -h * 0.33f, w * 0.05f, -h * 0.29f, -0.0443f, 12); On(Mat.Paint, Soot); Panel(0f, 0f, 0.11f, 0.11f, 0.008f, -0.05f, -0.043f, 0.002f); On(Mat.Steel, Plated); foreach (float x in new[] { -0.045f, 0.045f }) foreach (float y in new[] { -0.045f, 0.045f }) Screw(x, y, -0.05f, -Z, 0.0042f); Front("rating", w * 0.27f, -h * 0.25f, -0.0445f, 0.07f); Front("s code", -w * 0.29f, 0.0f, -0.0445f, 0.05f); });
                Led(w / 2f - 0.012f, -h / 2f - 0.0095f, 0f, -Z, 0.0014f, Rgb(110, 255, 140)); On(Mat.Steel, Plated); Block(-0.02f, -h / 2f - 0.0115f, -0.0006f, 0.02f, -h / 2f - 0.0065f, 0.001f); On(Mat.Rubber, Coal); for (int k = 0; k < 4; k++) Block(w / 2f - 0.05f - k * 0.013f, -h / 2f - 0.0185f, 0.004f, w / 2f - 0.042f - k * 0.013f, -h / 2f - 0.0165f, 0.009f);
                if (note != null) In(Roll(-5f) * Move(-w / 2f + 0.05f, h / 2f - 0.02f, -0.0012f), () => Front(note, 0f, 0f, 0f, 0.075f)); On(Mat.Rubber, Coal); Cable(0.0035f, 6, V(-0.06f, -h * 0.3f, 0.044f), V(-0.06f, -h * 0.42f, 0.075f), V(-0.02f, -h * 0.55f, 0.07f)); Cable(0.003f, 6, V(0.03f, -h * 0.3f, 0.044f), V(0.035f, -h * 0.4f, 0.07f), V(0.012f, -h * 0.55f, 0.068f));
            });
        });
        Fine(() => { On(Mat.Rubber, Coal); In(Turn(0f), () => { Panel(0f, up * 0.62f, 0.028f, 0.034f, 0.012f, 0.0595f, 0.0785f); Lead(0.0036f, V(-0.01f, up * 0.66f, 0.07f), V(-0.012f, up * 0.4f, 0.1f), V(-0.03f, 0.012f, 0.14f), V(-0.06f, 0.0036f, 0.2f)); Lead(0.003f, V(0.01f, up * 0.66f, 0.07f), V(0.014f, up * 0.36f, 0.105f), V(0.02f, 0.01f, 0.15f), V(0.0f, 0.003f, 0.21f)); }); });
    }

    void Mouse(Vector4 color)
    {
        On(Mat.Paint, color); float Wide(float v) => 0.0315f * MathF.Pow(MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(2f * v - 1f), 3.2f)), 0.42f) * (1f - 0.1f * MathF.Sin(v * MathF.PI)); float High(float v) => 0.034f * MathF.Pow(MathF.Max(0f, MathF.Sin(MathF.PI * MathF.Pow(v, 1.12f) * 0.985f + 0.02f)), 0.62f);
        m.Sheet(12, 12, (u, v) => { float a = (u - 0.5f) * MathF.PI, k = MathF.Max(0f, MathF.Cos(a)); return P(MathF.Sin(a) * Wide(v), 0.0015f + High(v) * MathF.Pow(k, 0.62f), 0.054f - 0.108f * (1f - v) + 0.0f); }, new(0.1f, 0.1f)); On(Mat.Rubber, Rgb(10, 10, 12)); float Top(float v) => 0.0017f + High(v); Pipe(0.0007f, 4, false, Enumerable.Range(0, 7).Select(k => { float v = 0.42f + k * 0.55f / 6f; return V(0f, Top(v), -0.054f + 0.108f * v); }).ToArray());
        On(Mat.Rubber, Graphite); Turned(V(-0.0035f, Top(0.78f) - 0.0055f, -0.054f + 0.108f * 0.78f), X, 14, Soft(0.001f, V(0f, 0f), V(0.0085f, 0f), V(0.0085f, 0.007f), V(0f, 0.007f))); On(Mat.Rubber, Coal); Lead(0.0018f, V(0f, 0.008f, 0.053f), V(0.003f, 0.003f, 0.08f), V(-0.02f, 0.002f, 0.14f), V(0.02f, 0.002f, 0.22f));
    }

    void Tablet(string picture)
    {
        In(Tip(38f) * Move(0f, 0.004f, -0.05f), () => { On(Mat.Paint, Graphite); Panel(0f, 0.095f, 0.262f, 0.19f, 0.012f, 0f, 0.007f, 0.002f); On(Mat.Paint, Rgb(10, 11, 13, 1.7f)); Panel(0f, 0.095f, 0.258f, 0.186f, 0.011f, -0.0004f, 0.001f, 0f, false); Front(picture, 0f, 0.095f, -0.0008f, 0.238f, 0.8f); Fine(() => { On(Mat.Paint, Lens); Disc(V(0.124f, 0.095f, -0.0004f), -Z, 0.002f, 0.0003f, 0.0001f, 8); }); });
        On(Mat.Rubber, Navy); In(Tip(-62f) * Move(0f, 0.004f, 0.145f), () => Panel(0f, 0.0745f, 0.2f, 0.149f, 0.008f, 0f, 0.003f, 0.001f)); Block(-0.1f, 0f, -0.06f, 0.1f, 0.004f, 0.15f, 0.001f);
    }

    void Phone(string picture) => Fine(() =>
    {
        On(Mat.Paint, Coal); Plate(0f, 0f, 0.073f, 0.151f, 0.011f, 0.0012f, 0.0088f, 0.003f); On(Mat.Paint, Rgb(9, 10, 12, 1.9f)); Plate(0f, 0f, 0.0705f, 0.1485f, 0.0095f, 0.008f, 0.0091f, 0f, false); if (picture != null) Lying(picture, 0f, 0.0094f, 0f, 0.0655f, 0f, 0.8f); On(Mat.Rubber, Rgb(10, 10, 12)); Plate(0f, 0.0665f, 0.016f, 0.0045f, 0.002f, 0.009f, 0.0097f, 0f, false); On(Mat.Paint, Soot); Block(0.0362f, 0.004f, 0.02f, 0.0372f, 0.0062f, 0.034f); Block(-0.0372f, 0.004f, 0.028f, -0.0362f, 0.0062f, 0.046f); Block(-0.0372f, 0.004f, 0.006f, -0.0362f, 0.0062f, 0.024f);
    });

    // ---- sound ----

    /// <summary>A headset with its microphone. "up": worn upright (on a stand), else lying with its band flat.</summary>
    void Headset(Vector4 color, bool up) => Fine(() => In(up ? Move(0f, 0f, 0f) : Tip(107f) * Move(0f, 0.043f, 0f), () =>
    {
        Vector3 Arc(float t, float r) => V(-MathF.Cos(t) * (0.084f + r), MathF.Sin(t) * (0.112f + r), 0f); Vector3[] Line(float from, float to, float r, int n) => Enumerable.Range(0, n + 1).Select(k => Arc((from + (to - from) * k / n) * MathF.PI, r)).ToArray();
        On(Mat.Paint, Coal); Band(Z, 0.024f, 0.0028f, false, Line(0f, 1f, 0.004f, 18)); On(Mat.Rubber, Soot); Band(Z, 0.03f, 0.012f, false, Line(0.24f, 0.76f, -0.004f, 12)); On(Mat.Paint, color); Band(Z, 0.0255f, 0.0032f, false, Line(0.36f, 0.64f, 0.0062f, 8));
        foreach (int s in new[] { -1, 1 })
        {
            On(Mat.Steel, Plated); foreach (float z in new[] { -0.007f, 0.007f }) Bar(V(s * 0.088f, 0.03f, z), V(s * 0.089f, -0.006f, z), 0.0016f, 5); On(Mat.Paint, Coal); Pipe(0.0026f, 6, false, Enumerable.Range(0, 9).Select(k => { float a = (k / 8f) * MathF.PI; return V(s * 0.0885f, -0.012f + MathF.Sin(a) * 0.044f, -MathF.Cos(a) * 0.044f); }).ToArray());
            Turned(V(s * 0.074f, -0.012f, 0f), X * s, 22, Soft(0.004f, V(0.03f, 0f), V(0.041f, 0f), V(0.041f, 0.010f), V(0.034f, 0.021f), V(0.016f, 0.024f), V(0f, 0.024f))); On(Mat.Paint, color); Disc(V(s * 0.0975f, -0.012f, 0f), X * s, 0.0145f, 0.0014f, 0.0005f, 16); On(Mat.Rubber, Rgb(18, 18, 20, 1.1f)); Turned(V(s * 0.0765f, -0.012f, 0f), X * -s, 22, V(0.0405f, 0f), V(0.0435f, 0.006f), V(0.0425f, 0.011f), V(0.036f, 0.0155f), V(0.028f, 0.0135f), V(0.0245f, 0.007f), V(0.024f, 0f)); On(Mat.Cloth, Coal); Turned(V(s * 0.0735f, -0.012f, 0f), X * -s, 16, V(0.0245f, 0f), V(0f, 0.001f));
        }
        On(Mat.Paint, Coal); Disc(V(-0.0985f, -0.012f, 0f), -X, 0.0085f, 0.007f, 0.002f, 12); On(Mat.Rubber, Coal); Vector3[] boom = up ? [V(-0.102f, -0.012f, 0f), V(-0.103f, -0.03f, -0.03f), V(-0.094f, -0.06f, -0.075f), V(-0.06f, -0.078f, -0.104f)] : [V(-0.102f, -0.012f, 0f), V(-0.106f, 0.02f, -0.016f), V(-0.104f, 0.068f, -0.031f), V(-0.09f, 0.122f, -0.032f)]; Cable(0.0024f, 6, boom); var d = Vector3.Normalize(boom[^1] - boom[^2]); On(Mat.Cloth, Rgb(16, 16, 18)); Turned(boom[^1] - d * 0.004f, d, 12, V(0f, -0.002f), V(0.008f, 0.001f), V(0.0125f, 0.009f), V(0.0118f, 0.018f), V(0.007f, 0.025f), V(0f, 0.027f));
        if (!up) return; On(Mat.Rubber, Coal); Coil(0.0055f, 0.0016f, 28, V(-0.082f, -0.055f, 0f), V(-0.086f, -0.092f, 0.012f), V(-0.074f, -0.1172f, 0.055f), V(0.01f, -0.1172f, 0.1f), V(0.085f, -0.1172f, 0.095f), V(0.12f, -0.1172f, 0.14f)); Lead(0.0021f, V(0.12f, -0.1172f, 0.14f), V(0.126f, -0.1225f, 0.16f), V(0.12f, -0.1229f, 0.24f));
    }));

    /// <summary>A headset put down on a table, its cord in front of it.</summary>
    void HeadsetLying(Vector4 color) { Headset(color, false); Fine(() => { On(Mat.Rubber, Coal); Coil(0.0055f, 0.0016f, 34, V(-0.082f, 0.05f, -0.05f), V(-0.088f, 0.02f, -0.072f), V(-0.06f, 0.0073f, -0.125f), V(0.04f, 0.0073f, -0.155f), V(0.12f, 0.0073f, -0.11f), V(0.165f, 0.0073f, -0.03f)); Lead(0.0021f, V(0.165f, 0.0073f, -0.03f), V(0.172f, 0.003f, -0.01f), V(0.18f, 0.0021f, 0.08f)); }); }

    void HeadsetStand(Vector4 color)
    {
        Fine(() => { On(Mat.Paint, Coal); Disc(V(0f, 0f, 0f), Y, 0.055f, 0.012f, 0.004f, 24); On(Mat.Steel, Plated); Bar(V(0f, 0.01f, 0f), V(0f, 0.226f, 0f), 0.006f, 10); On(Mat.Rubber, Coal); Band(Z, 0.034f, 0.008f, false, Enumerable.Range(0, 9).Select(k => { float t = (k / 8f - 0.5f) * 1.5f; return V(MathF.Sin(t) * 0.052f, 0.186f + MathF.Cos(t) * 0.044f, 0f); }).ToArray()); }); In(Move(0f, 0.125f, 0f), () => Headset(color, true));
    }

    /// <summary>A microphone on a ribbed neck, on a heavy foot with a button.</summary>
    void DeskMic(bool on) => Fine(() =>
    {
        On(Mat.Paint, Soot); Cut([V(-0.066f, 0f), V(-0.066f, 0.014f), V(0.05f, 0.036f), V(0.066f, 0.034f), V(0.066f, 0f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), -0.052f, 0.052f, 0.004f, true, true); On(Mat.Paint, Coal); In(Tip(90f - 10.8f) * Move(0f, 0.0145f, -0.066f), () => { Panel(-0.02f, 0.03f, 0.036f, 0.024f, 0.003f, -0.0042f, 0f, 0.0012f); Front("s club", 0.0265f, 0.031f, -0.0006f, 0.036f); Panel(0f, 0.085f, 0.03f, 0.03f, 0.014f, -0.004f, 0f, 0.001f); });
        m.Shining(on ? Rgb(255, 50, 30) : Rgb(70, 220, 110), 1.3f); In(Tip(90f - 10.8f) * Move(0f, 0.0145f, -0.066f), () => Block(-0.0365f, 0.0205f, -0.0045f, -0.0035f, 0.0225f, -0.0041f)); var line = Smooth(9, V(0f, 0.03f, 0.022f), V(0f, 0.12f, 0.03f), V(0f, 0.22f, 0.025f), V(0f, 0.29f, -0.02f), V(0f, 0.315f, -0.085f)); On(Mat.Rubber, Coal); m.Tube(line.Select(P).ToArray(), 0.0046f, 8, false, true, i => i % 2 == 0 ? 1.16f : 0.86f);
        var tip = line[^1]; var d = Vector3.Normalize(line[^1] - line[^2]); On(Mat.Paint, Coal); Turned(tip - d * 0.006f, d, 14, Soft(0.002f, V(0f, 0f), V(0.0065f, 0f), V(0.0085f, 0.01f), V(0.0085f, 0.03f), V(0f, 0.03f))); m.Shining(on ? Rgb(255, 50, 30) : Rgb(70, 220, 110), 1.3f); Turned(tip + d * 0.02f, d, 14, V(0.0088f, 0f), V(0.0088f, 0f), V(0.0088f, 0.003f), V(0.0088f, 0.003f)); On(Mat.Cloth, Rgb(16, 16, 18)); Turned(tip + d * 0.024f, d, 16, V(0f, -0.004f), V(0.012f, 0f), V(0.0165f, 0.012f), V(0.016f, 0.026f), V(0.0105f, 0.038f), V(0f, 0.042f)); On(Mat.Rubber, Coal); Lead(0.003f, V(0f, 0.012f, 0.064f), V(0.01f, 0.003f, 0.1f), V(-0.02f, 0.003f, 0.18f));
    });

    /// <summary>The kind reporters hold under people's noses, with the station's cube on it.</summary>
    void HandMic(bool stand) => Fine(() => In(stand ? Tip(-32f) * Move(0f, 0.105f, 0f) : Tip(90f) * Turn(24f) * Move(0f, 0.028f, 0f), () =>
    {
        On(Mat.Paint, Coal); Turned(0f, -0.12f, 0f, 18, Soft(0.002f, V(0f, 0f), V(0.0105f, 0f), V(0.012f, 0.03f), V(0.0165f, 0.125f), V(0.0215f, 0.14f), V(0.0215f, 0.15f), V(0f, 0.15f))); On(Mat.Steel, Rgb(120, 124, 130)); Turned(0f, 0.03f, 0f, 18, V(0.0215f, 0f), V(0.0252f, 0.006f), V(0.0262f, 0.017f), V(0.0262f, 0.0175f), V(0.0268f, 0.0175f), V(0.0268f, 0.021f), V(0.0262f, 0.021f), V(0.0255f, 0.031f), V(0.018f, 0.043f), V(0f, 0.048f)); On(Mat.Rubber, Rgb(20, 20, 22)); for (int k = 0; k < 9; k++) { float a = k * MathF.PI / 9f; Pipe(0.0005f, 3, false, Enumerable.Range(0, 7).Select(i => { float t = (i / 6f * 2f - 1f) * 1.1f; return V(MathF.Cos(a) * MathF.Sin(t) * 0.0262f, 0.051f + MathF.Cos(t) * 0.0265f, MathF.Sin(a) * MathF.Sin(t) * 0.0262f); }).ToArray()); }
        In(Move(0f, -0.018f, 0f), () => { On(Mat.Paint, Navy); Block(-0.0275f, -0.0275f, -0.0275f, 0.0275f, 0.0275f, 0.0275f, 0.002f); for (int k = 0; k < 4; k++) In(Turn(k * 90f), () => Front("flag", 0f, 0f, -0.0278f, 0.05f)); }); On(Mat.Steel, Plated); Turned(0f, -0.128f, 0f, 12, V(0f, 0f), V(0.0088f, 0f), V(0.0088f, 0f), V(0.0088f, 0.01f), V(0f, 0.01f)); if (!stand) { On(Mat.Rubber, Coal); Cable(0.003f, 6, V(0f, -0.126f, 0f), V(0.01f, -0.17f, 0.018f), V(0.05f, -0.24f, 0.0245f), V(0.16f, -0.27f, 0.0245f), V(0.22f, -0.18f, 0.0245f), V(0.14f, -0.12f, 0.0245f), V(0.1f, -0.2f, 0.0215f), V(0.2f, -0.31f, 0.0245f)); }
    }));

    /// <summary>A turning knob on a face, with the line that says where it points.</summary>
    void Knob(Vector2 at, float r, float high, Vector4 cap, float turn)
    {
        On(Mat.Rubber, Rgb(24, 25, 28)); Turned(V(at.X, at.Y, 0f), -Z, 14, V(r * 1.12f, 0f), V(r * 1.12f, high * 0.12f), V(r, high * 0.2f), V(r * 0.88f, high * 0.94f), V(r * 0.88f, high * 0.94f), V(r * 0.7f, high * 0.94f)); On(Mat.Paint, cap); Turned(V(at.X, at.Y, -high * 0.93f), -Z, 14, V(r * 0.72f, 0f), V(r * 0.66f, high * 0.07f), V(0f, high * 0.07f)); In(Roll(turn) * Move(at.X, at.Y, 0f), () => { On(Mat.Paint, Snowy); Block(-r * 0.07f, r * 0.2f, -high * 1.02f, r * 0.07f, r * 0.9f, -high * 0.9f); });
    }

    /// <summary>A mixing desk with twelve faders and one that nobody may touch.</summary>
    void Mixer()
    {
        const float slope = 7.5f; On(Mat.Paint, Graphite); Cut([V(-0.21f, 0.006f), V(-0.21f, 0.034f), V(0.196f, 0.0875f), V(0.196f, 0.006f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), -0.243f, 0.243f, 0.002f, true, true); Cut([V(0.19f, 0.006f), V(0.19f, 0.088f), V(0.215f, 0.15f), V(0.262f, 0.142f), V(0.262f, 0.006f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), -0.243f, 0.243f, 0.003f, true, true); On(Mat.Wood, Rgb(120, 72, 40)); foreach (int s in new[] { -1, 1 }) Cut([V(-0.218f, 0f), V(-0.218f, 0.044f), V(0.19f, 0.1f), V(0.214f, 0.156f), V(0.268f, 0.148f), V(0.268f, 0f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), s * 0.2525f - 0.0095f, s * 0.2525f + 0.0095f, 0.003f, true, true);
        Fine(() =>
        {
            In(Tip(90f - slope) * Move(0f, 0.034f, -0.21f), () =>
            {
                Front("mixer", 0f, 0.205f, -0.0005f, 0.48f); Vector2 At(float px, float py) => new((px / 480f - 0.5f) * 0.48f, 0.005f + (1f - py / 400f) * 0.4f);
                for (int k = 0; k < 13; k++)
                {
                    bool main = k == 12; float px = main ? 446f : 27f + k * 34f; if (!main) for (int r = 0; r < 4; r++) Knob(At(px, 44f + r * 34f), 0.0056f, 0.0095f, r == 0 ? Crimson : r == 3 ? Royal : Silver, 220f + 100f * (R(k, 60 + r) - 0.5f) * 2f); for (int b = 0; b < 2; b++) { var q = At(px, 184f + b * 18f); bool lit = R(k, 70 + b) > 0.72f; if (lit) m.Shining(b == 0 ? Rgb(255, 60, 40) : Rgb(255, 200, 40), 1.3f); else On(Mat.Paint, b == 0 ? Rgb(110, 40, 36) : Rgb(140, 116, 40)); Panel(q.X, q.Y, 0.012f, 0.008f, 0.0015f, -0.004f, 0f, 0.001f, false); }
                    var a = At(px, 356f); var c = At(px, 232f); On(Mat.Rubber, Rgb(6, 6, 7)); Block(a.X - 0.0014f, a.Y, -0.0008f, a.X + 0.0014f, c.Y, 0f, 0f, Model.Side.Back); float y = a.Y + (c.Y - a.Y) * (main ? 0.74f : k == 11 ? 0f : 0.35f + 0.5f * R(k, 80)); On(Mat.Paint, main ? Crimson : k == 2 ? Yellow : Snowy); Cut([V(-0.011f, 0f), V(-0.0085f, 0.009f), V(-0.003f, 0.0065f), V(0.003f, 0.0065f), V(0.0085f, 0.009f), V(0.011f, 0f)], P(a.X, y, -0.001f), D(Y), -D(Z), D(X), -0.0062f, 0.0062f, 0.0008f, true, true); On(Mat.Paint, Coal); Block(a.X - 0.0064f, y - 0.0005f, -0.0085f, a.X + 0.0064f, y + 0.0005f, -0.007f);
                }
            });
            In(Tip(22f) * Move(0f, 0.088f, 0.19f), () => { for (int c = 0; c < 2; c++) for (int k = 0; k < 16; k++) { if (k < 11 + c) m.Shining(k > 13 ? Rgb(255, 40, 26) : k > 9 ? Rgb(255, 200, 40) : Rgb(70, 255, 120), 1.25f); else On(Mat.Paint, Rgb(40, 46, 42)); Block(0.02f + k * 0.0125f, 0.018f + c * 0.016f, -0.0012f, 0.03f + k * 0.0125f, 0.027f + c * 0.016f, 0f, 0f, Model.Side.All & ~Model.Side.Front); } Front("s club", -0.17f, 0.032f, -0.0006f, 0.066f); });
            In(Turn(180f), () => { for (int k = 0; k < 9; k++) { float x = -0.2f + k * 0.05f; On(Mat.Steel, Plated); Turned(V(x, 0.05f, -0.262f), -Z, 12, V(0.0115f, 0f), V(0.0115f, 0f), V(0.0115f, 0.005f), V(0.0095f, 0.005f), V(0.0095f, 0f), V(0f, 0f)); if (R(k, 90) < 0.3f) continue; On(Mat.Rubber, new[] { Coal, Crimson, Royal, Yellow }[k % 4]); Bar(V(x, 0.05f, -0.262f), V(x, 0.05f, -0.292f), 0.0085f, 10); On(Mat.Rubber, Coal); Lead(0.003f, V(x, 0.05f, -0.29f), V(x, 0.03f, -0.32f), V(x * 0.8f, 0.003f, -0.35f), V(x * 0.5f, 0.003f, -0.42f)); } });
        });
    }

    // ---- paper and pens ----

    void Clipboard(string card, Vector4 color)
    {
        On(Mat.Wood, color); Plate(0f, 0f, 0.228f, 0.318f, 0.012f, 0.001f, 0.0042f, 0.001f); Fine(() =>
        {
            On(Mat.Paint, Skin); In(Turn(2.2f), () => Plate(0.002f, -0.012f, 0.205f, 0.286f, 0f, 0.0042f, 0.0047f)); Plate(0f, -0.014f, 0.205f, 0.286f, 0f, 0.0047f, 0.0054f); Lying(card, 0f, 0.0056f, -0.014f, 0.203f); On(Mat.Steel, Chrome); Block(-0.052f, 0.004f, 0.118f, 0.052f, 0.0095f, 0.147f, 0.002f); Bar(V(-0.046f, 0.0115f, 0.14f), V(0.046f, 0.0115f, 0.14f), 0.0042f, 10); Cut([V(-0.02f, 0f), V(0.02f, 0f), V(0.028f, 0.02f), V(0.02f, 0.034f), V(-0.02f, 0.034f), V(-0.028f, 0.02f)], P(0f, 0.0125f, 0.128f), D(X), D(Z), D(Y), 0f, 0.0014f, 0.0004f, true, true); foreach (float x in new[] { -0.04f, 0.04f }) Screw(x, 0.0095f, 0.126f, Y, 0.003f);
        });
    }

    /// <summary>A pen lying down, its tip to the right.</summary>
    void Pen(Vector4 color, bool pencil = false) => Fine(() =>
    {
        const float r = 0.0043f; if (pencil) { On(Mat.Paint, color); Turned(V(-0.075f, r, 0f), X, 6, V(r, 0f), V(r, 0f), V(r, 0.135f), V(r, 0.135f)); On(Mat.Wood, Rgb(216, 176, 124)); Turned(V(0.06f, r, 0f), X, 6, V(r, 0f), V(r * 0.36f, 0.012f)); On(Mat.Paint, Coal); Turned(V(0.072f, r, 0f), X, 6, V(r * 0.36f, 0f), V(0f, 0.005f)); On(Mat.Steel, Plated); Turned(V(-0.081f, r, 0f), X, 8, V(r * 1.05f, 0f), V(r * 1.05f, 0.007f)); On(Mat.Rubber, Rgb(214, 120, 120)); Turned(V(-0.088f, r, 0f), X, 8, V(0f, 0f), V(r * 0.9f, 0.001f), V(r * 0.95f, 0.008f)); return; }
        On(Mat.Paint, color); Turned(V(-0.07f, r, 0f), X, 10, Soft(0.001f, V(0f, 0f), V(r, 0.001f), V(r, 0.055f), V(r, 0.055f), V(r * 0.94f, 0.0555f), V(r * 0.94f, 0.12f))); On(Mat.Steel, Chrome); Turned(V(0.05f, r, 0f), X, 10, V(r * 0.94f, 0f), V(r * 0.5f, 0.014f), V(0.0011f, 0.016f), V(0.0008f, 0.0195f), V(0f, 0.0195f)); Turned(V(-0.0165f, r, 0f), X, 10, V(r * 1.06f, 0f), V(r * 1.06f, 0.003f)); Strip(V(-0.066f, r * 2.35f, 0f), V(-0.03f, r * 2.2f, 0f), 0.0026f, 0.0008f); Block(-0.069f, r * 1.6f, -0.0013f, -0.0655f, r * 2.45f, 0.0013f); Turned(V(-0.07f, r, 0f), -X, 8, V(0.0022f, 0f), V(0.0022f, 0.005f), V(0f, 0.0058f));
    });

    void PenPot(Vector4 color) => Fine(() =>
    {
        On(Mat.Paint, color); Turned(0f, 0f, 0f, 20, V(0f, 0f), V(0.039f, 0f), V(0.039f, 0f), V(0.041f, 0.1f), V(0.041f, 0.1f), V(0.0385f, 0.1f), V(0.0385f, 0.1f), V(0.036f, 0.004f), V(0.036f, 0.004f), V(0f, 0.004f)); for (int k = 0; k < 7; k++) { float a = k * 2.4f, lean = 9f + 6f * R(k, 31); In(Move(0.07f, -0.004f, 0f) * Roll(90f) * Tip(lean) * Turn(a * 57.3f) * Move(MathF.Sin(a) * 0.012f, 0.022f, MathF.Cos(a) * 0.012f), () => Pen(k % 2 == 0 ? new[] { Yellow, Crimson, Moss, Royal }[k / 2] : new[] { Royal, Coal, Crimson }[k / 2], k % 2 == 0)); }
    });

    /// <summary>So many sheets on each other, not quite straight.</summary>
    void Papers(string print, int sheets, int seed, float w = 0.21f) => Fine(() =>
    {
        float h = w / art.SmallAspect(print); On(Mat.Paint, Skin); for (int k = 0; k < sheets; k++) { float y = k * 0.0011f, a = (R(seed + k, 21) - 0.5f) * 9f; bool last = k == sheets - 1; In(Turn(a) * Move((R(seed + k, 22) - 0.5f) * 0.012f, y, (R(seed + k, 23) - 0.5f) * 0.012f), () => { Plate(0f, 0f, w, h, 0f, 0.0004f, 0.0014f, 0f, false); if (last) Lying(print, 0f, 0.0016f, 0f, w * 0.996f); }); }
    });

    void Programmes(int count, int seed)
    {
        for (int k = 0; k < count; k++) { float y = k * 0.0042f; bool last = k == count - 1; In(Turn((R(seed + k, 24) - 0.5f) * 7f) * Move((R(seed + k, 25) - 0.5f) * 0.008f, y, 0f), () => { On(Mat.Paint, k % 2 == 0 ? Navy : Skin); Plate(0f, 0f, 0.168f, 0.224f, 0f, 0.0002f, 0.004f, 0.0005f, false); if (last) Lying("programme", 0f, 0.0043f, 0f, 0.166f); }); }
    }

    /// <summary>A folded card with a name, to be read from the ice.</summary>
    void NamePlate(string who) => In(Turn(180f), () => { On(Mat.Paint, Snowy); In(Tip(24f) * Move(0f, 0f, -0.032f), () => { Panel(0f, 0.0365f, 0.215f, 0.073f, 0f, 0f, 0.0012f); Front("plate " + who, 0f, 0.0365f, -0.0004f, 0.213f); }); In(Turn(180f) * Tip(-24f) * Move(0f, 0f, 0.032f), () => { }); In(Tip(-24f) * Move(0f, 0f, 0.032f), () => Panel(0f, 0.0365f, 0.215f, 0.073f, 0f, -0.0012f, 0f)); });

    // ---- things to drink from ----

    void Mug(string print, Vector4 color) => Fine(() =>
    {
        On(Mat.Paint, color); Turned(0f, 0f, 0f, 26, V(0f, 0.002f), V(0.029f, 0.002f), V(0.031f, 0f), V(0.0345f, 0.002f), V(0.0392f, 0.012f), V(0.0408f, 0.03f), V(0.0408f, 0.09f), V(0.0404f, 0.0945f), V(0.0392f, 0.0958f), V(0.0378f, 0.0945f), V(0.0372f, 0.09f), V(0.0368f, 0.03f), V(0.033f, 0.012f), V(0f, 0.009f)); Pipe(0.0056f, 9, false, Smooth(5, V(0.0385f, 0.079f, 0f), V(0.055f, 0.083f, 0f), V(0.0685f, 0.069f, 0f), V(0.0685f, 0.047f, 0f), V(0.056f, 0.029f, 0f), V(0.0385f, 0.0245f, 0f))); On(Mat.Paint, Rgb(52, 28, 14, 1.7f)); Turned(0f, 0.077f, 0f, 24, V(0.0374f, 0f), V(0f, 0f)); if (print != null) Wrap(print, 0f, 0f, 0.021f, 0.0785f, 0.0412f, 0.0412f, -50f, 50f, 10);
    });

    /// <summary>empty: somebody drank it, and one can look into it.</summary>
    void PaperCup(bool lid, bool empty = false) => Fine(() =>
    {
        On(Mat.Paint, Snowy); Turned(0f, 0f, 0f, 24, V(0f, 0.004f), V(0.0285f, 0.004f), V(0.0285f, 0f), V(0.0295f, 0f), V(0.0405f, 0.112f), V(0.0418f, 0.1135f), V(0.0415f, 0.116f), V(0.0398f, 0.1155f), V(0.039f, 0.112f), V(0.032f, 0.04f)); Wrap("sleeve", 0f, 0f, 0.032f, 0.086f, 0.0336f, 0.0389f); if (!lid)
        {
            if (empty) { On(Mat.Paint, Snowy); Turned(0f, 0f, 0f, 24, V(0.032f, 0.04f), V(0.0283f, 0.008f), V(0f, 0.008f)); }
            On(Mat.Paint, Rgb(120, 78, 44, 1.5f)); if (empty) Turned(0f, 0.0084f, 0f, 18, V(0.022f, 0f), V(0f, 0f)); else Turned(0f, 0.1f, 0f, 24, V(0.0385f, 0f), V(0f, 0f)); return;
        }
        On(Mat.Paint, Rgb(244, 246, 248, 0.9f)); Turned(0f, 0.112f, 0f, 24, V(0.0425f, 0f), V(0.0438f, 0.003f), V(0.043f, 0.006f), V(0.0395f, 0.0075f), V(0.0385f, 0.0165f), V(0.037f, 0.018f), V(0.0355f, 0.0172f), V(0.034f, 0.0125f), V(0f, 0.0125f)); On(Mat.Rubber, Coal); Plate(0f, -0.029f, 0.012f, 0.0045f, 0.002f, 0.1245f, 0.1249f, 0f, false);
    });

    /// <summary>One that fell over: it lies on its side, which isn't level.</summary>
    void CupLying(bool lid) => In((lid ? Tip(82.9f) : Tip(83.8f)) * Move(0f, 0.0293f, -0.056f), () => PaperCup(lid, true));

    /// <summary>Water in clear plastic, with a label.</summary>
    /// <summary>full: 0 to 1.</summary>
    void WaterBottle(float full) => Fine(() =>
    {
        full = 0.012f + 0.15f * MathF.Min(1f, full); On(Mat.Clear, Vector4.One); Turned(0f, 0f, 0f, 22, V(0f, 0.006f), V(0.018f, 0.004f), V(0.028f, 0f), V(0.0325f, 0.005f), V(0.0325f, 0.03f), V(0.0308f, 0.034f), V(0.0325f, 0.038f), V(0.0325f, 0.05f), V(0.0308f, 0.054f), V(0.0325f, 0.058f), V(0.0325f, 0.068f), V(0.0325f, 0.13f), V(0.031f, 0.144f), V(0.024f, 0.166f), V(0.0155f, 0.182f), V(0.0132f, 0.188f), V(0.0132f, 0.2f)); if (full > 0f) { Turned(0f, 0f, 0f, 22, V(0.0315f, 0.004f), V(0.0315f, full)); Turned(0f, full, 0f, 22, V(0.0315f, 0f), V(0f, 0f)); } Wrap("water", 0f, 0f, 0.07f, 0.121f, 0.0329f, 0.0329f); On(Mat.Paint, Rgb(214, 232, 244, 1.6f)); Turned(0f, 0.187f, 0f, 18, V(0.0132f, 0f), V(0.0165f, 0.0005f), V(0.0165f, 0.003f), V(0.0132f, 0.0035f)); On(Mat.Paint, Rgb(30, 110, 200)); Ridged(V(0f, 0.192f, 0f), Y, 0.0148f, 0.0145f, 24, 0.0007f);
    });

    void SportsBottle(Vector4 color, string print) => Fine(() =>
    {
        On(Mat.Paint, color); Turned(0f, 0f, 0f, 24, V(0f, 0.003f), V(0.03f, 0f), V(0.0355f, 0.004f), V(0.0365f, 0.014f), V(0.0365f, 0.088f), V(0.0345f, 0.1f), V(0.0325f, 0.112f), V(0.0345f, 0.124f), V(0.0365f, 0.134f), V(0.0365f, 0.152f), V(0.033f, 0.164f)); if (print != null) Wrap(print, 0f, 0f, 0.03f, 0.074f, 0.0368f, 0.0368f, -86f, 86f, 14); On(Mat.Rubber, Coal); Ridged(V(0f, 0.16f, 0f), Y, 0.0355f, 0.02f, 34, 0.0009f); Turned(0f, 0.18f, 0f, 22, V(0.035f, 0f), V(0.03f, 0.006f), V(0.013f, 0.012f), V(0.0115f, 0.02f), V(0.0115f, 0.02f), V(0f, 0.02f)); On(Mat.Paint, Snowy); Turned(0f, 0.198f, 0f, 14, Soft(0.001f, V(0.0075f, 0f), V(0.0075f, 0.008f), V(0.0105f, 0.0095f), V(0.0098f, 0.018f), V(0.004f, 0.019f), V(0.004f, 0.015f), V(0f, 0.015f)));
    });

    void Can(string print = "can") => Fine(() =>
    {
        On(Mat.Steel, Silver); Turned(0f, 0f, 0f, 24, V(0f, 0.004f), V(0.019f, 0.003f), V(0.021f, 0f), V(0.0235f, 0.001f), V(0.0268f, 0.009f), V(0.0268f, 0.012f)); Wrap(print, 0f, 0f, 0.012f, 0.122f, 0.0268f, 0.0268f, -180f, 180f, 24); Turned(0f, 0.122f, 0f, 24, V(0.0268f, 0f), V(0.0238f, 0.009f), V(0.0242f, 0.0105f), V(0.0242f, 0.0125f), V(0.023f, 0.013f), V(0.0222f, 0.0115f), V(0.0215f, 0.0085f), V(0f, 0.0085f)); On(Mat.Rubber, Coal); Plate(0f, -0.0105f, 0.013f, 0.009f, 0.0042f, 0.1306f, 0.1309f, 0f, false); On(Mat.Steel, Plated); Plate(0f, 0.0025f, 0.0105f, 0.018f, 0.005f, 0.1312f, 0.1322f, 0.0003f); On(Mat.Rubber, Coal); Plate(0f, 0.0065f, 0.006f, 0.0055f, 0.0024f, 0.1322f, 0.1324f, 0f, false);
    });

    // ---- curling's own ----

    void Stopwatch(float turn, Vector4 color) => Fine(() => In(Turn(turn), () =>
    {
        On(Mat.Rubber, color); Turned(0f, 0f, 0f, 24, Soft(0.002f, V(0f, 0f), V(0.026f, 0f), V(0.0315f, 0.004f), V(0.0315f, 0.0095f), V(0.027f, 0.0135f), V(0f, 0.0135f))); On(Mat.Paint, Coal); Plate(0f, 0.001f, 0.043f, 0.027f, 0.004f, 0.0133f, 0.0142f, 0.0003f, false); Lying("lcd watch", 0f, 0.0145f, 0.001f, 0.037f); foreach (var (a, wide) in new[] { (0f, 0.006f), (-42f, 0.0045f), (42f, 0.0045f) }) In(Turn(a), () => { On(Mat.Steel, Chrome); Bar(V(0f, 0.0065f, 0.03f), V(0f, 0.0065f, 0.0375f), wide * 0.55f, 10); On(Mat.Rubber, Coal); Bar(V(0f, 0.0065f, 0.0375f), V(0f, 0.0065f, 0.0415f), wide, 12); });
        On(Mat.Steel, Chrome); Pipe(0.0013f, 5, true, Enumerable.Range(0, 12).Select(k => V(MathF.Cos(k * MathF.Tau / 12f) * 0.0085f, 0.0065f, 0.049f + MathF.Sin(k * MathF.Tau / 12f) * 0.0085f)).ToArray()); On(Mat.Cloth, Coal); Band(V(0.2f, 0.98f, 0f), 0.009f, 0.0013f, false, Smooth(5, V(0f, 0.007f, 0.056f), V(0.03f, 0.005f, 0.09f), V(0.09f, 0.005f, 0.095f), V(0.125f, 0.005f, 0.05f), V(0.1f, 0.005f, 0.0f), V(0.055f, 0.005f, -0.03f), V(0.05f, 0.006f, 0.02f), V(0.075f, 0.0065f, 0.07f), V(0.03f, 0.0068f, 0.112f), V(-0.004f, 0.007f, 0.058f)));
    }));

    /// <summary>Two big buttons a sheet: whoever is thinking pays with time.</summary>
    void TimeDesk()
    {
        On(Mat.Paint, Soot); Cut([V(-0.13f, 0f), V(-0.13f, 0.03f), V(0.1f, 0.095f), V(0.135f, 0.09f), V(0.135f, 0f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), -0.36f, 0.36f, 0.005f, true, true); In(Tip(90f - 15.8f) * Move(0f, 0.03f, -0.13f), () =>
        {
            for (int k = 0; k < 4; k++) { float x = -0.27f + k * 0.18f; On(Mat.Paint, Graphite); Panel(x, 0.118f, 0.168f, 0.205f, 0.008f, -0.002f, 0.001f, 0.0008f, false); Fine(() => { for (int t = 0; t < 2; t++) { float a = x - 0.039f + t * 0.078f; On(Mat.Paint, Coal); Turned(V(a, 0.07f, -0.002f), -Z, 26, V(0.034f, 0f), V(0.034f, 0.004f), V(0.031f, 0.007f), V(0.029f, 0.007f), V(0.029f, 0.003f)); bool on = (k + t) % 3 == 0; if (on) m.Shining(t == 0 ? Rgb(80, 120, 255) : Rgb(255, 60, 50), 1.35f); else On(Mat.Paint, t == 0 ? Rgb(34, 66, 190, 1.5f) : Rgb(180, 24, 36, 1.5f)); Turned(V(a, 0.07f, -0.004f), -Z, 24, V(0.0285f, 0f), V(0.0285f, on ? 0.003f : 0.009f), V(0.026f, on ? 0.007f : 0.0135f), V(0f, on ? 0.0085f : 0.016f)); } Front("lcd " + "abcd"[k], x, 0.158f, -0.0026f, 0.1f); On(Mat.Paint, Snowy); Raised("ABCD"[k].ToString(), V(x - 0.066f, 0.196f, -0.0023f), 0.02f); foreach (float sx in new[] { -0.078f, 0.078f }) foreach (float y in new[] { 0.022f, 0.214f }) { On(Mat.Steel, Plated); Screw(x + sx, y, -0.002f, -Z, 0.0028f); } }); }
        });
        Fine(() => { On(Mat.Rubber, Coal); Lead(0.004f, V(-0.2f, 0.03f, 0.135f), V(-0.2f, 0.006f, 0.17f), V(-0.17f, 0.004f, 0.22f), V(-0.19f, 0.004f, 0.3f)); });
    }

    /// <summary>A letter standing off a face.</summary>
    void Raised(string text, Vector3 at, float high) { var line = Outline.Text(text, "SairaCondensed-Bold", 0f, 4); m.Raise(line, P(at), D(X), D(Y), high, 0.0006f, () => { }, null); }

    /// <summary>A photographer's camera with a long white lens, looking away over the ice.</summary>
    void PhotoCamera() 
    {
        In(Move(0f, 0.004f, 0f), () =>
        {
            On(Mat.Rubber, Coal); Panel(0f, 0.05f, 0.142f, 0.092f, 0.016f, -0.032f, 0.03f, 0.007f); Panel(0.055f, 0.045f, 0.04f, 0.088f, 0.014f, -0.036f, 0.055f, 0.01f); Cut([V(-0.03f, 0.09f), V(-0.02f, 0.118f), V(0.02f, 0.118f), V(0.03f, 0.09f)], P(-0.012f, 0f, 0f), D(X), D(Y), D(Z), -0.028f, 0.028f, 0.004f, true, true);
            On(Mat.Paint, Rgb(226, 228, 226, 0.9f)); Turned(V(-0.012f, 0.052f, 0.028f), Z, 28, Soft(0.002f, V(0.034f, 0f), V(0.036f, 0.02f), V(0.036f, 0.075f), V(0.049f, 0.1f), V(0.049f, 0.165f), V(0.058f, 0.185f), V(0.058f, 0.215f))); On(Mat.Rubber, Coal); Turned(V(-0.012f, 0.052f, 0.028f), Z, 28, Soft(0.0015f, V(0.036f, 0.032f), V(0.0385f, 0.033f), V(0.0385f, 0.066f), V(0.036f, 0.067f))); Turned(V(-0.012f, 0.052f, 0.24f), Z, 28, Soft(0.002f, V(0.0585f, 0f), V(0.062f, 0.001f), V(0.066f, 0.075f), V(0.0635f, 0.076f), V(0.059f, 0.004f), V(0.05f, 0.002f)));
            On(Mat.Paint, Lens); Turned(V(-0.012f, 0.052f, 0.232f), Z, 24, V(0.052f, 0.004f), V(0.047f, 0.009f), V(0.03f, 0.014f), V(0f, 0.017f));
        });
        Fine(() => In(Move(0f, 0.004f, 0f), () =>
        {
            On(Mat.Paint, Rgb(10, 11, 13, 1.7f)); Panel(-0.018f, 0.044f, 0.08f, 0.056f, 0.003f, -0.034f, -0.031f, 0.0008f); Front("viewfinder", -0.018f, 0.044f, -0.0343f, 0.074f, 0.7f); On(Mat.Rubber, Rgb(12, 12, 14)); Panel(-0.012f, 0.1f, 0.034f, 0.022f, 0.006f, -0.041f, -0.028f, 0.003f); On(Mat.Paint, Lens); Panel(-0.012f, 0.1f, 0.022f, 0.012f, 0.004f, -0.0414f, -0.04f, 0f, false); On(Mat.Rubber, Soot); for (int k = 0; k < 4; k++) Disc(V(0.046f + 0.013f * (k % 2), 0.034f + 0.014f * (k / 2), -0.036f), -Z, 0.0038f, 0.0012f, 0.0005f, 10); Turned(V(0.05f, 0.07f, -0.036f), -Z, 14, V(0f, 0f), V(0.011f, 0f), V(0.011f, 0.002f), V(0f, 0.0026f));
            Ridged(V(-0.05f, 0.095f, 0f), Y, 0.0135f, 0.009f, 24, 0.0006f); Ridged(V(0.054f, 0.093f, 0.008f), Y, 0.009f, 0.007f, 18, 0.0006f); On(Mat.Steel, Chrome); Disc(V(0.056f, 0.089f, 0.034f), Y, 0.0068f, 0.004f, 0.0012f, 14); Block(-0.021f, 0.1185f, -0.018f, -0.003f, 0.1205f, 0.01f, 0.0006f); On(Mat.Paint, Crimson); Turned(V(-0.012f, 0.052f, 0.028f), Z, 28, V(0.0493f, 0.106f), V(0.0496f, 0.1065f), V(0.0496f, 0.1095f), V(0.0493f, 0.11f)); On(Mat.Paint, Rgb(226, 228, 226, 0.9f)); Block(-0.024f, 0.004f, 0.105f, 0f, 0.012f, 0.16f, 0.002f); Turned(V(-0.012f, 0.052f, 0.028f), Z, 28, Soft(0.001f, V(0.049f, 0.118f), V(0.0515f, 0.1185f), V(0.0515f, 0.129f), V(0.049f, 0.13f)));
            In(Tip(90f) * Move(-0.012f, 0.052f, 0.028f), () => Wrap("lens", 0f, 0f, 0.134f, 0.142f, 0.0493f, 0.0493f, -180f, 180f, 28)); On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) Block(s * 0.075f - 0.005f, 0.066f, -0.004f, s * 0.075f + 0.005f, 0.076f, 0.004f, 0.001f); On(Mat.Cloth, Navy); Band(V(0.06f, 0.99f, 0f), 0.034f, 0.0022f, false, Smooth(6, V(-0.079f, 0.064f, 0f), V(-0.1f, 0.05f, -0.02f), V(-0.135f, 0.018f, -0.07f), V(-0.1f, 0.0175f, -0.14f), V(-0.02f, 0.0175f, -0.16f), V(0.03f, 0.0175f, -0.115f), V(0.08f, 0.0175f, -0.13f), V(0.125f, 0.019f, -0.08f), V(0.112f, 0.04f, -0.02f), V(0.079f, 0.064f, 0.002f)));
        }));
    }

    // ---- what decides who gets to keep it ----

    void Trophy()
    {
        On(Mat.Wood, Rgb(70, 38, 22, 1.4f)); Plate(0f, 0f, 0.21f, 0.21f, 0.004f, 0f, 0.03f, 0.004f); Plate(0f, 0f, 0.18f, 0.18f, 0.003f, 0.03f, 0.12f, 0.003f); Plate(0f, 0f, 0.2f, 0.2f, 0.004f, 0.12f, 0.135f, 0.004f); var gold = Rgb(236, 190, 92, 1.25f); On(Mat.Steel, gold);
        Turned(0f, 0.135f, 0f, 36, V(0f, 0f), V(0.066f, 0f), V(0.066f, 0.006f), V(0.05f, 0.012f), V(0.026f, 0.03f), V(0.016f, 0.05f), V(0.022f, 0.062f), V(0.026f, 0.068f), V(0.022f, 0.075f), V(0.017f, 0.084f), V(0.03f, 0.098f), V(0.075f, 0.125f), V(0.1f, 0.165f), V(0.108f, 0.21f), V(0.106f, 0.255f), V(0.112f, 0.262f), V(0.115f, 0.268f), V(0.111f, 0.272f), V(0.104f, 0.268f), V(0.1f, 0.255f), V(0.101f, 0.21f), V(0.09f, 0.165f), V(0f, 0.12f));
        Turned(0f, 0.405f, 0f, 36, V(0.114f, 0f), V(0.112f, 0.006f), V(0.09f, 0.022f), V(0.05f, 0.04f), V(0.02f, 0.05f), V(0.02f, 0.058f), V(0f, 0.058f)); Fine(() =>
        {
            foreach (int s in new[] { -1, 1 }) { On(Mat.Steel, gold); Pipe(0.0062f, 10, false, Smooth(6, V(s * 0.104f, 0.375f, 0f), V(s * 0.145f, 0.395f, 0f), V(s * 0.172f, 0.36f, 0f), V(s * 0.16f, 0.31f, 0f), V(s * 0.125f, 0.285f, 0f), V(s * 0.092f, 0.283f, 0f), V(s * 0.1f, 0.305f, 0f), V(s * 0.115f, 0.303f, 0f))); m.Ball(P(s * 0.145f, 0.4f, 0f), 0.0105f, 12, 8); }
            In(Turn(-12f) * Move(0f, 0.461f, 0f), () => Duck(0.13f, gold, gold, Rgb(214, 218, 224, 1.3f), Mat.Steel));
            for (int k = 0; k < 4; k++) In(Turn(k * 90f), () => { if (k == 0) Front("trophy", 0f, 0.075f, -0.0905f, 0.15f); else for (int i = 0; i < 6; i++) Front("winners", -0.054f + i % 3 * 0.054f, 0.096f - i / 3 * 0.042f, -0.0905f, 0.048f); }); foreach (int s in new[] { -1, 1 }) { On(Mat.Cloth, s < 0 ? Royal : Crimson); m.BothSides(() => m.Sheet(5, 14, (u, v) => { float t = 1f - v; return P(s * (0.166f + 0.012f * MathF.Sin(t * 7f + u)) + (u - 0.5f) * 0.026f, 0.35f - t * 0.24f, -0.012f - 0.03f * t + 0.012f * MathF.Sin(t * 9f + s) + (u - 0.5f) * 0.02f * MathF.Sin(t * 6f)); }, new(0.1f, 0.7f))); }
        });
    }

    void Medals()
    {
        On(Mat.Wood, Rgb(84, 46, 26, 1.2f)); Block(-0.2f, 0f, -0.11f, 0.2f, 0.012f, 0.11f, 0.002f); foreach (int s in new[] { -1, 1 }) { Block(s * 0.2f, 0f, -0.11f, s * 0.19f, 0.034f, 0.11f, 0.002f); Block(-0.2f, 0f, s * 0.11f, 0.2f, 0.034f, s * 0.1f, 0.002f); } On(Mat.Cloth, Navy); Block(-0.19f, 0.012f, -0.1f, 0.19f, 0.02f, 0.1f, 0f, Model.Side.Top); In(Tip(14f) * Move(0f, 0.034f, 0.1f), () => { On(Mat.Wood, Rgb(84, 46, 26, 1.2f)); Panel(0f, 0.11f, 0.4f, 0.22f, 0.004f, 0f, 0.012f, 0.002f); On(Mat.Cloth, Navy); Panel(0f, 0.11f, 0.37f, 0.19f, 0.002f, -0.001f, 0f, 0f, false); });
        Fine(() => { Vector4[] tone = [Rgb(255, 206, 96), Rgb(236, 240, 246), Rgb(222, 146, 88)]; for (int k = 0; k < 6; k++) In(Turn((R(k, 33) - 0.5f) * 14f) * Move(-0.14f + k % 3 * 0.14f, 0.02f, -0.05f + k / 3 * 0.085f), () => { On(Mat.Steel, tone[k % 3] * new Vector4(0.8f, 0.8f, 0.8f, 1.2f)); Disc(V(0f, 0f, 0f), Y, 0.029f, 0.0052f, 0.0015f, 24); OnTop(0.0054f, () => Coin("medal", V(0f, 0f, 0f), X, Y, 0.0262f, tone[k % 3], 24)); On(Mat.Cloth, k / 3 == 0 ? Royal : Crimson); Band(V(1f, 0f, 0f), 0.024f, 0.0014f, false, V(0f, 0.004f, 0.028f), V(0f, 0.0055f, 0.04f), V(0.003f, 0.0045f, 0.06f)); On(Mat.Cloth, Snowy); Band(V(1f, 0f, 0f), 0.007f, 0.0016f, false, V(0f, 0.0043f, 0.028f), V(0f, 0.0058f, 0.04f), V(0.003f, 0.0048f, 0.06f)); }); });
    }

    // ---- what else collects on tables ----

    void Tissues()
    {
        On(Mat.Paint, Rgb(127, 208, 230)); Plate(0f, 0f, 0.22f, 0.115f, 0.002f, 0f, 0.075f, 0.002f); Fine(() => { Front("tissue", 0f, 0.0375f, -0.0579f, 0.146f); In(Turn(180f), () => Front("tissue", 0f, 0.0375f, -0.0579f, 0.146f)); On(Mat.Rubber, Rgb(40, 44, 50)); Plate(0f, 0f, 0.12f, 0.032f, 0.015f, 0.0745f, 0.0756f, 0f, false); On(Mat.Cloth, Snowy); m.BothSides(() => m.Sheet(12, 6, (u, v) => { float a = (u - 0.5f) * 2f; return P(a * (0.035f + 0.045f * v) + 0.006f * MathF.Sin(v * 6f + a * 3f), 0.074f + 0.075f * v * (1f - 0.35f * a * a) + 0.008f * MathF.Sin(a * 9f) * v, 0.02f * MathF.Sin(a * 5f + v * 2f) * (0.3f + v)); }, new(0.3f, 0.2f))); });
    }

    void Sweets() => Fine(() =>
    {
        On(Mat.Paint, Snowy); Turned(0f, 0f, 0f, 28, V(0f, 0.003f), V(0.036f, 0f), V(0.04f, 0.004f), V(0.072f, 0.03f), V(0.088f, 0.058f), V(0.0905f, 0.061f), V(0.087f, 0.061f), V(0.07f, 0.034f), V(0.03f, 0.012f), V(0f, 0.011f)); Vector4[] tone = [Crimson, Yellow, Royal, Rgb(60, 170, 80), Orange, Snowy]; for (int k = 0; k < 46; k++) { float a = k * 2.39996f, r = 0.064f * MathF.Sqrt(k / 46f), y = 0.05f + 0.012f * (1f - r / 0.064f) + 0.004f * R(k, 35); On(Mat.Paint, tone[k % 6] with { W = 1.7f }); if (k % 5 == 0) In(Roll(R(k, 36) * 60f) * Turn(a * 57f) * Move(MathF.Cos(a) * r, y, MathF.Sin(a) * r), () => Turned(V(-0.014f, 0f, 0f), X, 8, V(0.007f, 0f), V(0.0012f, 0.006f), V(0.0065f, 0.009f), V(0.0065f, 0.019f), V(0.0012f, 0.022f), V(0.007f, 0.028f))); else m.Ball(P(MathF.Cos(a) * r, y, MathF.Sin(a) * r), 0.0088f, 10, 7); }
    });

    void Tape(Vector4 color, float r = 0.05f, float wide = 0.05f) => Fine(() => { On(Mat.Cloth, color); Turned(0f, 0f, 0f, 28, Soft(0.001f, V(0.0385f, 0f), V(r, 0f), V(r, wide), V(0.0385f, wide))); On(Mat.Wood, Rgb(190, 150, 104)); m.BothSides(() => Turned(0f, 0f, 0f, 24, V(0.0384f, 0.0002f), V(0.0384f, wide - 0.0002f))); On(Mat.Rubber, color * new Vector4(0.6f, 0.6f, 0.6f, 1f)); Block(r * 0.6f, 0.002f, -r * 0.803f, r * 0.62f, wide - 0.002f, -r * 0.78f); });

    void FirstAid() => In(Move(0f, -0.01f, 0f), () =>
    {
        On(Mat.Paint, Rgb(200, 24, 32, 1.1f)); Panel(0f, 0.11f, 0.32f, 0.2f, 0.02f, -0.055f, -0.002f, 0.006f); Panel(0f, 0.11f, 0.32f, 0.2f, 0.02f, 0.002f, 0.055f, 0.006f); On(Mat.Rubber, Coal); Panel(0f, 0.11f, 0.314f, 0.194f, 0.018f, -0.003f, 0.003f); Fine(() => { On(Mat.Paint, Snowy); foreach (int s in new[] { 0, 1 }) In(Turn(s * 180f), () => { Panel(0f, 0.11f, 0.034f, 0.11f, 0f, -0.0558f, -0.054f); Panel(0f, 0.11f, 0.11f, 0.034f, 0f, -0.0557f, -0.054f); }); On(Mat.Rubber, Coal); Pipe(0.007f, 8, false, Smooth(5, V(-0.06f, 0.205f, 0f), V(-0.055f, 0.236f, 0f), V(0f, 0.243f, 0f), V(0.055f, 0.236f, 0f), V(0.06f, 0.205f, 0f))); foreach (int s in new[] { -1, 1 }) { On(Mat.Steel, Chrome); Block(s * 0.1f - 0.014f, 0.196f, -0.012f, s * 0.1f + 0.014f, 0.2125f, 0.012f, 0.002f); } });
    });

    /// <summary>A strip of sockets with some of its plugs in. It lies along x.</summary>
    void PowerStrip(int plugs) => Fine(() =>
    {
        On(Mat.Paint, Snowy); Plate(0f, 0f, 0.34f, 0.055f, 0.006f, 0f, 0.036f, 0.004f); Lying("sockets", 0f, 0.0363f, 0f, 0.32f); m.Shining(Rgb(255, 70, 40), 1.4f); Block(-0.152f, 0.036f, -0.008f, -0.134f, 0.0405f, 0.008f, 0.001f); for (int k = 0; k < plugs; k++) { float x = -0.1f + k * 0.046f; On(Mat.Rubber, k % 2 == 0 ? Coal : Snowy); Block(x - 0.013f, 0.036f, -0.014f, x + 0.013f, 0.062f, 0.014f, 0.004f); Cable(0.0034f, 6, V(x, 0.06f, 0f), V(x + 0.005f, 0.085f, 0.02f), V(x + 0.01f, 0.05f, 0.07f), V(x - 0.02f, 0.004f, 0.12f), V(x + 0.03f, 0.004f, 0.2f)); } On(Mat.Rubber, Snowy); Cable(0.0042f, 6, V(-0.17f, 0.018f, 0f), V(-0.21f, 0.006f, 0.01f), V(-0.3f, 0.0042f, 0.08f), V(-0.42f, 0.0042f, 0.05f), V(-0.6f, 0.0042f, 0.1f));
    });
}
