using System.Numerics;
using System.Runtime.CompilerServices;

/// <summary>What one can eat and drink, and what it is made and sold with.</summary>
sealed partial class Hall
{
    static readonly Vector4 Enamel = Rgb(14, 78, 48, 1.3f), Oak = Rgb(178, 128, 78, 1f), Dark_ = Rgb(74, 48, 32, 0.9f), Brass = Rgb(206, 164, 84, 1.2f);

    void Put_(float x, float y, float z, float turn, Action what, [CallerFilePath] string file = null, [CallerLineNumber] int line = 0, [CallerArgumentExpression(nameof(what))] string said = null) => In(Turn(turn) * Move(x, y, z), what, file, line, said);

    // ---- what one can eat ----

    void Bun(int kind)
    {
        if (kind == 0) { On(Mat.Paint, Rgb(190, 116, 46, 1.25f)); Turned(0f, 0f, 0f, 18, V(0.03f, 0f), V(0.041f, 0.007f), V(0.044f, 0.018f), V(0.039f, 0.032f), V(0.024f, 0.043f), V(0f, 0.047f)); Fine(() => { On(Mat.Paint, Rgb(240, 226, 190)); for (int k = 0; k < 14; k++) { float a = k * 2.39996f, r = 0.026f * MathF.Sqrt((k + 0.5f) / 14f); m.Ball(P(MathF.Cos(a) * r, 0.0465f - r * r * 9f, MathF.Sin(a) * r), 0.0019f, 5, 3); } }); }
        else if (kind == 1) { On(Mat.Paint, Rgb(206, 146, 76, 1f)); Turned(0f, 0f, 0f, 22, V(0.04f, 0f), V(0.046f, 0.006f), V(0.046f, 0.024f), V(0.04f, 0.031f), V(0f, 0.031f)); Fine(() => { On(Mat.Paint, Rgb(96, 50, 22, 1.2f)); Pipe(0.0026f, 5, false, Enumerable.Range(0, 34).Select(i => { float a = i * 0.52f, r = 0.004f + i * 0.0011f; return V(MathF.Cos(a) * r, 0.0312f, MathF.Sin(a) * r); }).ToArray()); On(Mat.Paint, Rgb(244, 240, 230, 1.3f)); Pipe(0.0024f, 5, false, V(-0.036f, 0.0325f, -0.012f), V(-0.01f, 0.034f, 0.016f), V(0.008f, 0.034f, -0.018f), V(0.034f, 0.0325f, 0.012f)); }); }
        else { On(Mat.Paint, Rgb(178, 112, 52, 0.9f)); Turned(0f, 0f, 0f, 24, V(0.036f, 0f), V(0.041f, 0.003f), V(0.0405f, 0.0085f), V(0.034f, 0.0105f)); Fine(() => Coin("cocoa", V(0f, 0.0106f, 0f), X, Z, 0.041f)); }
    }

    // ---- what one pays with ----

    void Till() { On(Mat.Paint, Snowy); Turned(0f, 0f, 0f, 26, Soft(0.004f, V(0f, 0f), V(0.075f, 0f), V(0.07f, 0.014f), V(0f, 0.014f))); Strip(V(0f, 0.01f, 0.045f), V(0f, 0.15f, 0.012f), 0.05f, 0.014f, 0.004f); In(Tip(32f) * Move(0f, 0.17f, 0.01f), () => { On(Mat.Paint, Snowy); Panel(0f, 0f, 0.29f, 0.215f, 0.012f, -0.006f, 0.012f, 0.004f); Front("till", 0f, 0f, -0.0064f, 0.265f, 1.05f); }); Fine(() => { On(Mat.Rubber, Coal); Cable(0.0028f, 6, V(0.02f, 0.1f, 0.04f), V(0.05f, 0.02f, 0.08f), V(0.12f, 0.003f, 0.11f), V(0.2f, 0.003f, 0.06f), V(0.24f, 0.003f, -0.05f)); }); }

