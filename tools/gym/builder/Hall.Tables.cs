using System.Numerics;

/// <summary>Folding tables with cloth around them, and what one sits on.</summary>
sealed partial class Hall
{
    /// <summary>What one sees of the table from above, with its own piece of the light map for the shadows of what stands on it.</summary>
    void Tops(float hx, float hz, float h)
    {
        int tables = (int)MathF.Round(2f * hx / TableWide);         On(Mat.Paint, Rgb(236, 238, 240, 1.1f)); m.Chart = m.NewChart("desk", P(-hx, h, -hz), D(X) * (2f * hx), D(Z) * (2f * hz), D(Y), 62f); for (int k = 0; k < tables; k++) { float x = -hx + TableWide * (k + 0.5f); Lid(Rounded(TableWide - 0.013f, 2f * hz - 0.008f, 0.037f, 4), p => P(x + p.X, h - 0.0005f, p.Y), D(Y), true); } m.Chart = null;
    }
    const float TableWide = 1.9f;

    /// <summary>Folding tables in a row, each 1.9 wide. Cloth hangs on their far side and around both ends.</summary>
    void Table(float hx, float hz, float h, Vector4 cloth)
    {
        const float wide = TableWide, deep = 0.042f; int tables = (int)MathF.Round(2f * hx / wide);
        for (int k = 0; k < tables; k++)
        {
            float x = -hx + wide * (k + 0.5f); On(Mat.Rubber, Rgb(44, 46, 50)); Cut(Rounded(wide - 0.005f, 2f * hz, 0.04f, 4), P(x, 0f, 0f), D(X), D(Z), D(Y), h - deep, h - 0.0005f, 0.004f, false, false); On(Mat.Paint, Rgb(190, 192, 194, 0.6f)); Lid(Rounded(wide - 0.013f, 2f * hz - 0.008f, 0.037f, 4), p => P(x + p.X, h - deep, p.Y), -D(Y), true);
            // Rails, and legs that fold up under it, both within the cloth
            float rail = hz - 0.055f, leg = hz - 0.085f;
            On(Mat.Steel, Iron); foreach (int e in new[] { -1, 1 }) { Block(x - 0.88f, h - deep - 0.035f, e * rail - 0.012f, x + 0.88f, h - deep, e * rail + 0.012f, 0.002f); float a = x + e * 0.74f; foreach (int d in new[] { -1, 1 }) { Bar(V(a, 0.02f, d * leg), V(a, h - deep - 0.02f, d * leg), 0.0155f, 10); On(Mat.Rubber, Coal); Turned(a, 0f, d * leg, 12, Soft(0.004f, V(0f, 0f), V(0.021f, 0f), V(0.019f, 0.04f), V(0.0155f, 0.043f))); On(Mat.Steel, Iron); } Bar(V(a, 0.13f, -leg), V(a, 0.13f, leg), 0.0125f, 8); Bar(V(a, h - deep - 0.05f, -leg), V(a, h - deep - 0.05f, leg), 0.0125f, 8); foreach (int d in new[] { -1, 1 }) Bar(V(a, 0.66f, d * 0.2f), V(x + e * 0.3f, h - deep - 0.01f, d * 0.2f), 0.008f, 6); Bar(V(a, 0.66f, -leg), V(a, 0.66f, leg), 0.0125f, 8); }
            Fine(() => { On(Mat.Steel, Plated); foreach (int e in new[] { -1, 1 }) foreach (int d in new[] { -1, 1 }) { float a = x + e * 0.74f; Block(a - 0.045f, h - deep - 0.003f, d * leg - 0.03f, a + 0.045f, h - deep, d * leg + 0.03f); foreach (float q in new[] { -0.03f, 0.03f }) Screw(a + q, h - deep - 0.003f, d * leg + 0.018f, -Y, 0.004f); Bar(V(a, 0.66f, d * 0.2f - 0.016f), V(a, 0.66f, d * 0.2f + 0.016f), 0.0165f, 10); } });
        }
        On(Mat.Cloth, cloth); void Skirt(Vector3 from, Vector3 to, Vector3 n)
        {
            float length = (to - from).Length(); int folds = (int)MathF.Round(length / 0.19f); m.BothSides(() => m.Sheet(folds * (Rough ? 3 : 6), Rough ? 2 : 5, (u, v) =>
            {
                float q = u * folds * MathF.Tau, wave = (MathF.Sin(q) + 0.24f * MathF.Sin(2f * q + 0.7f)) * (0.027f - 0.018f * v) + (0.012f * MathF.Sin(u * 17f + v * 2f) + 0.006f * MathF.Sin(u * 41f)) * (1f - v); return P(Vector3.Lerp(from, to, u) + V(0f, 0.004f + (h - 0.03f) * v, 0f) + n * (wave - 0.002f - 0.03f * v));
            }, new(length / 0.35f, h / 0.35f)));
            Fine(() => { var along = Vector3.Normalize(to - from); for (int k = 0; k * 0.38f < length; k++) { var at = from + along * MathF.Min(length - 0.03f, 0.03f + k * 0.38f) + V(0f, h, 0f); On(Mat.Rubber, Coal); m.Oriented(P(at + V(0f, -0.018f, 0f) + n * 0.024f), D(along), D(Y), D(n), new(0.014f, 0.021f, 0.003f), 0.0015f); m.Oriented(P(at + V(0f, 0.0018f, 0f) + n * 0.006f), D(along), D(Y), D(n), new(0.014f, 0.0018f, 0.02f), 0.001f); } }); On(Mat.Cloth, cloth);
        }
        Vector3 a0 = V(hx - 0.02f, 0f, hz - 0.012f), b0 = V(-hx + 0.02f, 0f, hz - 0.012f); Skirt(a0, b0, Z); Skirt(b0, V(-hx + 0.02f, 0f, -hz + 0.02f), -X); Skirt(V(hx - 0.02f, 0f, -hz + 0.02f), a0, X);
    }

