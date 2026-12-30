using System.Numerics;

/// <summary>What stands around in every hall: chairs, bins, a ladder, foam, brooms.</summary>
sealed partial class Hall
{
    // ---- stones on a cart ----

    // ---- carpet, foam, a ladder ----

    /// <summary>Two ladders that slide in each other, leaning at the wall behind it.</summary>
    void Ladder() => In(Tip(13.2f) * Move(0f, 0f, 0f), () =>
    {
        void Rails(float half, float z, float y0, float y1, float first)
        {
            On(Mat.Steel, Alu); foreach (int s in new[] { -1, 1 }) m.Extrude(P(s * half, y0, z), P(s * half, y1, z), D(X * s), D(Z), Rough ? [new(-0.0125f, -0.034f), new(0.0125f, -0.034f), new(0.0125f, 0.034f), new(-0.0125f, 0.034f)] : [new(-0.0125f, -0.034f), new(0.0105f, -0.034f), new(0.0125f, -0.032f), new(0.0125f, -0.012f), new(0.0115f, -0.01f), new(0.0115f, 0.01f), new(0.0125f, 0.012f), new(0.0125f, 0.032f), new(0.0105f, 0.034f), new(-0.0125f, 0.034f), new(-0.0125f, 0.0312f), new(0.009f, 0.0312f), new(0.009f, -0.0312f), new(-0.0125f, -0.0312f)]);
            for (float y = first; y < y1 - 0.1f; y += 0.28f) { float at = y; On(Mat.Steel, Alu); if (Rough) Bar(V(-half, y, z), V(half, y, z), 0.015f, 6, false); else { Ridged(V(-half + 0.008f, y, z), X, 0.0158f, 2f * half - 0.016f, 14, 0.0016f); Fine(() => { foreach (int s in new[] { -1, 1 }) Turned(V(s * (half + 0.0113f), at, z), X * s, 12, V(0.0125f, 0f), V(0.0125f, 0.0022f), V(0.009f, 0.003f), V(0.007f, 0.0004f), V(0f, 0.0004f)); }); } }
            On(Mat.Paint, Crimson); foreach (int s in new[] { -1, 1 }) Block(s * half - 0.0145f, y1 - 0.004f, z - 0.036f, s * half + 0.0145f, y1 + 0.014f, z + 0.036f, 0.004f);
        }
        Rails(0.225f, 0f, 0.05f, 4.45f, 0.3f); Rails(0.188f, -0.074f, 0.24f, 4.2f, 0.47f); On(Mat.Rubber, Coal); foreach (int s in new[] { -1, 1 }) { In(Tip(-13.2f) * Move(s * 0.225f, 0f, 0f), () => { Block(-0.021f, 0f, -0.052f, 0.021f, 0.021f, 0.052f, 0.004f); Cut([V(-0.04f, 0.018f), V(0.04f, 0.018f), V(0.03f, 0.1f), V(-0.03f, 0.1f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), 0.013f, 0.0165f, 0.001f, true, true); }); }
        Fine(() =>
        {
            Small("ladder", V(0.2378f, 1.42f, 0f), Z, Y, 0.056f); Small("ladder", V(-0.2378f, 1.42f, 0f), -Z, Y, 0.056f); Small("tested", V(0.2378f, 1.0f, 0f), Z, Y, 0.046f); On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) { foreach (float y in new[] { 0.62f, 3.9f }) { Block(s * 0.201f, y, -0.112f, s * 0.243f, y + 0.045f, -0.03f, 0.002f); Screw(s * 0.2432f, y + 0.0225f, -0.02f, X * s, 0.006f); } }
            // The rope that pulls the inner one up, with its wheel
            On(Mat.Cloth, Rgb(226, 214, 170)); Cable(0.005f, 7, V(0.05f, 4.08f, -0.09f), V(0.052f, 2.4f, -0.112f), V(0.04f, 1.35f, -0.115f), V(0.02f, 1.28f, -0.125f), V(-0.03f, 1.3f, -0.12f), V(-0.02f, 1.62f, -0.108f), V(-0.01f, 2.6f, -0.102f), V(0.0f, 4.08f, -0.1f)); On(Mat.Steel, Plated); Turned(V(0.025f, 4.09f, -0.103f), Z, 16, V(0f, 0f), V(0.03f, 0f), V(0.03f, 0.003f), V(0.025f, 0.007f), V(0.03f, 0.011f), V(0.03f, 0.014f), V(0f, 0.014f));
        });
    });

