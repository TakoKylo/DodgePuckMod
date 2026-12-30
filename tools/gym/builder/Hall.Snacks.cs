using System.Numerics;
using static Model;

/// <summary>The Duck Stop: what a school sells when there is a match.</summary>
sealed partial class Hall
{
    static readonly Vector4 Ketchup = Rgb(188, 28, 22, 1.4f), Mustard = Rgb(236, 180, 32, 1.4f), Corn = Rgb(250, 232, 178, 0.8f);

    // ---- what comes over the counter ----

    /// <summary>One piece of popcorn.</summary>
    void Kernel(Vector3 at, float r, int seed)
    {
        On(Mat.Cloth, Dim(Corn, 0.92f + 0.16f * Model.Random(seed, 5))); for (int k = 0; k < 3; k++) { float a = k * 2.1f + seed; var o = V(MathF.Cos(a), 0.5f * R(seed, k + 3), MathF.Sin(a)) * (r * 0.55f); m.Ball(P(at + o), r * (0.62f + 0.2f * Model.Random(seed, k)), 6, 4); }
    }

    /// <summary>A heap of it inside a rectangle, w wide and d deep, from y up to high.</summary>
    void Popcorn(float w, float d, float y, float high, int count, int seed)
    {
        On(Mat.Cloth, Corn); float Top(float u, float v) { float a = 2f * u - 1f, b = 2f * v - 1f; return y + high * (0.35f + 0.65f * MathF.Max(0f, 1f - 0.8f * (a * a + b * b))) * (0.92f + 0.08f * MathF.Sin(a * 13f + b * 9f)); } m.Sheet(Few(10), Few(8), (u, v) => P((u - 0.5f) * w, Top(u, v), (v - 0.5f) * d), new Vector2(w * 3f, d * 3f), D(Y)); Fine(() => { for (int k = 0; k < count; k++) { float u = 0.06f + 0.88f * Model.Random(seed, k * 2), v = 0.06f + 0.88f * Model.Random(seed + 1, k * 2 + 1); Kernel(V((u - 0.5f) * w, Top(u, v) + 0.004f, (v - 0.5f) * d), 0.0095f + 0.003f * Model.Random(seed, k), seed + k); } });
    }

    /// <summary>A box of popcorn, striped, wider at the top.</summary>
    void CartonLying(int seed) => In(Tip(84.5f) * Move(0f, 0.0302f, -0.06f), () => Carton(false, seed));

    void Carton(bool full, int seed)
    {
        const float a = 0.042f, b = 0.058f, c = 0.03f, d = 0.042f, h = 0.125f; var red = Rgb(204, 30, 34); foreach (float turn in new[] { 0f, 90f, 180f, 270f }) In(Turn(turn), () =>
        {
            bool wide = turn is 0f or 180f; float lo = wide ? a : c, hi = wide ? b : d, zl = wide ? c : a, zh = wide ? d : b; int n = wide ? 7 : 5; for (int k = 0; k < n; k++) { float u0 = 2f * k / n - 1f, u1 = 2f * (k + 1) / n - 1f; On(Mat.Paint, k % 2 == 0 ? red : Snowy); m.Flat(P(u0 * lo, 0f, -zl), P(u0 * hi, h, -zh), P(u1 * hi, h, -zh), P(u1 * lo, 0f, -zl), D(V(0f, -0.1f, -1f))); }
            On(Mat.Paint, Snowy); m.BothSides(() => m.Flat(P(-hi, h, -zh), P(-hi * 0.55f, h + 0.012f, -zh - 0.002f), P(hi * 0.55f, h + 0.012f, -zh - 0.002f), P(hi, h, -zh), D(-Z)));
        });
        Fine(() => { On(Mat.Paint, Snowy); Turned(V(0f, 0.066f, -0.0362f), V(0f, -0.1f, -1f), 20, V(0.024f, 0f), V(0.024f, 0.0008f), V(0f, 0.0009f)); Coin("s b", V(0f, 0.066f, -0.0374f), X, V(0f, 1f, -0.1f), 0.021f); });
        if (!full)
        {
            // Empty: its inside
            On(Mat.Paint, Snowy); foreach (float turn in new[] { 0f, 90f, 180f, 270f }) In(Turn(turn), () => { bool wide = turn is 0f or 180f; float lo = wide ? a : c, hi = wide ? b : d, zl = (wide ? c : a) - 0.001f, zh = (wide ? d : b) - 0.001f; m.Flat(P(-lo, 0.002f, -zl), P(lo, 0.002f, -zl), P(hi, h, -zh), P(-hi, h, -zh), D(V(0f, 0.1f, 1f))); });
            m.Flat(P(-a, 0.002f, -c), P(-a, 0.002f, c), P(a, 0.002f, c), P(a, 0.002f, -c), D(Y)); return;
        }
        On(Mat.Paint, Rgb(222, 214, 196)); m.Flat(P(-b * 0.97f, h * 0.9f, -d * 0.97f), P(-b * 0.97f, h * 0.9f, d * 0.97f), P(b * 0.97f, h * 0.9f, d * 0.97f), P(b * 0.97f, h * 0.9f, -d * 0.97f), D(Y)); Popcorn(2f * b * 0.94f, 2f * d * 0.94f, h * 0.9f, 0.045f, 26, seed);
    }

    /// <summary>A carton of milk with a roof.</summary>
    void Milk() { On(Mat.Paint, Snowy); Block(-0.035f, 0f, -0.035f, 0.035f, 0.1f, 0.035f, 0.001f); foreach (float turn in new[] { 0f, 180f }) In(Turn(turn), () => { Front("carton", 0f, 0.05f, -0.0354f, 0.07f, 0f, 0.098f); m.Flat(P(-0.035f, 0.1f, -0.035f), P(-0.035f, 0.128f, 0f), P(0.035f, 0.128f, 0f), P(0.035f, 0.1f, -0.035f), D(V(0f, 0.8f, -0.6f))); }); foreach (int s in Two) m.Three(new(P(s * 0.033f, 0.1f, -0.034f), D(X) * s, default), new(P(s * 0.03f, 0.128f, 0f), D(X) * s, default), new(P(s * 0.033f, 0.1f, 0.034f), D(X) * s, default), D(X) * s); Block(-0.035f, 0.126f, -0.0012f, 0.035f, 0.144f, 0.0012f); }

    void Doughnut(Vector4 icing, bool sprinkles, int fine = 22)
    {
        int n = Few(fine + 2), q = Few(fine / 2 + 1); Vector3 At(float a, float b, float r) => V((0.029f + r * MathF.Cos(b)) * MathF.Cos(a), 0.0165f + r * MathF.Sin(b), (0.029f + r * MathF.Cos(b)) * MathF.Sin(a)); On(Mat.Paint, Rgb(204, 140, 66, 1.1f)); Pipe(0.0165f, q, true, Enumerable.Range(0, n).Select(k => At(k * MathF.Tau / n, 0f, 0f)).ToArray()); On(Mat.Paint, icing); m.Sheet(n, Few(8), (u, v) => { float a = u * MathF.Tau; return P(At(a, MathF.PI * (0.04f + 0.92f * v) + 0.1f * MathF.Sin(a * 5f) * (0.5f - v), 0.0178f)); }, new Vector2(0.2f, 0.06f), D(Y)); if (sprinkles) Fine(() => { for (int k = 0; k < fine; k++) { On(Mat.Paint, Playful[k % 6]); float a = k * 2.39996f, b = MathF.PI * (0.3f + 0.4f * Model.Random(k, 7)); var p = At(a, b, 0.0184f); var t = V(R(k, 8), 0f, R(k, 9)); t = Vector3.Normalize(t + V(0.01f, 0f, 0f)) * 0.0026f; Bar(p - t, p + t, 0.0009f, fine > 20 ? 4 : 3, fine > 20); } });
    }

