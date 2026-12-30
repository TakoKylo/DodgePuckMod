using System.Numerics;
using static Model;

/// <summary>What is screwed to the walls. Every one of them: the wall at z = 0, its front towards -z.</summary>
sealed partial class Hall
{
    /// <summary>A picture from the large sheet, facing its user, w wide.</summary>
    void Big(string name, float x, float y, float z, float w, float lit = 0f, float h = 0f) { m.Split = 0f; Print(name, P(x, y, z), D(X), D(Y), h > 0f ? h : w / art.PrintAspect(name), lit, w); }

    /// <summary>Steel tube with square corners between two points, and a plate with four bolts where it meets a wall.</summary>
    void Foot(float x, float y, float half, float high) { On(Mat.Paint, Steel); Panel(x, y, 2f * half, 2f * high, 0.012f, -0.012f, -0.001f, 0.002f); Fine(() => { On(Mat.Steel, Plated); foreach (int s in Two) foreach (int e in Two) Turned(V(x + s * (half - 0.025f), y + e * (high - 0.025f), -0.012f), -Z, 6, V(0.0125f, 0f), V(0.0125f, 0f), V(0.0125f, 0.009f), V(0f, 0.0095f)); }); }

    // ---- doors ----

    /// <summary>Two leaves of steel, 2.6 wide with their frame, a narrow window in each. What is behind can be seen through them.</summary>
    void DoubleDoor(int seed, Vector4 color, string plate = "push")
    {
        const float high = 2.13f, half = 1.3f, frame = 0.12f, front = -0.055f; On(Mat.Paint, Dark);
        foreach (int s in Two) { Block(MathF.Min(s * half, s * (half - frame)), 0f, -0.1f, MathF.Max(s * half, s * (half - frame)), high + frame, -0.0005f, 0.007f); Block(MathF.Min(s * (half - frame), s * (half - frame - 0.018f)), 0f, -0.03f, MathF.Max(s * (half - frame), s * (half - frame - 0.018f)), high, 0.05f, 0f); } Block(-half + frame, high, -0.1f, half - frame, high + frame, -0.0005f, 0.007f); Block(-half + frame, high - 0.018f, -0.03f, half - frame, high, 0.05f, 0f);
        On(Mat.Steel, Alu); Block(-half + frame, 0f, -0.075f, half - frame, 0.008f, 0.04f, 0.003f);
        foreach (int s in Two)
        {
            float x0 = MathF.Min(s * 0.004f, s * (half - frame - 0.004f)), x1 = MathF.Max(s * 0.004f, s * (half - frame - 0.004f)), wx = s * 0.27f, w0 = wx - 0.1f, w1 = wx + 0.1f, lo = 1.02f, hi = 1.9f; int n = s;
            On(Mat.Paint, Vary(color, seed + s, 71, 0.04f)); Board(x0, 0.012f, x1, high - 0.004f, front, V4(w0, lo, w1, hi)); Hollow(w0, lo, w1, hi, front, 0.005f, false); m.Flat(P(x0, 0.012f, front), P(x0, high - 0.004f, front), P(x0, high - 0.004f, 0f), P(x0, 0.012f, 0f), D(-X)); m.Flat(P(x1, 0.012f, front), P(x1, high - 0.004f, front), P(x1, high - 0.004f, 0f), P(x1, 0.012f, 0f), D(X)); m.Flat(P(x0, high - 0.004f, front), P(x1, high - 0.004f, front), P(x1, high - 0.004f, 0f), P(x0, high - 0.004f, 0f), D(Y));
            // The leaf's back, seen from the corridor
            In(Turn(180f), () => Board(-x1, 0.012f, -x0, high - 0.004f, -0.005f, V4(-w1, lo, -w0, hi)));
            On(Mat.Clear, new Vector4(0.1f, 0.44f, seed + s * 3, 1.4f)); m.LetsLightBy = true; m.Flat(P(w0, lo, -0.03f), P(w0, hi, -0.03f), P(w1, hi, -0.03f), P(w1, lo, -0.03f), D(-Z)); m.LetsLightBy = false;
            // Bead around the window, wire in it
            On(Mat.Paint, Dim(color, 0.7f)); foreach (float x in new[] { w0, w1 }) Block(x - 0.014f, lo - 0.014f, front - 0.008f, x + 0.014f, hi + 0.014f, front + 0.004f, 0.003f); foreach (float y in new[] { lo, hi }) Block(w0 + 0.014f, y - 0.014f, front - 0.008f, w1 - 0.014f, y + 0.014f, front + 0.004f, 0.003f);
            Fine(() => { On(Mat.Steel, Rgb(120, 122, 120)); Wires(V(w0, lo, -0.028f), X * 0.2f, Y * (hi - lo), 9, 38, 0.00055f); On(Mat.Steel, Plated); foreach (float y in new[] { lo, (lo + hi) / 2f, hi }) foreach (float x in new[] { w0, w1 }) Screw(x, y, front - 0.008f, -Z, 0.0042f, 8); });
            // Kick plate, bar to push, closer, hinges
            On(Mat.Steel, Rgb(178, 182, 186, 1.2f)); Panel((x0 + x1) / 2f, 0.17f, x1 - x0 - 0.05f, 0.28f, 0.006f, front - 0.0022f, front + 0.001f, 0.0008f); Fine(() => { On(Mat.Steel, Plated); for (int k = 0; k < 5; k++) foreach (float y in new[] { 0.045f, 0.295f }) Screw(x0 + 0.045f + k * (x1 - x0 - 0.09f) / 4f, y, front - 0.0022f, -Z, 0.0042f, 8); });
            On(Mat.Paint, Coal); foreach (float x in new[] { x0 + 0.075f, x1 - 0.075f }) { Panel(x, 0.96f, 0.052f, 0.13f, 0.008f, front - 0.03f, front, 0.004f); Block(x - 0.017f, 0.945f, front - 0.085f, x + 0.017f, 0.985f, front - 0.02f, 0.006f); } On(Mat.Steel, Chrome); Bar(V(x0 + 0.06f, 0.965f, front - 0.075f), V(x1 - 0.06f, 0.965f, front - 0.075f), 0.0145f, 14);
            Fine(() => { float x = s * 0.72f; On(Mat.Paint, White); Panel(x, 1.16f, 0.17f, 0.074f, 0.006f, front - 0.0024f, front, 0.0006f); Front(plate, x, 1.16f, front - 0.0027f, 0.16f); });
            On(Mat.Paint, Silver); float cx = s * (half - frame - 0.32f); Block(cx - 0.13f, high - 0.105f, front - 0.05f, cx + 0.13f, high - 0.045f, front, 0.006f); On(Mat.Steel, Plated); Turned(V(cx + s * 0.05f, high - 0.045f, front - 0.025f), Y, 12, V(0.012f, 0f), V(0.012f, 0.014f), V(0f, 0.015f)); Strip(V(cx + s * 0.05f, high - 0.028f, front - 0.025f), V(cx - s * 0.17f, high - 0.024f, front - 0.2f), 0.02f, 0.006f, 0.002f); Strip(V(cx - s * 0.17f, high - 0.018f, front - 0.2f), V(cx - s * 0.3f, high + 0.02f, -0.1f), 0.02f, 0.006f, 0.002f);
            On(Mat.Steel, Plated); foreach (float y in new[] { 0.24f, 1.07f, 1.88f }) Turned(V(s * (half - frame - 0.004f), y - 0.055f, front - 0.004f), Y, 12, V(0f, -0.004f), V(0.0095f, 0f), V(0.0095f, 0.036f), V(0.0088f, 0.037f), V(0.0095f, 0.038f), V(0.0095f, 0.073f), V(0.0088f, 0.074f), V(0.0095f, 0.075f), V(0.0095f, 0.11f), V(0f, 0.114f));
        }
        On(Mat.Rubber, Coal); Block(-0.004f, 0.012f, front + 0.004f, 0.004f, high - 0.006f, -0.002f, 0f); Block(-half + frame + 0.01f, 0.008f, front + 0.01f, half - frame - 0.01f, 0.0125f, -0.01f, 0f);
        // Hung on a hook: who keeps it open on hot days
        Fine(() => { On(Mat.Wood, Oak); In(Turn(8f) * Move(half + 0.1f, 0f, -0.13f), () => { Cut([V(0f, 0f), V(0.13f, 0f), V(0.13f, 0.008f), V(0f, 0.045f)], P(0f, 0f, 0f), D(X), D(Y), D(-Z), -0.02f, 0.02f, 0.001f, true, true); }); });
    }
    static Vector4 V4(float x, float y, float z, float w) => new(x, y, z, w);

