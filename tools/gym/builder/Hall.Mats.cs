using System.Numerics;
using static Model;

/// <summary>Mats and what lies, hangs and stands about between them.</summary>
sealed partial class Hall
{
    static readonly Vector4[] Playful = { Rgb(222, 52, 44, 1.3f), Rgb(36, 104, 200, 1.3f), Rgb(244, 190, 28, 1.3f), Rgb(46, 150, 72, 1.3f), Rgb(240, 116, 26, 1.3f), Rgb(140, 62, 160, 1.3f) };

    /// <summary>A handle of webbing on a side that faces -z.</summary>
    void Webbing(float x, float y, float z, float w = 0.17f) => Fine(() =>
    {
        On(Mat.Cloth, Coal); Band(Y, 0.03f, 0.003f, false, Smooth(3, V(x - w / 2f, y, z - 0.002f), V(x - w * 0.36f, y, z - 0.006f), V(x - w * 0.2f, y - 0.004f, z - 0.02f), V(x, y - 0.007f, z - 0.026f), V(x + w * 0.2f, y - 0.004f, z - 0.02f), V(x + w * 0.36f, y, z - 0.006f), V(x + w / 2f, y, z - 0.002f))); On(Mat.Cloth, Snowy); foreach (int s in Two) { float at = x + s * w * 0.44f; foreach (int e in Two) Pipe(0.0008f, 3, false, V(at - 0.01f, y - e * 0.011f, z - 0.0052f), V(at + 0.01f, y + e * 0.011f, z - 0.0052f)); }
    });

    /// <summary>A mat that lies on height y: vinyl with a seam all around it and handles at the sides. Its length goes along x.</summary>
    void FloorMat(float y, Vector4 color, float high = 0.06f, float w = 2f, float d = 1f)
    {
        On(Mat.Paint, color); Plate(0f, 0f, w, d, 0.03f, y + 0.001f, y + high, 0.011f, true); Fine(() =>
        {
            On(Mat.Paint, Dim(color, 0.62f)); foreach (float at in new[] { y + 0.012f, y + high - 0.012f }) Pipe(0.0024f, 5, true, Rounded(w + 0.001f, d + 0.001f, 0.0305f, 3).Select(q => V(q.X, at, q.Y)).ToArray());
            foreach (float turn in new[] { 0f, 180f }) In(Turn(turn), () => { foreach (float x in new[] { -w * 0.28f, w * 0.28f }) Webbing(x, y + high / 2f, -d / 2f); On(Mat.Cloth, Coal); if (turn == 0f) Small("s mat", V(0f, y + high / 2f, -d / 2f - 0.0012f), X, Y, MathF.Min(0.1f, high * 1.9f)); });
        });
    }

    /// <summary>A pile of mats, none quite on top of the other.</summary>
    void MatPile(int count, int seed) { for (int k = 0; k < count; k++) { int n = k; In(Turn(3.4f * R(seed, k)) * Move(0.05f * R(seed + 1, k), 0f, 0.035f * R(seed + 2, k)), () => FloorMat(n * 0.0605f, n == count - 2 ? Rgb(186, 44, 44, 1f) : Vary(MatBlue, seed + n, 21, 0.09f))); } }

    /// <summary>What one falls into: knee-deep foam. Straps, vents to let the air out, a belt around it.</summary>
    void CrashMat(Vector4 color, float w = 2f, float d = 1.5f)
    {
        const float h = 0.36f; On(Mat.Paint, color); Plate(0f, 0f, w, d, 0.075f, 0.002f, h, 0.035f, true);
        Fine(() =>
        {
            On(Mat.Paint, Dim(color, 0.6f)); foreach (float at in new[] { 0.042f, h - 0.04f }) Pipe(0.0042f, 6, true, Rounded(w + 0.001f, d + 0.001f, 0.0755f, 4).Select(q => V(q.X, at, q.Y)).ToArray());
            foreach (float turn in new[] { 0f, 180f }) In(Turn(turn), () => { foreach (float x in new[] { -0.62f, 0.62f }) Webbing(x, h / 2f, -d / 2f, 0.24f); On(Mat.Cloth, Rgb(20, 22, 28)); Panel(0f, h / 2f, 0.44f, 0.13f, 0.02f, -d / 2f - 0.004f, -d / 2f + 0.01f, 0.002f); On(Mat.Paint, Dim(color, 0.6f)); Pipe(0.004f, 6, true, Rounded(0.45f, 0.14f, 0.022f, 4).Select(q => V(q.X, h / 2f + q.Y, -d / 2f - 0.004f)).ToArray()); Small("s mat", V(-0.3f, 0.095f, -d / 2f - 0.0025f), X, Y, 0.15f); });
            foreach (int s in Two) In(Turn(s * 90f), () => { Webbing(0f, h / 2f, -w / 2f, 0.24f); });
        });
    }

