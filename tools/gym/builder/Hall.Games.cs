using System.Numerics;
using static Model;

/// <summary>Table tennis, volleyball, badminton, hockey on the floor, and what nobody quite knows the rules of.</summary>
sealed partial class Hall
{
    /// <summary>A table tennis table folded up, on wheels: both halves stand back to back. 1.53 wide, 0.62 deep.</summary>
    void TableTennis()
    {
        const float w = 0.7625f, low = 0.3f, high = 1.67f; foreach (int s in Two) In(Turn(s < 0 ? 0f : 180f), () =>
        {
            In(Tip(3.5f) * Move(0f, low, -0.17f), () =>
            {
                float h = high - low; On(Mat.Wood, Rgb(92, 78, 62)); Block(-w, 0f, 0.0005f, w, h, 0.019f, 0.001f); On(Mat.Paint, Rgb(24, 78, 110, 0.95f)); Block(-w, 0f, -0.0015f, w, h, 0.001f, 0f, Model.Side.All & ~Model.Side.Front); On(Mat.Paint, White); foreach (int e in Two) Block(e * (w - 0.01f) - 0.01f, 0f, -0.0021f, e * (w - 0.01f) + 0.01f, h, -0.0014f, 0f, Model.Side.Back); Block(-w, h - 0.02f, -0.0021f, w, h, -0.0014f, 0f, Model.Side.Back); Block(-0.0015f, 0f, -0.0021f, 0.0015f, h, -0.0014f, 0f, Model.Side.Back);
                On(Mat.Paint, Rgb(34, 38, 44)); Block(-w + 0.02f, 0.03f, 0.019f, w - 0.02f, 0.07f, 0.045f, 0.003f); Block(-w + 0.02f, h - 0.08f, 0.019f, w - 0.02f, h - 0.04f, 0.045f, 0.003f); foreach (int e in Two) Block(e * (w - 0.04f) - 0.02f, 0.03f, 0.019f, e * (w - 0.04f) + 0.02f, h - 0.04f, 0.045f, 0.003f);
                Fine(() => { Small("s pong", V(0f, 0.055f, -0.0026f), X, Y, 0.2f); On(Mat.Rubber, Coal); foreach (int e in Two) foreach (float y in new[] { 0.004f, h - 0.004f }) Turned(V(e * (w - 0.006f), y - 0.012f, 0.009f), Y, 12, V(0.013f, 0f), V(0.013f, 0.024f)); });
                // Legs fold flat against the back
                On(Mat.Paint, Rgb(34, 38, 44)); foreach (int e in Two) { Bar(V(e * 0.6f, 0.16f, 0.06f), V(e * 0.6f, 0.95f, 0.056f), 0.0145f, 10); Bar(V(e * 0.6f, 0.95f, 0.056f), V(e * 0.6f, 0.95f, 0.03f), 0.01f, 8); } Bar(V(-0.6f, 0.3f, 0.059f), V(0.6f, 0.3f, 0.059f), 0.0105f, 8); foreach (int e in Two) Block(e * 0.62f - 0.03f, 0.085f, 0.018f, e * 0.62f + 0.03f, 0.155f, 0.024f, 0.002f);
            });
            // What holds this half on the frame
            On(Mat.Paint, Rgb(34, 38, 44)); foreach (int e in Two) Strip(V(e * 0.62f, 0.42f, 0.01f), V(e * 0.62f, 0.42f, -0.142f), 0.03f, 0.022f, 0.003f);
        });
        On(Mat.Paint, Rgb(34, 38, 44)); foreach (int s in Two) { Block(s * 0.62f - 0.02f, 0.13f, -0.3f, s * 0.62f + 0.02f, 0.17f, 0.3f, 0.004f); Block(s * 0.62f - 0.02f, 0.15f, -0.02f, s * 0.62f + 0.02f, 0.5f, 0.02f, 0.004f); foreach (int e in Two) Castor(s * 0.62f, e * 0.27f, s * 40f + e * 25f, e < 0, 0.9f); } Block(-0.62f, 0.4f, -0.02f, 0.62f, 0.44f, 0.02f, 0.003f);
        // The net stays on, two bats and a ball in a pocket at the side
        Fine(() => { On(Mat.Steel, Rgb(70, 74, 80)); foreach (int s in Two) Pipe(0.006f, 8, false, V(s * 0.79f, 1.5f, -0.05f), V(s * 0.86f, 1.5f, -0.03f), V(s * 0.86f, 1.66f, 0f), V(s * 0.86f, 1.72f, 0f)); On(Mat.Cloth, Rgb(26, 60, 90)); for (int k = 0; k < 7; k++) Bar(V(-0.86f, 1.575f + k * 0.022f, 0f), V(0.86f, 1.575f + k * 0.022f, 0f), 0.0007f, 3); for (int k = 0; k < 74; k++) Bar(V(-0.85f + k * 1.7f / 73f, 1.575f, 0f), V(-0.85f + k * 1.7f / 73f, 1.707f, 0f), 0.0006f, 3); On(Mat.Cloth, Snowy); Block(-0.86f, 1.704f, -0.0035f, 0.86f, 1.72f, 0.0035f, 0.001f); });
    }

