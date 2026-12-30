using System.Numerics;
using static Model;

/// <summary>What the dance club wore in "Swan Lake" (all parts played by ducks), on a rail on wheels up on the red side's gallery.</summary>
sealed partial class Hall
{
    /// <summary>Of something sewn: how high, how far from the middle to its sides and to its front, how far it waves there.</summary>
    readonly record struct Row(float Y, float Half, float Thick, float Wave = 0f);

    /// <summary>
    /// Something sewn, the way it hangs: flat, front and back one behind the other, and both wave together, more and more towards the hem.
    /// rows: from the hem up to the neck. jag: how deep its hem is cut. What is sewn on asks Front for its place.
    /// </summary>
    sealed class Sewn(Row[] rows, float folds, float seed, float jag)
    {
        const float Round = 0.72f;
        static float Curve(float a, float b, float c, float d, float f) => b + 0.5f * f * (c - a + f * (2f * a - 5f * b + 4f * c - d + f * (3f * (b - c) + d - a)));
        Row At(float t)
        {
            float q = Math.Clamp(t, 0f, 1f) * (rows.Length - 1); int i = Math.Min((int)q, rows.Length - 2); float f = q - i; Row a = rows[Math.Max(0, i - 1)], b = rows[i], c = rows[i + 1], d = rows[Math.Min(rows.Length - 1, i + 2)];
            return new(b.Y + (c.Y - b.Y) * f, MathF.Max(0.003f, Curve(a.Half, b.Half, c.Half, d.Half, f)), MathF.Max(0.002f, Curve(a.Thick, b.Thick, c.Thick, d.Thick, f)), MathF.Max(0f, Curve(a.Wave, b.Wave, c.Wave, d.Wave, f)));
        }
        float Waves(float x) => 0.64f * MathF.Sin(folds * MathF.PI * x + seed) + 0.36f * MathF.Sin(folds * 5.4f * x + seed * 2.3f);
        /// <summary>u: around it, v: from the hem (0) to the neck (1).</summary>
        public Vector3 Around(float u, float v)
        {
            var r = At(v); float a = u * MathF.Tau, c = MathF.Cos(a), s = MathF.Sin(a), x = MathF.CopySign(MathF.Pow(MathF.Abs(c), Round), c), z = MathF.CopySign(MathF.Pow(MathF.Abs(s), Round), s);
            return new(r.Half * x, r.Y - (v < 0.02f ? jag * MathF.Abs(MathF.Sin(a * 11f + seed)) : 0f), r.Thick * z + r.Wave * Waves(x));
        }
        /// <summary>The place on its front this far from the middle and this high, a little off the cloth.</summary>
        public Vector3 Front(float x, float y, float off = 0.0012f)
        {
            float low = 0f, high = 1f; for (int k = 0; k < 22; k++) { float t = (low + high) / 2f; if (At(t).Y < y) low = t; else high = t; }
            var r = At(low); float s = Math.Clamp(x / r.Half, -1f, 1f); return new(x, y, -r.Thick * MathF.Pow(1f - MathF.Pow(MathF.Abs(s), 2f / Round), Round / 2f) + r.Wave * Waves(s) - off);
        }
    }

    Sewn Sew(float folds, float seed, int high, bool both, float jag, params Row[] rows)
    {
        var made = new Sewn(rows, folds, seed, jag); void All() => m.Sheet(Few(48), Few(high), (u, v) => P(made.Around(u, v)), V(1f, 1f)); if (both && !Rough) m.BothSides(All); else All(); return made;
    }

    /// <summary>A ribbon down the front of something sewn.</summary>
    void Ribbon(Sewn on, float wide, float from, float to, Func<float, float> x, int steps = 12, float off = 0.0012f, float thick = 0.0016f) => Band(X, wide, thick, false, Enumerable.Range(0, steps + 1).Select(k => { float y = from + (to - from) * k / steps; return on.Front(x(y), y, off); }).ToArray());

    Vector2[] Circle(int sides) => Enumerable.Range(0, Few(sides)).Select(k => V(MathF.Cos(k * MathF.Tau / Few(sides)), MathF.Sin(k * MathF.Tau / Few(sides)))).ToArray();