    /// <summary>A mat rolled up and tied, lying along x.</summary>
    void MatRoll(Vector4 color, float r = 0.2f, float w = 1f)
    {
        const float thick = 0.022f; int turns = Rough ? 2 : (int)((r - 0.035f) / thick), n = Rough ? 14 : 26; if (Rough) { On(Mat.Paint, color); Turned(V(-w / 2f, r, 0f), X, 14, V(0f, 0f), V(r, 0f), V(r, 0f), V(r, w), V(r, w), V(0f, w)); return; }
        var path = new List<Vector3>(); for (int k = 0; k <= turns * n; k++) { float a = k * MathF.Tau / n - MathF.PI / 2f - 0.35f, rr = 0.035f + (r - 0.035f - thick / 2f) * k / (turns * n); path.Add(V(0f, r + rr * MathF.Sin(a), rr * MathF.Cos(a))); } On(Mat.Paint, color); Band(X, w, thick * 0.86f, false, path.ToArray());
        On(Mat.Cloth, Coal); foreach (float x in new[] { -w * 0.27f, w * 0.27f }) { Band(X, 0.035f, 0.003f, true, Enumerable.Range(0, 28).Select(k => { float a = k * MathF.Tau / 28f; return V(x, r + (r + 0.0035f) * MathF.Sin(a), (r + 0.0035f) * MathF.Cos(a)); }).ToArray()); On(Mat.Paint, Coal); In(Tip(35f) * Move(x, r, 0f), () => Block(-0.024f, -0.02f, -r - 0.012f, 0.024f, 0.02f, -r - 0.002f, 0.003f)); On(Mat.Cloth, Coal); }
    }

    /// <summary>A pile of mats on wheels, a rail at both ends to push it by.</summary>
    void MatTrolley(int seed)
    {
        const float w = 1.1f, d = 0.5f; foreach (int a in Two) foreach (int b in Two) Castor(a * (w - 0.14f), b * (d - 0.09f), 150f * R(seed + a * 3 + b, 31), b < 0, 1.05f); On(Mat.Paint, SchoolBlue); foreach (int s in Two) { Block(-w, 0.15f, s * (d - 0.03f) - 0.025f, w, 0.2f, s * (d - 0.03f) + 0.025f, 0.004f); Pipe(0.0175f, 12, false, Smooth(5, V(s * (w + 0.01f), 0.17f, -d + 0.05f), V(s * (w + 0.01f), 0.9f, -d + 0.05f), V(s * (w + 0.01f), 0.99f, -d + 0.09f), V(s * (w + 0.01f), 1.01f, -d + 0.2f), V(s * (w + 0.01f), 1.01f, d - 0.2f), V(s * (w + 0.01f), 0.99f, d - 0.09f), V(s * (w + 0.01f), 0.9f, d - 0.05f), V(s * (w + 0.01f), 0.17f, d - 0.05f))); Bar(V(s * (w + 0.01f), 0.6f, -d + 0.05f), V(s * (w + 0.01f), 0.6f, d - 0.05f), 0.012f, 10); }
        On(Mat.Wood, Ply); Block(-w + 0.02f, 0.2f, -d + 0.005f, w - 0.02f, 0.218f, d - 0.005f, 0.002f); Fine(() => { On(Mat.Rubber, Coal); foreach (int s in Two) Turned(V(s * (w + 0.01f), 1.01f, -0.16f), Z, 14, Soft(0.004f, V(0.018f, 0f), V(0.0225f, 0f), V(0.0225f, 0.32f), V(0.018f, 0.32f))); }); In(Move(0f, 0.218f, 0f), () => MatPile(8, seed));
    }

