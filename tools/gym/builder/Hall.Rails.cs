using System.Numerics;
using static Model;

/// <summary>
/// What the low walls along the court and the net over them are held together with: posts in sleeves, ropes and the rings
/// they are tied to, screws, the seams of the pads. Whoever plays runs along here all the time.
/// In here x goes along the wall as seen from the court, y up from the floor, z away from the court: the pads end at 0.
/// </summary>
sealed partial class Hall
{
    const int NetBays = 16;
    /// <summary>The middle of the wall, where its net and its posts are.</summary>
    const float NetZ = NetBack;
    static readonly Vector4 Rope = Rgb(226, 226, 218, 0.4f), Brassy = Rgb(196, 158, 88, 0.9f);

    void Rails(int side)
    {
        var w = new Wall(new Vector3(side * HW, 0f, 0f), new Vector3(0f, 0f, -side), new Vector3(-side, 0f, 0f)); const float bay = 2f * HL / NetBays; string at = side > 0 ? "east" : "west";
        for (int i = 0; i < NetBays; i++)
        {
            int n = i; float from = -HL + i * bay; In(Stand(w.At(from, 0f, 0f), -w.N), () => Group($"net {at} {n + 1}", P(bay / 2f, 1.7f, NetZ), () =>
            {
                Twice(() => { NetPost(side, n); if (n == NetBays - 1) In(Move(bay, 0f, 0f), () => NetPost(side, NetBays)); });
                Fine(() => { NetRopes(bay, side * 40 + n); WallTrim(side, from, bay); });
            }));
        }
    }

