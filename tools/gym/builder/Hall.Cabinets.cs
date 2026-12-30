using System.Numerics;
using static Model;

/// <summary>Machines that take coins, cabinets that take dust, lockers that take everything.</summary>
sealed partial class Hall
{
    /// <summary>A bag of chips standing up, puffed by its own air. w wide.</summary>
    void Chips(string print, float w = 0.12f)
    {
        float h = w * 1.36f; Vector3 At(float u, float v, int side) { float x = 2f * u - 1f, y = 2f * v - 1f, puff = MathF.Pow(MathF.Max(0f, 1f - x * x), 0.6f) * MathF.Pow(MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(y) / 0.9f, 3f)), 0.8f); return V(x * w / 2f * (1f - 0.05f * puff), h * v, side * (0.0005f + 0.024f * puff)); }
        Bent(print, Few(12), Few(12), (u, v) => At(u, v, -1)); On(Mat.Steel, print.EndsWith('a') ? Rgb(196, 40, 36, 1.2f) : print.EndsWith('b') ? Rgb(40, 110, 62, 1.2f) : Rgb(236, 170, 40, 1.2f)); m.Sheet(Few(8), Few(8), (u, v) => P(At(1f - u, v, 1)), new Vector2(1f, 1f));
    }

    /// <summary>A bar of chocolate, lying on its long edge.</summary>
    void Sweet(string print) { On(Mat.Paint, Rgb(120, 60, 30, 1.3f)); Panel(0f, 0.017f, 0.112f, 0.034f, 0.008f, -0.008f, 0.008f, 0.005f); Front(print, 0f, 0.017f, -0.0084f, 0.108f); }

    /// <summary>A tall machine for cans, lit from inside, humming. 0.94 wide, 0.8 deep, 1.83 high.</summary>
    void ColaMachine()
    {
        const float w = 0.47f, d = 0.8f, h = 1.83f; On(Mat.Paint, Rgb(178, 28, 30, 1.4f)); Panel(0f, h / 2f + 0.03f, 2f * w, h - 0.06f, 0.02f, -d, -0.03f, 0.012f); On(Mat.Paint, Coal); Block(-w + 0.03f, 0.02f, -d + 0.05f, w - 0.03f, 0.07f, -0.05f); foreach (int s in Two) foreach (float z in new[] { -d + 0.09f, -0.12f }) Turned(s * (w - 0.08f), 0f, z, 12, V(0.024f, 0f), V(0.024f, 0.01f), V(0.012f, 0.014f), V(0.012f, 0.03f));
        On(Mat.Paint, Coal); Panel(-0.09f, 1.045f, 0.7f, 1.29f, 0.012f, -d - 0.01f, -d + 0.002f, 0.004f); Big("cola", -0.09f, 1.045f, -d - 0.0108f, 0.665f, 0.95f, 1.255f);
        // Right of the picture: what one has to press
        On(Mat.Paint, Coal); Panel(0.357f, 1.2f, 0.15f, 0.72f, 0.01f, -d - 0.012f, -d + 0.002f, 0.004f); string[] print = ["can", "can b", "can c", "can", "can b"]; for (int k = 0; k < 5; k++) { float y = 1.5f - 0.072f * k; On(Mat.Paint, k == 3 ? Rgb(70, 74, 80) : Snowy); Panel(0.357f, y, 0.115f, 0.058f, 0.008f, -d - 0.02f, -d - 0.01f, 0.003f); int n = k; Fine(() => { Front(print[n], 0.35f, y, -d - 0.0204f, 0.085f, n == 3 ? 0f : 0.5f, 0.04f); Led(0.406f, y, -d - 0.02f, -Z, 0.0028f, n == 3 ? Rgb(255, 60, 40) : Rgb(90, 255, 120)); }); }
        On(Mat.Steel, Alu); Panel(0.357f, 1.045f, 0.1f, 0.105f, 0.006f, -d - 0.018f, -d - 0.008f, 0.003f); Fine(() => { Front("vend slot", 0.357f, 1.045f, -d - 0.0184f, 0.078f); On(Mat.Paint, Rgb(12, 12, 14)); Block(0.332f, 0.91f, -d - 0.0125f, 0.382f, 0.955f, -d - 0.0118f); On(Mat.Steel, Plated); Panel(0.357f, 0.932f, 0.07f, 0.065f, 0.008f, -d - 0.016f, -d - 0.0115f, 0.002f); On(Mat.Paint, Rgb(12, 12, 14)); Panel(0.357f, 0.932f, 0.046f, 0.04f, 0.006f, -d - 0.0165f, -d - 0.0158f, 0f); });
        // The flap at the bottom, a can that nobody took
        On(Mat.Paint, Rgb(14, 14, 16)); Panel(-0.09f, 0.255f, 0.5f, 0.17f, 0.012f, -d - 0.012f, -d + 0.001f, 0.004f); On(Mat.Steel, Alu); In(Tip(-9f) * Move(-0.09f, 0.33f, -d - 0.012f), () => Panel(0f, -0.075f, 0.46f, 0.145f, 0.008f, -0.006f, 0f, 0.002f)); Fine(() => { On(Mat.Paint, Coal); Slits(-w + 0.06f, 0.09f, w - 0.06f, 0.15f, -d - 0.0004f, 7, true); Small("s code", V(0.357f, 0.6f, -d - 0.0006f), X, Y, 0.09f); In(Roll(-4f) * Move(0.3f, 0.42f, -d - 0.0008f), () => Small("s hurry", V(0f, 0f, 0f), X, Y, 0.11f)); In(Turn(-90f) * Move(-w, 1.25f, -0.4f), () => { Small("flag", V(0f, 0f, -0.0006f), X, Y, 0.13f); }); });
        Light(Lamp.Panel(zone, P(-0.09f, 1.045f, -d - 0.02f), D(-X) * 0.33f, D(Y) * 0.62f, L(Rgb(255, 130, 120), 1.5f)));
    }

    /// <summary>A machine for what one shouldn't eat before sport: five shelves of bags and bars in wire spirals behind glass.</summary>
    void SnackMachine(int seed)
    {
        const float w = 0.47f, d = 0.82f, h = 1.83f, x0 = -0.42f, x1 = 0.24f, y0 = 0.46f, y1 = 1.6f, front = -d, back = -0.25f; Vector4 body = Rgb(34, 46, 84, 1.3f); On(Mat.Paint, body);
        // A body with a hole in front
        Board(-w, 0.06f, w, h, front, V4(x0, y0, x1, y1)); Hollow(x0, y0, x1, y1, front, back); foreach (int s in Two) m.Flat(P(s * w, 0.06f, front), P(s * w, h, front), P(s * w, h, -0.03f), P(s * w, 0.06f, -0.03f), D(X) * s); m.Flat(P(-w, h, front), P(-w, h, -0.03f), P(w, h, -0.03f), P(w, h, front), D(Y)); On(Mat.Paint, Coal); Block(-w + 0.03f, 0.02f, front + 0.05f, w - 0.03f, 0.07f, -0.05f);
        foreach (int s in Two) foreach (float z in new[] { front + 0.09f, -0.12f }) Turned(s * (w - 0.08f), 0f, z, 12, V(0.024f, 0f), V(0.024f, 0.01f), V(0.012f, 0.014f), V(0.012f, 0.03f));
        m.Shining(Rgb(255, 250, 236), 2.6f); Bar(V(x0 + 0.03f, y1 - 0.02f, front + 0.05f), V(x1 - 0.03f, y1 - 0.02f, front + 0.05f), 0.011f, 8); Light(Lamp.Tube(zone, P(x0 + 0.03f, y1 - 0.035f, front + 0.05f), P(x1 - 0.03f, y1 - 0.035f, front + 0.05f), 0.012f, L(Rgb(255, 250, 236), 13f))); On(Mat.Paint, White); m.Flat(P(x0, y0, back - 0.001f), P(x0, y1, back - 0.001f), P(x1, y1, back - 0.001f), P(x1, y0, back - 0.001f), D(-Z));
        for (int row = 0; row < 5; row++)
        {
            float y = y1 - 0.205f - row * 0.212f; bool bars = row >= 3; int count = bars ? 5 : 4; On(Mat.Steel, Rgb(210, 212, 214)); Block(x0, y - 0.006f, front + 0.075f, x1, y, back, 0.001f); Block(x0, y - 0.028f, front + 0.07f, x1, y + 0.004f, front + 0.076f, 0.001f);
            for (int k = 0; k < count; k++)
            {
                float x = x0 + (k + 0.5f) * (x1 - x0) / count; int n = k, j = row; string name = bars ? $"bar {"abc"[(k + row) % 3]}" : $"chips {"abc"[(k + row * 2) % 3]}"; int rest = (k * 5 + row * 3 + seed) % 7 == 0 ? 0 : Rough ? 1 : (k + row) % 3 == 0 ? 2 : 3; for (int q = 0; q < rest; q++) { float z = front + 0.115f + q * 0.075f; In(Turn(6f * R(seed + q, k * 7 + j)) * Tip(3f * R(seed + q, k + j)) * Move(x, y + 0.004f, z), () => { if (bars) In(Roll(90f) * Move(0f, 0.056f, 0f), () => Sweet(name)); else Chips(name, 0.118f); }); }
                Fine(() => { On(Mat.Steel, Plated); Coil(bars ? 0.042f : 0.055f, 0.0016f, 6, V(x, y + (bars ? 0.046f : 0.06f), front + 0.09f), V(x, y + (bars ? 0.046f : 0.06f), front + 0.3f), V(x, y + (bars ? 0.046f : 0.06f), back - 0.01f)); Front($"price {"abc"[(n + j) % 3]}", x, y - 0.012f, front + 0.0697f, 0.038f); });
            }
        }
        // One that got stuck on its way down
        Fine(() => In(Roll(38f) * Tip(12f) * Move(x0 + 0.28f, y0 + 0.05f, front + 0.045f), () => Chips("chips b", 0.118f)));
        On(Mat.Clear, new Vector4((x1 - x0) / 2f, (y1 - y0) / 2f, seed, 1.1f)); m.LetsLightBy = true; m.Flat(P(x0, y0, front + 0.006f), P(x0, y1, front + 0.006f), P(x1, y1, front + 0.006f), P(x1, y0, front + 0.006f), D(-Z)); m.LetsLightBy = false; On(Mat.Paint, Coal); foreach (float x in new[] { x0, x1 }) Block(x - 0.012f, y0 - 0.012f, front - 0.008f, x + 0.012f, y1 + 0.012f, front + 0.002f, 0.003f); foreach (float y in new[] { y0, y1 }) Block(x0 + 0.012f, y - 0.012f, front - 0.008f, x1 - 0.012f, y + 0.012f, front + 0.002f, 0.003f);
        Big("snacks top", 0f, 1.717f, front - 0.0012f, 0.8f, 0.9f); On(Mat.Paint, Coal); Panel(0.355f, 1.19f, 0.17f, 0.62f, 0.01f, front - 0.012f, front + 0.002f, 0.004f); Front("lcd a", 0.355f, 1.44f, front - 0.0124f, 0.12f, 1f); On(Mat.Paint, Rgb(12, 12, 14)); Front("keys pad", 0.355f, 1.29f, front - 0.0124f, 0.13f, 0f); On(Mat.Steel, Alu); Panel(0.355f, 1.1f, 0.12f, 0.12f, 0.006f, front - 0.018f, front - 0.01f, 0.003f); Fine(() => { Front("vend", 0.355f, 1.1f, front - 0.0184f, 0.1f); On(Mat.Paint, Rgb(12, 12, 14)); Panel(0.355f, 0.96f, 0.055f, 0.05f, 0.006f, front - 0.0125f, front - 0.0118f, 0f); Led(0.41f, 1.0f, front - 0.012f, -Z, 0.0028f, Rgb(90, 255, 120)); });
        On(Mat.Paint, Rgb(14, 14, 16)); Panel(-0.09f, 0.27f, 0.62f, 0.2f, 0.012f, front - 0.012f, front + 0.001f, 0.004f); On(Mat.Paint, Rgb(52, 56, 62, 1.4f)); In(Tip(-7f) * Move(-0.09f, 0.36f, front - 0.012f), () => { Panel(0f, -0.088f, 0.58f, 0.17f, 0.008f, -0.006f, 0f, 0.002f); Fine(() => Small("push", V(0f, -0.088f, -0.0064f), X, Y, 0.1f)); }); Fine(() => { In(Roll(3f) * Move(0.35f, 0.72f, front - 0.0008f), () => Small("out of order", V(0f, 0f, 0f), X, Y, 0.16f)); });
    }

    // ---- prizes ----

    /// <summary>A cup of a kind: 0 with two handles, 1 slim with a figure on top, 2 a plate on a stand, 3 a ball on a foot, 4 a star. About 0.3 high.</summary>
    void Prize(int kind, Vector4 metal, string plate)
    {
        On(Mat.Wood, Dark_); Plate(0f, 0f, 0.1f, 0.1f, 0.006f, 0f, 0.035f, 0.004f); Plate(0f, 0f, 0.078f, 0.078f, 0.005f, 0.035f, 0.052f, 0.004f); Fine(() => Small(plate, V(0f, 0.018f, -0.0504f), X, Y, 0.062f)); On(Mat.Steel, metal); switch (kind)
        {
            case 0: Turned(0f, 0.052f, 0f, 28, V(0.028f, 0f), V(0.026f, 0.006f), V(0.009f, 0.02f), V(0.0085f, 0.06f), V(0.015f, 0.066f), V(0.0085f, 0.072f), V(0.02f, 0.085f), V(0.05f, 0.12f), V(0.06f, 0.18f), V(0.064f, 0.225f), V(0.067f, 0.228f), V(0.064f, 0.231f), V(0.057f, 0.18f), V(0.045f, 0.13f), V(0f, 0.105f)); foreach (int s in Two) Pipe(0.0045f, Few(8), false, Smooth(4, V(s * 0.052f, 0.18f, 0f), V(s * 0.075f, 0.185f, 0f), V(s * 0.098f, 0.225f, 0f), V(s * 0.092f, 0.262f, 0f), V(s * 0.062f, 0.266f, 0f))); break;
            case 1: Turned(0f, 0.052f, 0f, 24, V(0.03f, 0f), V(0.026f, 0.008f), V(0.012f, 0.014f), V(0.012f, 0.17f), V(0.02f, 0.178f), V(0.024f, 0.186f), V(0.012f, 0.192f), V(0f, 0.194f)); On(Mat.Paint, Royal); Turned(0f, 0.075f, 0f, 20, V(0.0165f, 0f), V(0.0165f, 0.13f)); On(Mat.Steel, metal); Figure(0.245f); break;
            case 2: On(Mat.Wood, Dark_); foreach (int s in Two) { Strip(V(s * 0.03f, 0.05f, -0.002f), V(s * 0.03f, 0.13f, 0.0247f), 0.008f, 0.008f, 0.001f); Block(s * 0.03f - 0.004f, 0.052f, -0.03f, s * 0.03f + 0.004f, 0.056f, 0f, 0.0005f); Block(s * 0.03f - 0.004f, 0.052f, -0.034f, s * 0.03f + 0.004f, 0.064f, -0.03f, 0.0005f); } On(Mat.Steel, metal); In(Tip(18.45f) * Move(0f, 0.1553f, 0.0226f), () => { Turned(V(0f, 0f, 0.006f), -Z, 36, V(0f, 0f), V(0.1f, 0f), V(0.104f, 0.004f), V(0.101f, 0.008f), V(0.075f, 0.003f), V(0.072f, 0.0055f), V(0f, 0.006f)); Fine(() => Coin("medal", V(0f, 0f, -0.0008f), X, Y, 0.05f)); }); break;
            case 3: Turned(0f, 0.052f, 0f, 22, V(0.028f, 0f), V(0.024f, 0.008f), V(0.009f, 0.02f), V(0.008f, 0.055f), V(0.02f, 0.068f), V(0.034f, 0.076f)); In(Move(0f, 0.182f, 0f), () => { m.Ball(P(0f, 0f, 0f), 0.062f, Few(28), Few(18)); Fine(() => { On(Mat.Steel, Dim(metal, 0.55f)); foreach (float turn in new[] { 0f, 90f }) In(Turn(turn), () => Pipe(0.0016f, 5, true, Enumerable.Range(0, 32).Select(k => V(0.062f * MathF.Cos(k * MathF.Tau / 32f), 0.062f * MathF.Sin(k * MathF.Tau / 32f), 0f)).ToArray())); }); }); break;
            default: Turned(0f, 0.052f, 0f, 22, V(0.03f, 0f), V(0.026f, 0.008f), V(0.008f, 0.016f), V(0.008f, 0.095f)); Upright(Enumerable.Range(0, 10).Select(k => { float a = k * MathF.Tau / 10f + MathF.PI / 2f, r = k % 2 == 0 ? 0.095f : 0.042f; return V(r * MathF.Cos(a), 0.185f + r * MathF.Sin(a)); }).ToArray(), -0.0085f, 0.0085f, 0.004f); break;
        }
    }

    /// <summary>A little man of metal who has just thrown a ball, his feet at height y.</summary>
    void Figure(float y)
    {
        In(Move(0f, y, 0f), () => { void Limb(Vector3 a, Vector3 b, float r) => m.Tube([P(a), P((a + b) / 2f), P(b)], r, Few(9), false, true, k => k == 1 ? 1.1f : 0.85f); Limb(V(-0.018f, 0f, 0.006f), V(-0.012f, 0.045f, 0f), 0.0062f); Limb(V(-0.012f, 0.045f, 0f), V(-0.004f, 0.078f, 0f), 0.0075f); Limb(V(0.028f, 0.004f, -0.004f), V(0.018f, 0.044f, -0.012f), 0.0062f); Limb(V(0.018f, 0.044f, -0.012f), V(0.004f, 0.078f, 0f), 0.0075f); m.Tube([P(0f, 0.074f, 0f), P(0.001f, 0.095f, 0f), P(-0.001f, 0.125f, 0f), P(-0.001f, 0.134f, 0f)], 0.012f, Few(12), false, true, k => k is 0 ? 0.9f : k is 1 ? 0.85f : k is 2 ? 1.15f : 0.6f); m.Ball(P(-0.002f, 0.152f, 0f), 0.0115f, Few(14), Few(10)); Limb(V(-0.013f, 0.126f, 0f), V(-0.034f, 0.142f, 0f), 0.0048f); Limb(V(-0.034f, 0.142f, 0f), V(-0.03f, 0.17f, 0.004f), 0.0042f); Limb(V(0.012f, 0.126f, 0f), V(0.034f, 0.112f, -0.008f), 0.0048f); Limb(V(0.034f, 0.112f, -0.008f), V(0.054f, 0.124f, -0.012f), 0.0042f); m.Ball(P(-0.03f, 0.189f, 0.004f), 0.0155f, Few(16), Few(12)); });
    }

    static readonly Vector4 Golden = Rgb(226, 170, 62, 1.5f), Silvery = Rgb(200, 204, 208, 1.5f), Bronze = Rgb(176, 108, 58, 1.4f);

    /// <summary>A cabinet on the wall for what was won: glass in front, three shelves of glass, two lights. 2.4 wide, 1.75 high, stands on the floor.</summary>
    void TrophyCase(int seed)
    {
        const float w = 1.2f, d = 0.42f, y0 = 0.62f, y1 = 2.06f; On(Mat.Wood, Dark_ with { W = 1.3f }); Block(-w, 0.06f, -d, w, y0, -0.002f, 0.006f); Block(-w, y1, -d, w, y1 + 0.14f, -0.002f, 0.01f); foreach (int s in Two) Block(MathF.Min(s * w, s * (w - 0.05f)), y0, -d, MathF.Max(s * w, s * (w - 0.05f)), y1, -0.002f, 0.005f); On(Mat.Paint, Coal); Block(-w + 0.04f, 0f, -d + 0.04f, w - 0.04f, 0.06f, -0.01f); Fine(() => { On(Mat.Wood, Dark_ with { W = 1.3f }); for (int k = 0; k < 4; k++) { float x = -w + 0.31f + k * 0.593f; foreach (int s in Two) { Block(x + s * 0.25f - 0.012f, 0.13f, -d - 0.006f, x + s * 0.25f + 0.012f, y0 - 0.06f, -d + 0.001f, 0.003f); Block(x - 0.238f, (s > 0 ? y0 - 0.06f : 0.13f) - 0.012f, -d - 0.006f, x + 0.238f, (s > 0 ? y0 - 0.06f : 0.13f) + 0.012f, -d + 0.001f, 0.003f); } On(Mat.Steel, Brass); Turned(V(x + (k % 2 == 0 ? 0.2f : -0.2f), 0.36f, -d - 0.001f), -Z, 14, V(0.007f, 0f), V(0.006f, 0.012f), V(0.013f, 0.02f), V(0.011f, 0.028f), V(0f, 0.03f)); On(Mat.Wood, Dark_ with { W = 1.3f }); } });
        On(Mat.Cloth, Rgb(34, 50, 104)); m.Flat(P(-w + 0.05f, y0, -0.02f), P(-w + 0.05f, y1, -0.02f), P(w - 0.05f, y1, -0.02f), P(w - 0.05f, y0, -0.02f), D(-Z)); m.Flat(P(-w + 0.05f, y0 + 0.002f, -d), P(-w + 0.05f, y0 + 0.002f, -0.02f), P(w - 0.05f, y0 + 0.002f, -0.02f), P(w - 0.05f, y0 + 0.002f, -d), D(Y));
        foreach (float x in new[] { -0.62f, 0.62f }) { m.Shining(Rgb(255, 236, 200), 3f); Bar(V(x - 0.4f, y1 - 0.02f, -d + 0.07f), V(x + 0.4f, y1 - 0.02f, -d + 0.07f), 0.009f, 8); Light(Lamp.Tube(zone, P(x - 0.4f, y1 - 0.035f, -d + 0.07f), P(x + 0.4f, y1 - 0.035f, -d + 0.07f), 0.01f, L(Rgb(255, 232, 196), 15f))); }
        float[] shelf = [y0 + 0.003f, y0 + 0.5f, y0 + 0.98f]; foreach (float y in shelf.Skip(1)) { On(Mat.Clear, new Vector4(w, 0.2f, y, 1.4f)); m.LetsLightBy = true; Block(-w + 0.052f, y - 0.008f, -d + 0.05f, w - 0.052f, y, -0.024f, 0f, Model.Side.Top | Model.Side.Back); m.LetsLightBy = false; On(Mat.Steel, Brass); Fine(() => { foreach (float x in new[] { -w + 0.06f, 0f, w - 0.06f }) foreach (float z in new[] { -d + 0.1f, -0.06f }) Turned(V(x, y - 0.018f, z), Y, 10, V(0.004f, 0f), V(0.007f, 0.004f), V(0.007f, 0.01f)); }); }
        // What stands in it
        int at = 0; void Row(float y, params (float x, float z, float k, int kind, Vector4 metal)[] all) { foreach (var (x, z, k, kind, metal) in all) { int n = at++; In(Matrix4x4.CreateScale(k) * Turn(14f * R(seed, n)) * Move(x, y, z), () => Prize(kind, metal, $"plaque {n % 5 + 1}")); } }
        Row(shelf[0], (-0.98f, -0.2f, 1.15f, 0, Silvery), (-0.32f, -0.17f, 1.35f, 0, Golden), (0.34f, -0.21f, 1f, 3, Golden), (0.6f, -0.17f, 1.1f, 1, Golden), (1.0f, -0.2f, 1.05f, 4, Bronze)); Row(shelf[1], (-1.02f, -0.19f, 1f, 1, Golden), (-0.8f, -0.19f, 0.95f, 1, Silvery), (-0.05f, -0.18f, 1.1f, 2, Silvery), (0.75f, -0.19f, 1.05f, 0, Bronze), (1.02f, -0.18f, 0.95f, 3, Silvery)); Row(shelf[2], (-0.6f, -0.19f, 0.95f, 4, Golden), (-0.33f, -0.18f, 1f, 0, Golden), (0.42f, -0.19f, 0.9f, 2, Golden), (0.98f, -0.19f, 1f, 1, Bronze));
        In(Tip(9f) * Move(-0.64f, shelf[0] + 0.02f, -0.0635f), () => In(Move(0f, 0.1325f, 0f), () => Photo("photo 2008", 0.3f, 2))); In(Tip(9f) * Move(0.42f, shelf[1] + 0.02f, -0.066f), () => In(Move(0f, 0.1405f, 0f), () => Photo("photo 1999", 0.32f, 1))); In(Turn(30f) * Move(-0.46f, shelf[1] + 0.1155f, -0.2f), () => Globe(Ball.Kind.Dodge, 0.115f, Rgb(232, 200, 180))); On(Mat.Steel, Brass); Turned(-0.46f, shelf[1], -0.2f, 28, V(0.046f, 0.0002f), V(0.057f, 0.0002f), V(0.0535f, 0.011f), V(0.049f, 0.011f), V(0.046f, 0.0002f)); Fine(() => { Small("plaque 3", V(-0.46f, shelf[1] + 0.02f, -0.31f), X, V(0f, 1f, 0.5f), 0.12f); In(Turn(-20f) * Move(0.06f, shelf[2], -0.2f), () => Duck(0.13f, Golden, Golden, null, Mat.Steel)); In(Move(-0.93f, shelf[2], -0.2f), Medals); In(Turn(-7f) * Move(0.02f, shelf[0], -0.27f), VideoTape); });
        // Glass doors that slide, their finger holes, a lock
        foreach (int s in Two) { On(Mat.Clear, new Vector4(0.6f, (y1 - y0) / 2f, seed + s, 1.2f)); m.LetsLightBy = true; float a = s < 0 ? -w + 0.05f : -0.03f, b = s < 0 ? 0.03f : w - 0.05f, z = -d + (s < 0 ? 0.012f : 0.022f); m.Flat(P(a, y0, z), P(a, y1, z), P(b, y1, z), P(b, y0, z), D(-Z)); m.LetsLightBy = false; int e = s; Fine(() => { On(Mat.Steel, Brass); Turned(V(e * (w - 0.13f), (y0 + y1) / 2f, z), -Z, 18, V(0.018f, 0f), V(0.018f, 0.002f), V(0.014f, 0.003f), V(0.013f, 0.001f), V(0f, 0.001f)); }); } On(Mat.Steel, Brass); Fine(() => { Block(-0.012f, y0 + 0.1f, -d - 0.002f, 0.012f, y0 + 0.13f, -d + 0.012f, 0.003f); Small("do not touch", V(0f, y0 - 0.031f, -d - 0.0006f), X, Y, 0.1f); Painted2("trophy", 0f, y1 + 0.07f, -d - 0.0008f, 0.2f); });
        // Too big for inside
        In(Turn(12f) * Matrix4x4.CreateScale(1.5f) * Move(-0.5f, y1 + 0.14f, -0.22f), () => Prize(0, Golden, "plaque 2")); In(Turn(-20f) * Matrix4x4.CreateScale(1.25f) * Move(0.62f, y1 + 0.14f, -0.2f), () => Prize(1, Silvery, "plaque 4"));
    }
    /// <summary>The final of 1994, if nobody has recorded something else over it.</summary>
    void VideoTape()
    {
        On(Mat.Paint, Rgb(24, 25, 29)); Block(-0.094f, 0f, -0.0515f, 0.094f, 0.025f, 0.0515f, 0.002f); Front("tapes", 0f, 0.0125f, -0.0519f, 0.156f);
        On(Mat.Paint, Rgb(120, 126, 136, 1.4f)); Plate(0f, 0f, 0.118f, 0.046f, 0.004f, 0.0245f, 0.0254f, 0f, false); On(Mat.Paint, Snowy); foreach (int s in Two) Turned(s * 0.041f, 0.0254f, 0f, 18, V(0.0135f, 0f), V(0.0135f, 0.0004f), V(0.006f, 0.0004f));
    }
    void Painted2(string small, float x, float y, float z, float w) => Front(small, x, y, z, w);

    // ---- lockers ----

    /// <summary>Lockers of steel in a row, two above each other in some. One stands open, one has eaten a jacket. 0.38 wide each.</summary>
    void Lockers(int count, int seed, Vector4 color)
    {
        const float w = 0.38f, d = 0.46f, h = 1.8f, foot = 0.12f; float left = -count * w / 2f; On(Mat.Paint, Dim(color, 0.5f)); Block(left + 0.02f, 0f, -d + 0.05f, -left - 0.02f, foot, -0.02f); On(Mat.Paint, Dim(color, 0.92f)); Block(left, foot, -d, -left, foot + h, -0.002f, 0f, Model.Side.All & ~(Model.Side.Back | Model.Side.Bottom));
        for (int k = 0; k < count; k++)
        {
            float x = left + (k + 0.5f) * w; bool twin = (k + seed) % 3 == 1; int open = (k + seed * 5) % 7 == 3 ? 1 : 0, n = k; var tint = Vary(color, seed + k, 73, 0.07f); foreach (var (a, b, half) in twin ? new[] { (foot, foot + h / 2f, 0), (foot + h / 2f, foot + h, 1) } : new[] { (foot, foot + h, 0) })
            {
                // Its frame, then the door
                On(Mat.Paint, Dim(color, 0.92f)); Board(x - w / 2f, a, x + w / 2f, b, -d - 0.001f, V4(x - w / 2f + 0.012f, a + 0.012f, x + w / 2f - 0.012f, b - 0.012f)); bool stands = open == 1 && half == 0; int which = half;
                if (!stands) { On(Mat.Paint, Rgb(12, 13, 16)); m.Flat(P(x - w / 2f + 0.01f, a + 0.01f, -d + 0.004f), P(x + w / 2f - 0.01f, a + 0.01f, -d + 0.004f), P(x + w / 2f - 0.01f, b - 0.01f, -d + 0.004f), P(x - w / 2f + 0.01f, b - 0.01f, -d + 0.004f), D(-Z)); }
                else { On(Mat.Paint, Dim(color, 0.6f)); Hollow(x - w / 2f + 0.012f, a + 0.012f, x + w / 2f - 0.012f, b - 0.012f, -d - 0.001f, -0.02f); In(Move(x, a + 0.012f, 0f), () => LockerThings(seed + n, b - a)); }
                In(stands ? Move(w / 2f - 0.014f, 0f, 0f) * Turn(112f) * Move(x - w / 2f + 0.014f, 0f, -d - 0.008f) : Move(x, 0f, -d - 0.008f), () =>
                {
                    float hw = w / 2f - 0.015f; On(Mat.Paint, tint); Panel(0f, (a + b) / 2f, 2f * hw, b - a - 0.03f, 0.004f, -0.018f, 0.006f, 0.003f); Fine(() =>
                    {
                        On(Mat.Paint, Rgb(14, 15, 18)); foreach (float y in twin ? new[] { b - 0.12f } : new[] { b - 0.16f, a + 0.2f }) Slits(-0.07f, y - 0.05f, 0.07f, y + 0.05f, -0.0184f, 5, true); On(Mat.Steel, Plated); float hy = (a + b) / 2f; Panel(hw - 0.05f, hy, 0.034f, 0.12f, 0.006f, -0.021f, -0.017f, 0.0015f); On(Mat.Paint, Rgb(14, 15, 18)); Panel(hw - 0.05f, hy + 0.015f, 0.02f, 0.05f, 0.005f, -0.0215f, -0.0205f, 0f); On(Mat.Steel, Plated); Block(hw - 0.053f, hy - 0.005f, -0.03f, hw - 0.047f, hy + 0.038f, -0.02f, 0.002f);
                        if (!stands && (n + which) % 3 != 2) { On(Mat.Steel, (n + which) % 2 == 0 ? Brass : Rgb(40, 60, 130, 1.4f)); Panel(hw - 0.05f, hy - 0.055f, 0.03f, 0.028f, 0.005f, -0.036f, -0.022f, 0.003f); On(Mat.Steel, Chrome); Pipe(0.0025f, 6, false, V(hw - 0.0585f, hy - 0.043f, -0.029f), V(hw - 0.0585f, hy - 0.024f, -0.029f), V(hw - 0.05f, hy - 0.015f, -0.029f), V(hw - 0.0415f, hy - 0.024f, -0.029f), V(hw - 0.0415f, hy - 0.043f, -0.029f)); }
                        On(Mat.Steel, Alu); Panel(-hw + 0.045f, b - 0.05f, 0.044f, 0.03f, 0.003f, -0.0195f, -0.017f, 0.0006f); m.Split = 0f; Number(n * 2 % 23 + 1 + which, V(-hw + 0.045f, b - 0.05f, -0.0199f), X, Y, 0.034f); if (!stands && (n * 7 + which * 3 + seed) % 4 == 0) { string[] all = ["s a", "s b", "s c", "s d", "s knees", "s club"]; In(Roll(10f * R(seed, n)) * Move(-0.03f, hy + 0.12f, -0.0186f), () => Small(all[(n + seed) % 6], V(0f, 0f, 0f), X, Y, (n + seed) % 6 is 0 or 2 ? 0.08f : 0.13f)); }
                    });
                });
            }
        }
        // A jacket's hem caught in a door that is shut
        Fine(() => { int caught = Enumerable.Range(seed + 1, 3).Select(k => k % count).First(k => (k + seed * 5) % 7 != 3); float x = left + (caught + 0.5f) * w; On(Mat.Cloth, Rgb(176, 44, 40)); m.Sheet(8, 5, (u, v) => P(x - 0.1f + 0.13f * u + 0.01f * MathF.Sin(v * 5f), foot + 0.4f - 0.17f * v, -d - 0.0215f - 0.012f * MathF.Sin(u * 9f) * v - 0.012f * v), new Vector2(1f, 1f)); });
    }

    /// <summary>What is in an open locker: a shelf, a jacket on a hook, books, a mirror's worth of mess. The floor of it at the origin.</summary>
    void LockerThings(int seed, float high) => Fine(() =>
    {
        const float back = -0.03f, w = 0.33f; float shelf = high * 0.72f; On(Mat.Paint, Slate); Block(-w / 2f, shelf, -0.44f, w / 2f, shelf + 0.012f, back, 0.002f); Vector4[] cover = [Rgb(176, 40, 40), Rgb(40, 90, 160), Rgb(222, 180, 60), Rgb(50, 130, 80), Rgb(120, 60, 140)]; float x = -w / 2f + 0.012f; for (int k = 0; k < 5; k++) { float t = 0.018f + 0.016f * Model.Random(seed, k), h = 0.19f + 0.05f * Model.Random(seed, k + 9); Book(x, shelf + 0.012f, -0.3f, t, h, 0.15f, cover[(k + seed) % 5]); x += t + 0.002f; }
        On(Mat.Steel, Plated); Pipe(0.0035f, 6, false, V(0.05f, shelf - 0.03f, back), V(0.05f, shelf - 0.04f, back - 0.05f), V(0.05f, shelf - 0.02f, back - 0.07f)); On(Mat.Cloth, Rgb(46, 74, 60)); Loft(Rounded(0.24f, 0.11f, 0.05f, 4), 10, t => (V(0.03f, shelf - 0.05f - 0.52f * t, back - 0.09f), X * (0.35f + 0.65f * MathF.Min(1f, t * 3f) + 0.05f * MathF.Sin(t * 14f)), Z * (0.6f + 0.4f * t)));
        foreach (int s in Two) In(Turn(8f * s) * Move(s * 0.06f, 0f, -0.27f), () => Sneaker(Rgb(232, 230, 224), Rgb(36, 90, 180), s)); On(Mat.Cloth, Snowy); In(Move(-0.03f, 0.13f, -0.18f), () => Lump(V(0f, 0f, 0f), V(0.09f, 0.04f, 0.07f), 5f, 20f));
    });

    /// <summary>A book standing up, its spine to the front: its left lower front corner is given.</summary>
    void Book(float x, float y, float z, float thick, float high, float deep, Vector4 cover) { On(Mat.Paint, cover); Block(x, y, z, x + thick, y + high, z + 0.003f, 0.001f); Block(x, y, z, x + 0.0022f, y + high, z + deep); Block(x + thick - 0.0022f, y, z, x + thick, y + high, z + deep); On(Mat.Cloth, Rgb(236, 230, 212)); Block(x + 0.0022f, y + 0.003f, z + 0.003f, x + thick - 0.0022f, y + high - 0.003f, z + deep - 0.004f); On(Mat.Paint, Rgb(240, 226, 180)); Block(x + thick * 0.2f, y + high * 0.72f, z - 0.0004f, x + thick * 0.8f, y + high * 0.88f, z + 0.001f, 0f, Model.Side.Back); }

    /// <summary>A sneaker, toe to -z, its sole on the floor. side: 1 right, -1 left.</summary>
    void Sneaker(Vector4 upper, Vector4 stripe, int side)
    {
        // The sole's line, then rings of the upper that get narrower towards the ankle
        const float l = 0.285f; float Wide(float t) => 0.047f * (0.62f + 0.38f * MathF.Sin(MathF.PI * MathF.Pow(1f - t, 0.8f) * 0.92f + 0.25f)) * (t < 0.06f || t > 0.95f ? 0.78f : 1f); float Bend(float t) => side * 0.012f * MathF.Sin(MathF.PI * (1f - t)) * (1f - t);
        Vector2[] sole = Enumerable.Range(0, 13).Select(k => V(Bend(k / 12f) + Wide(k / 12f), -l / 2f + l * k / 12f)).Concat(Enumerable.Range(0, 13).Select(k => V(Bend(1f - k / 12f) - Wide(1f - k / 12f), l / 2f - l * k / 12f))).ToArray(); On(Mat.Paint, Rgb(238, 236, 230)); Flat(sole, 0f, 0.024f, 0.004f); On(Mat.Paint, stripe); Fine(() => Flat(sole.Select(q => q * 1.012f).ToArray(), 0.008f, 0.013f, 0.0004f, false));
        On(Mat.Cloth, upper); float High(float t) => t < 0.42f ? 0.036f + 0.062f * MathF.Pow(t / 0.42f, 1.25f) : 0.098f - 0.004f * MathF.Sin((t - 0.42f) * 5f); int n = Few(16); m.Sheet(Few(14), n, (u, v) => { float t = 0.015f + 0.97f * v, a = MathF.PI * (1f - u), w = Wide(t) * 0.96f, h = High(t); float up = MathF.Max(0f, MathF.Sin(a)), x = MathF.Cos(a) * w * (1f - 0.42f * up * up * (t > 0.45f ? 1f : 0.3f)), y = 0.02f + (h - 0.02f) * MathF.Pow(up, 0.72f); if (t > 0.52f && y > h * 0.9f) y = h * 0.9f - 0.02f; return P(Bend(t) + x, y, -l / 2f + l * t); }, new Vector2(1f, 1f));
        On(Mat.Cloth, Rgb(34, 36, 44)); Flat(Enumerable.Range(0, 14).Select(k => { float a = k * MathF.Tau / 14f; return V(Bend(0.74f) + 0.0225f * MathF.Cos(a), 0.062f + 0.05f * MathF.Sin(a)); }).ToArray(), 0.069f, 0.0702f, 0f, false);
        On(Mat.Paint, Dim(upper, 0.95f)); Loft(Rounded(1f, 1f, 0.45f, 3), 6, t => (V(Bend(0.98f), 0.022f + 0.07f * t, l / 2f - 0.012f), X * Wide(0.96f) * 1.7f * (1f - 0.1f * t), Z * 0.02f)); On(Mat.Cloth, stripe); foreach (int s in Two) Strip(V(Bend(0.45f) + s * 0.043f, 0.028f, -0.015f), V(Bend(0.6f) + s * 0.033f, 0.078f, 0.03f), 0.012f, 0.003f, 0.001f); Fine(() => { On(Mat.Cloth, Snowy); for (int k = 0; k < 5; k++) { float t = 0.24f + 0.055f * k, y = High(t) + 0.0035f; Bar(V(Bend(t) - 0.018f, y - 0.004f, -l / 2f + l * t), V(Bend(t) + 0.018f, y - 0.004f, -l / 2f + l * (t + 0.03f)), 0.0021f, 5); } foreach (int s in Two) { float y = High(0.5f) + 0.004f; Pipe(0.0018f, 5, true, Smooth(4, V(0f, y, 0f), V(s * 0.02f, y + 0.01f, -0.006f), V(s * 0.036f, y - 0.004f, -0.002f), V(s * 0.018f, y - 0.002f, 0.004f))); } });
    }
}