    /// <summary>A small trampoline that leans up: steel frame, springs all around, a blue cushion over them.</summary>
    void Trampoline()
    {
        const float a = 0.56f;
        // Lying at a slant: the frame is lower towards the one who runs up
        In(Tip(90f - 14f) * Move(0f, 0.3f, 0f), () =>
        {
            On(Mat.Steel, Alu); Pipe(0.018f, 12, true, Rounded(2f * a, 2f * a, 0.07f, 5).Select(q => V(q.X, q.Y, 0f)).ToArray()); On(Mat.Cloth, Rgb(32, 34, 40)); Block(-a + 0.14f, -a + 0.14f, -0.004f, a - 0.14f, a - 0.14f, 0f, 0f); if (!Rough) { On(Mat.Steel, Chrome); foreach (float turn in new[] { 0f, 90f, 180f, 270f }) In(Roll(turn), () => { for (int k = 0; k < 11; k++) { float x = -a + 0.17f + k * (2f * a - 0.34f) / 10f; Turned(V(x, -a + 0.02f, 0f), Y, 7, V(0.0022f, 0f), V(0.0022f, 0.014f), V(0.0065f, 0.018f), V(0.0065f, 0.1f), V(0.0022f, 0.104f), V(0.0022f, 0.122f)); } }); }
            On(Mat.Paint, MatBlue); foreach (float turn in new[] { 0f, 90f, 180f, 270f }) In(Roll(turn), () => { Panel(0f, -a + 0.035f, 2f * a + 0.05f - 0.24f, 0.17f, 0.02f, -0.05f, -0.022f, 0.01f); }); On(Mat.Paint, MatBlue); foreach (int s in Two) foreach (int e in Two) Panel(s * (a - 0.035f), e * (a - 0.035f), 0.15f, 0.15f, 0.045f, -0.051f, -0.021f, 0.01f);
            Fine(() => { On(Mat.Cloth, Crimson); Block(-0.09f, -0.012f, -0.0046f, 0.09f, 0.012f, -0.004f, 0f, Model.Side.Back); Block(-0.012f, -0.09f, -0.0047f, 0.012f, 0.09f, -0.004f, 0f, Model.Side.Back); Small("s mat", V(0.2f, -a + 0.035f, -0.0512f), X, Y, 0.14f); });
        });
        float lean = 14f * MathF.PI / 180f; On(Mat.Steel, Alu); foreach (int s in Two) foreach (int e in Two) { var top = V(s * (a - 0.02f), 0.3f + e * a * MathF.Sin(lean) * 0.86f, e * a * MathF.Cos(lean) * 0.86f); var foot = V(s * (a + 0.02f), 0.012f, e * a * 0.95f); Bar(top, foot, 0.0145f, 10); On(Mat.Rubber, Coal); Turned(foot - V(0f, 0.012f, 0f), Y, 12, Soft(0.003f, V(0f, 0f), V(0.022f, 0f), V(0.02f, 0.04f), V(0.0155f, 0.042f))); On(Mat.Steel, Alu); }
        foreach (int s in Two) Bar(V(s * (a + 0.012f), 0.06f, -a * 0.94f), V(s * (a + 0.012f), 0.06f, a * 0.94f), 0.009f, 8);
    }