    /// <summary>A lit sign on two arms.</summary>
    void ExitSign()
    {
        On(Mat.Paint, Pale); foreach (int s in Two) Bar(V(s * 0.15f, 0.13f, 0f), V(s * 0.15f, 0.13f, -0.055f), 0.007f, 8); Panel(0f, 0f, 0.5f, 0.25f, 0.012f, -0.085f, -0.028f, 0.006f); On(Mat.Paint, Coal); Panel(0f, 0f, 0.476f, 0.226f, 0.008f, -0.0862f, -0.08f, 0f, false); Big("exit", 0f, 0f, -0.0868f, 0.46f, 1.15f); Fine(() => { Led(0.2f, -0.128f, -0.06f, -Y, 0.0025f, Rgb(80, 255, 120)); On(Mat.Steel, Plated); foreach (int s in Two) Screw(s * 0.235f, 0.112f, -0.085f, -Z, 0.004f, 8); });
        Light(Lamp.Panel(zone, P(0f, 0f, -0.1f), D(-X) * 0.2f, D(Y) * 0.1f, L(Rgb(70, 220, 110), 0.5f)));
    }

    // ---- warmth, water, air ----

    /// <summary>A radiator with ribs, standing off the wall on brackets, its valve and its two pipes.</summary>
    void Radiator(float w = 1.6f, float h = 0.6f)
    {
        float x0 = -w / 2f; const float y0 = 0.17f; On(Mat.Paint, Rgb(224, 222, 212, 1.2f)); int n = (int)(w / 0.05f); foreach (float z in new[] { -0.115f, -0.05f }) { if (Rough) { Block(x0, y0, z - 0.012f, -x0, y0 + h, z + 0.012f, 0f); continue; } for (int k = 0; k < n; k++) { float x = x0 + (k + 0.5f) * w / n; Panel(x, y0 + h / 2f, w / n - 0.0125f, h - 0.055f, 0.009f, z - 0.0125f, z + 0.0125f, 0.005f); } Block(x0, y0, z - 0.0055f, -x0, y0 + h, z + 0.0055f, 0.002f); foreach (float y in new[] { y0 + 0.02f, y0 + h - 0.02f }) Bar(V(x0, y, z), V(-x0, y, z), 0.0155f, 12); }
        Fine(() => { foreach (int s in Two) Block(s * (w / 2f - 0.012f) - 0.004f, y0, -0.115f, s * (w / 2f - 0.012f) + 0.004f, y0 + h, -0.05f, 0.001f); for (int k = 0; k < n * 2; k++) { float x = x0 + 0.02f + (k + 0.5f) * (w - 0.04f) / (n * 2); Block(x - 0.0012f, y0 + h - 0.006f, -0.103f, x + 0.0012f, y0 + h - 0.002f, -0.062f); } });
        On(Mat.Paint, Rgb(224, 222, 212, 1.2f)); foreach (float x in new[] { x0 + 0.25f, -x0 - 0.25f }) Block(x - 0.015f, y0 + 0.05f, -0.045f, x + 0.015f, y0 + h - 0.05f, 0f, 0.002f); foreach (int s in Two) { float x = s * (w / 2f + 0.055f); Pipe(0.0105f, 10, false, V(x, 0f, -0.083f), V(x, y0 + 0.02f, -0.083f)); On(Mat.Steel, Chrome); Turned(V(x, y0 + 0.004f, -0.083f), Y, 12, V(0.0105f, 0f), V(0.0165f, 0.002f), V(0.0165f, 0.02f), V(0.0135f, 0.022f), V(0.0135f, 0.03f), V(0f, 0.031f)); Bar(V(x, y0 + 0.02f, -0.083f), V(s * w / 2f, y0 + 0.02f, -0.083f), 0.0095f, 10); if (s > 0) { On(Mat.Paint, White); Ridged(V(x, y0 + 0.03f, -0.083f), Y, 0.0235f, 0.052f, 14, 0.002f); } else { On(Mat.Paint, Coal); Turned(V(x, y0 + 0.03f, -0.083f), Y, 12, V(0.0125f, 0f), V(0.0125f, 0.022f), V(0f, 0.023f)); } On(Mat.Paint, Rgb(224, 222, 212, 1.2f)); }
    }

