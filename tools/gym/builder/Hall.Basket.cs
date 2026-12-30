using System.Numerics;
using static Model;

/// <summary>The baskets over the goals, and the table the match is kept at.</summary>
sealed partial class Hall
{
    /// <summary>A basket on arms of steel that fold up. The wall is at z = 0, the floor at y = 0, the board 1.3 out. stuck: there is always one up there.</summary>
    void Basket(bool stuck)
    {
        const float low = 2.95f, high = 4.02f;
        foreach (int s in Two)
        {
            Foot(s * 0.52f, 3.3f, 0.1f, 0.13f); Foot(s * 0.52f, 2.49f, 0.1f, 0.12f); On(Mat.Paint, Steel); Strip(V(s * 0.52f, 3.3f, -0.012f), V(s * 0.52f, 3.3f, -1.28f), 0.06f, 0.06f, 0.006f); Strip(V(s * 0.52f, 2.5f, -0.04f), V(s * 0.52f, 3.26f, -1.2f), 0.045f, 0.045f, 0.005f); Strip(V(s * 0.52f, low + 0.03f, -1.3f), V(s * 0.52f, high - 0.03f, -1.3f), 0.05f, 0.05f, 0.005f);
            // Pins the arm turns around, gussets
            Fine(() => { On(Mat.Steel, Plated); foreach (var (y, z) in new[] { (3.3f, -0.07f), (2.52f, -0.075f), (3.3f, -1.24f), (3.235f, -1.16f) }) Turned(V(s * 0.52f - 0.05f, y, z), X, 8, V(0f, 0f), V(0.014f, 0.001f), V(0.014f, 0.01f), V(0.009f, 0.011f), V(0.009f, 0.09f), V(0.014f, 0.091f), V(0.014f, 0.1f), V(0f, 0.101f)); On(Mat.Paint, Steel); foreach (int e in Two) Cut([V(0f, 0f), V(0.17f, 0f), V(0f, 0.17f)], P(s * 0.52f + e * 0.034f, 3.33f, -1.28f), D(Z), D(Y), D(X), -0.003f, 0.003f, 0f, true, true); });
        }
        On(Mat.Paint, Steel); Strip(V(-0.52f, 3.3f, -0.7f), V(0.52f, 3.3f, -0.7f), 0.05f, 0.05f, 0.005f); Strip(V(-0.5f, 3.3f, -0.12f), V(0.5f, 3.3f, -1.2f), 0.03f, 0.03f, 0.003f); Strip(V(0.5f, 3.262f, -0.12f), V(-0.5f, 3.262f, -1.2f), 0.03f, 0.03f, 0.003f); foreach (float y in new[] { low + 0.07f, high - 0.09f }) Strip(V(-0.545f, y, -1.3f), V(0.545f, y, -1.3f), 0.05f, 0.05f, 0.005f);
        Backboard(false);
        if (stuck) In(Turn(40f) * Move(-0.01f, 3.3475f, -0.843f), () => Globe(Ball.Kind.Basket, 0.12f)); Fine(() => { On(Mat.Steel, Plated); Coil(0.014f, 0.0025f, 5, V(-0.3f, 3.86f, -0.05f), V(-0.3f, 3.8f, -0.12f)); Pipe(0.0035f, 5, false, V(-0.3f, 3.8f, -0.12f), V(-0.3f, 3.33f, -0.72f)); On(Mat.Paint, Steel); Panel(-0.3f, 3.86f, 0.08f, 0.08f, 0.006f, -0.01f, -0.001f, 0.002f); Pipe(0.005f, 8, true, Enumerable.Range(0, 14).Select(k => V(-0.3f + 0.018f * MathF.Cos(k * MathF.Tau / 14f), 3.86f + 0.018f * MathF.Sin(k * MathF.Tau / 14f), -0.022f)).ToArray()); });
    }