    /// <summary>A square board on four castors that one sits on until a finger gets under a wheel.</summary>
    void ScooterBoard(Vector4 color)
    {
        On(Mat.Paint, color); Plate(0f, 0f, 0.4f, 0.4f, 0.06f, 0.075f, 0.092f, 0.006f); foreach (int s in Two) { Fine(() => { foreach (int e in Two) Castor(s * 0.14f, e * 0.14f, s * 60f + e * 35f, false, 0.52f); }); On(Mat.Paint, Dim(color, 0.92f)); Pipe(0.0095f, Few(9), false, Smooth(4, V(s * 0.196f, 0.083f, -0.08f), V(s * 0.225f, 0.092f, -0.07f), V(s * 0.232f, 0.096f, 0f), V(s * 0.225f, 0.092f, 0.07f), V(s * 0.196f, 0.083f, 0.08f))); }
        Fine(() => { On(Mat.Steel, Plated); foreach (int s in Two) foreach (int e in Two) Screw(s * 0.14f, 0.092f, e * 0.14f, Y, 0.008f, 10); On(Mat.Paint, Dim(color, 0.7f)); foreach (int e in Two) for (int k = 0; k < 5; k++) Block(-0.1f, 0.092f, e * 0.035f + e * k * 0.016f - 0.004f, 0.1f, 0.0935f, e * 0.035f + e * k * 0.016f + 0.004f, 0.001f); });
    }

    void ScooterBoards(int count, int seed) { for (int k = 0; k < count; k++) { int n = k; In(Turn(9f * R(seed, k)) * Move(0.012f * R(seed + 1, k), k * 0.0945f, 0.012f * R(seed + 2, k)), () => ScooterBoard(Playful[(n + seed) % 4])); } }

    /// <summary>A wheel around the origin with its axle along x: tyre, rim, spokes.</summary>
    void Wheel(float r, int spokes)
    {
        int n = Few(40); Vector3 Rim(float a, float rr) => V(0f, rr * MathF.Sin(a), rr * MathF.Cos(a)); On(Mat.Rubber, Coal); Pipe(0.022f, Few(12), true, Enumerable.Range(0, n).Select(k => Rim(k * MathF.Tau / n, r - 0.022f)).ToArray()); On(Mat.Steel, Chrome); Pipe(0.0125f, Few(8), true, Enumerable.Range(0, n).Select(k => Rim(k * MathF.Tau / n, r - 0.044f)).ToArray()); Turned(V(-0.034f, 0f, 0f), X, Few(18), V(0f, 0f), V(0.02f, 0f), V(0.02f, 0f), V(0.02f, 0.006f), V(0.012f, 0.01f), V(0.012f, 0.058f), V(0.02f, 0.062f), V(0.02f, 0.068f), V(0.02f, 0.068f), V(0f, 0.068f));
        for (int k = 0; k < (Rough ? spokes / 3 : spokes); k++) { float a = k * MathF.Tau / (Rough ? spokes / 3 : spokes); int s = k % 2 * 2 - 1; Bar(V(s * 0.03f, 0f, 0f) + Rim(a + (k % 4 < 2 ? 1.25f : -1.25f), 0.017f), Rim(a, r - 0.05f), Rough ? 0.0018f : 0.0011f, 4); }
    }

    /// <summary>One wheel, one saddle, nobody who can ride it. It leans against the wall behind it.</summary>
    void Unicycle() => In(Tip(11f), () =>
    {
        const float r = 0.25f; In(Move(0f, r + 0.004f, 0f), () => Wheel(r, 28)); On(Mat.Paint, Playful[4]); foreach (int s in Two) { Pipe(0.0125f, 10, false, Smooth(5, V(s * 0.052f, r - 0.02f, 0f), V(s * 0.052f, 2f * r - 0.02f, 0f), V(s * 0.044f, 2f * r + 0.045f, 0f), V(0f, 2f * r + 0.07f, 0f))); Block(s * 0.052f - 0.012f, r - 0.03f, -0.018f, s * 0.052f + 0.012f, r + 0.018f, 0.018f, 0.004f); } Turned(0f, 2f * r + 0.05f, 0f, 16, V(0.018f, 0f), V(0.018f, 0.12f), V(0.021f, 0.121f), V(0.021f, 0.145f), V(0.0145f, 0.146f)); On(Mat.Steel, Chrome); Bar(V(0f, 2f * r + 0.17f, 0f), V(0f, 2f * r + 0.33f, 0f), 0.0127f, 14);
        On(Mat.Rubber, Coal); Loft(Rounded(0.15f, 0.06f, 0.028f, 4), 16, t => { float e = 2f * t - 1f; return (V(0f, 2f * r + 0.355f + 0.026f * e * e, 0.15f * e), X * (0.62f + 0.38f * MathF.Pow(MathF.Abs(e), 1.6f)) * (MathF.Abs(e) > 0.93f ? 0.72f : 1f), Y * (MathF.Abs(e) > 0.93f ? 0.65f : 1f)); });
        On(Mat.Steel, Chrome); foreach (int s in Two) { var hub = V(s * 0.07f, r + 0.004f, 0f); var end = hub + V(s * 0.012f, -s * 0.125f, s * 0.03f); Strip(hub, end, 0.02f, 0.012f, 0.003f); On(Mat.Paint, Playful[0]); Block(end.X + (s > 0 ? 0.008f : -0.098f), end.Y - 0.012f, end.Z - 0.045f, end.X + (s > 0 ? 0.098f : -0.008f), end.Y + 0.012f, end.Z + 0.045f, 0.005f); On(Mat.Steel, Chrome); }
    });