    void CardReader() { In(Tip(14f) * Move(0f, 0.034f, 0f), () => { On(Mat.Paint, Coal); Panel(0f, 0.045f, 0.074f, 0.15f, 0.01f, -0.012f, 0.012f, 0.005f); m.Shining(Rgb(120, 190, 255), 0.75f); Panel(0f, 0.09f, 0.058f, 0.032f, 0.002f, -0.0125f, -0.012f, 0f, false); Front("keys pad", 0f, 0.03f, -0.0124f, 0.054f); }); On(Mat.Paint, Coal); Block(-0.03f, 0f, -0.02f, 0.03f, 0.02f, 0.05f, 0.004f); }

    void TipJar()
    {
        Fine(() =>
        {
            for (int k = 0; k < 26; k++) { float a = k * 2.39996f, r = 0.031f * MathF.Sqrt(R(k, 94)); On(Mat.Steel, k % 3 == 0 ? Rgb(196, 122, 74, 1.1f) : k % 3 == 1 ? Brass : Silver); Turned(V(MathF.Cos(a) * r, 0.007f + 0.0011f * k, MathF.Sin(a) * r), V(0.5f * (R(k, 95) - 0.5f), 1f, 0.5f * (R(k, 96) - 0.5f)), 12, V(0.0105f, 0f), V(0.0105f, 0.0018f), V(0f, 0.0018f)); }
            On(Mat.Paint, Rgb(120, 166, 120)); m.BothSides(() => m.Sheet(3, 6, (u, v) => P(-0.016f + 0.034f * u + 0.008f * v, 0.045f + 0.1f * v, 0.01f * MathF.Sin(v * 5f + u * 2f)), new(0.05f, 0.1f))); On(Mat.Clear, Vector4.One); Turned(0f, 0f, 0f, 24, V(0f, 0.002f), V(0.038f, 0f), V(0.043f, 0.006f), V(0.043f, 0.1f), V(0.036f, 0.114f), V(0.036f, 0.128f), V(0.039f, 0.13f)); In(Turn(0f) * Move(0f, 0f, 0f), () => Wrap("tips", 0f, 0f, 0.03f, 0.074f, 0.0434f, 0.0434f, -45f, 45f, 10)); On(Mat.Cloth, Rgb(190, 160, 110)); Pipe(0.0016f, 5, true, Enumerable.Range(0, 18).Select(i => { float a = i * MathF.Tau / 18f; return V(MathF.Cos(a) * 0.0375f, 0.116f, MathF.Sin(a) * 0.0375f); }).ToArray());
        });
    }

    // ---- what the coffee comes out of ----