    /// <summary>A place to drink: a basin of steel in a box, its button, its label. It has a drip.</summary>
    void Fountain()
    {
        On(Mat.Steel, Rgb(186, 190, 194, 1.2f)); Panel(0f, 0.74f, 0.42f, 0.5f, 0.02f, -0.3f, -0.002f, 0.012f); Cut(Rounded(0.44f, 0.36f, 0.06f, 5), P(0f, 0f, -0.18f), D(X), D(Z), D(Y), 0.99f, 1.035f, 0.01f, true, false); int n = Few(28); Vector2[] rim = Rounded(0.44f, 0.36f, 0.06f, 6), bowl = Rounded(0.34f, 0.25f, 0.1f, 6); int c = rim.Length; for (int k = 0; k < c; k++) { int j = (k + 1) % c; Vector3 a = V(rim[k].X * 0.98f, 1.035f, rim[k].Y * 0.98f - 0.18f), b = V(rim[j].X * 0.98f, 1.035f, rim[j].Y * 0.98f - 0.18f), e = V(bowl[k].X, 1.031f, bowl[k].Y - 0.19f), f = V(bowl[j].X, 1.031f, bowl[j].Y - 0.19f), g = V(bowl[k].X * 0.35f, 0.965f, bowl[k].Y * 0.35f - 0.19f), h = V(bowl[j].X * 0.35f, 0.965f, bowl[j].Y * 0.35f - 0.19f); m.Flat(P(a), P(b), P(f), P(e), D(Y)); m.Flat(P(e), P(f), P(h), P(g), D(Y) - D(V(bowl[k].X, 0f, bowl[k].Y))); }
        On(Mat.Steel, Dim(Alu, 0.8f)); Turned(0f, 0.962f, -0.19f, 20, V(0.062f, 0f), V(0.062f, 0.004f), V(0f, 0.0042f)); Fine(() => { On(Mat.Rubber, Coal); for (int k = 0; k < 7; k++) Turned(V(0.022f * MathF.Cos(k * 1.05f) * (k > 0 ? 1f : 0f), 0.9663f, -0.19f + 0.022f * MathF.Sin(k * 1.05f) * (k > 0 ? 1f : 0f)), Y, 8, V(0.0045f, 0f), V(0f, 0.0002f)); });
        On(Mat.Steel, Chrome); Turned(0.13f, 1.034f, -0.1f, 16, V(0.022f, 0f), V(0.022f, 0.008f), V(0.012f, 0.014f), V(0.012f, 0.05f), V(0.015f, 0.054f)); Pipe(0.0095f, 10, false, Smooth(5, V(0.13f, 1.08f, -0.1f), V(0.13f, 1.115f, -0.1f), V(0.105f, 1.128f, -0.115f), V(0.075f, 1.112f, -0.135f))); Turned(V(0f, 0.93f, -0.3f), -Z, 20, Soft(0.003f, V(0.028f, 0f), V(0.028f, 0.006f), V(0.021f, 0.009f), V(0.021f, 0.018f), V(0f, 0.02f)));
        Fine(() => { Front("fountain", 0f, 0.82f, -0.3006f, 0.22f); On(Mat.Paint, Dark); Slits(-0.13f, 0.54f, 0.13f, 0.66f, -0.3004f, 9, true); On(Mat.Steel, Plated); foreach (int s in Two) foreach (float y in new[] { 0.53f, 0.95f }) Screw(s * 0.185f, y, -0.3f, -Z, 0.005f, 8); });
        On(Mat.Steel, Alu); Pipe(0.016f, 12, false, V(-0.06f, 0.49f, -0.12f), V(-0.06f, 0.3f, -0.12f), V(-0.06f, 0.25f, -0.09f), V(-0.06f, 0.25f, 0f)); Turned(V(-0.06f, 0.25f, 0f), -Z, 16, V(0.034f, 0f), V(0.034f, 0.004f), V(0.017f, 0.008f)); Pipe(0.007f, 8, false, V(0.09f, 0.49f, -0.1f), V(0.09f, 0.36f, -0.1f), V(0.09f, 0.33f, -0.07f), V(0.09f, 0.33f, 0f));
    }