    /// <summary>A stick for hockey on a gym's floor, or on ice: it stands on the end of its shaft, blade up, 1.5 long. Lead: which way the blade points (1 right, -1 left).</summary>
    void Stick(Vector4 shaft, Vector4 blade, int lead, bool wood)
    {
        On(wood ? Mat.Wood : Mat.Paint, shaft); Cut(Rounded(0.03f, 0.021f, 0.005f, 2), P(0f, 0f, 0f), D(X), D(Z), D(Y), 0f, 1.32f, 0.002f, true, true);
        // The blade grows out of the shaft and turns away from it
        On(wood ? Mat.Wood : Mat.Paint, blade); int l = lead; Loft(Rounded(1f, 1f, 0.3f, 3), 12, t => { float a = MathF.Min(1f, t * 2.2f) * 1.22f, s = MathF.Max(0f, t - 0.18f); var o = V(l * (0.02f * t + 0.285f * MathF.Pow(s / 0.82f, 1.15f)), 1.31f + 0.075f * MathF.Sin(MathF.Min(1f, t * 1.8f) * 1.57f) + 0.045f * t, 0.018f * t * t); float high = 0.03f + 0.042f * MathF.Min(1f, t * 2.4f), thin = 0.02f - 0.013f * MathF.Min(1f, t * 2f); if (t > 0.97f) { high *= 0.7f; } return (o, V(MathF.Cos(a) * l * -1f, MathF.Sin(a), 0f) * high * -1f, Z * thin); });
        Fine(() => { On(Mat.Cloth, Snowy); foreach (var (a, b) in new[] { (0.005f, 0.05f), (0.06f, 0.24f) }) Cut(Rounded(0.0318f, 0.0228f, 0.006f, 2), P(0f, 0f, 0f), D(X), D(Z), D(Y), a, b, 0.0006f, true, true); });
    }

    /// <summary>A tub full of sticks.</summary>
    void StickTub(int seed)
    {
        On(Mat.Paint, Rgb(40, 74, 132, 1.1f)); Turned(0f, 0f, 0f, 30, V(0f, 0.012f), V(0.2f, 0.012f), V(0.2f, 0.012f), V(0.21f, 0f), V(0.225f, 0.004f), V(0.262f, 0.5f), V(0.27f, 0.505f), V(0.276f, 0.52f), V(0.27f, 0.532f), V(0.258f, 0.53f), V(0.252f, 0.5f), V(0.216f, 0.03f), V(0f, 0.03f)); Fine(() => { On(Mat.Paint, Rgb(32, 60, 110, 1.1f)); foreach (float y in new[] { 0.16f, 0.36f }) Pipe(0.006f, 6, true, Enumerable.Range(0, 32).Select(k => { float a = k * MathF.Tau / 32f, r = 0.224f + 0.075f * y; return V(r * MathF.Cos(a), y, r * MathF.Sin(a)); }).ToArray()); Wrap("shelf 5", 0f, 0f, 0.2f, 0.29f, 0.2408f, 0.2475f, -58f, 58f, 14); });
        for (int k = 0; k < 9; k++) { float a = k * 0.72f + seed, r = 0.05f + 0.105f * ((k * 7 % 9) / 9f), lean = 5f + 4f * Model.Random(seed, k); int n = k; bool wood = k % 3 == 0; In(Turn(40f * R(seed, k + 3)) * Tip(-lean * MathF.Sin(a)) * Roll(lean * MathF.Cos(a)) * Move(r * MathF.Cos(a), 0.034f, r * MathF.Sin(a)), () => Stick(wood ? Beech : Playful[(n + seed) % 6], wood ? Beech : n % 2 == 0 ? Snowy : Coal, n % 2 * 2 - 1, wood)); }
    }