    /// <summary>A sleeve, from the shoulder down. s: on which side.</summary>
    void Sleeve(int s, float reach, float low, float wide, float thick, float cuff = 0.8f, bool caps = true)
    {
        var way = Smooth(5, V(s * 0.15f, -0.176f, 0f), V(s * (reach - 0.03f), -0.196f, 0f), V(s * reach, -0.28f, 0f), V(s * (reach + 0.006f), (low - 0.28f) / 2f, 0.004f), V(s * (reach + 0.002f), low, -0.01f));
        Vector3 At(float t) { float q = Math.Clamp(t, 0f, 1f) * (way.Length - 1); int i = Math.Min((int)q, way.Length - 2); return Vector3.Lerp(way[i], way[i + 1], q - i); }
        Loft(Circle(14), 14, t => { var along = Vector3.Normalize(At(t + 0.06f) - At(t - 0.06f)); float k = (1f + (cuff - 1f) * t) * (1f + 0.045f * MathF.Sin(t * 23f + s)); return (At(t), V(-along.Y, along.X, 0f) * (wide * k), Z * (thick * k)); }, caps);
    }

    /// <summary>A hanger of wood on a bar that runs through (0, 0, 0). Its shoulders are 0.066 lower.</summary>
    void ClothesHanger(Vector4 wood)
    {
        Fine(() => { On(Mat.Steel, Plated); Pipe(0.0022f, 7, false, Smooth(3, V(0f, -0.07f, 0f), V(0f, -0.042f, 0f), V(0.012f, -0.024f, 0f), V(0.0186f, -0.003f, 0f), V(0.0135f, 0.0112f, 0f), V(0f, 0.0162f, 0f), V(-0.0135f, 0.0112f, 0f), V(-0.0186f, -0.003f, 0f), V(-0.0176f, -0.0105f, 0f))); });
        On(Mat.Wood, wood); foreach (int s in Two) { Strip(V(0f, -0.066f, 0f), V(s * 0.176f, -0.141f, 0f), 0.012f, 0.02f, 0.004f); Fine(() => m.Ball(P(s * 0.176f, -0.141f, 0f), 0.0086f, 10, 7)); }
    }

    static readonly Vector4 Braid = Rgb(222, 170, 66, 1.5f), Satin = Rgb(238, 176, 182, 1.5f);

    void PrincesJacket(Vector4 cloth)
    {
        ClothesHanger(Beech); On(Mat.Cloth, cloth); var body = Sew(2f, 0.7f, 16, true, 0f, new(-0.73f, 0.2f, 0.042f, 0.008f), new(-0.6f, 0.186f, 0.041f, 0.004f), new(-0.47f, 0.17f, 0.038f), new(-0.33f, 0.186f, 0.042f), new(-0.21f, 0.198f, 0.035f), new(-0.138f, 0.186f, 0.026f), new(-0.09f, 0.068f, 0.027f));
        foreach (int s in Two) Sleeve(s, 0.222f, -0.65f, 0.055f, 0.03f);
        On(Mat.Cloth, Dim(cloth, 0.8f)); Sew(0f, 0f, 3, true, 0f, new(-0.098f, 0.07f, 0.031f), new(-0.052f, 0.058f, 0.03f));
        On(Mat.Cloth, Braid);
        foreach (int s in Two)
        {
            Loft(Circle(14), 1, t => (V(s * 0.2242f, -0.656f + 0.05f * t, -0.0098f + 0.0015f * t), X * 0.0475f, Z * 0.0268f), false);
            In(Roll(-19f * s) * Move(s * 0.17f, -0.121f, 0f), () => Lump(V(0f, 0f, 0f), V(0.046f, 0.0085f, 0.036f), 0f, 0f, 18));
            Fine(() => { for (int k = 0; k < 13; k++) { float a = (k / 12f - 0.5f) * 2.7f; var at = V(s * (0.17f + 0.0415f * MathF.Cos(a)), -0.124f - 0.0145f * MathF.Cos(a), 0.034f * MathF.Sin(a)); Bar(at, at + V(s * 0.004f, -0.034f - 0.004f * R(k, 611), 0f), 0.0021f, 5); } });
        }
        Fine(() =>
        {
            Sew(0f, 0f, 1, false, 0f, new(-0.057f, 0.0605f, 0.0322f), new(-0.05f, 0.0592f, 0.0318f)); Sew(2f, 0.7f, 1, false, 0f, new(-0.7306f, 0.2022f, 0.0442f, 0.008f), new(-0.717f, 0.2018f, 0.0442f, 0.008f)); Ribbon(body, 0.012f, -0.1f, -0.725f, _ => 0f, 18);
            for (int k = 0; k < 7; k++) { float y = -0.165f - 0.069f * k, w = 0.086f - 0.0055f * k; Pipe(0.0024f, 6, false, Enumerable.Range(0, 13).Select(i => { float f = i / 6f - 1f; return body.Front(f * w, y - 0.012f * MathF.Sin(MathF.Abs(f) * MathF.PI), 0.0022f); }).ToArray()); On(Mat.Steel, Golden); foreach (float x in new[] { -w, 0f, w }) m.Ball(P(body.Front(x, y, 0.004f)), 0.0078f, 12, 8); On(Mat.Cloth, Braid); }
        });
    }