    /// <summary>A post: a plate with four bolts, the sleeve it stands in, a cap. Every fourth has the winch that keeps the net tight.</summary>
    void NetPost(int side, int i)
    {
        const float foot = WallY + 0.07f; bool winch = i % 4 == 0; int seed = side * 50 + i;
        m.Split = 0.6f; On(Mat.Paint, Steel); Bar(V(0f, foot + 0.19f, NetZ), V(0f, NetY, NetZ), 0.034f, 18, false); m.Split = 0f;
        Turned(0f, foot, NetZ, 20, V(0f, 0f), V(0.074f, 0f), V(0.076f, 0.002f), V(0.076f, 0.009f), V(0.074f, 0.011f), V(0.05f, 0.011f), V(0.0465f, 0.016f), V(0.0435f, 0.028f), V(0.0435f, 0.185f), V(0.0435f, 0.185f), V(0.0355f, 0.194f), V(0.0335f, 0.194f));
        On(Mat.Paint, Dark); Turned(0f, NetY, NetZ, 18, V(0.034f, -0.05f), V(0.0385f, -0.05f), V(0.0395f, -0.048f), V(0.0395f, 0.012f), V(0.036f, 0.024f), V(0.025f, 0.033f), V(0f, 0.037f));
        if (winch)
        {
            // On the side of the spectators: a drum, its crank folded in, and the wire up to the top of the post
            On(Mat.Paint, Rgb(40, 74, 140, 1.1f)); Panel(0f, 1.82f, 0.09f, 0.13f, 0.012f, NetZ + 0.034f, NetZ + 0.092f, 0.006f); On(Mat.Steel, Plated); Bar(V(-0.052f, 1.835f, NetZ + 0.066f), V(0.066f, 1.835f, NetZ + 0.066f), 0.011f, 12); Bar(V(0.016f, 1.88f, NetZ + 0.05f), V(0.016f, NetY - 0.05f, NetZ + 0.05f), 0.0024f, 5, false);
            On(Mat.Paint, Coal); Strip(V(0.07f, 1.845f, NetZ + 0.066f), V(0.07f, 1.69f, NetZ + 0.066f), 0.008f, 0.022f, 0.002f); Bar(V(0.07f, 1.7f, NetZ + 0.066f), V(0.128f, 1.7f, NetZ + 0.066f), 0.0125f, 12);
            On(Mat.Paint, Dark); Block(-0.004f, NetY - 0.075f, NetZ + 0.03f, 0.036f, NetY - 0.035f, NetZ + 0.062f, 0.004f); Fine(() => { On(Mat.Steel, Plated); Turned(V(0.004f, NetY - 0.053f, NetZ + 0.05f), X, 14, V(0f, 0f), V(0.019f, 0f), V(0.019f, 0.004f), V(0.0155f, 0.0075f), V(0.0155f, 0.0145f), V(0.019f, 0.018f), V(0.019f, 0.022f), V(0f, 0.022f)); foreach (int a in Two) foreach (int b in Two) Turned(V(a * 0.032f, 1.82f + b * 0.05f, NetZ + 0.092f), Z, 6, V(0.0062f, 0f), V(0.0062f, 0f), V(0.0062f, 0.004f), V(0f, 0.0043f)); });
        }
        Fine(() =>
        {
            // Bolts, the clamp of the sleeve, and the cords the net is tied on with
            On(Mat.Steel, Plated); for (int k = 0; k < 4; k++) { float a = (k + 0.5f) * MathF.PI / 2f; float x = 0.0615f * MathF.Cos(a), z = NetZ + 0.0615f * MathF.Sin(a); Turned(x, foot + 0.011f, z, 14, V(0.0098f, 0f), V(0.0098f, 0.0013f), V(0f, 0.0013f)); In(Turn(37f * R(seed, k)) * Move(x, foot + 0.0123f, z), () => { Turned(0f, 0f, 0f, 6, V(0.0074f, 0f), V(0.0074f, 0f), V(0.0074f, 0.0055f), V(0.0062f, 0.0064f), V(0f, 0.0064f)); Turned(0f, 0.006f, 0f, 8, V(0.0038f, 0f), V(0.0038f, 0.004f), V(0f, 0.0044f)); }); }
            Turned(V(0f, foot + 0.15f, NetZ + 0.042f), Z, 6, V(0.0105f, 0f), V(0.0105f, 0f), V(0.0105f, 0.008f), V(0f, 0.0085f)); On(Mat.Paint, Coal); Bar(V(0f, foot + 0.15f, NetZ + 0.05f), V(0f, foot + 0.15f, NetZ + 0.083f), 0.0045f, 8); foreach (int s in Two) { Vector3 from = V(0f, foot + 0.15f, NetZ + 0.079f), to = from + V(s * 0.032f, -0.003f, 0.004f); Bar(from, to, 0.0052f, 8); m.Ball(P(to), 0.0072f, 10, 7); }
            for (int k = 0; k < 9; k++)
            {
                float y = 1.57f + k * 0.235f + 0.02f * (R(seed, k + 10) - 0.5f), lean = 0.02f * (R(seed, k + 20) - 0.5f), turn = 60f * (R(seed, k + 30) - 0.5f); if (winch && y is > 1.72f and < 1.92f) y = 1.95f; On(Mat.Cloth, Rope);
                In(Turn(turn) * Move(0f, y, NetZ), () => { for (int q = 0; q < 2; q++) { float d = q * 0.0052f; Pipe(0.0026f, 4, true, Enumerable.Range(0, 12).Select(a => { float b = a * MathF.Tau / 12f; return V(MathF.Cos(b) * 0.0368f, d + lean * MathF.Cos(b), MathF.Sin(b) * 0.0368f); }).ToArray()); } m.Ball(P(0f, 0.002f, -0.0395f), 0.0062f, 7, 4); foreach (int s in Two) Pipe(0.0021f, 3, false, V(0f, 0.002f, -0.0405f), V(s * 0.009f, -0.008f, -0.045f), V(s * 0.013f, -0.03f - 0.012f * R(seed, k + 40 + s), -0.042f)); });
            }
        });
    }

