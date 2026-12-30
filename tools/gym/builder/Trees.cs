using System.Numerics;
using SkiaSharp;

/// <summary>What grows outside, as pictures to cut out: branches for the near trees, whole trees for those far off.</summary>
static class Trees
{
    public const int BranchW = 1000, BranchH = 440;

    /// <summary>All of it in one picture. Under what is cut away the colours go on, so that small sizes have no dark edge.</summary>
    public static void Make(Atlas atlas, Action<string, int, int, Action<SKCanvas, float, float>> add)
    {
        for (int i = 0; i < 3; i++) { int seed = i; add("branch " + i, BranchW, BranchH, (c, w, h) => Branch(c, w, h, 11 + seed * 7, -0.12f + 0.3f * seed)); }
        add("bush", 900, BranchH, (c, w, h) => { for (int k = 0; k < 11; k++) Bare(c, w * (0.21f + 0.058f * k), h - 6f, -MathF.PI / 2f + (k - 5f) * 0.07f, h * (0.22f + 0.045f * (k % 3)), 5f, 70 + k, 3, new SKColor(84, 46, 42)); });
        var branches = Enumerable.Range(0, 3).Select(i => { var b = new SKBitmap(new SKImageInfo(BranchW, BranchH, SKColorType.Rgba8888, SKAlphaType.Premul)); using var c = new SKCanvas(b); c.Clear(SKColors.Transparent); Branch(c, BranchW, BranchH, 40 + i * 7, -0.1f + 0.22f * i); return SKImage.FromBitmap(b); }).ToArray();
        for (int i = 0; i < 3; i++) { int seed = i; add("spruce " + i, 480, 960, (c, w, h) => Spruce(c, w, h, 100 + seed, branches)); }
        add("birch", 480, 960, (c, w, h) => { c.Save(); c.Translate(w * 0.5f, h); c.Scale(0.87f); c.Translate(-w * 0.5f, -h); Bare(c, w * 0.46f, h - 4f, -MathF.PI / 2f - 0.03f, h * 0.37f, 13f, 12, 6, new SKColor(74, 64, 68), true); Bare(c, w * 0.55f, h - 4f, -MathF.PI / 2f + 0.03f, h * 0.28f, 9f, 9, 6, new SKColor(74, 64, 68), true); c.Restore(); });
        _ = atlas;
    }

    /// <summary>The colours of what is there, spread over what is not.</summary>
    public static Img Spread(Img p)
    {
        var own = p.Each((_, _, c) => new Vector4(c.X * c.W, c.Y * c.W, c.Z * c.W, c.W)); Img near = own.Blur(2), wide = own.Blur(14);
        return p.Each((x, y, c) =>
        {
            Vector4 n = near[x, y], f = wide[x, y]; var a = n.W > 0.02f ? new Vector3(n.X, n.Y, n.Z) / n.W : f.W > 1e-4f ? new Vector3(f.X, f.Y, f.Z) / f.W : new Vector3(0.05f, 0.07f, 0.06f);
            return new Vector4(Vector3.Lerp(a, new Vector3(c.X, c.Y, c.Z), Math.Clamp(c.W * 1.5f, 0f, 1f)), c.W);
        });
    }