    /// <summary>Slats in a frame, for the air. Seen from below there is nothing but dark behind them.</summary>
    void Grille(float w, float h)
    {
        On(Mat.Paint, Rgb(12, 13, 15)); m.Flat(P(-w / 2f, -h / 2f, -0.002f), P(-w / 2f, h / 2f, -0.002f), P(w / 2f, h / 2f, -0.002f), P(w / 2f, -h / 2f, -0.002f), D(-Z)); On(Mat.Paint, Pale); foreach (int s in Two) { Block(s * w / 2f - 0.022f, -h / 2f - 0.022f, -0.024f, s * w / 2f + 0.022f, h / 2f + 0.022f, -0.001f, 0.004f); Block(-w / 2f + 0.022f, s * h / 2f - 0.022f, -0.024f, w / 2f - 0.022f, s * h / 2f + 0.022f, -0.001f, 0.004f); }
        int n = Rough ? Math.Max(3, (int)(h / 0.07f)) : (int)(h / 0.03f); float step = (h - 0.044f) / n; for (int k = 0; k < n; k++) { float y = -h / 2f + 0.022f + (k + 0.5f) * step; if (Rough) { Block(-w / 2f + 0.02f, y - step * 0.35f, -0.018f, w / 2f - 0.02f, y + step * 0.2f, -0.006f); continue; } In(Tip(-38f) * Move(0f, y, -0.012f), () => Block(-w / 2f + 0.02f, -step * 0.62f, -0.0012f, w / 2f - 0.02f, step * 0.62f, 0.0012f)); } Fine(() => { On(Mat.Paint, Pale); Block(-0.006f, -h / 2f, -0.0215f, 0.006f, h / 2f, -0.016f, 0.001f); On(Mat.Steel, Plated); foreach (int s in Two) foreach (int e in Two) Screw(s * w / 2f, e * h / 2f, -0.024f, -Z, 0.006f, 8); });
    }