    /// <summary>Rungs to climb on, screwed to a wall that stands at z = 0. Each field is 0.9 wide; the rungs below and above are closer to the wall than the topmost.</summary>
    void WallBars(int fields, int seed, float high = 2.75f)
    {
        const float w = 0.9f, deep = 0.11f; float left = -fields * w / 2f; for (int k = 0; k <= fields; k++)
        {
            float x = left + k * w; On(Mat.Wood, Vary(Lacquer, seed + k, 41, 0.05f)); Block(x - 0.021f, 0.02f, -deep, x + 0.021f, high, -0.035f, 0.005f); Block(x - 0.021f, high - 0.36f, -deep - 0.085f, x + 0.021f, high, -deep + 0.004f, 0.005f); float at = x;
            Fine(() => { foreach (float y in new[] { 0.34f, high * 0.52f, high - 0.22f }) { On(Mat.Paint, Rgb(44, 48, 54)); Block(at - 0.045f, y - 0.03f, -0.036f, at + 0.045f, y + 0.03f, -0.002f, 0.003f); foreach (int s in Two) { Block(at + s * 0.026f - 0.003f, y - 0.03f, -0.085f, at + s * 0.026f + 0.003f, y + 0.03f, -0.03f, 0.001f); On(Mat.Steel, Plated); Screw(at + s * 0.036f, y + 0.017f, -0.036f, -Z, 0.0062f, 8); Screw(at + s * 0.036f, y - 0.017f, -0.036f, -Z, 0.0062f, 8); Screw(at + s * 0.029f, y, -0.06f, X * s, 0.0065f, 8); On(Mat.Paint, Rgb(44, 48, 54)); } } });
        }
        int count = (int)((high - 0.2f) / 0.155f); for (int f = 0; f < fields; f++) for (int j = 0; j < count; j++)
        {
            float y = high - 0.09f - (count - 1 - j) * 0.155f, a = left + f * w + 0.018f, z = j == count - 1 ? -deep - 0.045f : -deep + 0.035f; if (Rough && j % 2 == 1 && j != count - 1) continue; float worn = 1.02f + 0.16f * MathF.Exp(-MathF.Pow((y - 1.25f) / 0.75f, 2f)) + 0.05f * R(seed + f, j);
            On(Mat.Wood, Dim(Lacquer, worn) with { W = 1.35f }); Cut(Rounded(0.029f, 0.041f, 0.0142f, 4), P(a, y, z), D(Z), D(Y), D(X), 0f, w - 0.036f, 0f, false, false);
        }
        On(Mat.Paint, Coal); foreach (int k in Enumerable.Range(0, fields + 1)) Block(left + k * w - 0.028f, 0f, -deep - 0.006f, left + k * w + 0.028f, 0.03f, -0.02f, 0.003f);
    }

    /// <summary>A hoop around the origin, facing -z, with a coloured band wound around it.</summary>
    void Hoop(float r, Vector4 color, bool wound = false)
    {
        int n = Few(44); Vector3 At(float a, float o = 0f) => V((r + o) * MathF.Cos(a), (r + o) * MathF.Sin(a), 0f); On(Mat.Paint, color); Pipe(0.0092f, Few(9), true, Enumerable.Range(0, n).Select(k => At(k * MathF.Tau / n)).ToArray()); if (Rough) return;
        On(Mat.Paint, wound ? Snowy : Dim(color, 0.72f)); int bands = wound ? 9 : 1; for (int b = 0; b < bands; b++) Pipe(0.0096f, 9, false, Enumerable.Range(0, 4).Select(k => At(b * MathF.Tau / bands + (wound ? 0.11f : 0.03f) * k + 1.2f)).ToArray());
    }