    /// <summary>The board, its ring and its net, where they are when they hang on the wall. limp: it is folded up under the roof, and its net hangs down through the ring.</summary>
    void Backboard(bool limp)
    {
        const float low = 2.95f, high = 4.02f, half = 0.915f, face = -1.366f, back = -1.33f; float mid = (low + high) / 2f;
        // The board: ply in a steel edge, painted front
        On(Mat.Paint, Chalk); Block(-half, low, face, half, high, back, 0f); On(Mat.Print, Vector4.One); Big("backboard", 0f, mid, face - 0.0008f, 2f * half - 0.01f, 0f, high - low - 0.01f); On(Mat.Paint, Rgb(170, 174, 178, 1.3f)); foreach (int s in Two) Block(s * half - 0.012f, low - 0.01f, face - 0.007f, s * half + 0.012f, high + 0.012f, back + 0.012f, 0.003f); Block(-half + 0.012f, high - 0.01f, face - 0.007f, half - 0.012f, high + 0.012f, back + 0.012f, 0.003f);
        On(Mat.Paint, Rgb(36, 60, 128, 1.1f)); Cut(Rounded(0.1f, 0.075f, 0.03f, 5), P(0f, low + 0.005f, face + 0.018f), D(Z), D(Y), D(X), -half - 0.03f, half + 0.03f, 0.02f, true, true); foreach (int s in Two) Cut(Rounded(0.1f, 0.06f, 0.026f, 5), P(s * (half + 0.004f), low + 0.17f, face + 0.018f), D(Z), D(X), D(Y), -0.16f, 0.18f, 0.02f, true, true);
        Fine(() => { On(Mat.Steel, Plated); foreach (float x in new[] { -0.7f, -0.45f, 0.45f, 0.7f }) foreach (float y in new[] { low + 0.09f, high - 0.08f }) Screw(x, y, face - 0.0008f, -Z, 0.009f, 10); for (int k = 0; k < 7; k++) Screw(-half + 0.12f + k * (2f * half - 0.24f) / 6f, low + 0.012f, face - 0.033f, -Z, 0.007f, 8); });
        // The rim gives way when somebody hangs on it: a hinge, two springs in a housing
        var orange = Rgb(222, 82, 28, 1.3f); float ry = low + 0.13f, rz = face - 0.38f; On(Mat.Paint, orange); Panel(0f, ry - 0.005f, 0.24f, 0.17f, 0.008f, face - 0.013f, face, 0.002f); Block(-0.085f, ry - 0.075f, face - 0.09f, 0.085f, ry - 0.012f, face - 0.012f, 0.006f); foreach (int s in Two) { Strip(V(s * 0.075f, ry - 0.01f, face - 0.02f), V(s * 0.088f, ry - 0.004f, face - 0.166f), 0.012f, 0.045f, 0.002f); }
        int n = Few(44); Vector3 Ring(float a, float r, float y) => V(r * MathF.Sin(a), y, rz + r * MathF.Cos(a)); On(Mat.Paint, orange); Pipe(0.0092f, Few(10), true, Enumerable.Range(0, n).Select(k => Ring(k * MathF.Tau / n, 0.235f, ry)).ToArray()); Pipe(0.0055f, Few(7), false, Enumerable.Range(0, Few(20) + 1).Select(k => Ring(-1.05f + 2.1f * k / Few(20), 0.24f, ry - 0.02f)).ToArray());
        Fine(() => { On(Mat.Steel, Plated); foreach (int s in Two) foreach (int e in Two) Turned(V(s * 0.095f, ry - 0.005f + e * 0.065f, face - 0.013f), -Z, 6, V(0.012f, 0f), V(0.012f, 0f), V(0.012f, 0.009f), V(0f, 0.0095f)); Front("rim", 0f, ry - 0.044f, face - 0.0905f, 0.15f); foreach (int s in Two) Coil(0.011f, 0.002f, 6, V(s * 0.045f, ry - 0.1f, face - 0.05f), V(s * 0.045f, ry - 0.08f, face - 0.05f)); On(Mat.Paint, orange); for (int k = 0; k < 12; k++) { float a = (k + 0.5f) * MathF.Tau / 12f; Pipe(0.0026f, 5, false, Smooth(3, Ring(a - 0.05f, 0.232f, ry - 0.006f), Ring(a - 0.045f, 0.228f, ry - 0.024f), Ring(a + 0.045f, 0.228f, ry - 0.024f), Ring(a + 0.05f, 0.232f, ry - 0.006f))); } });
        // The net: twelve cords that go zigzag, a knot wherever two meet. It hangs a little askew
        Vector3 Knot(float at, int level) { float a = (at + 0.5f) * MathF.Tau / 12f; if (limp) { float t = level / 5f; var p = Ring(a, 0.229f, ry - 0.022f); var end = V(p.X * 0.42f, ry - 0.09f + 0.03f * MathF.Cos(a * 5f), rz - 0.44f - 0.05f * MathF.Sin(a * 3f)); return Vector3.Lerp(p, end, t) + V(0f, -0.07f * MathF.Sin(t * MathF.PI), 0f); } float r = level switch { 0 => 0.229f, 1 => 0.205f, 2 => 0.172f, 3 => 0.146f, 4 => 0.136f, _ => 0.142f }; return Ring(a, r, ry - 0.022f - level * 0.082f) + V(0.0035f * level, 0f, 0.002f * level); }
        On(Mat.Cloth, Rgb(236, 234, 226)); int levels = Rough ? 3 : 5, cords = 12; for (int i = 0; i < cords; i++) for (int l = 0; l < levels; l++) { float o = l % 2 * 0.5f; Vector3 a = Knot(i + o, l); foreach (int s in Two) { var b = Knot(i + o + s * 0.5f, l + 1); if (Rough) Bar(a, b, 0.004f, 3, false); else Pipe(0.003f, 6, false, a, (a + b) / 2f + V(0f, -0.004f, 0f), b); } if (l > 0 || true) { int ll = l; Fine(() => m.Ball(P(Knot(i + o, ll)), l == 0 ? 0.0045f : 0.0062f, 7, 5)); } }
    }