    /// <summary>Tight above, and then three layers of tulle, each a little shorter than the one under it.</summary>
    void SwanDress(Vector4 cloth, Vector4 sash, float longer, int seed)
    {
        ClothesHanger(Beech); On(Mat.Cloth, cloth); var top = Sew(1f, seed, 10, true, 0f, new(-0.47f, 0.112f, 0.027f), new(-0.4f, 0.117f, 0.029f), new(-0.3f, 0.143f, 0.035f), new(-0.236f, 0.15f, 0.031f), new(-0.212f, 0.149f, 0.027f));
        for (int k = Rough ? 2 : 0; k < 3; k++) { float hem = -0.98f - longer + (Rough ? 0f : 0.065f * k), o = 0.0055f * k; On(Mat.Cloth, Dim(cloth, 0.9f + 0.05f * k)); Sew(3.5f, seed * 1.7f, 12, k == 0, 0.013f, new(hem, 0.222f + o, 0.032f + o, 0.021f), new((hem - 0.56f) / 2f - 0.04f, 0.196f + o, 0.034f + o, 0.013f), new(-0.56f, 0.15f + o, 0.032f + o, 0.003f), new(-0.456f, 0.113f + 0.3f * o, 0.0276f + 0.3f * o)); }
        On(Mat.Cloth, sash); Sew(0f, 0f, 2, false, 0f, new(-0.482f, 0.1215f, 0.0345f), new(-0.446f, 0.1168f, 0.0325f));
        Fine(() =>
        {
            foreach (int s in Two) { Lump(V(s * 0.024f, -0.462f, -0.04f), V(0.023f, 0.0135f, 0.006f), 0f, s * 12f, 14); Band(X, 0.016f, 0.0014f, false, Smooth(4, V(s * 0.004f, -0.466f, -0.042f), V(s * 0.012f, -0.52f, -0.048f), V(s * 0.022f, -0.6f, -0.062f), V(s * 0.02f, -0.69f, -0.07f))); } Lump(V(0f, -0.462f, -0.043f), V(0.007f, 0.009f, 0.006f), 0f, 0f, 10);
            // The lacing down the front, and feathers along the edge
            Pipe(0.0013f, 5, false, Enumerable.Range(0, 11).Select(k => top.Front(k % 2 == 0 ? -0.02f : 0.02f, -0.25f - 0.0175f * k, 0.0016f)).ToArray()); Pipe(0.0013f, 5, false, Enumerable.Range(0, 11).Select(k => top.Front(k % 2 == 0 ? 0.02f : -0.02f, -0.25f - 0.0175f * k, 0.0022f)).ToArray());
            On(Mat.Cloth, Dim(cloth, 1.04f)); for (int k = 0; k < 24; k++) { float a = (k + 0.5f) * MathF.Tau / 24f; Lump(V(0.147f * MathF.Cos(a), -0.214f - 0.006f * R(seed, k), 0.028f * MathF.Sin(a)), V(0.0125f, 0.0165f, 0.0042f), 0f, 90f - a * 180f / MathF.PI + 40f * (R(seed + 9, k) - 0.5f), 10); }
        });
        On(Mat.Cloth, sash); foreach (int s in Two) Band(X, 0.013f, 0.0016f, false, Smooth(Rough ? 1 : 4, V(s * 0.1f, -0.226f, -0.03f), V(s * 0.097f, -0.135f, -0.015f), V(s * 0.095f, -0.0952f, 0f), V(s * 0.097f, -0.135f, 0.015f), V(s * 0.1f, -0.226f, 0.03f)));
    }