    /// <summary>A post for the volleyball net in a foot on wheels, a winch at its side.</summary>
    void VolleyPost(bool winch)
    {
        On(Mat.Paint, Coal); Plate(0f, 0f, 0.62f, 0.62f, 0.08f, 0.03f, 0.075f, 0.006f); foreach (int s in Two) foreach (int e in Two) { On(Mat.Rubber, Coal); Turned(V(s * 0.27f - 0.02f, 0.045f, e * 0.27f), X, 16, V(0f, 0f), V(0.045f, 0f), V(0.045f, 0f), V(0.045f, 0.04f), V(0.045f, 0.04f), V(0f, 0.04f)); }
        On(Mat.Paint, Rgb(226, 178, 30, 1.2f)); Turned(0f, 0.075f, 0f, 20, V(0.085f, 0f), V(0.083f, 0.012f), V(0.05f, 0.02f), V(0.048f, 0.16f), V(0.051f, 0.165f), V(0.051f, 0.18f), V(0.0395f, 0.182f)); Turned(0f, 0.2f, 0f, 20, V(0.0385f, 0f), V(0.0385f, 2.35f), V(0.034f, 2.362f), V(0f, 2.365f));
        On(Mat.Paint, MatBlue); if (!Rough || true) Turned(0f, 0.27f, 0f, 24, Soft(0.012f, V(0.04f, 0f), V(0.092f, 0f), V(0.092f, 1.5f), V(0.04f, 1.5f))); Fine(() => { On(Mat.Cloth, Coal); foreach (float y in new[] { 0.45f, 1f, 1.55f }) Band(Y, 0.03f, 0.002f, true, Enumerable.Range(0, 24).Select(k => { float a = k * MathF.Tau / 24f; return V(0.093f * MathF.Cos(a), y, 0.093f * MathF.Sin(a)); }).ToArray()); Wrap("s mat", 0f, 0f, 1.2f, 1.262f, 0.0928f, 0.0928f, -48f, 48f, 12); });
        On(Mat.Steel, Plated); Turned(V(-0.012f, 2.5f, -0.055f), X, 18, V(0f, 0f), V(0.03f, 0f), V(0.03f, 0f), V(0.026f, 0.008f), V(0.026f, 0.016f), V(0.03f, 0.024f), V(0.03f, 0.024f), V(0f, 0.024f)); if (!winch) return;
        On(Mat.Paint, Coal); Block(-0.045f, 1.86f, -0.1f, 0.045f, 1.98f, -0.036f, 0.005f); On(Mat.Steel, Plated); Turned(V(-0.036f, 1.92f, -0.075f), X, 18, V(0.012f, 0f), V(0.036f, 0f), V(0.036f, 0.004f), V(0.018f, 0.008f), V(0.018f, 0.064f), V(0.036f, 0.068f), V(0.036f, 0.072f), V(0.012f, 0.072f)); Bar(V(0.036f, 1.92f, -0.075f), V(0.075f, 1.92f, -0.075f), 0.007f, 8); Strip(V(0.075f, 1.92f, -0.075f), V(0.08f, 1.79f, -0.09f), 0.02f, 0.006f, 0.002f); Bar(V(0.08f, 1.8f, -0.09f), V(0.15f, 1.8f, -0.09f), 0.007f, 8); On(Mat.Paint, Playful[0]); Turned(V(0.095f, 1.8f, -0.09f), X, 12, Soft(0.004f, V(0f, 0f), V(0.0145f, 0f), V(0.0145f, 0.055f), V(0f, 0.055f))); On(Mat.Steel, Alu); Fine(() => Pipe(0.0022f, 5, false, V(0f, 1.94f, -0.093f), V(0f, 2.5f, -0.083f), V(0.004f, 2.528f, -0.06f)));
    }