    /// <summary>A fan in its cage that would turn its head if anybody pulled the cord.</summary>
    void WallFan(float turn)
    {
        On(Mat.Paint, Rgb(222, 220, 210, 1.2f)); Panel(0f, 0f, 0.13f, 0.19f, 0.02f, -0.045f, -0.001f, 0.012f); Pipe(0.016f, 12, false, Smooth(4, V(0f, 0.03f, -0.04f), V(0f, 0.04f, -0.12f), V(0f, 0.0f, -0.17f), V(0f, -0.05f, -0.18f)));
        In(Turn(turn) * Move(0f, -0.06f, -0.18f), () => In(Tip(-9f), () =>
        {
            Turned(V(0f, 0f, 0.05f), -Z, 22, Soft(0.012f, V(0f, 0f), V(0.055f, 0f), V(0.062f, 0.04f), V(0.05f, 0.13f), V(0f, 0.13f))); On(Mat.Steel, Rgb(60, 104, 150, 1.2f)); for (int k = 0; k < 4; k++) In(Roll(k * 90f + 17f) * Move(0f, 0f, -0.13f), () => { m.Sheet(Few(8), 5, (u, v) => { float r = 0.035f + 0.15f * v, a = (u - 0.5f) * (0.5f + 0.75f * v) + 0.25f * v; return P(r * MathF.Sin(a), r * MathF.Cos(a), 0.045f * (u - 0.5f) * (1f - 0.3f * v)); }, new Vector2(1f, 1f)); });
            On(Mat.Paint, Rgb(222, 220, 210, 1.2f)); Turned(V(0f, 0f, -0.1f), -Z, 18, V(0.03f, 0f), V(0.03f, 0.05f), V(0.022f, 0.062f), V(0f, 0.066f)); On(Mat.Steel, Chrome); int rings = Rough ? 14 : 40; Vector3 At(float a, float r, float z) => V(r * MathF.Cos(a), r * MathF.Sin(a), z); foreach (var (r, z) in new[] { (0.215f, -0.13f), (0.21f, -0.16f), (0.21f, -0.1f), (0.14f, -0.215f), (0.06f, -0.225f), (0.14f, -0.045f) }) Pipe(r > 0.212f ? 0.0045f : 0.0022f, 5, true, Enumerable.Range(0, 28).Select(k => At(k * MathF.Tau / 28f, r, z)).ToArray()); for (int k = 0; k < rings; k++) { float a = k * MathF.Tau / rings; Pipe(0.0011f, 4, false, At(a, 0.055f, -0.224f), At(a, 0.13f, -0.217f), At(a, 0.19f, -0.19f), At(a, 0.213f, -0.13f), At(a, 0.19f, -0.07f), At(a, 0.06f, -0.03f)); } On(Mat.Paint, Rgb(60, 104, 150, 1.2f)); Turned(V(0f, 0f, -0.222f), -Z, 22, V(0.058f, 0f), V(0.056f, 0.004f), V(0f, 0.007f)); Fine(() => Coin("s d", V(0f, 0f, -0.2295f), X, Y, 0.03f));
        })); Fine(() => { On(Mat.Steel, Plated); Pipe(0.0014f, 4, false, V(0.03f, -0.09f, -0.03f), V(0.032f, -0.42f, -0.03f)); On(Mat.Wood, Maple); Turned(0.032f, -0.455f, -0.03f, 12, V(0f, 0f), V(0.007f, 0.006f), V(0.005f, 0.026f), V(0f, 0.036f)); });
    }