    void KingsCape()
    {
        var fur = Rgb(244, 241, 234, 0.4f); ClothesHanger(Beech); On(Mat.Cloth, Rgb(150, 18, 34, 1.2f)); var body = Sew(3f, 2.1f, 15, true, 0f, new(-1.2f, 0.236f, 0.036f, 0.026f), new(-0.8f, 0.224f, 0.036f, 0.018f), new(-0.42f, 0.208f, 0.036f, 0.008f), new(-0.2f, 0.198f, 0.034f, 0.001f), new(-0.138f, 0.18f, 0.028f), new(-0.09f, 0.072f, 0.027f));
        On(Mat.Cloth, fur); Sew(3f, 2.1f, 3, true, 0f, new(-1.216f, 0.236f, 0.035f, 0.026f), new(-1.2f, 0.243f, 0.043f, 0.026f), new(-1.155f, 0.2425f, 0.043f, 0.0252f), new(-1.143f, 0.236f, 0.036f, 0.0248f));
        var collar = Sew(1f, 0f, 9, true, 0f, new(-0.272f, 0.19f, 0.03f), new(-0.284f, 0.214f, 0.047f), new(-0.255f, 0.226f, 0.054f), new(-0.19f, 0.216f, 0.05f), new(-0.13f, 0.186f, 0.042f), new(-0.082f, 0.082f, 0.036f), new(-0.066f, 0.066f, 0.031f));
        foreach (int s in Two) Ribbon(body, 0.034f, -0.25f, -1.16f, _ => s * 0.0185f, Rough ? 5 : 26, 0.0055f, 0.008f);
        Fine(() =>
        {
            On(Mat.Cloth, Rgb(24, 22, 24)); void Tail(Vector3 at, float lean) => Lump(at, V(0.0042f, 0.0115f, 0.0026f), 0f, lean, 8);
            for (int k = 0; k < 15; k++) { float x = -0.178f + 0.0255f * k, y = k % 2 == 0 ? -0.238f : -0.176f; if (MathF.Abs(x) > 0.015f) Tail(collar.Front(x, y - 0.006f * R(k, 612), 0.0002f), 0f); }
            for (int k = 0; k < 9; k++) foreach (int s in Two) Tail(body.Front(s * (0.0185f + (k % 2 == 0 ? 0.006f : -0.006f)), -0.32f - 0.096f * k, 0.0098f), 0f);
            On(Mat.Steel, Golden); foreach (int s in Two) Turned(collar.Front(s * 0.036f, -0.118f, 0.001f), -Z, 14, V(0f, 0f), V(0.0125f, 0f), V(0.0125f, 0.002f), V(0.008f, 0.005f), V(0f, 0.006f)); Cable(0.0018f, 6, collar.Front(-0.036f, -0.118f, 0.006f), collar.Front(-0.015f, -0.142f, 0.006f), collar.Front(0.015f, -0.142f, 0.006f), collar.Front(0.036f, -0.118f, 0.006f));
        });
    }