    /// <summary>Hoops on a peg at a wall.</summary>
    void Hoops(int count, int seed)
    {
        On(Mat.Wood, Oak); Panel(0f, 0f, 0.16f, 0.2f, 0.012f, -0.022f, -0.001f, 0.003f); On(Mat.Steel, Plated); Pipe(0.0075f, 9, false, Smooth(4, V(0f, 0.01f, -0.02f), V(0f, 0.004f, -0.1f), V(0f, 0.008f, -0.2f), V(0f, 0.035f, -0.235f))); Fine(() => { foreach (int s in Two) Screw(0.055f * s, 0.07f * s, -0.022f, -Z, 0.006f, 8); });
        for (int k = 0; k < count; k++) { float r = k % 3 == 2 ? 0.3f : 0.39f; int n = k; In(Move(0f, -r + 0.004f, 0f) * Turn(5f * R(seed, k)) * Roll(9f * R(seed + 1, k)) * Move(0.004f * R(seed + 2, k), 0.004f, -0.05f - 0.0195f * k), () => Hoop(r, Playful[(n * 2 + n / 3 + seed) % Playful.Length], n % 3 == 1)); }
    }

    /// <summary>Medicine balls on two steps of wood, their weights written on them.</summary>
    void MedicineBalls(int seed)
    {
        const float w = 0.72f; On(Mat.Wood, Lacquer); foreach (int s in Two) { Upright([V(-0.24f, 0f, 0f), V(0.24f, 0f, 0f), V(0.24f, 0.2f, 0f), V(0f, 0.2f, 0f), V(0f, 0.52f, 0f), V(-0.03f, 0.55f, 0f), V(-0.24f, 0.55f, 0f)], s * w, 0.022f); }
        void Upright(Vector3[] line, float x, float thick) => Cut(line.Select(q => new Vector2(q.X, q.Y)).ToArray(), P(x, 0f, 0f), D(-Z), D(Y), D(X), -thick / 2f, thick / 2f, 0.003f, true, true);
        foreach (var (y, z, back) in new[] { (0.15f, -0.13f, 0f), (0.46f, 0.11f, 0f) }) { On(Mat.Wood, Dim(Lacquer, 0.94f)); foreach (int s in Two) Block(-w + 0.01f, y + (s > 0 ? 0.03f : 0f), z + s * 0.075f - 0.025f, w - 0.01f, y + 0.02f + (s > 0 ? 0.03f : 0f), z + s * 0.075f + 0.025f, 0.004f); }
        // Each ball lies on the edges of two boards, the back one of which is 3 cm higher
        foreach (var (tier, y, z) in new[] { (0, 0.15f, -0.13f), (1, 0.46f, 0.11f) }) for (int k = 0; k < 4; k++) { float r = 0.15f - 0.017f * ((k + tier) % 4); if (tier == 1 && k == 2) continue; float x = -0.53f + k * 0.355f, high = MathF.Sqrt(r * r - 0.0522f * 0.0522f), cy = y + 0.035f + 0.958f * high, cz = z - 0.287f * high; Loose(Ball.Kind.Medicine, x, cy - r, cz, seed + k * 3 + tier, k % 2 == 1 ? Rgb(255, 214, 180) : null, r); int kg = new[] { 5, 3, 2, 1 }[(k + tier) % 4]; Fine(() => { var c = V(x, cy, cz); var n = Vector3.Normalize(V(0.12f * R(seed, k), 0.3f, -1f)); Coin("kg " + kg, c + n * (r + 0.0012f), X, Vector3.Normalize(Vector3.Cross(n, X) * -1f), 0.036f, null, 20); }); }
    }