    /// <summary>A horn that everything is announced through and nothing understood.</summary>
    void Horn() { On(Mat.Paint, Rgb(150, 154, 156)); Panel(0f, 0.02f, 0.08f, 0.14f, 0.01f, -0.012f, -0.001f, 0.003f); Strip(V(0f, 0.02f, -0.01f), V(0f, 0.02f, -0.12f), 0.05f, 0.012f, 0.003f); In(Tip(-14f) * Move(0f, 0f, -0.14f), () => { Turned(V(0f, 0f, 0.1f), -Z, 24, V(0f, 0f), V(0.045f, 0.002f), V(0.05f, 0.012f), V(0.05f, 0.075f), V(0.032f, 0.09f), V(0.034f, 0.11f), V(0.05f, 0.15f), V(0.085f, 0.2f), V(0.15f, 0.25f), V(0.162f, 0.255f), V(0.162f, 0.262f), V(0.15f, 0.262f), V(0.082f, 0.21f), V(0.045f, 0.155f), V(0.03f, 0.115f), V(0f, 0.11f)); On(Mat.Paint, Rgb(120, 124, 126)); Turned(V(0f, 0f, -0.03f), -Z, 18, V(0f, 0f), V(0.03f, 0.03f), V(0.034f, 0.06f), V(0.026f, 0.1f), V(0f, 0.115f)); }); Fine(() => { On(Mat.Steel, Plated); foreach (int s in Two) foreach (int e in Two) Screw(s * 0.028f, 0.02f + e * 0.055f, -0.012f, -Z, 0.005f, 8); On(Mat.Rubber, Coal); Cable(0.0032f, 6, V(0.02f, -0.02f, -0.05f), V(0.04f, -0.1f, -0.03f), V(0.03f, 0.08f, -0.004f), V(0.03f, 0.3f, -0.004f)); }); }

    /// <summary>The bell that ends every lesson: a red gong, its hammer, the box that drives it.</summary>
    void Bell()
    {
        On(Mat.Paint, Rgb(40, 44, 50)); Panel(0f, -0.02f, 0.13f, 0.3f, 0.012f, -0.035f, -0.001f, 0.006f); On(Mat.Paint, Rgb(196, 30, 26, 1.5f)); Turned(V(0f, 0.04f, -0.035f), -Z, 36, V(0.128f, 0f), V(0.13f, 0.004f), V(0.128f, 0.02f), V(0.112f, 0.042f), V(0.075f, 0.058f), V(0.03f, 0.064f), V(0f, 0.065f)); On(Mat.Steel, Plated); Turned(V(0f, 0.04f, -0.1f), -Z, 6, V(0.012f, 0f), V(0.012f, 0f), V(0.012f, 0.008f), V(0f, 0.009f)); Strip(V(0.03f, -0.13f, -0.05f), V(0.1f, -0.1f, -0.05f), 0.008f, 0.004f, 0.001f); m.Ball(P(0.106f, -0.092f, -0.05f), 0.0135f, 14, 10); On(Mat.Paint, Rgb(40, 44, 50)); Panel(0f, -0.13f, 0.09f, 0.075f, 0.008f, -0.062f, -0.03f, 0.005f); On(Mat.Paint, Pale); Bar(V(0f, 0.12f, -0.012f), V(0f, 0.5f, -0.012f), 0.009f, 8);
    }