    /// <summary>The whole duck, but for the head: that is always lost.</summary>
    void DuckSuit()
    {
        var down = Rgb(248, 204, 58, 0.6f); var feet = Rgb(232, 112, 26, 0.7f); ClothesHanger(Beech); On(Mat.Cloth, down); var body = Sew(2f, 1.3f, 18, false, 0f, new(-0.8f, 0.11f, 0.034f), new(-0.75f, 0.182f, 0.052f, 0.002f), new(-0.58f, 0.212f, 0.066f, 0.004f), new(-0.4f, 0.204f, 0.06f, 0.003f), new(-0.24f, 0.196f, 0.044f), new(-0.14f, 0.184f, 0.03f), new(-0.09f, 0.07f, 0.028f));
        foreach (int s in Two)
        {
            On(Mat.Cloth, down); Loft(Circle(14), 8, t => (V(s * (0.092f + 0.012f * t), -0.72f - 0.4f * t, 0.004f * MathF.Sin(t * 6f + s)), X * (0.082f - 0.026f * t + 0.004f * MathF.Sin(t * 17f)), Z * (0.046f - 0.012f * t)));
            // Wings: a wide sleeve that ends in three feathers
            Sleeve(s, 0.226f, -0.5f, 0.066f, 0.026f, 1.05f); for (int k = 0; k < 3; k++) In(Roll(s * (k - 1) * 13f) * Move(s * (0.228f + (k - 1) * 0.036f), -0.505f, -0.01f + 0.004f * k), () => Lump(V(0f, -0.045f, 0f), V(0.03f, 0.075f - 0.008f * k, 0.013f), 0f, 0f, 14));
            On(Mat.Cloth, feet); Loft(Circle(14), 2, t => (V(s * 0.104f, -1.105f - 0.03f * t, 0.001f), X * 0.0605f, Z * 0.0385f));
            In(Move(s * 0.104f, -1.13f, 0f), () => Upright([V(-0.03f, 0f), V(-0.074f, -0.118f), V(-0.062f, -0.134f), V(-0.034f, -0.122f), V(-0.012f, -0.15f), V(0.012f, -0.15f), V(0.034f, -0.122f), V(0.062f, -0.134f), V(0.074f, -0.118f), V(0.03f, 0f)], -0.012f, 0.012f, 0.005f));
        }
        On(Mat.Cloth, Rgb(252, 236, 176, 0.6f)); int grid = Rough ? 4 : 14; m.Sheet(grid, grid, (u, v) => { float a = 2f * u - 1f, b = 2f * v - 1f, x = a * MathF.Sqrt(1f - b * b / 2f), y = b * MathF.Sqrt(1f - a * a / 2f), q = x * x + y * y; return P(body.Front(0.118f * x, -0.5f + 0.19f * y, 0.0052f - 0.0046f * q * q * q)); }, V(1f, 1f), D(-Z));
        Fine(() => { On(Mat.Steel, Silver); Ribbon(body, 0.007f, -0.1f, -0.3f, _ => 0f, 8, 0.0014f); Panel(0f, -0.312f, 0.007f, 0.022f, 0.003f, body.Front(0f, -0.312f).Z - 0.003f, body.Front(0f, -0.312f).Z - 0.001f, 0.0005f); });
    }

    void GarmentBag()
    {
        ClothesHanger(Beech); On(Mat.Cloth, Rgb(46, 50, 62, 0.8f)); var bag = Sew(2.5f, 0.4f, 16, false, 0f, new(-1.13f, 0.02f, 0.004f), new(-1.13f, 0.222f, 0.026f, 0.003f), new(-0.95f, 0.226f, 0.032f, 0.006f), new(-0.55f, 0.226f, 0.036f, 0.005f), new(-0.24f, 0.224f, 0.036f, 0.002f), new(-0.138f, 0.19f, 0.028f), new(-0.086f, 0.05f, 0.02f), new(-0.079f, 0.014f, 0.008f));
        On(Mat.Cloth, Rgb(24, 26, 32)); Ribbon(bag, 0.026f, -0.1f, -1.1f, _ => 0f, Rough ? 4 : 18, 0.0006f);
        Fine(() =>
        {
            On(Mat.Steel, Silver); Ribbon(bag, 0.006f, -0.1f, -1.1f, _ => 0f, 18, 0.0016f); var pull = bag.Front(0f, -0.19f, 0.003f); Panel(0f, pull.Y - 0.012f, 0.007f, 0.026f, 0.003f, pull.Z - 0.0025f, pull.Z, 0.0006f);
            var card = bag.Front(0.112f, -0.34f, 0.002f); In(Turn(-7f) * Move(card.X, card.Y, card.Z - 0.004f), () => { On(Mat.Paint, Rgb(214, 218, 224, 1.6f)); Panel(0f, 0f, 0.108f, 0.072f, 0.004f, -0.0015f, 0.004f, 0.0005f); Front("s costume", 0f, 0f, -0.0022f, 0.098f); });
        });
    }