    /// <summary>A machine for two at a time. Its front looks at whoever makes the coffee.</summary>
    void EspressoMachine()
    {
        const float w = 0.39f; On(Mat.Steel, Chrome); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Turned(a * 0.33f, 0f, b * 0.17f, 14, V(0.022f, 0f), V(0.022f, 0.01f), V(0.013f, 0.014f), V(0.013f, 0.045f)); On(Mat.Steel, Silver); Block(-w, 0.04f, -0.26f, w, 0.115f, 0.23f, 0.008f); On(Mat.Paint, Rgb(150, 24, 30, 1.5f)); Cut([V(0.235f, 0.115f), V(0.235f, 0.4f), V(0.2f, 0.44f), V(-0.2f, 0.44f), V(-0.25f, 0.405f), V(-0.256f, 0.3f), V(-0.09f, 0.275f), V(-0.075f, 0.255f), V(-0.075f, 0.115f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), -w + 0.012f, w - 0.012f, 0f, true, true);
        On(Mat.Steel, Chrome); foreach (int s in new[] { -1, 1 }) Cut([V(0.243f, 0.05f), V(0.243f, 0.402f), V(0.206f, 0.448f), V(-0.204f, 0.448f), V(-0.258f, 0.41f), V(-0.265f, 0.295f), V(-0.09f, 0.268f), V(-0.082f, 0.25f), V(-0.082f, 0.05f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), s * (w - 0.003f) - 0.009f, s * (w - 0.003f) + 0.009f, 0.003f, true, true); Panel(0f, 0.27f, 2f * w - 0.04f, 0.1f, 0.012f, 0.2352f, 0.2372f, 0f); Rear("s club", 0f, 0.27f, 0.2378f, 0.15f);
        Fine(() =>
        {
            OnTop(0.1153f, () => { Slits(-0.34f, -0.25f, 0.34f, -0.09f, -0.0004f, 30); }); On(Mat.Steel, Chrome); foreach (int s in new[] { -1, 1 })
            {
                float x = s * 0.155f; Turned(V(x, 0.29f, -0.17f), -Y, 26, V(0.034f, -0.02f), V(0.034f, 0.012f), V(0.041f, 0.016f), V(0.041f, 0.036f), V(0.036f, 0.04f)); Turned(V(x, 0.251f, -0.17f), -Y, 24, V(0.035f, 0f), V(0.035f, 0.02f), V(0.029f, 0.026f), V(0.012f, 0.03f), V(0f, 0.03f)); foreach (int e in new[] { -1, 1 }) Pipe(0.0045f, 7, false, V(x, 0.222f, -0.17f), V(x + e * 0.012f, 0.217f, -0.17f), V(x + e * 0.014f, 0.205f, -0.17f)); Bar(V(x, 0.24f, -0.2f), V(x, 0.237f, -0.236f), 0.0085f, 10); On(Mat.Rubber, Coal); Turned(V(x, 0.237f, -0.236f), V(0f, -0.06f, -1f), 14, V(0.01f, 0f), V(0.0125f, 0.012f), V(0.0115f, 0.05f), V(0.0145f, 0.098f), V(0.0095f, 0.112f), V(0f, 0.114f)); On(Mat.Steel, Chrome);
                Pipe(0.0048f, 8, false, V(s * 0.33f, 0.31f, -0.235f), V(s * 0.332f, 0.29f, -0.262f), V(s * 0.336f, 0.2f, -0.275f), V(s * 0.34f, 0.135f, -0.282f)); Turned(V(s * 0.34f, 0.137f, -0.2818f), -Y, 10, V(0.0048f, 0f), V(0.0066f, 0.004f), V(0.005f, 0.012f), V(0f, 0.013f)); On(Mat.Rubber, Coal); Bar(V(s * 0.3345f, 0.235f, -0.2705f), V(s * 0.3375f, 0.185f, -0.2765f), 0.0082f, 10); In(Move(s * 0.33f, 0.35f, -0.256f), () => { On(Mat.Rubber, Coal); Ridged(V(0f, 0f, 0f), -Z, 0.0245f, 0.026f, 16, 0.002f); On(Mat.Steel, Chrome); Turned(V(0f, 0f, -0.0265f), -Z, 16, V(0.014f, 0f), V(0.013f, 0.0015f), V(0f, 0.002f)); });
                for (int k = 0; k < 4; k++) Led(x - 0.045f + k * 0.03f, 0.365f, -0.2542f, -Z, 0.0068f, k == 0 ? Rgb(120, 255, 170) : Rgb(190, 214, 255)); Put_(x + 0.004f * s, 0.1165f, -0.17f, 60f * s, () => Espresso(false));
            }
            On(Mat.Steel, Chrome); Turned(V(0f, 0.352f, -0.2535f), -Z, 24, V(0.031f, 0f), V(0.031f, 0.006f), V(0.028f, 0.008f), V(0.0265f, 0.006f)); Coin("gauge", V(0f, 0.352f, -0.2597f), X, Y, 0.0265f);
            // Cups are kept warm on top, behind a rail
            On(Mat.Steel, Chrome); Pipe(0.0048f, 8, true, V(-0.36f, 0.482f, -0.18f), V(0.36f, 0.482f, -0.18f), V(0.36f, 0.482f, 0.2f), V(-0.36f, 0.482f, 0.2f)); foreach (float x in new[] { -0.36f, 0f, 0.36f }) foreach (float z in new[] { -0.18f, 0.2f }) Bar(V(x, 0.43f, z), V(x, 0.482f, z), 0.004f, 6); for (int k = 0; k < 8; k++) for (int j = 0; j < 4; j++) if (R(k * 4 + j, 97) > 0.16f) Put_(-0.31f + k * 0.0885f, 0.44f, -0.13f + j * 0.092f, 360f * R(k * 4 + j, 98), () => In(Tip(180f) * Move(0f, 0.056f, 0f), () => Espresso(k % 3 == 1)));
        });
    }
    void Espresso(bool green) { On(Mat.Paint, green ? Enamel : Rgb(240, 238, 232, 1.3f)); Turned(0f, 0f, 0f, 16, V(0f, 0.003f), V(0.017f, 0.002f), V(0.018f, 0f), V(0.02f, 0.002f), V(0.03f, 0.022f), V(0.0325f, 0.055f), V(0.031f, 0.056f), V(0.028f, 0.024f), V(0.018f, 0.006f), V(0f, 0.005f)); Pipe(0.0032f, 5, false, V(0.031f, 0.046f, 0f), V(0.042f, 0.046f, 0f), V(0.047f, 0.036f, 0f), V(0.041f, 0.024f, 0f), V(0.03f, 0.02f, 0f)); }

    /// <summary>A grinder, its hopper so full (0 to 1).</summary>
    void Grinder(float full)
    {
        On(Mat.Paint, Rgb(36, 38, 42, 1.2f)); Block(-0.075f, 0f, -0.13f, 0.075f, 0.028f, 0.1f, 0.006f); Turned(0f, 0.028f, 0.03f, 28, V(0.06f, 0f), V(0.062f, 0.01f), V(0.062f, 0.2f), V(0.055f, 0.225f), V(0.044f, 0.232f)); On(Mat.Steel, Chrome); Turned(0f, 0.22f, 0.03f, 28, V(0.0635f, -0.02f), V(0.0635f, -0.008f), V(0.05f, 0.016f), V(0.046f, 0.05f)); On(Mat.Paint, Rgb(58, 34, 20, 1.1f)); float top = 0.29f + 0.11f * full, r = 0.041f + 0.036f * full; Turned(0f, 0.268f, 0.03f, 20, V(0.04f, 0f), V(r, top - 0.268f), V(0f, top - 0.262f)); Fine(() =>
        {
            for (int k = 0; k < 46; k++) { float a = k * 2.39996f, q = (r - 0.006f) * MathF.Sqrt((k + 0.5f) / 46f); var at = V(MathF.Cos(a) * q, top + 0.001f + 0.005f * (1f - q / r), 0.03f + MathF.Sin(a) * q); In(Turn(a * 90f) * Roll(30f * (R(k, 99) - 0.5f)) * Move(at.X, at.Y, at.Z), () => m.Sheet(6, 4, (u, v) => { float b = u * MathF.Tau, c = v * MathF.PI; return P(MathF.Cos(b) * MathF.Sin(c) * 0.0072f, MathF.Cos(c) * 0.0036f, MathF.Sin(b) * MathF.Sin(c) * 0.005f); }, new(0.02f, 0.02f))); }
            On(Mat.Clear, Vector4.One); Turned(0f, 0.262f, 0.03f, 26, V(0.044f, 0f), V(0.0805f, 0.135f), V(0.0805f, 0.152f)); On(Mat.Paint, Coal); Turned(0f, 0.414f, 0.03f, 26, V(0.082f, 0f), V(0.083f, 0.006f), V(0.076f, 0.012f), V(0.014f, 0.014f), V(0.012f, 0.026f), V(0f, 0.027f)); On(Mat.Steel, Chrome); Cut([V(-0.022f, 0f), V(0.022f, 0f), V(0.012f, -0.05f), V(-0.012f, -0.05f)], P(0f, 0.2f, -0.032f), D(X), D(Y), -D(Z), 0f, 0.034f, 0.004f, true, true); foreach (int s in new[] { -1, 1 }) Bar(V(s * 0.03f, 0.11f, -0.03f), V(s * 0.03f, 0.108f, -0.105f), 0.0045f, 8); Front("lcd watch", 0f, 0.06f, -0.0325f, 0.042f, 1f); On(Mat.Rubber, Coal); Cable(0.0042f, 6, V(0.03f, 0.02f, 0.1f), V(0.04f, 0.005f, 0.14f), V(0.1f, 0.004f, 0.16f), V(0.16f, 0.004f, 0.12f)); On(Mat.Paint, Rgb(70, 42, 24)); Turned(0f, 0.028f, -0.085f, 12, V(0.022f, 0f), V(0.008f, 0.005f), V(0f, 0.006f));
        });
    }

    void CupStack(int n, bool green) { const float step = 0.0125f; Fine(() => { On(Mat.Paint, green ? Rgb(16, 84, 52, 1f) : Rgb(244, 242, 236, 1f)); Turned(0f, 0f, 0f, 22, Enumerable.Range(0, n).SelectMany(k => { float y = 0.092f + k * step; return k == 0 ? new[] { V(0.0275f, 0f), V(0.0275f, 0f), V(0.0395f, y) , V(0.0425f, y), V(0.0425f, y + 0.004f), V(0.0395f, y + 0.0045f) } : [V(0.0385f, y - 0.0075f), V(0.0397f, y), V(0.0425f, y), V(0.0425f, y + 0.004f), V(0.0395f, y + 0.0045f)]; }).ToArray()); }); if (Rough) { On(Mat.Paint, green ? Rgb(16, 84, 52, 1f) : Rgb(244, 242, 236, 1f)); Turned(0f, 0f, 0f, 14, V(0.029f, 0f), V(0.041f, 0.09f), V(0.0425f, 0.092f + n * step), V(0f, 0.092f + n * step)); } }
    void Lids(int n) => Fine(() => { On(Mat.Paint, Rgb(236, 236, 234, 1.1f)); for (int k = 0; k < n; k++) Turned(0f, k * 0.0095f, 0f, 22, V(0.0445f, 0f), V(0.0455f, 0.002f), V(0.0445f, 0.0055f), V(0.0385f, 0.0075f), V(0.037f, 0.0135f), V(0.034f, 0.0142f), V(0.031f, 0.0115f), V(0f, 0.0115f)); });

    void Syrup(string label, int k)
    {
        Vector4[] c = [Rgb(150, 84, 26, 1.6f), Rgb(110, 52, 18, 1.6f), Rgb(196, 150, 60, 1.6f)]; On(Mat.Paint, c[k % 3]); Turned(0f, 0f, 0f, 22, V(0.03f, 0f), V(0.035f, 0.005f), V(0.035f, 0.165f), V(0.031f, 0.185f), V(0.016f, 0.208f), V(0.0135f, 0.215f), V(0.0135f, 0.238f)); if (Rough) return; Wrap(label, 0f, 0f, 0.045f, 0.135f, 0.0354f, 0.0354f, -170f, 170f, 20); On(Mat.Paint, Snowy); Turned(0f, 0.234f, 0f, 14, V(0.0165f, 0f), V(0.0165f, 0.014f), V(0.0065f, 0.018f), V(0.0045f, 0.02f), V(0.0045f, 0.05f), V(0.011f, 0.052f), V(0.011f, 0.062f), V(0f, 0.065f)); Pipe(0.0036f, 7, false, V(0f, 0.292f, 0f), V(0f, 0.293f, -0.03f), V(0f, 0.286f, -0.046f));
    }

    void CoffeeBag(string print, int seed)
    {
        float lean = 3f * (R(seed, 100) - 0.5f); On(Mat.Paint, Rgb(30, 20, 18, 1.1f)); In(Roll(lean), () => { Loft(Rounded(0.108f, 0.068f, 0.012f, 2), 8, t => { float flat = MathF.Pow(t, 2.6f); return (V(0f, 0.215f * t, 0.004f * MathF.Sin(t * 7f + seed)), X * (1f - 0.02f * flat + 0.02f * MathF.Sin(t * 11f + seed)), Z * MathF.Max(0.07f, 1f - 0.93f * flat)); }); Block(-0.052f, 0.205f, -0.007f, 0.052f, 0.228f, 0.003f, 0.001f); if (Rough) return; Bent(print, 4, 6, (u, v) => { float t = 0.06f + 0.66f * v; return V((u - 0.5f) * 0.098f, 0.215f * t, -0.034f * MathF.Max(0.07f, 1f - 0.93f * MathF.Pow(t, 2.6f)) + 0.004f * MathF.Sin(t * 7f + seed)); }, 0.0012f); On(Mat.Steel, Brass); Block(-0.058f, 0.212f, -0.0085f, 0.058f, 0.217f, 0.0045f, 0.0008f); });
    }

    void Jar(Vector4 inside) { On(Mat.Paint, inside); Turned(0f, 0f, 0f, 20, V(0f, 0.003f), V(0.046f, 0.003f), V(0.047f, 0.012f), V(0.047f, 0.105f), V(0.03f, 0.112f), V(0f, 0.115f)); Fine(() => { for (int k = 0; k < 20; k++) { float a = k * 2.39996f, q = 0.04f * MathF.Sqrt((k + 0.5f) / 20f); m.Ball(P(MathF.Cos(a) * q, 0.112f - q * 0.1f, MathF.Sin(a) * q), 0.0085f, 7, 5); } On(Mat.Clear, Vector4.One); Turned(0f, 0f, 0f, 24, V(0.048f, 0f), V(0.052f, 0.006f), V(0.052f, 0.15f), V(0.044f, 0.165f), V(0.044f, 0.172f)); }); On(Mat.Wood, Oak); Turned(0f, 0.17f, 0f, 22, V(0.047f, 0f), V(0.047f, 0.016f), V(0.012f, 0.018f), V(0.013f, 0.032f), V(0f, 0.034f)); }

    void Plant()
    {
        On(Mat.Paint, Rgb(214, 206, 190, 1f)); Turned(0f, 0f, 0f, 22, V(0.034f, 0f), V(0.046f, 0.075f), V(0.049f, 0.077f), V(0.049f, 0.085f), V(0.042f, 0.085f), V(0.041f, 0.07f)); On(Mat.Cloth, Rgb(48, 34, 24)); Turned(0f, 0.07f, 0f, 14, V(0.0415f, 0f), V(0f, 0.004f)); int leaves = Rough ? 7 : 22; for (int k = 0; k < leaves; k++)
        {
            float a = k * 2.39996f, out_ = 0.05f + 0.085f * R(k, 101), up = 0.13f * (1f - k / (float)leaves) + 0.03f, wide = 0.018f + 0.008f * R(k, 102); var o = V(MathF.Cos(a), 0f, MathF.Sin(a)); var side = V(-o.Z, 0f, o.X); On(Mat.Cloth, k % 3 == 0 ? Rgb(60, 130, 58) : Rgb(38, 102, 48)); m.BothSides(() => m.Sheet(2, Rough ? 2 : 6, (u, v) => { float w = wide * MathF.Sin(MathF.Min(1f, v * 1.02f + 0.02f) * MathF.PI) * (u - 0.5f) * 2f; return P(V(0f, 0.075f, 0f) + o * (out_ * v) + V(0f, up * MathF.Sin(v * 2.1f) * 1.1f - MathF.Abs(u - 0.5f) * 0.006f, 0f) + side * w); }, new(0.1f, 0.2f)));
        }
    }

    void SoupKettle()
    {
        On(Mat.Paint, Rgb(24, 25, 28, 1.3f)); Turned(0f, 0f, 0f, 32, V(0.12f, 0f), V(0.128f, 0.01f), V(0.15f, 0.06f), V(0.158f, 0.13f), V(0.152f, 0.2f), V(0.146f, 0.215f)); On(Mat.Steel, Chrome); Turned(0f, 0.212f, 0f, 32, V(0.147f, 0f), V(0.154f, 0.003f), V(0.154f, 0.012f), V(0.146f, 0.016f), V(0.14f, 0.018f), V(0.09f, 0.036f), V(0.02f, 0.045f), V(0f, 0.045f)); Fine(() => { On(Mat.Rubber, Coal); Turned(0f, 0.256f, 0f, 16, V(0.008f, 0f), V(0.008f, 0.012f), V(0.019f, 0.018f), V(0.02f, 0.026f), V(0f, 0.032f)); Ridged(V(0f, 0.035f, -0.136f), -Z, 0.019f, 0.02f, 16, 0.0015f); Led(0.045f, 0.035f, -0.136f, -Z, 0.004f, Rgb(255, 90, 40)); On(Mat.Steel, Chrome); Pipe(0.0042f, 7, false, V(0.06f, 0.235f, -0.06f), V(0.11f, 0.29f, -0.1f), V(0.16f, 0.36f, -0.14f), V(0.175f, 0.372f, -0.152f), V(0.18f, 0.36f, -0.158f)); Wrap("s club", 0f, 0f, 0.09f, 0.165f, 0.157f, 0.1575f, -23f, 23f, 10); On(Mat.Rubber, Coal); Cable(0.004f, 6, V(0.03f, 0.03f, 0.13f), V(0.05f, 0.005f, 0.17f), V(0.12f, 0.004f, 0.2f)); });
    }
    void WaterKettle() { On(Mat.Steel, Chrome); Turned(0f, 0.02f, 0f, 28, V(0.075f, 0f), V(0.077f, 0.01f), V(0.066f, 0.12f), V(0.05f, 0.165f), V(0.044f, 0.172f), V(0f, 0.178f)); On(Mat.Rubber, Coal); Turned(0f, 0f, 0f, 28, V(0.08f, 0f), V(0.082f, 0.004f), V(0.079f, 0.02f)); Turned(0f, 0.196f, 0f, 14, V(0.01f, 0f), V(0.014f, 0.014f), V(0f, 0.018f)); Pipe(0.0095f, 9, false, V(0.05f, 0.17f, 0f), V(0.085f, 0.185f, 0f), V(0.115f, 0.16f, 0f), V(0.118f, 0.1f, 0f), V(0.1f, 0.06f, 0f)); On(Mat.Steel, Chrome); Pipe(0.0062f, 8, false, V(-0.066f, 0.06f, 0f), V(-0.1f, 0.075f, 0f), V(-0.112f, 0.13f, 0f), V(-0.125f, 0.165f, 0f), V(-0.15f, 0.17f, 0f)); }

    // ---- in front of it ----

    /// <summary>A high table somebody has just left.</summary>
    void StandingTable()
    {
        On(Mat.Steel, Dark); Turned(0f, 0f, 0f, 32, V(0.24f, 0f), V(0.245f, 0.006f), V(0.23f, 0.014f), V(0.05f, 0.026f), V(0.032f, 0.04f), V(0.032f, 1.02f), V(0.1f, 1.045f), V(0.1f, 1.052f)); On(Mat.Wood, Oak); int around = Few(40); Cut(Enumerable.Range(0, around).Select(i => V(MathF.Cos(i * MathF.Tau / around) * 0.35f, MathF.Sin(i * MathF.Tau / around) * 0.35f)).ToArray(), P(0f, 0f, 0f), D(X), D(Z), D(Y), 1.052f, 1.082f, 0.006f, true, true); const float y = 1.082f; Put_(-0.13f, y, 0.06f, 30f, () => PaperCup(true)); Put_(0.12f, y, -0.1f, -50f, () => Fine(() => Mug("mug skip", Rgb(150, 34, 40)))); Fine(() =>
        {
            Put_(0.02f, y, 0.16f, 0f, () => { On(Mat.Paint, Snowy); Turned(0f, 0f, 0f, 26, V(0.05f, 0f), V(0.056f, 0.004f), V(0.088f, 0.012f), V(0.09f, 0.0145f), V(0.086f, 0.0145f), V(0.054f, 0.007f), V(0f, 0.006f)); Put_(0.012f, 0.0065f, 0f, 20f, () => Bun(2)); On(Mat.Paint, Rgb(178, 112, 52, 0.9f)); for (int k = 0; k < 14; k++) { float a = k * 2.39996f, q = 0.03f + 0.045f * R(k, 104); m.Ball(P(MathF.Cos(a) * q, 0.0075f + q * q * 0.6f, MathF.Sin(a) * q), 0.0012f + 0.0014f * R(k, 105), 5, 3); } });
            Put_(0.2f, y, 0.08f, 0f, () => Crumpled(V(0f, 0.018f, 0f), 0.022f, 11, Snowy)); Put_(-0.06f, y, -0.17f, 24f, () => Programmes(1, 5));
        });
    }
}