    /// <summary>The ropes along the edges of the net, and the rings on the rail that the lower one hangs in.</summary>
    void NetRopes(float bay, int seed)
    {
        static float Top(float t) => NetY - 0.032f - 0.05f * 4f * t * (1f - t); const float low = 1.382f, rail = WallY + 0.07f; On(Mat.Cloth, Rope); m.Split = 0f; Pipe(0.0095f, 7, false, Enumerable.Range(0, 25).Select(k => { float t = k / 24f; return V(0.03f + (bay - 0.06f) * t, Top(t), NetZ); }).ToArray()); Pipe(0.0085f, 7, false, Enumerable.Range(0, 25).Select(k => { float t = k / 24f; return V(0.03f + (bay - 0.06f) * t, low - 0.007f * MathF.Pow(MathF.Sin(t * MathF.PI * 6f), 2f), NetZ); }).ToArray());
        for (int k = 0; k < 6; k++)
        {
            float x = bay * (k + 0.5f) / 6f, turn = 24f * (R(seed, k) - 0.5f); In(Turn(turn) * Move(x, rail, NetZ), () =>
            {
                On(Mat.Steel, Plated); Turned(0f, 0f, 0f, 14, V(0.0135f, 0f), V(0.0135f, 0.0016f), V(0.0052f, 0.0026f), V(0.0042f, 0.0082f)); Pipe(0.0028f, 6, true, Enumerable.Range(0, 12).Select(a => { float b = a * MathF.Tau / 12f; return V(MathF.Cos(b) * 0.0118f, 0.0185f + MathF.Sin(b) * 0.0118f, 0f); }).ToArray());
                On(Mat.Cloth, Rope); float up = low - rail + 0.0045f; Pipe(0.0024f, 5, true, V(0f, 0.0235f, -0.0062f), V(0f, 0.0265f, 0f), V(0f, 0.0235f, 0.0062f), V(0f, up - 0.012f, 0.0118f), V(0f, up, 0.0088f), V(0f, up + 0.0055f, 0f), V(0f, up, -0.0088f), V(0f, up - 0.012f, -0.0118f)); m.Ball(P(0f, 0.033f, -0.009f), 0.0052f, 8, 6); Pipe(0.002f, 4, false, V(0f, 0.033f, -0.012f), V(0.004f, 0.022f, -0.018f), V(0.008f, 0.004f, -0.02f));
            });
        }
    }