    // ---- where things are thrown ----

    void Bin(bool cans, int seed)
    {
        const float r0 = 0.172f, r1 = 0.208f, high = 0.62f; var color = cans ? Rgb(30, 92, 54) : Rgb(62, 66, 72); float Out(float y) => r0 + (r1 - r0) * y / high; On(Mat.Paint, color); Turned(0f, 0f, 0f, 30, V(r0 - 0.012f, 0f), V(r0 + 0.004f, 0f), V(r0 + 0.004f, 0.012f), V(Out(0.02f), 0.02f), V(Out(0.17f), 0.17f), V(Out(0.17f) + 0.0055f, 0.178f), V(Out(0.19f) + 0.0055f, 0.19f), V(Out(0.198f), 0.198f), V(Out(0.43f), 0.43f), V(Out(0.43f) + 0.0055f, 0.438f), V(Out(0.45f) + 0.0055f, 0.45f), V(Out(0.458f), 0.458f), V(Out(high), high)); Turned(0f, high - 0.004f, 0f, 30, V(r1, 0f), V(r1 + 0.0085f, 0.004f), V(r1 + 0.0085f, 0.012f), V(r1 + 0.002f, 0.017f), V(r1 - 0.006f, 0.012f));
        // The bag is folded over its rim
        On(Mat.Rubber, Rgb(20, 21, 24, 1.6f)); m.BothSides(() => m.Sheet(Few(48), Rough ? 2 : 6, (u, v) => { float a = u * MathF.Tau, fold = MathF.Sin(a * 11f + seed) + 0.6f * MathF.Sin(a * 23f + seed * 2f) + 0.4f * MathF.Sin(a * 41f), low = 0.1f + 0.026f * MathF.Sin(a * 3f + seed) + 0.012f * MathF.Sin(a * 13f), t = v * 1.25f; Vector2 q = t < 1f ? new(Out(high - low * (1f - t)) + 0.0135f + 0.0035f * fold * (1f - 0.6f * t), high - low * (1f - t)) : new(r1 + 0.0135f - 0.03f * (t - 1f) / 0.25f, high + 0.016f * MathF.Sin((t - 1f) / 0.25f * MathF.PI)); return P(MathF.Cos(a) * q.X, q.Y, MathF.Sin(a) * q.X); }, new(3f, 0.6f)));
        m.Sheet(Few(40), Rough ? 2 : 6, (u, v) => { float a = u * MathF.Tau, fold = MathF.Sin(a * 9f + seed) + 0.5f * MathF.Sin(a * 21f), q = v < 0.999f ? r1 - 0.016f - 0.05f * v * v - 0.004f * fold * (0.3f + v) : 0f, y = high + 0.004f - 0.16f * MathF.Pow(v, 0.7f); return P(MathF.Cos(a) * q, y, MathF.Sin(a) * q); }, new(3f, 0.6f));
        Fine(() =>
        {
            Wrap(cans ? "recycle" : "litter", 0f, 0f, 0.24f, 0.396f, Out(0.24f) + 0.0008f, Out(0.396f) + 0.0008f, -24f, 24f, 8); for (int k = 0; k < 7; k++)
            {
                float a = k * 2.39996f + seed, q = 0.02f + 0.062f * MathF.Sqrt(k / 7f), x = MathF.Cos(a) * q, z = MathF.Sin(a) * q, y = 0.49f + 0.05f * R(seed + k, 71); int n = k; if (cans) In(Roll(70f + 40f * R(seed + k, 72)) * Turn(a * 57f) * Move(x, y + 0.02f, z), () => { if (n % 3 == 0) PaperCup(n % 2 == 0); else Can(); });
                else if (k % 3 == 1) In(Roll(100f) * Turn(a * 57f) * Move(x, y + 0.02f, z), () => PaperCup(true)); else Crumpled(V(x, y + 0.03f, z), 0.034f + 0.018f * R(seed + k, 73), seed + k, k % 2 == 0 ? Skin : Rgb(210, 180, 130));
            }
        });
    }