    /// <summary>A board with hooks at a wall: skipping ropes hang there in loops, bibs, a whistle and a stopwatch on its cord.</summary>
    void RopeBoard(int seed)
    {
        const float w = 0.7f; On(Mat.Wood, Lacquer); Panel(0f, 0f, 2f * w, 0.12f, 0.01f, -0.024f, -0.001f, 0.004f); Fine(() => { On(Mat.Steel, Plated); foreach (int s in Two) foreach (int e in Two) Screw(s * (w - 0.045f), e * 0.035f, -0.024f, -Z, 0.006f, 8); });
        for (int k = 0; k < 8; k++)
        {
            float x = -w + 0.1f + k * (2f * w - 0.2f) / 7f; On(Mat.Steel, Plated); Pipe(0.0042f, 7, false, Smooth(4, V(x, 0.012f, -0.022f), V(x, 0.008f, -0.07f), V(x, -0.012f, -0.088f), V(x, -0.004f, -0.106f), V(x, 0.02f, -0.108f))); Fine(() => Turned(V(x, 0.012f, -0.024f), -Z, 12, V(0.012f, 0f), V(0.01f, 0.003f), V(0f, 0.0035f)));
            if (k < 6) { float hang = 0.5f + 0.06f * R(seed, k); On(Mat.Cloth, k % 3 == 0 ? Snowy : Playful[(k + seed) % 6]); int loops = Rough ? 1 : 3; for (int j = 0; j < loops; j++) { float o = 0.017f * (j - 1), low = hang - 0.05f * j + 0.03f * R(seed + j, k); Pipe(0.0042f, 6, false, Smooth(5, V(x + o * 0.2f, -0.004f, -0.09f - 0.006f * j), V(x - 0.03f + o, -0.09f, -0.07f - 0.006f * j), V(x - 0.045f + o, -low * 0.7f, -0.045f - 0.005f * j), V(x + o, -low, -0.045f - 0.005f * j), V(x + 0.045f + o, -low * 0.7f, -0.045f - 0.005f * j), V(x + 0.03f + o, -0.09f, -0.07f - 0.006f * j), V(x + o * 0.2f, -0.004f, -0.09f - 0.006f * j))); } foreach (int s in Two) { float y = -hang - 0.02f - 0.04f * R(seed + s, k); On(Mat.Cloth, k % 3 == 0 ? Snowy : Playful[(k + seed) % 6]); Pipe(0.0042f, 6, false, Smooth(3, V(x + s * 0.012f, -0.03f, -0.085f), V(x + s * 0.028f, -0.25f, -0.06f), V(x + s * 0.024f, y, -0.045f))); On(Mat.Wood, k % 2 == 0 ? Maple : Playful[(k + 2) % 6]); Turned(V(x + s * 0.024f, y - 0.105f, -0.042f), Y, Few(12), Soft(0.003f, V(0f, 0f), V(0.0125f, 0f), V(0.0145f, 0.03f), V(0.0105f, 0.075f), V(0.012f, 0.105f), V(0f, 0.107f))); } }
            else Bib(k, x, seed);
        }
    }

    /// <summary>Team shirts of thin cloth over a hook.</summary>
    void Bib(int k, float x, int seed)
    {
        for (int j = 0; j < (Rough ? 1 : 4); j++) { int n = j; float w = 0.24f, z = -0.052f - 0.014f * j; On(Mat.Cloth, k % 2 == 0 ? Rgb(236, 176, 30) : Rgb(46, 150, 72)); m.Sheet(Rough ? 4 : 12, Rough ? 3 : 10, (u, v) => { float side = 2f * u - 1f, y = -0.56f - 0.02f * R(seed, n) + v * 0.565f, pinch = MathF.Pow(v, 2.2f), xx = x + side * w * (1f - 0.86f * pinch) * 0.5f + 0.01f * R(seed + n, k); return P(xx, y, z - 0.01f * MathF.Sin(side * 9f + n * 1.7f) * (1f - 0.4f * v) + 0.03f * pinch * (n - 1) * 0.3f - 0.02f * pinch); }, V2(1f, 2f)); }
        Fine(() => { m.Split = 0f; Coin("bibs", V(x + 0.003f, -0.36f, -0.113f), X, Y, 0.055f, null, 24); });
    }
    static Vector2 V2(float x, float y) => new(x, y);
}