    /// <summary>A board with numbers to flip, on a stand: what is shown when the electricity isn't.</summary>
    void FlipScore() => In(Move(0f, -0.016f, 0f), () =>
    {
        On(Mat.Steel, Alu); foreach (int s in Two) { Bar(V(s * 0.38f, 0.03f, 0f), V(s * 0.38f, 1.23f, 0.004f), 0.014f, 12); Block(s * 0.38f - 0.02f, 1.2f, -0.012f, s * 0.38f + 0.02f, 1.27f, 0.028f, 0.004f); Bar(V(s * 0.38f, 0.035f, -0.24f), V(s * 0.38f, 0.035f, 0.24f), 0.0125f, 10); Bar(V(s * 0.38f, 0.3f, 0f), V(s * 0.38f, 0.045f, 0.2f), 0.007f, 8); On(Mat.Rubber, Coal); foreach (int e in Two) Turned(V(s * 0.38f, 0.035f, e * 0.225f), Z * e, 12, Soft(0.003f, V(0f, 0f), V(0.019f, 0f), V(0.019f, 0.03f), V(0f, 0.032f))); On(Mat.Steel, Alu); } Bar(V(-0.38f, 0.32f, 0f), V(0.38f, 0.32f, 0f), 0.01f, 10);
        In(Tip(8f) * Move(0f, 1.2f, 0f), () => { On(Mat.Paint, Rgb(24, 26, 32)); Panel(0f, 0.28f, 1f, 0.58f, 0.012f, -0.014f, 0.014f, 0.004f); Big("flip", 0f, 0.27f, -0.0148f, 0.94f); Fine(() => { On(Mat.Steel, Chrome); for (int k = 0; k < 4; k++) foreach (int s in Two) { float x = -0.35f + k * 0.233f + s * 0.04f; Pipe(0.0028f, 6, true, Enumerable.Range(0, 12).Select(q => V(x, 0.52f + 0.02f * MathF.Sin(q * MathF.Tau / 12f), -0.014f + 0.014f * MathF.Cos(q * MathF.Tau / 12f))).ToArray()); } }); });
        Fine(() => { On(Mat.Cloth, Coal); Pipe(0.0018f, 5, false, Smooth(3, V(0.42f, 1.4f, -0.02f), V(0.43f, 1.2f, -0.04f), V(0.42f, 1.005f, -0.016f))); In(Move(0.42f, 0.98f, -0.02f), Whistle); });
    });

    /// <summary>A whistle, its ring upwards.</summary>
    void Whistle() { On(Mat.Steel, Chrome); Turned(V(-0.009f, 0f, 0f), X, Few(18), V(0f, 0f), V(0.0125f, 0f), V(0.0125f, 0.018f), V(0f, 0.018f)); Block(-0.009f, 0.002f, -0.042f, 0.009f, 0.0125f, -0.002f, 0.002f); On(Mat.Paint, Rgb(12, 12, 14)); Block(-0.0055f, 0.0122f, -0.016f, 0.0055f, 0.013f, -0.0105f); On(Mat.Steel, Chrome); Pipe(0.0012f, 5, true, Enumerable.Range(0, 10).Select(k => V(0f, 0.019f + 0.007f * MathF.Sin(k * MathF.Tau / 10f), 0.004f + 0.007f * MathF.Cos(k * MathF.Tau / 10f))).ToArray()); }
}