    /// <summary>A hot dog in its paper tray.</summary>
    void HotDog(bool mustard)
    {
        On(Mat.Paint, Snowy); foreach (int s in Two) m.BothSides(() => m.Flat(P(-0.09f, 0.001f, s * 0.026f), P(-0.095f, 0.028f, s * 0.042f), P(0.095f, 0.028f, s * 0.042f), P(0.09f, 0.001f, s * 0.026f), D(V(0f, 0.3f, s)))); Block(-0.09f, 0f, -0.026f, 0.09f, 0.002f, 0.026f); On(Mat.Paint, Rgb(216, 152, 78, 1.1f)); foreach (int s in Two) Loft(Rounded(0.034f, 0.036f, 0.015f, 4), 10, t => { float e = MathF.Abs(2f * t - 1f), k = e > 0.8f ? MathF.Sqrt(MathF.Max(0.05f, 1f - MathF.Pow((e - 0.8f) / 0.2f, 2f))) : 1f; return (V(0.082f * (2f * t - 1f), 0.021f, s * 0.0165f), Z * k, Y * k); });
        On(Mat.Paint, Rgb(160, 62, 34, 1.7f)); Loft(Rounded(0.024f, 0.024f, 0.0115f, 4), 12, t => { float e = MathF.Abs(2f * t - 1f), k = e > 0.88f ? MathF.Sqrt(MathF.Max(0.05f, 1f - MathF.Pow((e - 0.88f) / 0.12f, 2f))) : 1f; return (V(0.095f * (2f * t - 1f), 0.039f + 0.004f * e * e, 0f), Z * k, Y * k); }); On(Mat.Paint, mustard ? Mustard : Ketchup); Fine(() => Pipe(0.0028f, 6, false, Enumerable.Range(0, 34).Select(k => { float t = k / 33f; return V(-0.074f + 0.148f * t, 0.0515f, 0.0065f * MathF.Sin(t * 34f)); }).ToArray()));
    }

    /// <summary>A soft bottle with a nose.</summary>
    void Squeeze(string print, Vector4 color) { On(Mat.Paint, color); Turned(0f, 0f, 0f, 22, V(0f, 0.002f), V(0.029f, 0f), V(0.031f, 0.004f), V(0.031f, 0.11f), V(0.026f, 0.13f), V(0.024f, 0.133f), V(0.024f, 0.148f), V(0.012f, 0.152f), V(0.004f, 0.195f), V(0f, 0.196f)); Fine(() => Wrap(print, 0f, 0f, 0.028f, 0.088f, 0.0314f, 0.0314f, -80f, 80f, 14)); }

    /// <summary>A crate of plastic with bottles in it. 0.4 by 0.3.</summary>
    void BottleCrate(Vector4 color, int seed, bool full = true)
    {
        On(Mat.Paint, color); const float w = 0.2f, d = 0.15f, h = 0.27f; foreach (int s in Two) { Board2(s, w, d, h); Block(MathF.Min(s * w, s * (w - 0.012f)), 0f, -d, MathF.Max(s * w, s * (w - 0.012f)), 0.13f, d, 0.002f); Block(MathF.Min(s * w, s * (w - 0.012f)), 0.205f, -d, MathF.Max(s * w, s * (w - 0.012f)), h, d, 0.003f); foreach (int e in Two) Block(MathF.Min(s * w, s * (w - 0.012f)), 0.13f, e * (d - 0.03f) - 0.03f, MathF.Max(s * w, s * (w - 0.012f)), 0.205f, e * (d - 0.03f) + 0.03f, 0.002f); } Block(-w + 0.012f, 0.004f, -d + 0.01f, w - 0.012f, 0.012f, d - 0.01f);
        void Board2(int s, float a, float b, float c) { float z0 = MathF.Min(s * b, s * (b - 0.01f)), z1 = MathF.Max(s * b, s * (b - 0.01f)); Block(-a, 0f, z0, a, 0.15f, z1, 0.002f); Block(-a, 0.225f, z0, a, c, z1, 0.003f); for (int k = 0; k < 5; k++) Block(-a + k * (2f * a - 0.03f) / 4f, 0.15f, z0, -a + 0.03f + k * (2f * a - 0.03f) / 4f, 0.225f, z1, 0.001f); }
        for (int k = 0; k < 12; k++) { if (!full && Model.Random(seed, k) < 0.45f) continue; float x = -0.144f + k % 4 * 0.096f, z = -0.092f + k / 4 * 0.092f; int n = k; In(Move(x, 0.012f, z), () => { On(Mat.Paint, n % 5 == seed % 5 ? Rgb(196, 96, 24, 1.8f) : Rgb(58, 96, 40, 1.8f)); Turned(0f, 0f, 0f, Few(14), V(0f, 0.002f), V(0.03f, 0f), V(0.032f, 0.004f), V(0.032f, 0.145f), V(0.024f, 0.18f), V(0.0125f, 0.205f), V(0.012f, 0.235f), V(0.0135f, 0.237f), V(0.0135f, 0.243f)); On(Mat.Steel, n % 3 == 0 ? Crimson : Brass); Turned(0f, 0.24f, 0f, Few(14), V(0.0145f, 0f), V(0.015f, 0.002f), V(0.0135f, 0.007f), V(0f, 0.008f)); }); }
        Fine(() => { Small("s club", V(0f, 0.075f, -d - 0.0006f), X, Y, 0.17f); });
    }

    // ---- machines ----