    /// <summary>A net rolled up, tied and hung over two hooks at a wall. 1.6 wide.</summary>
    void NetRoll()
    {
        Vector3 At(float t) => V(-0.8f + 1.6f * t, -0.05f - 0.05f * MathF.Sin(t * MathF.PI) - 0.012f * MathF.Sin(t * 13f), -0.1f); On(Mat.Cloth, Rgb(30, 32, 38)); Loft(Rounded(0.15f, 0.14f, 0.06f, 5), 18, t => { float k = 1f + 0.08f * MathF.Sin(t * 23f) + 0.05f * MathF.Sin(t * 57f) - (t is < 0.03f or > 0.97f ? 0.35f : 0f); return (At(t), Z * k, Y * k); });
        On(Mat.Cloth, Snowy); foreach (float o in new[] { 0.05f, 0.095f, 0.075f }) { float a = o * 40f; Pipe(0.0085f, 6, false, Enumerable.Range(0, 17).Select(k => At(k / 16f) + V(0f, 0.077f * MathF.Sin(a + k * 0.22f), 0.079f * MathF.Cos(a + k * 0.22f))).ToArray()); }
        Fine(() => { On(Mat.Cloth, Snowy); foreach (float t in new[] { 0.14f, 0.5f, 0.84f }) { var c = At(t); Pipe(0.004f, 6, true, Enumerable.Range(0, 16).Select(k => c + V(0f, 0.081f * MathF.Sin(k * MathF.Tau / 16f), 0.085f * MathF.Cos(k * MathF.Tau / 16f))).ToArray()); Pipe(0.0035f, 6, false, Smooth(3, c + V(0f, -0.08f, -0.03f), c + V(0.02f, -0.14f, -0.05f), c + V(0.03f, -0.22f, -0.04f))); } });
        foreach (float x in new[] { -0.55f, 0.55f }) { On(Mat.Steel, Plated); Panel(x, 0.06f, 0.04f, 0.1f, 0.006f, -0.006f, -0.001f, 0.001f); Pipe(0.006f, 8, false, Smooth(4, V(x, 0.06f, -0.006f), V(x, 0.03f, -0.03f), V(x, -0.1f, -0.03f), V(x, -0.16f, -0.08f), V(x, -0.14f, -0.17f), V(x, -0.06f, -0.2f))); }
    }

    /// <summary>A racket: its head upwards in the x-y plane, foot of the handle at the origin.</summary>
    void Racket(Vector4 color)
    {
        On(Mat.Cloth, Coal); Turned(0f, 0f, 0f, Few(10), Soft(0.003f, V(0f, 0f), V(0.0145f, 0f), V(0.0125f, 0.02f), V(0.0115f, 0.17f), V(0.0045f, 0.18f))); On(Mat.Steel, Rgb(60, 64, 70)); Bar(V(0f, 0.175f, 0f), V(0f, 0.415f, 0f), 0.0036f, Few(8)); On(Mat.Paint, color); int n = Few(34); Vector3 At(float a) => V(0.096f * MathF.Cos(a), 0.53f + 0.118f * MathF.Sin(a), 0f); Pipe(0.0045f, Few(7), true, Enumerable.Range(0, n).Select(k => At(k * MathF.Tau / n)).ToArray()); if (Rough) return;
        On(Mat.Cloth, Snowy); for (int k = -9; k <= 9; k++) { float x = k * 0.0096f, h = 0.118f * MathF.Sqrt(MathF.Max(0f, 1f - x * x / (0.096f * 0.096f))); Bar(V(x, 0.53f - h, 0.0004f * (k % 2)), V(x, 0.53f + h, 0f), 0.0004f, 3); } for (int k = -10; k <= 10; k++) { float y = k * 0.0106f, h = 0.096f * MathF.Sqrt(MathF.Max(0f, 1f - y * y / (0.118f * 0.118f))); Bar(V(-h, 0.53f + y, 0f), V(h, 0.53f + y, 0f), 0.0004f, 3); }
    }

    /// <summary>A shuttlecock that stands on its feathers.</summary>
    void Shuttle()
    {
        On(Mat.Cloth, Snowy); int n = Few(14); for (int k = 0; k < n; k++) { float a = k * MathF.Tau / n, b = a + 0.35f; m.BothSides(() => m.Flat(P(0.033f * MathF.Cos(a), 0f, 0.033f * MathF.Sin(a)), P(0.012f * MathF.Cos(a), 0.062f, 0.012f * MathF.Sin(a)), P(0.012f * MathF.Cos(b), 0.062f, 0.012f * MathF.Sin(b)), P(0.033f * MathF.Cos(b + 0.12f), 0.002f, 0.033f * MathF.Sin(b + 0.12f)), D(V(MathF.Cos(a), 0.35f, MathF.Sin(a))))); } On(Mat.Cloth, Maple); Turned(0f, 0.058f, 0f, Few(14), V(0.0125f, 0f), V(0.0128f, 0.012f), V(0.009f, 0.021f), V(0f, 0.0245f)); On(Mat.Cloth, Rgb(40, 140, 70)); Fine(() => Turned(0f, 0.058f, 0f, 14, V(0.0129f, 0f), V(0.013f, 0.004f)));
    }