    void Stool(Vector4 seat)
    {
        On(Mat.Rubber, Coal); Turned(0f, 0f, 0f, 32, V(0.19f, 0f), V(0.2135f, 0f), V(0.2145f, 0.006f), V(0.21f, 0.008f)); On(Mat.Steel, Chrome); Turned(0f, 0f, 0f, 32, V(0.211f, 0.006f), V(0.209f, 0.0105f), V(0.19f, 0.0145f), V(0.11f, 0.026f), V(0.05f, 0.037f), V(0.036f, 0.05f), V(0.034f, 0.066f)); Bar(V(0f, 0.06f, 0f), V(0f, 0.44f, 0f), 0.028f, 16, false); Bar(V(0f, 0.45f, 0f), V(0f, 0.765f, 0f), 0.0145f, 12, false); On(Mat.Rubber, Coal); Turned(0f, 0.428f, 0f, 16, Soft(0.004f, V(0.028f, 0f), V(0.033f, 0.001f), V(0.033f, 0.026f), V(0.0145f, 0.032f)));
        On(Mat.Steel, Chrome); Pipe(0.0105f, 9, true, Enumerable.Range(0, 24).Select(k => V(MathF.Cos(k * MathF.Tau / 24f) * 0.168f, 0.33f, MathF.Sin(k * MathF.Tau / 24f) * 0.168f)).ToArray()); for (int k = 0; k < 3; k++) { float a = k * MathF.Tau / 3f + 0.5f; Bar(V(0.02f * MathF.Cos(a), 0.345f, 0.02f * MathF.Sin(a)), V(0.166f * MathF.Cos(a), 0.33f, 0.166f * MathF.Sin(a)), 0.0075f, 8, false); }
        Turned(0f, 0.32f, 0f, 16, Soft(0.003f, V(0.028f, 0f), V(0.034f, 0f), V(0.034f, 0.036f), V(0.028f, 0.036f))); On(Mat.Paint, Coal); Turned(0f, 0.752f, 0f, 24, V(0f, 0f), V(0.09f, 0f), V(0.165f, 0.014f), V(0.181f, 0.022f)); On(Mat.Rubber, seat with { W = 1.15f }); Turned(0f, 0.772f, 0f, 30, V(0.18f, 0f), V(0.188f, 0.011f), V(0.1885f, 0.026f), V(0.18f, 0.041f), V(0.15f, 0.052f), V(0.08f, 0.053f), V(0.0f, 0.049f));
        On(Mat.Steel, Chrome); foreach (int s in new[] { -1, 1 }) Pipe(0.0082f, 8, false, Smooth(5, V(s * 0.062f, 0.763f, -0.09f), V(s * 0.066f, 0.758f, -0.18f), V(s * 0.068f, 0.8f, -0.226f), V(s * 0.07f, 0.9f, -0.243f), V(s * 0.07f, 1.01f, -0.25f))); On(Mat.Rubber, seat with { W = 1.15f }); Loft(Rounded(0.036f, 0.15f, 0.017f, 3), 14, t => { float a = (t - 0.5f) * 1.7f, end = MathF.Abs(2f * t - 1f), k = 1f - 0.35f * MathF.Pow(end, 8f); return (V(MathF.Sin(a) * 0.215f, 0.985f + 0.004f * end * end, -0.012f - MathF.Cos(a) * 0.215f), V(MathF.Sin(a), 0f, -MathF.Cos(a)) * k, V(0f, 1f, 0f) * (1f - 0.22f * MathF.Pow(end, 5f))); });
        Fine(() => { On(Mat.Rubber, Coal); Pipe(0.0028f, 5, true, Enumerable.Range(0, 30).Select(k => V(MathF.Cos(k * MathF.Tau / 30f) * 0.187f, 0.809f, MathF.Sin(k * MathF.Tau / 30f) * 0.187f)).ToArray()); On(Mat.Steel, Plated); Bar(V(0.04f, 0.748f, 0.02f), V(0.165f, 0.738f, 0.075f), 0.0042f, 7); On(Mat.Rubber, Coal); Bar(V(0.15f, 0.739f, 0.068f), V(0.198f, 0.735f, 0.09f), 0.0085f, 9); On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) foreach (float y in new[] { 0.955f, 1.0f }) Screw(s * 0.07f, y, -0.2585f, -Z, 0.0055f, 8); });
    }

    // ---- who sits where ----

}