    /// <summary>Ice flowers on a window pane: feathers that have grown up from its lower edge, thick at the bottom. The right side goes on at the left.</summary>
    public static Img Frost(int w, int h)
    {
        using var made = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul)); using var c = new SKCanvas(made); c.Clear(SKColors.Black); var random = new Random(77); float R() => random.NextSingle();
        using var pen = new SKPaint { IsAntialias = true, IsStroke = true, StrokeCap = SKStrokeCap.Round, BlendMode = SKBlendMode.Plus };
        void Line(Vector2 a, Vector2 b, float thick, float strong) { byte v = (byte)(255f * strong); pen.StrokeWidth = thick; pen.Color = new SKColor(v, v, v); for (int k = -1; k <= 1; k++) if (MathF.Max(a.X, b.X) + k * w > -4f && MathF.Min(a.X, b.X) + k * w < w + 4f) c.DrawLine(a.X + k * w, a.Y, b.X + k * w, b.Y, pen); }
        void Feather(Vector2 at, float way, float length, float thick, int level, float strong)
        {
            int steps = Math.Max(4, (int)(length / (level > 1 ? 8f : 5f))); float bend = (R() - 0.5f) * (level > 1 ? 1.3f : 0.4f) / steps, own = 0.75f + 0.4f * R();
            for (int k = 0; k < steps; k++)
            {
                float t = k / (float)steps; way += bend; var to = at + Way(way) * (length / steps); Line(at, to, MathF.Max(0.8f, thick * (1f - 0.75f * t)), strong * (1f - 0.35f * t)); at = to; if (level == 0) continue;
                foreach (int s in new[] { -1, 1 }) { float l = length * 0.36f * own * MathF.Min(1f, t * 5f + 0.25f) * MathF.Pow(1f - t, 0.8f) * (0.55f + 0.6f * R()); if (l > 5f) Feather(at, way + s * (0.86f + 0.22f * R()), l, thick * 0.62f, level - 1, strong * 0.86f); }
            }
        }
        for (int k = 0; k < 13; k++) Feather(new((k + 0.9f * R()) / 13f * w, h + 6f), -MathF.PI / 2f + (R() - 0.5f) * 1.3f, h * (0.34f + 0.60f * MathF.Pow(R(), 1.4f)), 2.8f, 2, 0.34f);
        for (int k = 0; k < 46; k++) Feather(new((k + R()) / 46f * w, h + 4f), -MathF.PI / 2f + (R() - 0.5f) * 1.7f, h * (0.10f + 0.20f * R()), 1.9f, 1, 0.36f);
        // Between them thin ice, in plates
        var ferns = Img.From(made, true); var plates = new Img(w, h); var seeds = Enumerable.Range(0, 420).Select(_ => (x: R() * w, y: h - h * 0.62f * MathF.Pow(R(), 1.5f), v: R())).ToArray();
        Parallel.For(0, h, y => { for (int x = 0; x < w; x++) { float near = 1e9f, next = 1e9f, v = 0f; foreach (var s in seeds) { float dx = MathF.Abs(s.x - x); dx = MathF.Min(dx, w - dx); float dy = s.y - y, d = dx * dx + dy * dy; if (d < near) { next = near; near = d; v = s.v; } else if (d < next) next = d; } float edge = MathF.Sqrt(next) - MathF.Sqrt(near), up = (h - y) / (float)h, there = Math.Clamp(1.15f - up * 2.1f - 0.75f * v * MathF.Min(1f, up * 6f), 0f, 1f); plates.P[y * w + x] = new Vector4(there * (0.30f + 0.28f * v + 0.30f * MathF.Exp(-edge / 1.6f)), 0f, 0f, 1f); } });
        return ferns.Each((x, y, f) => { float up = (h - y) / (float)h, v = Math.Clamp(1f - (1f - MathF.Min(1f, f.X)) * (1f - plates[x, y].X), 0f, 1f) * Math.Clamp((1f - up) * 8f, 0f, 1f); return new Vector4(v, v, v, 1f); });
    }

    static Vector2 Way(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));

    /// <summary>A branch of a spruce from above, its foot at the left: twigs on twigs, needles on all of them, and the snow that lies on it.</summary>
    static void Branch(SKCanvas c, float w, float h, int seed, float snow)
    {
        var random = new Random(seed); float R() => random.NextSingle(); var twigs = new List<(Vector2 a, Vector2 b, float size)>();
        Vector2 Stem(float t) => new(w * 0.005f + t * w * 0.965f, h / 2f + MathF.Sin(t * 2.6f + seed) * h * 0.03f);
        for (int k = 0; k < 27; k++) foreach (int s in new[] { -1, 1 })
        {
            float t = 0.02f + 0.94f * (k + 0.5f * (s + 1) * 0.6f) / 27f, wide = MathF.Min(1f, t / 0.2f + 0.42f) * (1f - 0.84f * t), length = h * 0.485f * wide * (0.82f + 0.26f * R()), turn = s * ((60f - 24f * t + 14f * (R() - 0.5f)) * MathF.PI / 180f);
            Vector2 a = Stem(t), d = Way(turn), b = a + d * length; twigs.Add((a, b, 1f)); int m = Math.Max(1, (int)(length / 30f));
            for (int j = 0; j < m; j++) foreach (int s2 in new[] { -1, 1 }) { float at = (j + 0.6f + 0.3f * (s2 + 1)) / (m + 0.6f), l = length * 0.36f * (1f - 0.72f * at) * (0.7f + 0.55f * R()); if (l < 9f) continue; var from = Vector2.Lerp(a, b, at); twigs.Add((from, from + Way(turn + s2 * (0.72f + 0.2f * R())) * l, 0.75f)); }
        }
        for (int k = 0; k < 16; k++) twigs.Add((Stem(k / 16f), Stem((k + 1) / 16f), 1.25f));
        using var pen = new SKPaint { IsAntialias = true, IsStroke = true, StrokeCap = SKStrokeCap.Round };
        void Line(Vector2 a, Vector2 b, float width, SKColor color) { pen.StrokeWidth = width; pen.Color = color; c.DrawLine(a.X, a.Y, b.X, b.Y, pen); }
        foreach (var (a, b, size) in twigs) Line(a, b, 2.6f * size, new SKColor(62, 46, 34));
        void Needles(float every, float light)
        {
            foreach (var (a, b, size) in twigs)
            {
                float length = (b - a).Length(), turn = MathF.Atan2(b.Y - a.Y, b.X - a.X);
                for (float t = R() * every; t < length + 3f; t += every * (0.6f + 0.8f * R())) foreach (int s in new[] { -1, 1 })
                {
                    float l = (6.5f + 4.5f * R()) * (0.75f + 0.25f * size) * (1f - 0.35f * t / (length + 3f)), k = light * (0.55f + 0.75f * R()), brown = R() < 0.04f ? 1f : 0f; var from = a + (b - a) * MathF.Min(1f, t / length);
                    Line(from, from + Way(turn + s * (0.55f + 0.35f * R())) * l, 1.25f, new SKColor((byte)Math.Clamp((34f + 34f * brown) * k, 0f, 255f), (byte)Math.Clamp((62f - 14f * brown) * k, 0f, 255f), (byte)Math.Clamp((44f - 16f * brown) * k, 0f, 255f)));
                }
            }
        }
        Needles(2.4f, 0.62f); Needles(3.2f, 1.25f);
        // Snow: lumps along the twigs, their shaded side first
        var lumps = new List<(Vector2 at, float r)>();
        foreach (var (a, b, size) in twigs)
        {
            float length = (b - a).Length(), phase = R() * 9f;
            for (float t = 0f; t < length; t += 3f) { float k = MathF.Sin(t * 0.11f + phase) + 0.6f * MathF.Sin(t * 0.043f + phase * 2.1f) + 0.9f * (R() - 0.5f), r = (k * 0.5f + snow) * 6.2f * size * (1f - 0.4f * t / length); if (r > 1.1f) lumps.Add((Vector2.Lerp(a, b, t / length) + new Vector2(R() - 0.5f, R() - 0.5f) * 3.5f, r)); }
        }
        using var ink = new SKPaint { IsAntialias = true };
        ink.Color = new SKColor(118, 134, 164); foreach (var (at, r) in lumps) c.DrawCircle(at.X + 1.4f, at.Y + 1.9f, r + 0.6f, ink);
        foreach (var (at, r) in lumps) { byte v = (byte)(206f + 40f * R()); ink.Color = new SKColor((byte)(v * 0.955f), (byte)(v * 0.98f), v); c.DrawCircle(at.X, at.Y, r, ink); }
        // And needles that stick out of it
        foreach (var (a, b, size) in twigs) { if (R() > 0.5f) continue; float turn = MathF.Atan2(b.Y - a.Y, b.X - a.X); for (int k = 0; k < 3; k++) { var from = Vector2.Lerp(a, b, 0.2f + 0.8f * R()); Line(from, from + Way(turn + (R() - 0.5f) * 1.6f) * (7f + 5f * R()), 1.2f, new SKColor(30, 52, 38)); } _ = size; }
    }

    /// <summary>A whole spruce from the side, made of its branches: those behind first, the lower ones before the upper ones that lie on them.</summary>
    static void Spruce(SKCanvas c, float w, float h, int seed, SKImage[] branches)
    {
        var random = new Random(seed); float R() => random.NextSingle(); float x = w / 2f; using (var bark = new SKPaint { Color = new SKColor(48, 38, 32), IsAntialias = true }) { using var trunk = new SKPath(); trunk.MoveTo(x - 9f, h); trunk.LineTo(x - 1f, 8f); trunk.LineTo(x + 1f, 8f); trunk.LineTo(x + 9f, h); trunk.Close(); c.DrawPath(trunk, bark); }
        var all = new List<(float depth, float y, float turn, float length, int which)>(); const int whorls = 34;
        for (int k = 0; k < whorls; k++) { float t = (k + 0.4f) / whorls, y = h * (0.012f + 0.93f * t), length = w * 0.475f * (0.05f + 0.95f * MathF.Pow(t, 0.84f)); for (int j = 0; j < 9; j++) { float a = MathF.Tau * (j + 0.9f * R()) / 9f; all.Add((MathF.Sin(a), y + (R() - 0.5f) * 14f, a, length * (0.8f + 0.3f * R()), random.Next(branches.Length))); } }
        foreach (int layer in new[] { -1, 0, 1 }) foreach (var b in all.Where(b => (b.depth < -0.35f ? -1 : b.depth > 0.35f ? 1 : 0) == layer).OrderByDescending(b => b.y))
        {
            float t = b.y / h, across = MathF.Cos(b.turn) * b.length, down = b.length * (0.10f + 0.24f * t) + b.depth * b.length * 0.20f, shown = MathF.Max(0.34f * b.length, MathF.Sqrt(across * across + down * down)), light = layer < 0 ? 0.42f : layer == 0 ? 0.72f : 1f;
            c.Save(); c.Translate(x, b.y); c.RotateRadians(MathF.Atan2(down, across)); c.Scale(shown / BranchW, b.length / BranchW * (0.62f + 0.25f * MathF.Abs(b.depth)));
            using var paint = new SKPaint { ColorFilter = SKColorFilter.CreateColorMatrix([light, 0f, 0f, 0f, 0f, 0f, light, 0f, 0f, 0f, 0f, 0f, light * 1.04f, 0f, 0f, 0f, 0f, 0f, 1f, 0f]) }; c.DrawImage(branches[b.which], 0f, -BranchH / 2f, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), paint); c.Restore();
        }
    }

    /// <summary>A bare tree in winter: limbs that divide, white bark on the thick ones if it is a birch, snow on what lies flat enough.</summary>
    static void Bare(SKCanvas c, float x, float y, float turn, float length, float width, int seed, int levels, SKColor twig, bool birch = false)
    {
        var random = new Random(seed); float R() => random.NextSingle(); using var pen = new SKPaint { IsAntialias = true, IsStroke = true, StrokeCap = SKStrokeCap.Round };
        void Line(Vector2 a, Vector2 b, float thick, SKColor color) { pen.StrokeWidth = thick; pen.Color = color; c.DrawLine(a.X, a.Y, b.X, b.Y, pen); }
        void Grow(Vector2 at, float way, float long_, float thick, int level)
        {
            const int steps = 7; for (int k = 0; k < steps; k++)
            {
                way += (R() - 0.5f) * 0.17f - 0.025f * MathF.Cos(way) * MathF.Sign(MathF.Sin(way) * -1f) * (level < 3 ? 1f : 0.3f); var to = at + Way(way) * (long_ / steps); float here = MathF.Max(1.05f, thick * (1f - 0.45f * k / steps));
                bool bark = birch && here > 4.2f; float frost = birch && !bark ? Math.Clamp((5.2f - here) / 3.6f, 0f, 1f) * (0.45f + 0.55f * R()) : 0f; Line(at, to, here, bark ? new SKColor(188, 190, 194) : new SKColor((byte)(twig.Red + (196f - twig.Red) * frost), (byte)(twig.Green + (204f - twig.Green) * frost), (byte)(twig.Blue + (220f - twig.Blue) * frost))); if (bark) { Line(at + new Vector2(here * 0.3f, 0f), to + new Vector2(here * 0.3f, 0f), here * 0.38f, new SKColor(128, 130, 140)); if (R() < 0.75f) { var m = Vector2.Lerp(at, to, R()); float l = here * (0.2f + 0.35f * R()); Line(m - new Vector2(l, 0f), m + new Vector2(l * 0.4f, 0f), 2f, new SKColor(38, 34, 36)); } }
                if (MathF.Abs(MathF.Cos(way)) > 0.5f && here is > 1.5f and < 6f && R() < 0.6f) Line(at - new Vector2(0f, here * 0.5f), to - new Vector2(0f, here * 0.5f), MathF.Max(1f, here * 0.55f), new SKColor(214, 222, 238));
                at = to; if (level <= 0) continue;
                int count = level >= 5 ? (k > 1 ? 1 : 0) : birch && level <= 2 && k % 3 == 1 ? 0 : 1; for (int n = 0; n < count; n++) { int s = (k + n) % 2 == 0 ? 1 : -1; Grow(at, way + s * (0.42f + 0.38f * R()), long_ * (0.40f + 0.24f * R()), here * (0.42f + 0.16f * R()), level - 2 + (R() < 0.18f ? 1 : 0)); }
            }
            if (level > 0) Grow(at, way + (R() - 0.5f) * 0.3f, long_ * 0.62f, thick * 0.55f, level - 1);
        }
        Grow(new Vector2(x, y), turn, length, width, levels);
    }
}