    /// <summary>A little box that says how warm it is and that nobody may change it.</summary>
    void Thermostat() { On(Mat.Paint, White); Panel(0f, 0f, 0.12f, 0.085f, 0.008f, -0.026f, -0.001f, 0.005f); Front("thermostat", 0f, 0f, -0.0264f, 0.105f); On(Mat.Clear, new Vector4(0.06f, 0.045f, 2f, 1.3f)); Fine(() => { Panel(0f, -0.002f, 0.17f, 0.13f, 0.014f, -0.052f, -0.049f, 0f, false); }); On(Mat.Steel, Plated); Fine(() => { foreach (int s in Two) Bar(V(s * 0.075f, 0f, 0f), V(s * 0.075f, 0f, -0.05f), 0.003f, 6); }); }

    // ---- pictures, prizes ----

    /// <summary>A photograph of a team behind glass, in a frame, with its plate below. w: the picture's width.</summary>
    void Photo(string name, float w = 0.56f, int seed = 1)
    {
        float h = w / art.PrintAspect(name), a = w / 2f + 0.035f, b = h / 2f + 0.035f; On(Mat.Paint, Rgb(236, 230, 214, 0.5f)); Panel(0f, 0f, 2f * a, 2f * b, 0f, -0.012f, -0.001f, 0f, false); Big(name, 0f, 0f, -0.0126f, w); On(Mat.Wood, seed % 2 == 0 ? Dark_ : Oak); foreach (int s in Two) { Block(s * a - 0.014f, -b - 0.014f, -0.028f, s * a + 0.014f, b + 0.014f, -0.001f, 0.005f); Block(-a + 0.014f, s * b - 0.014f, -0.028f, a - 0.014f, s * b + 0.014f, -0.001f, 0.005f); }
        Fine(() => { On(Mat.Clear, new Vector4(a, b, seed, 0.9f)); m.LetsLightBy = true; m.Flat(P(-a, -b, -0.019f), P(-a, b, -0.019f), P(a, b, -0.019f), P(a, -b, -0.019f), D(-Z)); m.LetsLightBy = false; On(Mat.Steel, Brass); Panel(0f, -b + 0.0175f, 0.075f, 0.016f, 0.002f, -0.0145f, -0.012f, 0.0006f); });
    }

    /// <summary>The records of the school on a board of wood.</summary>
    void RecordBoard(float w = 1.5f)
    {
        float h = w / art.PrintAspect("records"), a = w / 2f + 0.04f, b = h / 2f + 0.04f; On(Mat.Wood, Dark_); Panel(0f, 0f, 2f * a, 2f * b, 0.004f, -0.03f, -0.001f, 0.004f); foreach (int s in Two) { Block(s * a - 0.03f, -b - 0.03f, -0.05f, s * a + 0.03f, b + 0.03f, -0.001f, 0.012f); Block(-a + 0.03f, s * b - 0.03f, -0.05f, a - 0.03f, s * b + 0.03f, -0.001f, 0.012f); } Big("records", 0f, 0f, -0.0306f, w); On(Mat.Steel, Brass); Fine(() => { foreach (int s in Two) foreach (int e in Two) Turned(V(s * a, e * b, -0.05f), -Z, 16, V(0.012f, 0f), V(0.01f, 0.006f), V(0f, 0.009f)); });
        // A lamp over it, as over a painting
        On(Mat.Steel, Brass); foreach (int s in Two) Pipe(0.006f, 8, false, Smooth(4, V(s * 0.3f, b + 0.02f, -0.045f), V(s * 0.3f, b + 0.09f, -0.07f), V(s * 0.3f, b + 0.11f, -0.15f), V(s * 0.3f, b + 0.095f, -0.2f))); int n = Few(14); Vector3 Shade(float t, float r) { float g = MathF.PI * (0.08f + 0.95f * t); return V(0f, b + 0.085f + r * MathF.Sin(g), -0.205f - r * MathF.Cos(g)); } for (int k = 0; k < n; k++) m.BothSides(() => m.Flat(P(Shade(k / (float)n, 0.03f) - X * 0.42f), P(Shade((k + 1f) / n, 0.03f) - X * 0.42f), P(Shade((k + 1f) / n, 0.03f) + X * 0.42f), P(Shade(k / (float)n, 0.03f) + X * 0.42f), D(Y))); m.Shining(Rgb(255, 224, 170), 2.4f); Bar(V(-0.4f, b + 0.082f, -0.205f), V(0.4f, b + 0.082f, -0.205f), 0.0095f, 8); Light(Lamp.Tube(zone, P(-0.4f, b + 0.07f, -0.205f), P(0.4f, b + 0.07f, -0.205f), 0.012f, L(Rgb(255, 214, 150), 7f)));
    }