    /// <summary>A popcorn machine: red, lit, half full. 0.56 wide, 0.46 deep, 0.86 high.</summary>
    void PopcornMachine()
    {
        const float w = 0.28f, d = 0.23f, y0 = 0.17f, y1 = 0.68f; var red = Rgb(190, 26, 28, 1.5f); On(Mat.Paint, red); Block(-w, 0.018f, -d, w, y0, d, 0.008f); Block(-w - 0.012f, y1, -d - 0.012f, w + 0.012f, y1 + 0.03f, d + 0.012f, 0.005f); foreach (int a in Two) foreach (int b in Two) { On(Mat.Rubber, Coal); Turned(a * (w - 0.04f), 0f, b * (d - 0.04f), 12, V(0.018f, 0f), V(0.018f, 0.018f)); On(Mat.Paint, red); Block(a * (w - 0.009f) - 0.009f, y0, b * (d - 0.009f) - 0.009f, a * (w - 0.009f) + 0.009f, y1, b * (d - 0.009f) + 0.009f, 0.002f); }
        // A roof like a little circus tent, its name on the front
        Loft([V(-1f, -1f), V(1f, -1f), V(1f, 1f), V(-1f, 1f)], 6, t => (V(0f, y1 + 0.03f + 0.15f * t, 0f), X * ((w + 0.006f) * (1f - 0.55f * MathF.Pow(t, 0.8f))), Z * ((d + 0.006f) * (1f - 0.62f * MathF.Pow(t, 0.8f))))); On(Mat.Steel, Brass); m.Ball(P(0f, y1 + 0.195f, 0f), 0.02f, 16, 10); In(Tip(-13f) * Move(0f, y1 + 0.05f, -d - 0.0142f), () => { On(Mat.Steel, Brass); Panel(0f, 0.045f, 0.3f, 0.13f, 0.012f, -0.006f, 0.002f, 0.002f); Front("kernels", 0f, 0.045f, -0.0064f, 0.176f, 0.35f, 0.117f); });
        // Glass all around, a light, the kettle on its rod, the heap
        m.Shining(Rgb(255, 206, 130), 3f); Turned(0f, y1 - 0.035f, -0.12f, 12, V(0f, 0f), V(0.018f, 0.008f), V(0.018f, 0.02f), V(0.01f, 0.034f)); m.Halo(P(0f, y1 - 0.02f, -0.12f), 0.22f, Rgb(255, 190, 110), 0.3f); Light(Lamp.Bulb(zone, P(0f, y1 - 0.06f, -0.12f), 0.03f, L(Rgb(255, 200, 120), 70f))); On(Mat.Steel, Chrome); In(Tip(-6f) * Move(0.02f, y1 - 0.2f, 0.04f), () => { Turned(0f, 0f, 0f, 24, V(0f, 0f), V(0.07f, 0.002f), V(0.078f, 0.012f), V(0.078f, 0.09f), V(0.08f, 0.092f), V(0.08f, 0.1f)); Turned(0f, 0.1f, 0f, 24, V(0.081f, 0f), V(0.07f, 0.008f), V(0.02f, 0.014f), V(0.008f, 0.016f), V(0.008f, 0.1f)); Bar(V(0.078f, 0.05f, 0f), V(0.24f, 0.055f, 0f), 0.006f, 8); On(Mat.Wood, Oak); Turned(V(-0.075f, 0.05f, 0f), -X, 12, V(0.007f, 0f), V(0.01f, 0.02f), V(0.01f, 0.08f), V(0f, 0.085f)); });
        Popcorn(2f * w - 0.03f, 2f * d - 0.03f, y0, 0.19f, 150, 3); Fine(() => { for (int k = 0; k < 12; k++) Kernel(V(0.05f * R(k, 1) + 0.02f, y1 - 0.09f - 0.02f * Model.Random(k, 3), 0.05f * R(k, 2) + 0.03f), 0.011f, 90 + k); });
        On(Mat.Clear, new Vector4(w, 0.25f, 3f, 1.2f)); m.LetsLightBy = true; m.Flat(P(-w + 0.016f, y0, -d + 0.004f), P(-w + 0.016f, y1, -d + 0.004f), P(w - 0.016f, y1, -d + 0.004f), P(w - 0.016f, y0, -d + 0.004f), D(-Z)); foreach (int s in Two) m.Flat(P(s * (w - 0.004f), y0, -d + 0.016f), P(s * (w - 0.004f), y1, -d + 0.016f), P(s * (w - 0.004f), y1, d - 0.016f), P(s * (w - 0.004f), y0, d - 0.016f), D(X) * s); m.LetsLightBy = false;
        Fine(() => { Front("s club", 0f, 0.095f, -d - 0.0006f, 0.16f); On(Mat.Steel, Brass); foreach (int s in Two) { Panel(s * 0.19f, 0.095f, 0.09f, 0.05f, 0.006f, -d - 0.004f, -d, 0.002f); Turned(V(s * 0.19f, 0.095f, -d - 0.004f), -Z, 14, V(0.006f, 0f), V(0.006f, 0.01f), V(0.012f, 0.016f), V(0f, 0.022f)); } In(Tip(70f) * Turn(25f) * Move(0.15f, y0 + 0.13f, -0.08f), () => { On(Mat.Steel, Alu); Loft(Rounded(0.07f, 0.035f, 0.015f, 3), 5, t => (V(0f, 0.1f * t, 0f), X * (1f - 0.3f * t), Z * (1f - 0.2f * t))); Bar(V(0f, 0.1f, 0f), V(0f, 0.19f, 0.01f), 0.007f, 8); }); Slits(-0.12f, 0.03f, 0.12f, 0.05f, -d - 0.0004f, 14); });
    }