    /// <summary>One that lies there: on the rim of its feathers and on its cork.</summary>
    void ShuttleLying() => In(Tip(106.1f) * Move(0f, 0.0317f, 0f), Shuttle);

    /// <summary>A cone to run around, of soft plastic: 0.3 high unless told otherwise.</summary>
    void Cone(Vector4 color, float h = 0.3f)
    {
        float b = h * 0.42f; On(Mat.Paint, color); Plate(0f, 0f, 2f * b, 2f * b, b * 0.3f, 0f, h * 0.045f, h * 0.012f); Turned(0f, h * 0.04f, 0f, 26, V(b * 0.86f, 0f), V(b * 0.8f, h * 0.02f), V(b * 0.2f, h * 0.94f), V(b * 0.17f, h * 0.955f), V(b * 0.13f, h * 0.95f), V(b * 0.13f, h * 0.9f)); On(Mat.Paint, White); float R0(float t) => b * (0.8f - 0.6f * t) + h * 0.0025f; Turned(0f, h * 0.06f, 0f, 26, V(R0(0.42f), h * 0.42f * 0.92f), V(R0(0.68f), h * 0.68f * 0.92f));
    }

    /// <summary>Cones pushed into each other.</summary>
    void ConeStack(int count, int seed) { for (int k = 0; k < count; k++) { int n = k; In(Turn(18f * R(seed, k)) * Tip(1.6f * R(seed + 1, k)) * Move(0f, 0.052f * k, 0f), () => Cone(n % 3 == 1 ? Playful[2] : Playful[4])); } }

    /// <summary>Flat discs to mark a field with, on a rod with a handle.</summary>
    void Markers(int count, int seed)
    {
        On(Mat.Paint, Coal); Turned(0f, 0f, 0f, 20, Soft(0.003f, V(0f, 0f), V(0.05f, 0f), V(0.05f, 0.01f), V(0.008f, 0.012f), V(0.008f, 0.012f), V(0.008f, 0.3f), V(0f, 0.302f))); Pipe(0.007f, 8, true, Enumerable.Range(0, 16).Select(k => V(0.032f * MathF.Cos(k * MathF.Tau / 16f), 0.325f + 0.026f * MathF.Sin(k * MathF.Tau / 16f), 0f)).ToArray()); for (int k = 0; k < count; k++) { On(Mat.Paint, Playful[(k / 5 + seed) % 5]); float y = 0.014f + 0.0098f * k; Turned(V(0.0015f * R(seed, k), y, 0.0015f * R(seed + 1, k)), Y, 22, V(0.099f, 0f), V(0.1f, 0.0014f), V(0.045f, 0.045f), V(0.03f, 0.046f), V(0.03f, 0.044f), V(0.044f, 0.0428f), V(0.0975f, 0.0002f)); }
    }

    /// <summary>A bench as every gym has them: a broad board on top, a rail to balance on below, hooks at one end. Its length goes along x.</summary>
    void GymBench(float length = 3.6f)
    {
        float w = length / 2f; const float h = 0.34f; On(Mat.Wood, Lacquer); Plate(0f, 0f, length, 0.25f, 0.012f, h - 0.032f, h, 0.006f, true); Block(-w + 0.1f, 0.075f, -0.0175f, w - 0.1f, 0.165f, 0.0175f, 0.005f);
        foreach (float x in length > 3f ? new[] { -w + 0.32f, 0f, w - 0.32f } : new[] { -w + 0.3f, w - 0.3f }) { On(Mat.Wood, Dim(Lacquer, 0.93f)); Upright([V2(-0.115f, h - 0.032f), V2(-0.105f, 0.2f), V2(-0.165f, 0.045f), V2(-0.165f, 0.022f), V2(0.165f, 0.022f), V2(0.165f, 0.045f), V2(0.105f, 0.2f), V2(0.115f, h - 0.032f)], x); On(Mat.Rubber, Coal); foreach (int s in Two) Block(x - 0.02f, 0f, s * 0.13f - 0.03f, x + 0.02f, 0.023f, s * 0.13f + 0.03f, 0.004f); }
        void Upright(Vector2[] line, float x) => Cut(line, P(x, 0f, 0f), D(-Z), D(Y), D(X), -0.0175f, 0.0175f, 0.003f, true, true);
        Fine(() => { On(Mat.Steel, Plated); foreach (float x in length > 3f ? new[] { -w + 0.32f, 0f, w - 0.32f } : new[] { -w + 0.3f, w - 0.3f }) foreach (int s in Two) Screw(x, h, s * 0.07f, Y, 0.0075f, 10); On(Mat.Paint, Coal); foreach (int s in Two) Strip(V(w - 0.14f, h - 0.038f, s * 0.06f), V(w + 0.05f, h - 0.038f, s * 0.06f), 0.03f, 0.008f, 0.002f); foreach (int s in Two) Strip(V(w + 0.046f, h - 0.036f, s * 0.06f), V(w + 0.05f, h - 0.09f, s * 0.06f), 0.03f, 0.008f, 0.002f); Small("s mat", V(-w + 0.55f, h - 0.0165f, -0.1254f), X, Y, 0.055f); Small("s club", V(w * 0.45f, h - 0.0165f, -0.1254f), X, Y, 0.042f); });
    }