    /// <summary>Paper somebody has done with.</summary>
    void Crumpled(Vector3 at, float r, int seed, Vector4 color) { On(Mat.Paint, color); m.Sheet(11, 8, (u, v) => { float a = -u * MathF.Tau, b = v * MathF.PI; int i = (int)MathF.Round(u * 11f) % 11, j = (int)MathF.Round(v * 8f); float q = r * (j is 0 or 8 ? 0.8f : 0.66f + 0.5f * R(seed * 131 + i * 9 + j, 74)); return P(at + V(MathF.Cos(a) * MathF.Sin(b), MathF.Cos(b) * 0.85f, MathF.Sin(a) * MathF.Sin(b)) * q); }, new(0.4f, 0.3f)); }

    // ---- chairs ----

    /// <summary>A folding chair, looked at from its front.</summary>
    void FoldingChair(Vector4 color)
    {
        var tube = Rgb(150, 155, 162, 1.1f); const float x1 = 0.212f, r = 0.0112f; On(Mat.Steel, tube); Vector3[] legs = [V(-x1, 0.012f, -0.215f), V(-x1, 0.46f, 0.008f), V(-x1, 0.8f, 0.198f), V(-x1 + 0.012f, 0.848f, 0.224f), V(-x1 + 0.045f, 0.866f, 0.234f), V(x1 - 0.045f, 0.866f, 0.234f), V(x1 - 0.012f, 0.848f, 0.224f), V(x1, 0.8f, 0.198f), V(x1, 0.46f, 0.008f), V(x1, 0.012f, -0.215f)]; Pipe(r, 9, false, legs);
        const float x2 = 0.186f; Pipe(r, 9, false, V(-x2, 0.012f, 0.255f), V(-x2, 0.4f, -0.13f), V(-x2 + 0.01f, 0.428f, -0.158f), V(-x2 + 0.03f, 0.436f, -0.166f), V(x2 - 0.03f, 0.436f, -0.166f), V(x2 - 0.01f, 0.428f, -0.158f), V(x2, 0.4f, -0.13f), V(x2, 0.012f, 0.255f)); Bar(V(-x1, 0.15f, -0.146f), V(x1, 0.15f, -0.146f), 0.0085f, 8, false); Bar(V(-x2, 0.17f, 0.098f), V(x2, 0.17f, 0.098f), 0.0085f, 8, false);
        On(Mat.Paint, color); m.BothSides(() => m.Sheet(Rough ? 3 : 10, Rough ? 3 : 10, (u, v) => { float a = 2f * u - 1f, b = 2f * v - 1f, edge = MathF.Max(MathF.Pow(MathF.Abs(a), 9f), MathF.Pow(MathF.Abs(b), 9f)); return P(a * 0.197f, 0.447f - 0.013f * (1f - a * a) * (1f - b * b) - 0.013f * edge, 0.008f - b * 0.188f); }, new(0.4f, 0.4f)));
        m.BothSides(() => m.Sheet(Rough ? 4 : 12, Rough ? 1 : 6, (u, v) => { float a = 2f * u - 1f, b = 2f * v - 1f, y = 0.735f + b * 0.09f, roll = MathF.Pow(MathF.Abs(b), 7f) * 0.01f; return P(a * 0.2f, y, 0.162f + (y - 0.735f) * 0.55f + 0.022f * (1f - a * a) - roll); }, new(0.4f, 0.2f)));
        On(Mat.Rubber, Coal); foreach (int s in new[] { -1, 1 }) { Turned(V(s * x1, 0f, -0.221f), Y, 12, Soft(0.003f, V(0f, 0f), V(0.0165f, 0f), V(0.0145f, 0.03f), V(r, 0.034f))); Turned(V(s * x2, 0f, 0.267f), Y, 12, Soft(0.003f, V(0f, 0f), V(0.0165f, 0f), V(0.0145f, 0.03f), V(r, 0.034f))); }
        Fine(() =>
        {
            In(Tip(28.8f) * Move(0f, 0.7745f, 0.2052f), () => { On(Mat.Rubber, Rgb(8, 8, 10)); Panel(0f, 0f, 0.1f, 0.026f, 0.0125f, -0.0016f, 0.0016f); }); In(Turn(180f) * Tip(29f) * Move(0f, 0.71f, 0.1707f), () => Front("s club", 0f, 0f, -0.0008f, 0.075f)); On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 })
            {
                Block(s * 0.2f, 0.428f, -0.03f, s * 0.2035f, 0.448f, 0.03f); Screw(s * (x1 + r - 0.001f), 0.436f, 0f, X * s, 0.007f, 8); Screw(s * (x1 + r - 0.001f), 0.29f, -0.077f, X * s, 0.007f, 8); Strip(V(s * (x2 + 0.013f), 0.29f, -0.077f), V(s * (x2 + 0.013f), 0.26f, 0.02f), 0.003f, 0.018f); foreach (float y in new[] { 0.69f, 0.78f }) Screw(s * 0.186f, y, 0.139f + (y - 0.69f) * 0.55f, -Z, 0.0048f, 8);
            }
        });
    }

    /// <summary>A jacket somebody has put around the back of a chair.</summary>
    void ChairJacket(Vector4 color)
    {
        Vector3 At(float u, float v) { float a = 2f * u - 1f, over = 0.36f, t = MathF.Abs(v - over); Vector2 q = v < over ? new(0.135f - 0.025f * v / over + 0.09f * v / over, 0.55f + 0.335f * v / over) : new(0.255f + 0.022f * MathF.Sin((v - over) * 5f), 0.885f - (v - over) / (1f - over) * 0.62f); float round = MathF.Exp(-MathF.Pow((v - over) / 0.05f, 2f)); q.Y += 0.01f * round; return V(a * (0.222f + 0.03f * MathF.Max(0f, v - over)), q.Y - 0.045f * a * a * a * a * MathF.Exp(-MathF.Pow((v - over) / 0.3f, 2f)), q.X - 0.03f * a * a * (v < over ? -0.3f : 1f) + (0.011f * MathF.Sin(a * 8f + v * 4f) + 0.006f * MathF.Sin(a * 17f + v * 6f)) * t * 1.7f); }
        On(Mat.Cloth, color); m.BothSides(() => m.Sheet(Rough ? 6 : 18, Rough ? 7 : 20, (u, v) => P(At(1f - u, v)), new(1.3f, 2.4f))); foreach (int s in new[] { -1, 1 }) { Vector3 Way(float t) => V(s * (0.208f + 0.035f * t + 0.008f * MathF.Sin(t * 5f)), 0.86f - 0.57f * t, 0.262f + 0.016f * MathF.Sin(t * 4f)); On(Mat.Cloth, color); Loft(Rounded(0.1f, 0.058f, 0.028f, 4), 22, u => { float t = u < 0.3f ? 0.11f * u / 0.3f : 0.11f + 0.89f * (u - 0.3f) / 0.7f, round = t < 0.11f ? MathF.Sqrt(MathF.Max(0.004f, 1f - MathF.Pow(1f - t / 0.11f, 2f))) : 1f, k = (1f - 0.36f * t + 0.03f * MathF.Sin(t * 19f + s)) * round; return (Way(t * 0.95f) + V(-0.03f * s * (1f - round), 0.022f * MathF.Max(0f, 1f - t / 0.11f), 0f), V(0.96f, 0.05f, -0.2f * s) * k, V(0.2f * s, 0f, 0.96f) * k); }); On(Mat.Cloth, Snowy); Loft(Rounded(0.1f, 0.058f, 0.028f, 3), 2, t => (Way(0.95f + 0.05f * t), V(0.96f, 0.05f, -0.2f * s) * 0.665f, V(0.2f * s, 0f, 0.96f) * 0.665f)); }
        On(Mat.Cloth, Snowy); Loft(Rounded(0.012f, 0.045f, 0.005f, 2), 12, t => { float a = (t - 0.5f) * 3.7f; return (V(MathF.Sin(a) * 0.075f, 0.908f - 0.018f * MathF.Cos(a * 0.8f), 0.2f + MathF.Cos(a) * 0.036f), V(MathF.Sin(a), 0f, MathF.Cos(a)), V(0f, 1f, 0f)); }); Fine(() => Bent("s club", 8, 4, (u, v) => At(0.73f - 0.46f * u, 0.72f - 0.2f * (1f - v) + 0f), 0.0015f));
    }

    // ---- for the ice ----

}