    /// <summary>Sausages turning on hot rollers behind a bent pane, buns in the drawer below. 0.62 wide.</summary>
    void HotDogRoller()
    {
        const float w = 0.31f, d = 0.24f; On(Mat.Steel, Rgb(190, 194, 198, 1.1f)); foreach (int a in Two) foreach (int b in Two) Turned(a * (w - 0.04f), 0f, b * (d - 0.04f), 12, V(0.016f, 0f), V(0.016f, 0.01f), V(0.01f, 0.012f), V(0.01f, 0.03f)); Block(-w, 0.03f, -d, w, 0.13f, d, 0.006f); foreach (int s in Two) Cut([V(-d, 0.13f), V(d, 0.13f), V(d, 0.25f), V(-d, 0.18f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), s * (w - 0.007f) - 0.007f, s * (w - 0.007f) + 0.007f, 0.002f, true, true);
        for (int k = 0; k < 9; k++) { float z = -0.19f + k * 0.047f, y = 0.158f + 0.0075f * k; On(Mat.Steel, Chrome); Bar(V(-w + 0.014f, y, z), V(w - 0.014f, y, z), 0.0165f, Few(14), false); if (k == 8) break; for (int j = 0; j < 2; j++) { if ((k * 3 + j * 5) % 7 == 2) continue; float x = -0.14f + j * 0.28f + 0.02f * R(k, j); On(Mat.Paint, Rgb(166 - k * 4, 66 + k * 2, 36, 1.9f)); Loft(Rounded(0.027f, 0.027f, 0.013f, 4), Few(10), t => { float e = MathF.Abs(2f * t - 1f), q = e > 0.86f ? MathF.Sqrt(MathF.Max(0.05f, 1f - MathF.Pow((e - 0.86f) / 0.14f, 2f))) : 1f; return (V(x + 0.085f * (2f * t - 1f), y + 0.0245f, z + 0.0235f), Z * q, Y * q); }); } }
        On(Mat.Clear, new Vector4(w, 0.2f, 7f, 1.2f)); m.LetsLightBy = true; m.Sheet(1, Few(10), (u, v) => { float a = v * 1.9f; return P(-w + 0.01f + (2f * w - 0.02f) * u, 0.18f + 0.22f * MathF.Sin(a) * 1.05f, -d - 0.005f + 0.3f * (1f - MathF.Cos(a)) * 0.9f); }, new Vector2(1f, 1f)); m.LetsLightBy = false; On(Mat.Steel, Chrome); foreach (int s in Two) Pipe(0.005f, 7, false, Enumerable.Range(0, 11).Select(k => { float a = k / 10f * 1.9f; return V(s * (w - 0.008f), 0.18f + 0.231f * MathF.Sin(a), -d - 0.005f + 0.27f * (1f - MathF.Cos(a))); }).ToArray());
        Fine(() => { Front("dogs", 0f, 0.08f, -d - 0.0006f, 0.3f); foreach (int s in Two) In(Move(s * 0.25f, 0.08f, -d), () => { On(Mat.Paint, Coal); Ridged(V(0f, 0f, 0f), -Z, 0.018f, 0.02f, 14, 0.0015f); On(Mat.Paint, White); Block(-0.0012f, 0.003f, -0.0206f, 0.0012f, 0.016f, -0.0198f); }); Led(0.2f, 0.1f, -d, -Z, 0.004f, Rgb(255, 80, 40)); });
    }

    /// <summary>Two tanks of ice that is always turning: one blue, one red. 0.42 wide, 0.5 deep, 0.76 high.</summary>
    void SlushMachine()
    {
        const float w = 0.21f; On(Mat.Paint, Rgb(228, 230, 232, 1.2f)); Block(-w, 0.03f, -0.1f, w, 0.34f, 0.25f, 0.012f); Block(-w, 0.03f, -0.25f, w, 0.06f, -0.1f, 0.006f); On(Mat.Paint, Coal); foreach (int a in Two) foreach (float z in new[] { -0.21f, 0.2f }) Turned(a * 0.16f, 0f, z, 12, V(0.018f, 0f), V(0.018f, 0.03f)); Fine(() => { Slits(-0.17f, -0.0f + 0.075f, 0.17f, 0.125f, -0.1004f, 6, true); Front("slush", 0f, 0.225f, -0.1006f, 0.25f, 0.2f); On(Mat.Steel, Alu); for (int k = 0; k < 9; k++) Block(-0.18f + k * 0.0425f, 0.06f, -0.24f, -0.17f + k * 0.0425f, 0.064f, -0.11f); });
        foreach (int s in Two)
        {
            float x = s * 0.105f; var ice = s < 0 ? Rgb(20, 120, 230, 1.5f) : Rgb(224, 30, 52, 1.5f); Vector2[] tank = [V(-0.09f, 0f), V(0.09f, 0f), V(0.09f, 0.2f), V(0.075f, 0.27f), V(0.04f, 0.3f), V(-0.04f, 0.3f), V(-0.075f, 0.27f), V(-0.09f, 0.2f)]; On(Mat.Paint, ice); Cut(tank.Select(q => V(q.X * 0.95f, MathF.Min(q.Y, 0.2f + 0.012f * MathF.Sin(q.X * 40f)) + 0.004f)).Distinct().ToArray(), P(x, 0.345f, 0f), D(X), D(Y), D(-Z), -0.235f, 0.18f, 0.004f, true, true); Fine(() => { for (int k = 0; k < 26; k++) m.Ball(P(x + 0.076f * R(k, 11 + s), 0.549f + 0.006f * R(k, 12), 0.03f + 0.19f * R(k, 13)), 0.012f + 0.006f * Model.Random(k, 14), 7, 4); });
            On(Mat.Paint, Snowy); Fine(() => { for (int k = 0; k < 30; k++) { float a = k * 0.55f; Strip(V(x + 0.03f * MathF.Cos(a), 0.47f + 0.03f * MathF.Sin(a), -0.1865f), V(x + 0.082f * MathF.Cos(a), 0.45f + 0.075f * MathF.Sin(a), -0.1865f), 0.003f, 0.003f); if (k > 10) break; } Bar(V(x, 0.46f, -0.19f), V(x, 0.46f, 0.22f), 0.012f, 10); });
            On(Mat.Clear, new Vector4(0.1f, 0.15f, s + 4f, 1.3f)); m.LetsLightBy = true; Cut(tank, P(x, 0.343f, 0f), D(X), D(Y), D(-Z), -0.24f, 0.19f, 0f, false, true); m.LetsLightBy = false; On(Mat.Paint, Rgb(228, 230, 232, 1.2f)); Block(x - 0.096f, 0.64f, -0.196f, x + 0.096f, 0.665f, 0.246f, 0.008f); On(Mat.Paint, Rgb(20, 21, 24)); Fine(() => Turned(0f, 0f, 0f, 3, V(0f, 0f), V(0f, 0f)));
            On(Mat.Paint, ice); Block(x - 0.018f, 0.335f, -0.24f, x + 0.018f, 0.375f, -0.188f, 0.005f); Block(x - 0.01f, 0.29f, -0.232f, x + 0.01f, 0.34f, -0.208f, 0.004f); On(Mat.Paint, Coal); Strip(V(x, 0.37f, -0.225f), V(x, 0.42f, -0.262f), 0.02f, 0.009f, 0.003f); m.Ball(P(x, 0.424f, -0.266f), 0.013f, 14, 9);
        }
        m.Shining(Rgb(236, 244, 255), 1.6f); Block(-0.19f, 0.635f, 0.05f, 0.19f, 0.6395f, 0.1f); Light(Lamp.Panel(zone, P(0f, 0.62f, -0.02f), D(X) * 0.17f, D(Z) * 0.1f, L(Rgb(230, 240, 255), 3f)));
    }

    // ---- the stand ----

    /// <summary>A tall fridge, lit from inside, its name on top. 0.72 wide, 1.95 high.</summary>
    void Fridge()
    {
        const float w = 0.36f, d = 0.62f, x0 = -0.31f, x1 = 0.31f, y0 = 0.22f, y1 = 1.62f; On(Mat.Paint, Rgb(30, 52, 116, 1.3f)); Board(-w, 0.08f, w, 1.92f, -d, V4(x0, y0, x1, y1)); foreach (int s in Two) m.Flat(P(s * w, 0.08f, -d), P(s * w, 1.92f, -d), P(s * w, 1.92f, -0.02f), P(s * w, 0.08f, -0.02f), D(X) * s); m.Flat(P(-w, 1.92f, -d), P(-w, 1.92f, -0.02f), P(w, 1.92f, -0.02f), P(w, 1.92f, -d), D(Y)); On(Mat.Paint, Coal); Block(-w + 0.02f, 0f, -d + 0.03f, w - 0.02f, 0.08f, -0.04f); Fine(() => Slits(-0.28f, 0.1f, 0.28f, 0.18f, -d - 0.0004f, 7, true)); On(Mat.Paint, Rgb(238, 240, 242)); Hollow(x0, y0, x1, y1, -d, -0.08f);
        Front("fridge", 0f, 1.77f, -d - 0.0008f, 0.66f, 1.05f); m.Shining(Rgb(230, 240, 255), 2.6f); foreach (int s in Two) Bar(V(s * 0.285f, y0 + 0.03f, -d + 0.045f), V(s * 0.285f, y1 - 0.03f, -d + 0.045f), 0.0085f, 8); foreach (int s in Two) Light(Lamp.Tube(zone, P(s * 0.27f, y0 + 0.05f, -d + 0.05f), P(s * 0.27f, y1 - 0.05f, -d + 0.05f), 0.01f, L(Rgb(230, 240, 255), 6f)));
        for (int r = 0; r < 5; r++)
        {
            float y = y0 + (r == 0 ? 0.0005f : 0.006f + r * 0.278f); if (r > 0) { On(Mat.Steel, Chrome); foreach (float z in new[] { -d + 0.08f, -0.35f, -0.1f }) Bar(V(x0, y - 0.006f, z), V(x1, y - 0.006f, z), 0.0036f, 5, false); if (!Rough) for (int k = 0; k < 20; k++) Bar(V(x0 + 0.015f + k * 0.031f, y - 0.002f, -d + 0.08f), V(x0 + 0.015f + k * 0.031f, y - 0.002f, -0.1f), 0.0018f, 4, false); }
            int row = r; for (int k = 0; k < 7; k++) for (int j = 0; j < (Rough ? 1 : 3); j++) { if (Model.Random(r * 50 + k * 3, j + 85) < (j == 0 ? 0.12f : 0.05f)) continue; int n = k, jj = j; In(Turn(90f * R(k + r * 9, 86)) * Move(x0 + 0.05f + k * 0.0867f, y, -d + 0.125f + j * 0.085f), () => { if (Rough || jj > 0) { On(Mat.Paint, row is 1 or 3 && n >= 3 ? (n < 5 ? Rgb(60, 160, 70, 1.4f) : Rgb(196, 40, 60, 1.4f)) : row == 1 || row == 3 ? Rgb(30, 90, 190) : row == 2 ? Rgb(240, 150, 40) : Rgb(150, 200, 230)); Turned(0f, 0f, 0f, Rough ? 7 : 12, V(0.028f, 0f), V(0.028f, 0.115f), V(0.022f, 0.122f), V(row is 1 or 3 ? 0.02f : 0.012f, row is 1 or 3 ? 0.123f : 0.16f), V(0f, row is 1 or 3 ? 0.122f : 0.165f)); } else if (row is 1 or 3) Can(n < 3 ? "can" : n < 5 ? "can b" : "can c"); else if (row == 2) SportsBottle(Playful[n % 5], "s club"); else WaterBottle(1f); }); }
        }
        On(Mat.Clear, new Vector4(0.33f, 0.72f, 2f, 1.3f)); m.LetsLightBy = true; m.Flat(P(x0 - 0.02f, y0 - 0.02f, -d - 0.02f), P(x0 - 0.02f, y1 + 0.02f, -d - 0.02f), P(x1 + 0.02f, y1 + 0.02f, -d - 0.02f), P(x1 + 0.02f, y0 - 0.02f, -d - 0.02f), D(-Z)); m.LetsLightBy = false; On(Mat.Steel, Alu); foreach (float x in new[] { x0 - 0.01f, x1 + 0.01f }) Block(x - 0.022f, y0 - 0.035f, -d - 0.034f, x + 0.022f, y1 + 0.035f, -d - 0.002f, 0.005f); foreach (float y in new[] { y0 - 0.013f, y1 + 0.013f }) Block(x0 + 0.012f, y - 0.022f, -d - 0.034f, x1 - 0.012f, y + 0.022f, -d - 0.002f, 0.005f); On(Mat.Paint, Coal); Pipe(0.011f, 10, false, Smooth(4, V(x1 + 0.006f, 0.8f, -d - 0.034f), V(x1 + 0.006f, 0.82f, -d - 0.07f), V(x1 + 0.006f, 1.14f, -d - 0.07f), V(x1 + 0.006f, 1.16f, -d - 0.034f))); Fine(() => { In(Roll(5f) * Move(0.12f, 1.35f, -d - 0.021f), () => Small("s hurry", V(0f, 0f, 0f), X, Y, 0.12f)); In(Roll(-3f) * Move(-0.17f, 0.42f, -d - 0.021f), () => Small("s tour", V(0f, 0f, 0f), X, Y, 0.13f)); });
    }

    const float StopHalf = 2.4f;

    /// <summary>The stand itself: counter, posts, awning, sign. Its customers stand at -z.</summary>
    void Stand_()
    {
        const float w = StopHalf, f = -1f; var navy = Rgb(26, 48, 112, 1f); On(Mat.Paint, navy);
        // Boards side by side, a beam above, a kick plate below
        Block(-w, 0f, f + 0.022f, w, 1.02f, -0.86f, 0f, Model.Side.All & ~Model.Side.Back); int boards = Rough ? 8 : 40; float step = 2f * w / boards; for (int k = 0; k < boards; k++) { On(Mat.Wood, Vary(Rgb(34, 62, 140, 1.1f), k, 57, 0.08f)); Block(-w + k * step + 0.0015f, 0.13f, f, -w + (k + 1) * step - 0.0015f, 0.94f, f + 0.024f, 0.004f); } On(Mat.Paint, Rgb(224, 186, 82, 1.1f)); Block(-w - 0.01f, 0.94f, f - 0.018f, w + 0.01f, 0.99f, f + 0.02f, 0.006f); On(Mat.Steel, Plated); Block(-w, 0f, f - 0.004f, w, 0.13f, f + 0.02f, 0.001f); On(Mat.Paint, navy); foreach (int s in Two) Block(s * w - 0.025f, 0f, f - 0.006f, s * w + 0.025f, 1.02f, 0.5f, 0.004f);
        On(Mat.Wood, Oak with { W = 1.3f }); for (int k = 0; k < 5; k++) Block(-w - 0.1f, 1.02f, -1.17f + k * 0.126f, w + 0.1f, 1.064f, -1.17f + k * 0.126f + 0.125f, 0.0035f); On(Mat.Paint, Cream); Block(-w + 0.026f, 0.03f, -0.866f, w - 0.026f, 1.02f, -0.86f, 0f, Model.Side.Front); foreach (int s in Two) Block(s * (w - 0.028f) - 0.003f, 0.03f, -0.86f, s * (w - 0.028f) + 0.003f, 1.02f, 0.5f); On(Mat.Wood, Rgb(150, 112, 74)); Block(-w + 0.03f, 0.5f, -0.86f, w - 0.03f, 0.52f, -0.5f, 0.002f);
        // On its front: what there is, painted on a board
        On(Mat.Paint, Cream); Panel(0f, 0.55f, 1.86f, 0.55f, 0.02f, f - 0.016f, f + 0.002f, 0.005f); Big("popcorn", 0f, 0.55f, f - 0.0166f, 1.78f); On(Mat.Steel, Brass); Fine(() => { foreach (int s in Two) foreach (int e in Two) Screw(s * 0.9f, 0.55f + e * 0.245f, f - 0.016f, -Z, 0.01f, 10); }); foreach (int s in Two) Medallion(s * 1.62f, 0.55f, f - 0.002f);
        void Medallion(float x, float y, float z) { On(Mat.Paint, Rgb(224, 186, 82, 1.1f)); Turned(V(x, y, z), -Z, 36, V(0.25f, 0f), V(0.25f, 0.008f), V(0.244f, 0.014f), V(0.222f, 0.014f), V(0.218f, 0.01f), V(0f, 0.01f)); On(Mat.Paint, Cream); Turned(V(x, y, z - 0.0085f), -Z, 36, V(0.216f, 0f), V(0.216f, 0.004f), V(0f, 0.004f)); In(Move(x - 0.01f, y - 0.105f, z - 0.03f), () => In(Turn(90f), () => In(Matrix4x4.CreateScale(0.22f, 1f, 1f), () => Duck(0.27f, DuckYellow, Bill, Rgb(196, 34, 34))))); }
        // Posts, beams, struts and rafters: all of it under the canvas, which slopes from 2.99 at the back to 2.41 at its front edge
        On(Mat.Paint, Cream); foreach (int s in Two)
        {
            Block(s * (w + 0.02f) - 0.04f, 1.064f, -1.04f, s * (w + 0.02f) + 0.04f, 2.47f, -0.96f, 0.006f); Block(s * (w + 0.02f) - 0.04f, 0f, 0.95f, s * (w + 0.02f) + 0.04f, 2.92f, 1.03f, 0.006f); Strip(V(s * (w + 0.02f), 2.44f, -1f), V(s * (w + 0.02f), 2.88f, 0.985f), 0.08f, 0.1f, 0.006f); Strip(V(s * (w - 0.02f), 2.04f, -1f), V(s * (w - 0.4f), 2.42f, -1f), 0.05f, 0.05f, 0.004f);
            Strip(V(s * 1.4f, 2.445f, -1f), V(s * 1.4f, 2.885f, 0.985f), 0.05f, 0.07f, 0.004f);
        }
        Block(-w - 0.06f, 2.395f, -1.045f, w + 0.06f, 2.495f, -0.95f, 0.006f); Block(-w - 0.06f, 2.84f, 0.945f, w + 0.06f, 2.94f, 1.035f, 0.006f); Block(-w, 2.795f, 0.625f, w, 2.85f, 0.675f, 0.004f);
        const int stripes = 17; float reach = w + 0.16f; for (int k = 0; k < stripes; k++)
        {
            float x0 = -reach + k * 2f * reach / stripes, x1 = x0 + 2f * reach / stripes, mid = (x0 + x1) / 2f, half = (x1 - x0) / 2f; Vector3 At(float u, float v) => V(x0 + (x1 - x0) * u, 2.99f - 0.58f * v - 0.028f * MathF.Sin(v * MathF.PI) * (0.6f + 0.4f * MathF.Cos((x0 + (x1 - x0) * u) * 5.2f)), 1.0f - 2.52f * v); On(Mat.Cloth, k % 2 == 0 ? Rgb(30, 62, 150) : Cream); m.BothSides(() => m.Sheet(Rough ? 1 : 2, Rough ? 3 : 18, (u, v) => P(At(u, v)), new(half * 2f, 2.6f)));
            int n = Rough ? 4 : 9; m.BothSides(() => m.Sheet(n, 1, (u, v) => { float a = 2f * u - 1f; return P(V(mid + a * half, v < 0.5f ? At(u, 1f).Y : 2.41f - 0.12f - 0.07f * MathF.Sqrt(MathF.Max(0f, 1f - a * a)), -1.52f - 0.012f * v)); }, new(half * 2f, 0.2f)));
        }
        On(Mat.Steel, Dark); Bar(V(-reach, 2.405f, -1.51f), V(reach, 2.405f, -1.51f), 0.014f, 10); foreach (float x in new[] { -w, -w / 3f, w / 3f, w }) Bar(V(x, 2.46f, -1.03f), V(x, 2.398f, -1.51f), 0.011f, 8);
        // The sign over it, bulbs around it that run. What holds it goes through the canvas, with a flap round it
        float sw = 3.5f, sh = sw * 300f / 1400f, sy = 2.76f + sh / 2f; On(Mat.Paint, Rgb(22, 26, 44)); Panel(0f, sy, sw + 0.22f, sh + 0.22f, 0.05f, -1.12f, -1.0f, 0.01f); On(Mat.Paint, Rgb(224, 186, 82, 1.2f)); Pipe(0.016f, 8, true, Rounded(sw + 0.21f, sh + 0.21f, 0.05f, 4).Select(q => V(q.X, sy + q.Y, -1.12f)).ToArray()); Big("stop", 0f, sy, -1.1212f, sw, 0.95f); foreach (int s in Two) { On(Mat.Steel, Dark); Strip(V(s * 1.4f, 2.44f, -1.02f), V(s * 1.4f, sy - 0.3f, -1.05f), 0.07f, 0.05f); Strip(V(s * 1.4f, sy + 0.3f, -1.0f), V(s * 1.4f, 2.675f, 0.02f), 0.04f, 0.04f, 0.003f); On(Mat.Rubber, Coal); foreach (var (z, deep) in new[] { (-1.023f, 0.05f), (-0.055f, 0.055f) }) { float v = (1f - z) / 2.52f, top = 2.99f - 0.58f * v - 0.028f * MathF.Sin(v * MathF.PI) * (0.6f + 0.4f * MathF.Cos(s * 1.4f * 5.2f)); In(Tip(-13f) * Move(s * 1.4f, top, z), () => Block(-0.056f, -0.002f, -deep, 0.056f, 0.004f, deep, 0.002f)); } }
        int across = 26, up = 5; var bulbs = new List<Vector3>(); for (int k = 0; k <= across; k++) foreach (int s in Two) bulbs.Add(V(-sw / 2f - 0.05f + k * (sw + 0.1f) / across, sy + s * (sh / 2f + 0.052f), -1.121f)); for (int k = 1; k < up; k++) foreach (int s in Two) bulbs.Add(V(s * (sw / 2f + 0.052f), sy - sh / 2f - 0.052f + k * (sh + 0.104f) / up, -1.121f)); for (int k = 0; k < bulbs.Count; k++) { var p = bulbs[k]; m.Shining(Rgb(255, 214, 140), 2f); m.Ball(P(p), 0.0155f, Few(10), Few(6)); } Light(Lamp.Panel(zone, P(0f, sy, -1.2f), D(-X) * 1.6f, D(Y) * 0.33f, L(Rgb(255, 224, 170), 1.3f)));
        // And who it all belongs to, on a board with two brackets
        On(Mat.Wood, Oak); foreach (int s in Two) Strip(V(0.35f + s * 0.17f, sy + sh / 2f + 0.057f, -0.68f), V(0.35f + s * 0.17f, sy + 0.1f, -1.005f), 0.03f, 0.03f, 0.003f);
        In(Turn(-14f) * Move(0.35f, sy + sh / 2f + 0.115f, -0.86f), () => { On(Mat.Wood, Oak); Block(-0.24f, -0.06f, -0.2f, 0.24f, 0f, 0.24f, 0.006f); Duck(0.86f, DuckYellow, Bill, Rgb(196, 34, 34)); });
    }

    /// <summary>What stands behind the counter: cupboards, a fridge, shelves, the menu.</summary>
    void StopBack()
    {
        const float f = 0.52f; On(Mat.Wood, Rgb(168, 132, 92)); m.Split = 0.44f; if (Rough) Block(-1.6f, 0.96f, 1.02f, 2.36f, 2.8f, 1.05f); else for (int k = 0; k < 9; k++) Block(-1.6f, 0.96f + k * 0.2f, 1.02f, 2.36f, 0.96f + k * 0.2f + 0.192f, 1.045f, 0.003f, Model.Side.All & ~Model.Side.Front); m.Split = 0f; On(Mat.Paint, Cream); Block(-1.58f, 0.08f, f, 2.36f, 0.9f, 1.05f, 0f, Model.Side.Back | Model.Side.Left | Model.Side.Right); On(Mat.Paint, Coal); Block(-1.56f, 0f, f + 0.06f, 2.34f, 0.08f, 1.05f, 0f, Model.Side.Back);
        for (int k = 0; k < 6; k++) { float x = -1.25f + k * 0.656f; int n = k; On(Mat.Paint, Cream); Panel(x, 0.49f, 0.64f, 0.79f, 0.004f, f - 0.02f, f - 0.001f, 0.003f, false); Fine(() => { On(Mat.Steel, Chrome); float side = n % 2 == 0 ? 1f : -1f; Pipe(0.005f, 7, false, V(x + side * 0.27f, 0.6f, f - 0.02f), V(x + side * 0.27f, 0.6f, f - 0.045f), V(x + side * 0.27f, 0.74f, f - 0.045f), V(x + side * 0.27f, 0.74f, f - 0.02f)); }); } On(Mat.Steel, Rgb(196, 200, 204, 1.2f)); Block(-1.6f, 0.9f, f - 0.04f, 2.36f, 0.94f, 1.05f, 0.005f);
        In(Move(-1.98f, 0f, 1.08f), Fridge); On(Mat.Steel, Dark); Block(-1.4f, 2.74f, 0.62f, 2.2f, 2.765f, 0.68f, 0.002f); m.Shining(Rgb(255, 226, 184), 2f); Block(-1.38f, 2.731f, 0.632f, 2.18f, 2.741f, 0.668f); On(Mat.Steel, Dark); foreach (float x in new[] { -1.2f, 0.4f, 2f }) Bar(V(x, 2.76f, 0.65f), V(x, 2.8f, 0.65f), 0.005f, 6, false);
        In(Move(-0.55f, 2.12f, 1.0094f), () => { On(Mat.Paint, Coal); Panel(0f, 0f, 1.56f, 0.99f, 0.006f, -0.012f, 0.01f); Big("menu", 0f, 0f, -0.0126f, 1.5f, 0.35f); On(Mat.Wood, Oak); foreach (int s in Two) { Block(s * 0.78f - 0.022f, -0.5f, -0.03f, s * 0.78f + 0.022f, 0.5f, 0f, 0.004f); Block(-0.758f, s * 0.49f - 0.022f, -0.029f, 0.758f, s * 0.49f + 0.022f, 0f, 0.004f); } });
        for (int r = 0; r < 3; r++)
        {
            float y = 1.32f + r * 0.38f; On(Mat.Wood, Oak); Block(0.42f, y, 0.78f, 2.3f, y + 0.026f, 1.02f, 0.003f); On(Mat.Steel, Dark); foreach (float x in new[] { 0.55f, 1.36f, 2.17f }) { Block(x - 0.012f, y - 0.14f, 1.011f, x + 0.012f, y, 1.02f); Strip(V(x, y - 0.13f, 1.012f), V(x, y - 0.006f, 0.83f), 0.012f, 0.006f); } int row = r;
            for (int k = 0; k < 13; k++) { float x = 0.5f + k * 0.143f; int n = k; Put_(x, y + 0.026f, 0.9f + 0.02f * R(row * 11 + k, 87), 12f * R(row * 11 + k, 88), () => { switch (row) { case 0: if (n < 6) Fine(() => Carton(false, n)); else if (n < 9) Syrup("syrup " + "abc"[n % 3], n); else if (n < 11) CoffeeBag(n % 2 == 0 ? "bag a" : "bag b", n); else Jar(n == 11 ? Rgb(216, 50, 60) : Rgb(70, 160, 90)); break; case 1: if (n % 4 == 3) CupStack(6, false); else if (n < 8) Mug(n % 3 == 0 ? "mug rock" : n % 3 == 1 ? "mug badge" : "mug skip", n % 3 == 1 ? Snowy : n % 3 == 0 ? Rgb(40, 70, 150) : Rgb(150, 34, 40)); else if (n > 9) Fine(() => Chips("chips " + "abc"[n % 3], 0.13f)); break; default: if (n < 5) Fine(() => Chips("chips " + "abc"[n % 3], 0.14f)); else if (n == 6) Plant(); else if (n == 8) Tissues(); else if (n > 9) Jar(Rgb(236, 170, 40)); break; } }); }
        }
        Put_(-1.36f, 0.94f, 0.74f, 6f, SlushMachine); Put_(0.78f, 0.94f, 0.76f, 8f, SoupKettle); Put_(1.3f, 0.94f, 0.78f, -30f, WaterKettle); Put_(0.02f, 0.94f, 0.74f, 0f, () => CupStack(9, false)); Put_(0.13f, 0.94f, 0.76f, 0f, () => CupStack(6, false)); Put_(0.24f, 0.94f, 0.74f, 0f, () => Lids(9)); Put_(-0.72f, 0.94f, 0.76f, 0f, EspressoMachine); Put_(-0.2f, 0.94f, 0.76f, 4f, () => Grinder(0.6f)); Put_(2.05f, 0.94f, 0.78f, -10f, () => { On(Mat.Paint, Snowy); Block(-0.2f, 0f, -0.14f, 0.2f, 0.012f, 0.14f, 0.004f); Fine(() => { for (int k = 0; k < 6; k++) In(Turn(70f * k) * Move(-0.13f + 0.052f * k, 0.012f, 0.045f * (k % 2 == 0 ? 1f : -1.2f)), () => Bun(k % 2)); }); });
        Fine(() => { In(Roll(-3f) * Move(0.33f, 2.12f, 1.0188f), () => Front("calendar", 0f, 0f, 0f, 0.16f)); });
        for (int k = 0; k < 3; k++) { int n = k; Put_(1.5f + (n == 2 ? -0.02f : 0.44f * (n - 1)), n == 2 ? 0.27f : 0f, 0.05f, 4f * R(n, 61), () => BottleCrate(n == 1 ? Rgb(190, 40, 36) : Rgb(236, 176, 30), n, n != 2)); }
    }

    /// <summary>On the counter, from the left to the right.</summary>
    void StopTop()
    {
        const float y = 1.064f; Put_(-1.98f, y, -0.86f, 4f, PopcornMachine); for (int k = 0; k < 4; k++) { int n = k; Put_(-1.6f + 0.125f * (n % 3) + (n == 3 ? 0.06f : 0f), y, n == 3 ? -1.085f : -0.95f, 14f * R(n, 63), () => Carton(true, n)); }
        Put_(-0.86f, y, -0.86f, 0f, HotDogRoller); Put_(-0.36f, y, -0.9f, 8f, () => { On(Mat.Steel, Alu); Block(-0.11f, 0f, -0.16f, 0.11f, 0.012f, 0.16f, 0.005f); foreach (float z in new[] { -0.09f, 0f, 0.09f }) { float zz = z; In(Turn(3f * R((int)(z * 100f), 3)) * Move(0f, 0.012f, zz), () => HotDog(zz > -0.05f)); } }); Put_(-0.16f, y, -1.04f, 0f, () => Squeeze("ketchup", Ketchup)); Put_(-0.085f, y, -1.05f, 20f, () => Squeeze("mustard", Mustard)); Put_(0.085f, y, -0.98f, -8f, Tissues);
        Put_(0.42f, y, -0.76f, 176f, Till); Put_(0.4f, y, -1.05f, -8f, CardReader); Put_(0.62f, y, -1.02f, 6f, TipJar); Put_(1.16f, y, -0.88f, 0f, DoughnutCase); Put_(1.68f, y, -0.92f, 0f, () => Jar(Rgb(226, 60, 90))); Put_(1.82f, y, -0.92f, 0f, () => Jar(Rgb(90, 190, 90))); Put_(1.96f, y, -0.92f, 0f, () => Jar(Rgb(240, 190, 40))); Put_(2.2f, y, -0.96f, -16f, () => Fine(() => { for (int k = 0; k < 3; k++) In(Move(-0.09f + 0.06f * k, 0f, 0.05f * k), () => Sweet("bar " + "abc"[k])); })); Put_(2.28f, y, -0.7f, 0f, () => { In(Turn(200f), () => Duck(0.12f, DuckYellow, Bill)); });
        // Open, on two chains; hours on the post
        In(Move(1.75f, 2.13f, -1.44f), () => { On(Mat.Paint, Rgb(26, 48, 112)); Panel(0f, 0f, 0.4f, 0.176f, 0.008f, -0.008f, 0.008f, 0.002f); Front("open", 0f, 0f, -0.0086f, 0.39f); Rear("open", 0f, 0f, 0.0086f, 0.39f); On(Mat.Steel, Brass); foreach (int s in Two) Pipe(0.002f, 5, false, V(s * 0.17f, 0.085f, 0f), V(s * 0.17f, 0.268f, -0.066f)); });
        foreach (float x in new[] { -1.5f, 0f, 1.5f }) { On(Mat.Rubber, Coal); Cable(0.0036f, 6, V(x, 2.45f, -0.952f), V(x, 2.4f, -0.8f), V(x, 2.26f, -0.78f)); On(Mat.Steel, Brass); Turned(V(x, 2.19f, -0.78f), Y, 16, V(0.024f, 0f), V(0.024f, 0.04f), V(0.014f, 0.06f), V(0.006f, 0.075f)); On(Mat.Paint, Rgb(190, 40, 36, 1.4f)); Turned(V(x, 2.06f, -0.78f), Y, 32, V(0.178f, 0f), V(0.18f, 0.004f), V(0.172f, 0.03f), V(0.14f, 0.075f), V(0.085f, 0.112f), V(0.04f, 0.13f), V(0.024f, 0.134f)); On(Mat.Paint, White); Turned(V(x, 2.06f, -0.78f), Y, 32, V(0.03f, 0.128f), V(0.083f, 0.108f), V(0.137f, 0.072f), V(0.169f, 0.028f), V(0.1775f, 0f)); m.Shining(Rgb(255, 220, 168), 2.4f); m.Ball(P(x, 2.11f, -0.78f), 0.034f, Few(14), Few(10)); m.Halo(P(x, 2.09f, -0.78f), 0.5f, Rgb(255, 206, 140), 0.3f); }
    }

    /// <summary>A case of glass with doughnuts on two shelves.</summary>
    void DoughnutCase()
    {
        const float w = 0.33f, d = 0.22f, h = 0.44f; On(Mat.Wood, Dark_); Block(-w - 0.01f, 0f, -d - 0.01f, w + 0.01f, 0.035f, d + 0.01f, 0.004f); On(Mat.Steel, Rgb(70, 72, 78, 1.1f)); foreach (int a in Two) foreach (int b in Two) Block(a * w - 0.006f, 0.035f, b * d - 0.006f, a * w + 0.006f, h, b * d + 0.006f, 0.001f); Block(-w - 0.008f, h, -d - 0.008f, w + 0.008f, h + 0.014f, d + 0.008f, 0.003f); m.Shining(Rgb(255, 224, 176), 2f); Block(-w + 0.02f, h - 0.012f, -d + 0.02f, w - 0.02f, h - 0.002f, -d + 0.045f); Light(Lamp.Tube(zone, P(-w + 0.03f, h - 0.03f, -d + 0.04f), P(w - 0.03f, h - 0.03f, -d + 0.04f), 0.01f, L(Rgb(255, 224, 176), 9f)));
        On(Mat.Paint, Rgb(236, 238, 238, 1.2f)); Block(-w + 0.008f, 0.225f, -d + 0.03f, w - 0.008f, 0.232f, d - 0.01f); Vector4[] ice = [Rgb(244, 140, 170, 1.6f), Rgb(96, 50, 26, 1.6f), Rgb(250, 246, 236, 1.6f), Rgb(120, 190, 240, 1.6f)]; for (int r = 0; r < 2; r++) for (int c = 0; c < 6; c++) for (int j = 0; j < (Rough ? 2 : 3); j++) { int seed = r * 60 + c * 10 + j; if (Model.Random(seed, 90) < 0.16f) continue; int n = c, row = r; Put_(-0.265f + c * 0.106f, r == 0 ? 0.037f : 0.234f, -0.11f + j * 0.1f, 90f * R(seed, 93), () => Doughnut(ice[(n / 2 + row * 2) % 4], (n / 2 + row) % 2 == 0, 14)); }
        On(Mat.Clear, new Vector4(w, h / 2f, 1f, 1.1f)); m.LetsLightBy = true; m.Flat(P(-w, 0.035f, -d), P(-w, h, -d), P(w, h, -d), P(w, 0.035f, -d), D(-Z)); foreach (int s in Two) m.Flat(P(s * w, 0.035f, -d), P(s * w, h, -d), P(s * w, h, d), P(s * w, 0.035f, d), D(X) * s); m.LetsLightBy = false; Fine(() => { Front("price a", -0.2f, 0.06f, -d - 0.0012f, 0.075f); Front("price b", 0.05f, 0.06f, -d - 0.0012f, 0.075f); });
    }

    /// <summary>All of it, in three pieces that are each shown finely from near.</summary>
    void DuckStop()
    {
        Light(Lamp.Tube(zone, P(-1.38f, 2.7f, 0.65f), P(2.18f, 2.7f, 0.65f), 0.02f, L(Rgb(255, 222, 176), 8f))); foreach (float x in new[] { -1.5f, 0f, 1.5f }) Light(Lamp.Bulb(zone, P(x, 2.05f, -0.78f), 0.045f, L(Rgb(255, 212, 150), 46f)));
        Group("stop", P(0f, 1.4f, 0f), () => Twice(Stand_)); Group("stop back", P(0f, 1.3f, 0.8f), () => Twice(StopBack)); Group("stop top", P(0f, 1.3f, -0.9f), () => Twice(StopTop));
    }
}