    /// <summary>A rope to climb, from a hook down to a knob of leather a little above the floor. The lowest part is laid from strands.</summary>
    void ClimbingRope(float top, float foot, float sway = 0f)
    {
        const float r = 0.0185f; Vector4 hemp = Rgb(190, 154, 104); Vector3 At(float y) => V(sway * (top - y) / (top - foot), y, 0f); float laid = Rough ? foot : MathF.Min(top, foot + 2.6f); On(Mat.Cloth, hemp); Pipe(r, Few(10), false, At(laid), At(top - 0.1f)); if (!Rough) for (int s = 0; s < 3; s++) { int n = (int)((laid - foot) / 0.0135f); Pipe(0.0106f, 6, false, Enumerable.Range(0, n + 1).Select(k => { float y = foot + (laid - foot) * k / n, a = y * MathF.Tau / 0.115f + s * MathF.Tau / 3f; return At(y) + V(0.0093f * MathF.Cos(a), 0f, 0.0093f * MathF.Sin(a)); }).ToArray()); }
        On(Mat.Paint, Hide); Turned(At(foot) - V(0f, 0.05f, 0f), Y, 18, V(0f, 0f), V(0.034f, 0.004f), V(0.043f, 0.02f), V(0.041f, 0.045f), V(0.03f, 0.065f), V(0.0215f, 0.075f), V(0.0215f, 0.26f), V(0.0185f, 0.262f)); Fine(() => { On(Mat.Paint, Dim(Hide, 0.6f)); foreach (float y in new[] { 0.045f, 0.18f, 0.195f }) Turned(At(foot) + V(0f, y, 0f), Y, 14, V(0.0225f, 0f), V(0.0233f, 0.003f), V(0.0225f, 0.006f)); }); On(Mat.Steel, Plated); Turned(At(top - 0.14f), Y, 14, V(0.0195f, 0f), V(0.023f, 0.004f), V(0.023f, 0.08f), V(0.012f, 0.12f), V(0.012f, 0.14f));
    }

    /// <summary>Two wooden rings on straps that hang down from a height.</summary>
    void Rings(float top, float low)
    {
        foreach (int s in Two) { float x = s * 0.25f; On(Mat.Cloth, Rgb(206, 196, 168)); Band(X, 0.035f, 0.0028f, false, V(x, top, 0f), V(x, low + 0.24f, 0f)); On(Mat.Steel, Plated); Panel(x, low + 0.25f, 0.052f, 0.035f, 0.006f, -0.006f, 0.006f, 0.002f); On(Mat.Paint, Hide); Band(X, 0.028f, 0.004f, true, Smooth(3, V(x, low + 0.24f, -0.007f), V(x, low + 0.17f, -0.02f), V(x, low + 0.135f, 0f), V(x, low + 0.17f, 0.02f), V(x, low + 0.24f, 0.007f))); On(Mat.Wood, Lacquer with { W = 1.4f }); int n = Few(30); In(Turn(20f * s) * Move(x, low + 0.055f, 0f), () => Pipe(0.0142f, Few(12), true, Enumerable.Range(0, n).Select(k => V(0.1f * MathF.Cos(k * MathF.Tau / n), 0.1f * MathF.Sin(k * MathF.Tau / n), 0f)).ToArray())); }
    }
}