    /// <summary>A shoe for dancing on the tips of one's toes, hung up by its ribbons.</summary>
    void PointeShoe(float x, float z, float low, float turn)
    {
        (float t, float w, float d)[] line = [(0f, 0.01f, 0.012f), (0.05f, 0.023f, 0.025f), (0.28f, 0.0265f, 0.027f), (0.55f, 0.0325f, 0.0235f), (0.8f, 0.0315f, 0.02f), (0.95f, 0.025f, 0.0165f), (1f, 0.019f, 0.0125f)];
        (float w, float d) At(float t) { int i = 0; while (i < line.Length - 2 && line[i + 1].t < t) i++; float f = Math.Clamp((t - line[i].t) / (line[i + 1].t - line[i].t), 0f, 1f); f = i is 0 or 5 ? MathF.Sqrt(f) : f * f * (3f - 2f * f); return (line[i].w + (line[i + 1].w - line[i].w) * f, line[i].d + (line[i + 1].d - line[i].d) * f); }
        In(Turn(turn) * Move(x, low, z), () =>
        {
            On(Mat.Cloth, Satin); Loft(Circle(16), 18, t => { var (w, d) = At(t); return (V(0f, 0.225f * (1f - t), 0.012f * MathF.Sin(t * 3f)), X * w, Z * d); });
            On(Mat.Cloth, Rgb(196, 140, 128, 0.5f)); m.Sheet(Few(20), Rough ? 1 : 3, (u, v) => { float a = u * MathF.Tau, q = 1f - v, y = 0.148f + 0.056f * q * MathF.Sin(a), px = 0.0178f * q * MathF.Cos(a) * (1f - 0.25f * MathF.Sin(a)); float t = 1f - y / 0.225f; var (w, d) = At(t); return P(px, y, 0.012f * MathF.Sin(t * 3f) - d * MathF.Sqrt(MathF.Max(0.02f, 1f - px * px / (w * w))) - 0.0008f); }, V(1f, 1f), D(-Z));
            Fine(() => { On(Mat.Cloth, Rgb(226, 160, 164, 1.2f)); Pipe(0.0016f, 6, true, Enumerable.Range(0, 24).Select(k => { float a = k * MathF.Tau / 24f, y = 0.148f + 0.057f * MathF.Sin(a), px = 0.0182f * MathF.Cos(a) * (1f - 0.25f * MathF.Sin(a)), t = 1f - y / 0.225f; var (w, d) = At(t); return V(px, y, 0.012f * MathF.Sin(t * 3f) - d * MathF.Sqrt(MathF.Max(0.02f, 1f - px * px / (w * w))) - 0.001f); }).ToArray()); });
        });
    }

    /// <summary>The rail, and on it, turned a little towards whoever comes along: the prince, the swans, the king, the duck.</summary>
    void Costumes()
    {
        const float bar = 1.66f; var white = Rgb(244, 244, 240, 0.8f); var ice = Rgb(150, 178, 214, 1.4f);
        foreach (int s in Two) { Castor(s * 0.78f, -0.22f, s * 40f, false, 0.7f); Castor(s * 0.78f, 0.22f, s * 70f, true, 0.7f); On(Mat.Steel, Chrome); Bar(V(s * 0.78f, 0.115f, -0.24f), V(s * 0.78f, 0.115f, 0.24f), 0.014f, 10); Bar(V(s * 0.78f, 0.115f, 0f), V(s * 0.78f, bar, 0f), 0.014f, 10); } On(Mat.Steel, Chrome); Bar(V(-0.8f, bar, 0f), V(0.8f, bar, 0f), 0.014f, 12); Bar(V(-0.78f, 0.13f, 0f), V(0.78f, 0.13f, 0f), 0.011f, 10);
        Action[] all = [() => PrincesJacket(Rgb(30, 58, 150, 0.9f)), () => SwanDress(white, ice, 0.02f, 3), KingsCape, () => SwanDress(Rgb(27, 28, 35, 0.9f), Rgb(150, 24, 48, 1.4f), 0.08f, 5), DuckSuit, () => SwanDress(white, ice, -0.06f, 8), GarmentBag];
        for (int k = 0; k < all.Length; k++) { int n = k; In(Turn(65f + 7f * (R(k, 7) - 0.5f)) * Move(-0.575f + 0.19f * k, bar, 0f), () => all[n]()); }
        In(Turn(58f) * Move(0.695f, bar, 0f), () => ClothesHanger(Maple));
        // Shoes for dancing, over the end of the rail
        On(Mat.Cloth, Satin); foreach (int s in Two) Band(X, 0.017f, 0.0014f, false, Smooth(Rough ? 1 : 4, V(-0.728f + s * 0.009f, bar + 0.0148f, 0f), V(-0.728f + s * 0.0095f, bar + 0.0092f, s * 0.0118f), V(-0.728f + s * 0.01f, bar - 0.004f, s * 0.0152f), V(-0.728f + s * 0.011f, 1.5f, s * 0.016f), V(-0.728f + s * 0.012f, 1.395f - 0.035f * (s + 1), s * 0.018f)));
        PointeShoe(-0.74f, -0.018f, 1.18f, 24f); PointeShoe(-0.7125f, 0.022f, 1.11f, -160f);
    }
}