    /// <summary>A shirt with a number behind glass: whoever wore it never has to run again.</summary>
    void FramedShirt(string number, Vector4 color)
    {
        const float a = 0.44f, b = 0.5f; On(Mat.Cloth, Rgb(226, 220, 204)); m.Flat(P(-a, -b, -0.006f), P(-a, b, -0.006f), P(a, b, -0.006f), P(a, -b, -0.006f), D(-Z)); On(Mat.Wood, Oak); foreach (int s in Two) { Block(s * a - 0.02f, -b - 0.02f, -0.075f, s * a + 0.02f, b + 0.02f, -0.001f, 0.006f); Block(-a + 0.02f, s * b - 0.02f, -0.075f, a - 0.02f, s * b + 0.02f, -0.001f, 0.006f); }
        // Laid out flat: body, sleeves, a collar
        On(Mat.Cloth, color); Vector2[] body = [V(-0.2f, -0.4f), V(0.2f, -0.4f), V(0.205f, 0f), V(0.215f, 0.12f), V(0.33f, -0.02f), V(0.4f, 0.05f), V(0.27f, 0.27f), V(0.19f, 0.335f), V(0.085f, 0.36f), V(0.05f, 0.315f), V(0f, 0.3f), V(-0.05f, 0.315f), V(-0.085f, 0.36f), V(-0.19f, 0.335f), V(-0.27f, 0.27f), V(-0.4f, 0.05f), V(-0.33f, -0.02f), V(-0.215f, 0.12f), V(-0.205f, 0f)]; Upright(body, -0.022f, -0.006f, 0.006f, false); On(Mat.Cloth, Rgb(236, 232, 220)); Pipe(0.009f, 7, false, Smooth(4, V(-0.087f, 0.357f, -0.022f), V(-0.05f, 0.315f, -0.024f), V(0f, 0.3f, -0.025f), V(0.05f, 0.315f, -0.024f), V(0.087f, 0.357f, -0.022f))); foreach (int s in Two) Strip(V(s * 0.334f, -0.012f, -0.0205f), V(s * 0.394f, 0.05f, -0.0205f), 0.02f, 0.006f, 0.002f); Block(-0.199f, -0.385f, -0.0235f, 0.199f, -0.36f, -0.02f, 0.001f);
        m.Split = 0f; Painted(number, P(0f, 0.02f, -0.0232f), D(X), D(Y), 0.34f, Rgb(236, 232, 220), 0.5f); Fine(() => { On(Mat.Steel, Brass); foreach (var q in body.Where((_, k) => k % 3 == 0)) Turned(V(q.X * 0.96f, q.Y * 0.97f, -0.022f), -Z, 8, V(0.0035f, 0f), V(0.0035f, 0.002f), V(0f, 0.003f)); Small("plaque 1", V(0f, -0.45f, -0.0075f), X, Y, 0.14f); });
        On(Mat.Clear, new Vector4(a, b, 5f, 0.9f)); m.LetsLightBy = true; m.Flat(P(-a, -b, -0.066f), P(-a, b, -0.066f), P(a, b, -0.066f), P(a, -b, -0.066f), D(-Z)); m.LetsLightBy = false;
    }
}