    /// <summary>One stretch of the wall: screws of the kick board, seams, vents and labels of the pads, seams of the rail, bolts at the back.</summary>
    void WallTrim(int side, float from, float bay)
    {
        // Each belongs to the stretch its middle is in; x counts from where the stretch begins
        void Along(int count, Action<int, float> what) { float each = 2f * HL / count; for (int k = 0; k < count; k++) { float r = -HL + (k + 0.5f) * each; if (r >= from && r < from + bay) what(k, r - from); } }
        const float board = 2f * HL / 38f, pad = 2f * HL / 72f; Vector4 Side(float x) => Team(-side * (from + x) > 0f ? 1 : -1);
        Along(38, (k, x) =>
        {
            foreach (float dx in new[] { -board / 2f + 0.055f, 0f, board / 2f - 0.055f }) foreach (float y in new[] { 0.048f, 0.152f })
            {
                On(Mat.Steel, Plated); Turned(V(x + dx, y, 0.0002f), -Z, 12, V(0.0115f, 0f), V(0.0106f, 0.0018f), V(0.0062f, 0.0014f), V(0f, 0.0014f)); int seed = k * 7 + (int)(dx * 10f) + (y > 0.1f ? 3 : 0); On(Mat.Rubber, Rgb(12, 12, 14)); In(Roll(180f * R(seed, 71)) * Move(x + dx, y, -0.0014f), () => { Block(-0.0036f, -0.0007f, -0.0002f, 0.0036f, 0.0007f, 0f, 0f, Model.Side.Back); Block(-0.0007f, -0.0036f, -0.0002f, 0.0007f, 0.0036f, 0f, 0f, Model.Side.Back); });
            }
        });
        Along(72, (k, x) =>
        {
            // The piping lies in the round of the edge, and the air gets out through two grommets
            var color = Side(x); float a = pad / 2f - 0.007f - 0.017f, y0 = 0.212f + 0.017f, y1 = WallY - 0.008f - 0.017f; const float r = 0.03f; On(Mat.Paint, Dim(color, 0.62f) with { W = 1.1f });
            var line = new List<Vector3>(); foreach (var (cx, cy, turn) in new[] { (a - r, y0 + r, 270f), (a - r, y1 - r, 0f), (-a + r, y1 - r, 90f), (-a + r, y0 + r, 180f) }) for (int q = 0; q < 4; q++) { float b = (turn + q * 30f) * MathF.PI / 180f; line.Add(V(x + cx + MathF.Cos(b) * r, cy + MathF.Sin(b) * r, 0.0118f)); } m.Split = 0.4f; Pipe(0.0042f, 6, true, line.ToArray()); m.Split = 0f;
            foreach (int s in Two) { Vector3 at = V(x + s * (pad / 2f - 0.17f), y1 - 0.12f, 0f); On(Mat.Steel, Brassy); Turned(at, -Z, 18, V(0.0135f, -0.001f), V(0.0128f, 0.0012f), V(0.0098f, 0.0022f), V(0.0068f, 0.0012f), V(0.0062f, -0.001f)); On(Mat.Rubber, Rgb(14, 14, 16)); Turned(at, -Z, 12, V(0.0064f, 0.0003f), V(0f, 0.0003f)); }
            if (k % 3 == 1) { On(Mat.Cloth, Coal); Panel(x + pad / 2f - 0.17f, y0 + 0.085f, 0.108f, 0.052f, 0.004f, -0.0014f, 0.001f, 0f, false); Front("s mat", x + pad / 2f - 0.17f, y0 + 0.085f, -0.0019f, 0.098f); }
        });
        // The cover of the rail is sewn together in pieces
        Along(36, (k, x) => { On(Mat.Paint, Dim(Dark, 0.7f)); foreach (float dx in new[] { -0.0085f, 0.0085f }) Pipe(0.0021f, 5, false, V(x + dx, WallY - 0.008f, -0.0202f), V(x + dx, WallY + 0.046f, -0.0202f), V(x + dx, WallY + 0.0625f, -0.0132f), V(x + dx, WallY + 0.0702f, 0.0035f), V(x + dx, WallY + 0.0702f, 0.2565f), V(x + dx, WallY + 0.0625f, 0.2732f), V(x + dx, WallY + 0.046f, 0.2802f), V(x + dx, WallY - 0.008f, 0.2802f)); });
        // At the back: bolts in the uprights, and what gets stuck on such a wall over the years
        Along(38, (k, at) => { float x = at - board / 2f; On(Mat.Steel, Plated); foreach (float y in new[] { 0.14f, 0.62f, 1.1f }) { Turned(V(x, y, 0.31f), Z, 14, V(0.0115f, 0f), V(0.0115f, 0.0016f), V(0f, 0.0016f)); Turned(V(x, y, 0.3115f), Z, 6, V(0.0082f, 0f), V(0.0082f, 0f), V(0.0082f, 0.006f), V(0.0068f, 0.0068f), V(0f, 0.0068f)); } });
        string[] stuck = ["s tour", "s club", "s hurry", "s slide", "s knees", "s code"]; float[] wide = [0.17f, 0.12f, 0.17f, 0.15f, 0.17f, 0.13f]; int n = (int)MathF.Round((from + HL) / bay) + (side > 0 ? 0 : 20); for (int k = 0; k < 2; k++) { int seed = n * 5 + k, which = (int)(R(seed, 72) * 5.99f); In(Roll(24f * (R(seed, 73) - 0.5f)) * Turn(180f) * Move(bay * (0.14f + 0.4f * k + 0.3f * R(seed, 74)), 0.55f + 0.45f * R(seed, 75), 0.2606f), () => Front(stuck[which], 0f, 0f, -0.0004f, wide[which])); }
    }
}
