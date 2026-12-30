using System.Numerics;
using System.Text.Json;
using SkiaSharp;

/// <summary>
/// Everything printed, painted or pinned up in the gym. The school, its teams and what they sell are made up.
/// Drawn once ("art"), then only looked up.
/// </summary>
sealed partial class Art
{
    readonly Dictionary<string, float[]> prints, small, signs, leaves;

    sealed class Index
    {
        public Dictionary<string, float[]> prints { get; set; }
        public Dictionary<string, float[]> small { get; set; }
        public Dictionary<string, float[]> signs { get; set; }
        public Dictionary<string, float[]> leaves { get; set; }
    }

    Art(Index index) { prints = index.prints; small = index.small; signs = index.signs; leaves = index.leaves; }

    public static Art Load(string folder) => new(JsonSerializer.Deserialize<Index>(File.ReadAllText(Path.Combine(folder, "art.json"))));

    readonly HashSet<string> used = new();
    /// <summary>What was drawn and then not asked for. Those take room for nothing.</summary>
    public IEnumerable<string> Unused => prints.Keys.Concat(small.Keys).Concat(leaves.Keys).Concat(signs.Keys).Where(n => !used.Contains(n)).Order();

    Vector4 Uv(Dictionary<string, float[]> all, string name) { lock (used) used.Add(name); var p = all.TryGetValue(name, out var v) ? v : throw new KeyNotFoundException("no picture " + name); return new Vector4(p[0], p[1], p[2], p[3]); }
    public Vector4 Print(string name) => Uv(prints, name);
    /// <summary>How wide it is for its height.</summary>
    public float PrintAspect(string name) => prints[name][4];
    public Vector4 Small(string name) => Uv(small, name);
    public float SmallAspect(string name) => small[name][4];
    /// <summary>Of what grows outside (Trees).</summary>
    public Vector4 Leaf(string name) => Uv(leaves, name);
    public Vector4 Sign(string name) => Uv(signs, name);
    public float SignAspect(string name) => signs[name][4];

    public static void Make(string folder)
    {
        Directory.CreateDirectory(folder);
        var index = new Index { prints = new(), small = new(), signs = new(), leaves = new() };
        void Fill(Atlas atlas, Dictionary<string, float[]> to, string file, Func<Img, Img> after, Action<Action<string, int, int, Action<SKCanvas, float, float>>> list)
        {
            var all = new List<(string name, int w, int h, Action<SKCanvas, float, float> draw)>(); list((name, w, h, draw) => all.Add((name, w, h, draw)));
            foreach (var (name, w, h, draw) in all.OrderByDescending(p => p.h).ThenByDescending(p => p.w)) atlas.Add(name, w, h, draw);
            var picture = atlas.Picture(); if (after != null) picture = after(picture); picture.Save(Path.Combine(folder, file));
            foreach (var (name, _, _, _) in all) { var r = atlas[name]; to[name] = [r.X, r.Y, r.Z, r.W, atlas.Aspect(name)]; }
            Console.WriteLine($"{file}: {all.Count} pictures fill {atlas.Used:0%}");
        }
        // The typefaces are looked up from several threads below: all of them once first
        foreach (var face in new[] { "Anton", "Bangers", "BarlowBold", "BarlowMedium", "Bebas", "Collegiate", "Graduate", "KaushanScript", "Lobster", "Marker", "Pacifico", "RacingSansOne", "Righteous", "SairaCondensed-Bold", "SairaCondensed-Medium", "Slab" }) Atlas.Face(face);
        Parallel.Invoke(
            () => Fill(new Atlas(4096, 4096), index.prints, "print.png", null, add => { Banners(add); Signs1(add); Posters(add); Shop(add); }),
            () => Fill(new Atlas(2048, 4096), index.small, "small.png", null, Small),
            () => { var trees = new Atlas(2048, 2048, true); Fill(trees, index.leaves, "leaf.png", Trees.Spread, add => Trees.Make(trees, add)); },
            () => Trees.Frost(1024, 512).Save(Path.Combine(folder, "frost.png"), true),
            () =>
            {
                var sdf = new Letters(4096, Letters.High); var names = new List<string>();
                void Sign(string name, string text, string face, int h, float spacing = 0f) { sdf.Add(name, text, face, h, spacing); names.Add(name); }
                // One letter to a pad behind the goals, the five D's over the gallery, the teams on the long walls
                foreach (var letter in "DOGEBAL") Sign(letter.ToString(), letter.ToString(), "Graduate", 170);
                Sign("five", "DODGE · DUCK · DIP · DIVE · DODGE", "Graduate", 104, 0.03f); Sign("blue", "BLUE", "Graduate", 128, 0.06f); Sign("red", "RED", "Graduate", 128, 0.06f);
                foreach (string digits in new[] { "7", "12" }) Sign(digits, digits, "Graduate", 120);
                foreach (string word in Stencils) Sign("case " + word, word.ToUpperInvariant(), "SairaCondensed-Bold", 64, 0.06f);
                sdf.Picture().Save(Path.Combine(folder, "letters.png"), true);
                foreach (var n in names) { var r = sdf[n]; index.signs[n] = [r.X, r.Y, r.Z, r.W, sdf.Aspect(n)]; }
            });
        File.WriteAllText(Path.Combine(folder, "art.json"), JsonSerializer.Serialize(index));
    }

    /// <summary>What is sprayed on cases, crates and boxes.</summary>
    public static readonly string[] Stencils = ["sound", "camera", "cables", "lights", "band", "balls", "a-v club"];

    // ---- tools ----

    static SKColor C(uint rgb, float a = 1f) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(a * 255f + 0.5f));
    static SKRect R(float x, float y, float w, float h) => SKRect.Create(x, y, w, h);
    static void Rect(SKCanvas c, float x, float y, float w, float h, SKColor color) { using var p = Atlas.Fill(color); c.DrawRect(x, y, w, h, p); }
    static void Round(SKCanvas c, float x, float y, float w, float h, float r, SKColor color) { using var p = Atlas.Fill(color); c.DrawRoundRect(R(x, y, w, h), r, r, p); }
    static void Frame(SKCanvas c, float x, float y, float w, float h, float r, SKColor color, float width) { using var p = Atlas.Line(color, width); if (r <= 0f) p.StrokeJoin = SKStrokeJoin.Miter; c.DrawRoundRect(R(x, y, w, h), r, r, p); }
    static void Dot(SKCanvas c, float x, float y, float r, SKColor color) { using var p = Atlas.Fill(color); c.DrawCircle(x, y, r, p); }
    static void Hoop(SKCanvas c, float x, float y, float r, SKColor color, float width) { using var p = Atlas.Line(color, width); c.DrawCircle(x, y, r, p); }
    static void Oval(SKCanvas c, float x, float y, float rx, float ry, SKColor color) { using var p = Atlas.Fill(color); c.DrawOval(x, y, rx, ry, p); }
    static void Line(SKCanvas c, float x0, float y0, float x1, float y1, SKColor color, float width) { using var p = Atlas.Line(color, width); c.DrawLine(x0, y0, x1, y1, p); }
    static void Poly(SKCanvas c, SKColor color, params float[] xy) { using var path = new SKPath(); path.MoveTo(xy[0], xy[1]); for (int i = 2; i < xy.Length; i += 2) path.LineTo(xy[i], xy[i + 1]); path.Close(); using var p = Atlas.Fill(color); c.DrawPath(path, p); }
    static void Curve(SKCanvas c, string data, SKColor color, float x, float y, float scale, float stroke = 0f)
    {
        using var path = SKPath.ParseSvgPathData(data); c.Save(); c.Translate(x, y); c.Scale(scale);
        using var p = stroke > 0f ? Atlas.Line(color, stroke) : Atlas.Fill(color); c.DrawPath(path, p); c.Restore();
    }
    static void Down(SKCanvas c, float x, float y, float w, float h, params SKColor[] colors)
    {
        using var shader = SKShader.CreateLinearGradient(new SKPoint(x, y), new SKPoint(x, y + h), colors, SKShaderTileMode.Clamp); using var p = new SKPaint { Shader = shader, IsAntialias = true }; c.DrawRect(x, y, w, h, p);
    }
    static float Text(SKCanvas c, string text, string face, float x, float y, float w, float h, SKColor color, float outline = 0f, SKColor edge = default, SKTextAlign align = SKTextAlign.Center) => Atlas.Text(c, text, face, R(x, y, w, h), color, 0f, align, outline, edge);
    static void Write(SKCanvas c, string text, string face, float x, float y, float size, SKColor color, SKTextAlign align = SKTextAlign.Center) => Atlas.Write(c, text, face, x, y, size, color, align);
    static float Width(string text, string face, float size) { using var f = new SKFont(Atlas.Face(face), size); return f.MeasureText(text); }
    /// <summary>Text leaning to the right, as fast things are written.</summary>
    static void Leaning(SKCanvas c, string text, string face, float x, float y, float w, float h, SKColor color, float lean = 0.2f)
    {
        c.Save(); c.Translate(x + w / 2f, y + h / 2f); c.Skew(-lean, 0f); Text(c, text, face, -w / 2f + h * lean / 2f, -h / 2f, w - h * lean, h, color); c.Restore();
    }
    static void Around(SKCanvas c, string text, string face, float x, float y, float r, float size, SKColor color, float middle, bool below = false)
    {
        // Letter by letter along a circle; the middle of the text at an angle (radians, from the top, clockwise)
        float whole = Width(text, face, size) / r, at = middle - (below ? -whole : whole) / 2f; using var font = new SKFont(Atlas.Face(face), size) { Subpixel = true, Edging = SKFontEdging.Antialias }; using var ink = Atlas.Fill(color);
        foreach (char l in text) { float wide = font.MeasureText(l.ToString()) / r, a = at + (below ? -wide : wide) / 2f; c.Save(); c.Translate(x + MathF.Sin(a) * r, y - MathF.Cos(a) * r); c.RotateRadians(below ? a + MathF.PI : a); c.DrawText(l.ToString(), 0f, 0f, SKTextAlign.Center, font, ink); c.Restore(); at += below ? -wide : wide; }
    }
    static void Grain(SKCanvas c, float w, float h, int seed, float k = 0.4f) { Atlas.Grain(c, w, h, seed, k * 0.32f, 0.006f); Atlas.Grain(c, w, h, seed + 9, k * 0.45f, 0.35f); }
    static void Turned(SKCanvas c, float degrees, float x, float y, Action draw) { c.Save(); c.RotateDegrees(degrees, x, y); draw(); c.Restore(); }

    static readonly SKColor Navy = C(0x223468), Red = C(0x962226), Gold = C(0xd6a42e), Cream = C(0xece5d0), Ink = C(0x1e2026), Paper = C(0xeeece4), Snow = C(0xfbfcfd), Crimson = C(0xc22630), Royal = C(0x2450b4), Green = C(0x1e7844), Sky = C(0x8cc4e0), Rubber = C(0xba2c24);

    /// <summary>The ball: red, with a weave and a seam moulded into it. "brushed": as someone paints it on paper.</summary>
    static void Ball(SKCanvas c, float x, float y, float r, bool brushed = false, SKColor? color = null)
    {
        var skin = color ?? Rubber; var dark = C(0x2c1e1e); var shine = C(0xf4d6c8); Dot(c, x, y, r, skin); Hoop(c, x + r * 0.02f, y - r * 0.01f, r, dark, r * 0.09f); using var lit = Atlas.Line(shine, r * 0.1f);
        if (brushed) { c.DrawArc(R(x - r * 0.66f, y - r * 0.66f, r * 1.32f, r * 1.32f), 190, 62, false, lit); return; }
        c.Save(); using var round = new SKPath(); round.AddCircle(x, y, r * 0.93f); c.ClipPath(round, antialias: true); var weave = new SKColor((byte)(skin.Red * 0.62f), (byte)(skin.Green * 0.5f), (byte)(skin.Blue * 0.55f));
        for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) for (int k = -1; k <= 1; k++) { float cx = x + i * r * 0.42f, cy = y + j * r * 0.42f, d = k * r * 0.11f, l = r * 0.13f; if (((i + j) & 1) == 0) Line(c, cx - l, cy + d, cx + l, cy + d, weave, r * 0.055f); else Line(c, cx + d, cy - l, cx + d, cy + l, weave, r * 0.055f); }
        c.Restore(); Curve(c, "M -0.98 0.12 Q 0 0.42 0.98 0.08", dark, x, y, r, 0.09f); c.DrawArc(R(x - r * 0.72f, y - r * 0.72f, r * 1.44f, r * 1.44f), 195, 50, false, lit);
    }
    /// <summary>A ball that has just come by.</summary>
    static void Flying(SKCanvas c, float x, float y, float r, SKColor trail, bool fromLeft = true) { float s = fromLeft ? -1f : 1f; foreach (int k in new[] { -1, 0, 1 }) Line(c, x + s * r * (1.5f + 0.15f * MathF.Abs(k)), y + k * r * 0.62f, x + s * r * (3f - 0.5f * MathF.Abs(k)), y + k * r * 0.62f, trail, r * 0.17f); Ball(c, x, y, r); }

    /// <summary>The school's duck from the side, 2 s long. y: what it sits on. "band": the colour of its headband.</summary>
    static void Duck(SKCanvas c, float x, float y, float s, SKColor body, SKColor beak, SKColor line, bool left = false, SKColor? band = null, bool drawn = false)
    {
        c.Save(); c.Translate(x, y); c.Scale(left ? -s : s, s); const string shape = "M -1 -0.72 C -0.95 -0.15 -0.45 0 0.05 0 C 0.6 0 0.92 -0.3 0.86 -0.65 C 0.83 -0.9 0.62 -0.95 0.52 -1.06 C 0.78 -1.26 0.72 -1.76 0.3 -1.8 C -0.12 -1.83 -0.3 -1.48 -0.2 -1.2 C -0.14 -1 -0.25 -0.86 -0.45 -0.86 C -0.65 -0.86 -0.82 -0.9 -1 -0.72 Z", bill = "M 0.6 -1.55 C 0.85 -1.62 1.03 -1.48 1.08 -1.38 C 0.98 -1.26 0.78 -1.26 0.6 -1.3 Z";
        Curve(c, shape, body, 0f, 0f, 1f); Curve(c, bill, beak, 0f, 0f, 1f); if (drawn) { Curve(c, shape, line, 0f, 0f, 1f, 0.07f); Curve(c, bill, line, 0f, 0f, 1f, 0.06f); } Curve(c, "M -0.55 -0.62 C -0.3 -0.8 0.15 -0.76 0.32 -0.56 C 0.15 -0.26 -0.3 -0.26 -0.55 -0.62 Z", line, 0f, 0f, 1f, 0.055f);
        if (band is { } cloth) { Curve(c, "M -0.13 -1.63 C 0.1 -1.75 0.45 -1.76 0.66 -1.68 L 0.68 -1.56 C 0.45 -1.64 0.1 -1.62 -0.2 -1.48 Z", cloth, 0f, 0f, 1f); Curve(c, "M -0.18 -1.56 L -0.5 -1.72 L -0.44 -1.56 L -0.56 -1.42 Z", cloth, 0f, 0f, 1f); }
        Dot(c, 0.4f, -1.45f, 0.07f, line); c.Restore();
    }

    /// <summary>The badge of the school: its duck, a ball just over it, its name around them.</summary>
    static void Badge(SKCanvas c, float x, float y, float r)
    {
        Dot(c, x, y, r, Navy); Hoop(c, x, y, r * 0.95f, Gold, r * 0.035f); Dot(c, x, y, r * 0.63f, Gold); Dot(c, x, y, r * 0.59f, Cream); c.Save(); using var round = new SKPath(); round.AddCircle(x, y, r * 0.59f); c.ClipPath(round, antialias: true); Rect(c, x - r, y + r * 0.26f, 2f * r, r, Sky); for (int k = 0; k < 3; k++) Line(c, x - r * (0.34f - 0.1f * k), y + r * (0.36f + 0.08f * k), x + r * (0.34f - 0.1f * k), y + r * (0.36f + 0.08f * k), Cream, r * 0.02f); c.Restore();
        Duck(c, x - r * 0.04f, y + r * 0.31f, r * 0.33f, Gold, C(0xd8641e), Ink, false, Crimson); Flying(c, x + r * 0.2f, y - r * 0.42f, r * 0.115f, Navy);
        Around(c, "PUCK CITY SCHOOL", "Graduate", x, y, r * 0.71f, r * 0.165f, Cream, 0f); Around(c, "HOME OF THE DUCKS", "SairaCondensed-Bold", x, y, r * 0.85f, r * 0.15f, Gold, MathF.PI, true);
    }

    /// <summary>Somebody on the court, h tall, standing on y. 0: stands, 1: throws, 2: leans out of the way, 3: ducks, 4: catches, 5: arms up.</summary>
    static void Player(SKCanvas c, float x, float y, float h, SKColor shirt, int pose, bool left = false, SKColor? skin = null)
    {
        var bare = skin ?? C(0xe2b48c); var shorts = C(0x2a2e3a); c.Save(); c.Translate(x, y); c.Scale(left ? -h : h, h);
        void Limb(SKColor color, float w, params float[] p) { using var path = new SKPath(); path.MoveTo(p[0], p[1]); for (int i = 2; i < p.Length; i += 2) path.LineTo(p[i], p[i + 1]); using var pen = Atlas.Line(color, w); c.DrawPath(path, pen); }
        var (hip, neck, head) = pose switch { 2 => ((0.02f, -0.47f), (-0.17f, -0.74f), (-0.25f, -0.88f)), 3 => ((-0.12f, -0.26f), (0.1f, -0.42f), (0.22f, -0.48f)), 1 => ((0f, -0.48f), (-0.03f, -0.79f), (0f, -0.92f)), _ => ((0f, -0.48f), (0f, -0.79f), (0f, -0.92f)) };
        float[][] legs = pose switch { 1 => [[0f, -0.48f, -0.16f, -0.26f, -0.24f, -0.02f], [0f, -0.48f, 0.16f, -0.28f, 0.2f, -0.02f]], 2 => [[0.02f, -0.47f, -0.05f, -0.24f, -0.02f, -0.02f], [0.02f, -0.47f, 0.2f, -0.28f, 0.28f, -0.06f]], 3 => [[-0.12f, -0.26f, 0.12f, -0.26f, 0.04f, -0.02f], [-0.12f, -0.26f, 0f, -0.2f, -0.16f, -0.02f]], _ => [[0f, -0.48f, -0.07f, -0.25f, -0.08f, -0.02f], [0f, -0.48f, 0.08f, -0.25f, 0.1f, -0.02f]] };
        foreach (var leg in legs) { Limb(bare, 0.075f, leg); Limb(shorts, 0.1f, leg[0], leg[1], leg[0] + (leg[2] - leg[0]) * 0.75f, leg[1] + (leg[3] - leg[1]) * 0.75f); Limb(C(0xf0f0ee), 0.07f, leg[4], leg[5], leg[4] + 0.06f, leg[5]); }
        float[][] arms = pose switch { 1 => [[-0.03f, -0.75f, -0.18f, -0.86f, -0.24f, -1.02f], [-0.03f, -0.75f, 0.15f, -0.72f, 0.26f, -0.8f]], 2 => [[-0.17f, -0.72f, -0.34f, -0.66f, -0.44f, -0.76f], [-0.17f, -0.72f, 0.0f, -0.74f, 0.14f, -0.84f]], 3 => [[0.1f, -0.4f, 0.24f, -0.3f, 0.32f, -0.44f], [0.1f, -0.4f, 0.12f, -0.24f, 0.24f, -0.18f]], 4 => [[0f, -0.74f, 0.13f, -0.6f, 0.25f, -0.68f], [0f, -0.74f, 0.1f, -0.54f, 0.23f, -0.56f]], 5 => [[0f, -0.75f, -0.14f, -0.92f, -0.17f, -1.1f], [0f, -0.75f, 0.14f, -0.92f, 0.17f, -1.1f]], _ => [[0f, -0.75f, -0.12f, -0.6f, -0.12f, -0.42f], [0f, -0.75f, 0.12f, -0.6f, 0.12f, -0.42f]] };
        foreach (var arm in arms) Limb(bare, 0.06f, arm); Limb(shirt, 0.17f, hip.Item1, hip.Item2 - 0.05f, neck.Item1, neck.Item2 + 0.04f); foreach (var arm in arms) Limb(shirt, 0.08f, arm[0], arm[1], arm[0] + (arm[2] - arm[0]) * 0.6f, arm[1] + (arm[3] - arm[1]) * 0.6f);
        Dot(c, head.Item1, head.Item2, 0.075f, bare); Curve(c, "M -0.08 0.01 C -0.09 -0.11 0.09 -0.11 0.08 0 C 0.04 -0.05 -0.04 -0.05 -0.08 0.01 Z", C(0x3a2820), head.Item1, head.Item2, 1f); c.Restore();
    }

    /// <summary>The court from above: blue to the left, red to the right.</summary>
    static void Court(SKCanvas c, float x, float y, float w, float h)
    {
        Rect(c, x, y, w, h, C(0xd8b17c)); Rect(c, x, y, w * 0.13f, h, C(0x3c5088)); Rect(c, x + w * 0.87f, y, w * 0.13f, h, C(0xa03c3a)); float t = MathF.Max(1f, w * 0.008f); Line(c, x + w * 0.13f, y, x + w * 0.13f, y + h, Royal, t); Line(c, x + w * 0.87f, y, x + w * 0.87f, y + h, Crimson, t); Line(c, x + w / 2f, y, x + w / 2f, y + h, C(0x6e2090), t * 1.3f); Hoop(c, x + w / 2f, y + h / 2f, h * 0.13f, C(0x6e2090), t); Frame(c, x, y, w, h, 0f, Snow, t);
        for (int k = 0; k < 9; k++) foreach (float at in new[] { 0.32f, 0.68f }) Line(c, x + w * at, y + h * (k + 0.25f) / 9f, x + w * at, y + h * (k + 0.75f) / 9f, at < 0.5f ? Royal : Crimson, t * 0.8f);
    }

    static void Screws(SKCanvas c, float w, float h, float inset, float r = 7f)
    {
        foreach (var (x, y) in new[] { (inset, inset), (w - inset, inset), (inset, h - inset), (w - inset, h - inset) }) { Dot(c, x, y, r, C(0x969692)); Line(c, x - r * 0.6f, y - r * 0.25f, x + r * 0.6f, y + r * 0.25f, C(0x5a5a58), r * 0.35f); }
    }

    /// <summary>Where balls have hit.</summary>
    static void Marks(SKCanvas c, float w, float h, int seed, int count, SKColor color, float size)
    {
        for (int i = 0; i < count; i++) { float x = Model.Random(seed, i) * w, y = h * 0.15f + Model.Random(seed + 1, i) * h * 0.8f, r = size * (1f + 1.3f * Model.Random(seed + 2, i)); using var mark = Atlas.Fill(color.WithAlpha((byte)(6 + 14 * Model.Random(seed + 3, i)))); mark.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, size * 0.4f); c.DrawOval(x, y, r, r * 0.85f, mark); }
    }

    static void Tally(SKCanvas c, float x, float y, int n, SKColor color)
    {
        for (int i = 0; i < n; i++) { int group = i / 5, k = i % 5; float gx = x + group % 2 * 66, gy = y + group / 2 * 56, j = Model.Random(i, (int)x) * 5 - 2; if (k < 4) Line(c, gx + k * 12 + j, gy + j, gx + k * 12 - 2, gy + 40 + j, color, 5); else Line(c, gx - 8, gy + 34, gx + 46, gy + 6, color, 5); }
    }

    /// <summary>One stroke of a wide brush, not quite covering.</summary>
    static void Brush(SKCanvas c, SKColor color, float width, float x0, float y0, float x1, float y1, float x2, float y2)
    {
        using var pen = Atlas.Line(color, width); using var path = new SKPath(); path.MoveTo(x0, y0); path.QuadTo(x1, y1, x2, y2); c.DrawPath(path, pen);
        pen.StrokeWidth = width * 0.4f; using var again = new SKPath(); again.MoveTo(x0 + 12, y0 + width * 0.8f); again.QuadTo(x1, y1 + width, x2 - 20, y2 + width * 0.7f); c.DrawPath(again, pen);
    }

    // ---- banners ----

    static void Banners(Action<string, int, int, Action<SKCanvas, float, float>> add)
    {
        // Felt, 1.7 m x 3 m. The point at the bottom is cut by the model
        void Banner(int n, string heading, SKColor cloth, SKColor border, SKColor title, Action<SKCanvas, float> rest) => add("banner" + n, 540, 936, (c, _, _) =>
        {
            const float w = 240f, h = 416f; c.Scale(2.25f); c.Clear(cloth); using var path = new SKPath(); path.MoveTo(11, 11); path.LineTo(w - 11, 11); path.LineTo(w - 11, 349); path.LineTo(w / 2f, 401); path.LineTo(11, 349); path.Close();
            using (var line = Atlas.Line(border, 8)) { line.StrokeJoin = SKStrokeJoin.Miter; c.DrawPath(path, line); } using (var stitch = Atlas.Line(new SKColor(0, 0, 0, 70), 0.7f)) { stitch.PathEffect = SKPathEffect.CreateDash([3.2f, 1.8f], 0); stitch.StrokeCap = SKStrokeCap.Butt; c.Save(); c.Scale(1f - 11f / w, 1f - 9f / h, w / 2f, 190f); c.DrawPath(path, stitch); c.Restore(); }
            Text(c, heading, "Graduate", 28, 40, w - 56, 34, title); Rect(c, 40, 85, w - 80, 4, border); rest(c, w); Atlas.Grain(c, w, h, 48 + n, 0.08f, 0.006f); Atlas.Grain(c, w, h, 60 + n, 0.16f, 0.5f);
        });
        void Say(SKCanvas c, string text, float x, float y, float right, float bottom, SKColor color) => Text(c, text, "Graduate", x, y, right - x, bottom - y, color);
        Banner(1, "DODGEBALL", Navy, Gold, Cream, (c, w) => { Say(c, "CITY", 60, 104, w - 60, 150, Cream); Say(c, "CHAMPIONS", 34, 162, w - 34, 200, Cream); Say(c, "1994", 44, 224, w - 44, 300, Gold); });
        Banner(2, "DODGEBALL", Red, Cream, Cream, (c, w) => { Say(c, "REGIONAL", 36, 104, w - 36, 142, Cream); Say(c, "FINALISTS", 36, 154, w - 36, 192, Cream); Say(c, "1999", 44, 220, w - 44, 296, Cream); });
        // Years were sewn on as they were won, and not by the same person
        Banner(3, "DODGEBALL", Cream, Navy, Navy, (c, w) => { Say(c, "LEAGUE", 50, 100, w - 50, 140, Navy); Say(c, "CHAMPIONS", 34, 150, w - 34, 184, Navy); Write(c, "2003", "Graduate", w / 2f, 232, 40, Red); Write(c, "2004", "Graduate", w / 2f + 2, 275, 40, Red); Turned(c, -2.2f, w / 2f, 318, () => Write(c, "2008", "Graduate", w / 2f - 3, 319, 41, Navy)); });
        Banner(4, "SPORTS DAY", Gold, Navy, Navy, (c, w) => { Say(c, "TUG OF WAR", 32, 104, w - 32, 142, Navy); Say(c, "3RD", 62, 162, w - 62, 238, Navy); Say(c, "PLACE 2011", 40, 262, w - 40, 296, Navy); });
        Banner(5, "DODGEBALL", Navy, Cream, Gold, (c, w) => { Say(c, "UNDEFEATED", 30, 106, w - 30, 142, Cream); Say(c, "14-0", 40, 166, w - 40, 236, Gold); Say(c, "SEASON 2016", 36, 262, w - 36, 294, Cream); });
        Banner(6, "DODGEBALL", Red, Gold, Gold, (c, w) => { Say(c, "CITY", 60, 104, w - 60, 150, Gold); Say(c, "CHAMPIONS", 34, 162, w - 34, 200, Gold); Say(c, "2022", 44, 224, w - 44, 300, Cream); });

        // Painted by hand on a roll of paper, for the railing
        void OnPaper(string name, SKColor paper, Action<SKCanvas> draw) => add(name, 1472, 400, (c, _, _) =>
        {
            const float w = 736f, h = 200f; c.Scale(2f); c.Clear(paper); draw(c); Atlas.Grain(c, w, h, name[^1], 0.1f, 0.005f); Atlas.Grain(c, w, h, name[^1] + 3, 0.1f, 0.4f);
            // It was folded
            foreach (float x in new[] { 184f, 368f, 552f }) { Line(c, x, 0, x + 1, h, new SKColor(0, 0, 0, 20), 2); Line(c, x + 2, 0, x + 3, h, new SKColor(255, 255, 255, 60), 2); }
        });
        OnPaper("paper1", C(0xf2f0e8), c => { var blue = C(0x1e3e96); Text(c, "GO BLUE!", "Marker", 60, 26, 500, 142, blue); Brush(c, blue, 10, 74, 176, 300, 186, 548, 172); Ball(c, 640, 96, 56, true); foreach (int k in new[] { 0, 1, 2 }) Dot(c, 588 - k * 11, 176 - k * 6, 3.4f - k, blue); });
        OnPaper("paper2", C(0xf4e296), c => { var red = C(0xa81c22); Ball(c, 78, 98, 50, true); Text(c, "LET'S GO RED", "Marker", 150, 34, 540, 124, red); Brush(c, red, 8, 170, 172, 420, 180, 676, 168); });
        OnPaper("paper3", C(0xc4a476), c => { var white = C(0xf4f2ec); Text(c, "DODGE THIS", "Marker", 40, 34, 480, 126, white); Ball(c, 660, 94, 48, true); foreach (int k in new[] { 0, 1, 2 }) Brush(c, white, 6, 590 - k * 3, 62 + k * 30, 572, 62 + k * 31, 548 + k * 4, 62 + k * 32); });
        OnPaper("paper4", C(0xf6f4ee), c => { Duck(c, 92, 170, 66, C(0xf0b428), C(0xd8641e), Ink, false, C(0xa81c22)); Text(c, "QUACK IF YOU'RE OUT", "Marker", 196, 40, 510, 104, C(0x2a2c34)); Brush(c, C(0xf0b428), 9, 206, 166, 440, 176, 694, 160); });
    }

    // ---- signs ----

    static void Signs1(Action<string, int, int, Action<SKCanvas, float, float>> add)
    {
        void Sign(string name, int w, int h, float k, Action<SKCanvas, float, float> draw, int seed = 0) => add(name, (int)(w * k), (int)(h * k), (c, _, _) => { c.Scale(k); draw(c, w, h); if (seed > 0) { Atlas.Grain(c, w, h, seed, 0.07f, 0.008f); Atlas.Grain(c, w, h, seed + 40, 0.07f, 0.4f); } });
        Sign("exit", 220, 104, 2f, (c, w, h) => { c.Clear(C(0xf6f4ee)); Text(c, "EXIT", "BarlowBold", 26, 20, w - 52, h - 40, C(0xd61814)); });
        Sign("skates", 330, 226, 2f, (c, w, h) =>
        {
            var red = C(0xba2020); c.Clear(C(0xf4f3ec)); Frame(c, 12, 12, w - 24, h - 24, 14, red, 9); Text(c, "NO SKATES", "BarlowBold", 36, 38, w - 72, 66, red); Text(c, "ON THE GYM FLOOR", "BarlowBold", 36, 122, w - 72, 30, Ink); Text(c, "THIS MEANS YOU", "BarlowMedium", 76, 168, w - 152, 20, Ink); Screws(c, w, h, 24, 4f);
        }, 5);
        Sign("rules", 300, 424, 2f, (c, w, h) =>
        {
            c.Clear(C(0xf2f0e8)); Rect(c, 0, 0, w, 76, Navy); Text(c, "GYM RULES", "BarlowBold", 24, 20, w - 48, 38, Cream); string[] rules = ["1. Clean shoes only", "2. No food, no drinks, no gum", "3. Hit means out. Be honest", "4. Throw below the shoulders", "5. No hanging on the rims", "6. Put the balls back", "7. The teacher is always right"];
            for (int i = 0; i < rules.Length; i++) Write(c, rules[i], "BarlowMedium", 24, 116 + i * 40, 20, Ink, SKTextAlign.Left);
            // Someone had something to add
            Turned(c, -4f, 150, 400, () => Write(c, "8. have fun", "Marker", 30, 405, 21, C(0x2642a0), SKTextAlign.Left)); Screws(c, w, h, 14, 4f);
        }, 6);
        Sign("tally", 360, 250, 1.8f, (c, w, h) =>
        {
            c.Clear(C(0xf0f3f4)); c.Save(); c.RotateDegrees(-9); Oval(c, 150, 190, 150, 26, C(0x788caa, 0.09f)); Oval(c, 80, 110, 90, 18, C(0x788caa, 0.09f)); c.Restore(); var blue = C(0x1c3ca0); var red = C(0xbe1e22);
            Write(c, "BLUE", "Marker", 30, 58, 38, blue, SKTextAlign.Left); Write(c, "RED", "Marker", 216, 58, 38, red, SKTextAlign.Left); Line(c, 180, 22, 176, 206, Ink, 4); Line(c, 22, 72, 338, 68, Ink, 4); Tally(c, 36, 92, 9, blue); Tally(c, 206, 92, 8, red); Write(c, "next: winner stays on", "Marker", 30, 232, 17, Ink, SKTextAlign.Left);
        });
        Sign("equipment", 260, 64, 2f, (c, w, h) => { c.Clear(Navy); Text(c, "EQUIPMENT ROOM", "BarlowBold", 20, 18, w - 40, h - 36, Cream); Screws(c, w, h, 9, 3f); }, 8);
        Sign("lockers", 260, 64, 2f, (c, w, h) => { c.Clear(Navy); Text(c, "LOCKER ROOMS", "BarlowBold", 20, 18, w - 40, h - 36, Cream); Screws(c, w, h, 9, 3f); }, 9);
        Sign("snacks", 260, 64, 2f, (c, w, h) => { c.Clear(Navy); Text(c, "THE DUCK STOP", "BarlowBold", 20, 18, 180, h - 36, Cream); Poly(c, Gold, 214, 32, 232, 16, 232, 26, 246, 26, 246, 38, 232, 38, 232, 48); Screws(c, w, h, 9, 3f); }, 10);
        Sign("backboard", 512, 300, 2f, (c, w, h) =>
        {
            c.Clear(C(0xeeeee8)); var red = C(0xb62822); Frame(c, 12, 12, w - 24, h - 24, 0, red, 15); Frame(c, w / 2f - 83, 118, 166, 128, 0, red, 15); Marks(c, w, h, 31, 46, C(0x6e503c), 12f);
            foreach (var (x, y) in new[] { (w / 2f - 34, 230f), (w / 2f + 34, 230f), (w / 2f - 34, 262f), (w / 2f + 34, 262f) }) { Dot(c, x, y, 6, C(0x8c8c88)); Dot(c, x, y, 3.4f, C(0x6a6a68)); } Write(c, "PROPERTY OF PUCK CITY SCHOOL", "BarlowMedium", w - 24, h - 25, 7.5f, C(0x9a9a94), SKTextAlign.Right);
        }, 11);
        Sign("flip", 300, 170, 2f, (c, w, h) =>
        {
            c.Clear(C(0x24262c)); void Card(float x, string s, SKColor back) { Round(c, x, 24, 58, 112, 4, back); Text(c, s, "BarlowBold", x + 6, 40, 46, 80, Cream); Line(c, x, 80, x + 58, 80, new SKColor(0, 0, 0, 90), 2); foreach (float r in new[] { 14f, 44f }) { Dot(c, x + r, 29, 2.6f, C(0x101114)); Line(c, x + r, 20, x + r, 29, C(0xc0c4c8), 2f); } }
            Card(16, "0", Navy); Card(80, "9", Navy); Card(162, "0", Red); Card(226, "8", Red); Text(c, "HOME", "BarlowBold", 40, 144, 76, 16, Cream); Text(c, "GUEST", "BarlowBold", 186, 144, 76, 16, Cream);
        });
        add("clock", 512, 512, (c, w, h) =>
        {
            c.Scale(2f); c.Clear(C(0xf0efe8)); for (int i = 0; i < 60; i++) { float t = MathF.Tau * i / 60f, x = MathF.Sin(t), y = -MathF.Cos(t); bool five = i % 5 == 0; using var pen = Atlas.Line(Ink, five ? 7 : 3); pen.StrokeCap = SKStrokeCap.Butt; c.DrawLine(128 + x * 118, 128 + y * 118, 128 + x * (five ? 104 : 111), 128 + y * (five ? 104 : 111), pen); }
            for (int i = 1; i <= 12; i++) { float t = MathF.Tau * i / 12f; Atlas.Text(c, i.ToString(), "BarlowBold", R(108 + MathF.Sin(t) * 84, 114 - MathF.Cos(t) * 84, 40, 28), Ink, 34); } Duck(c, 128, 98, 11, C(0x8a8a86), C(0x8a8a86), C(0xf0efe8)); Write(c, "SCHOOL TIME CO.", "BarlowMedium", 128, 172, 10, C(0x5a5a5a));
        });
        add("tape", 256, 80, (c, w, h) => { c.Scale(2f); c.Clear(C(0x96999c)); for (int i = 0; i < 64; i++) Line(c, i * 2, 0, i * 2, 40, C(0x808387), 0.5f); for (int i = 0; i < 12; i++) Line(c, 0, i * 3.5f + 1, 128, i * 3.5f + 1.5f, C(0x808387), 0.5f); Atlas.Grain(c, 128, 40, 12, 0.6f, 0.05f); });
        add("records", 960, 640, (c, w, h) =>
        {
            Rect(c, 0, 0, w, h, Navy); Frame(c, 14, 14, w - 28, h - 28, 8, Gold, 6); Text(c, "SCHOOL RECORDS", "Graduate", 170, 40, w - 340, 54, Gold); Badge(c, 86, 74, 50); Badge(c, w - 86, 74, 50); string[,] all = { { "MOST CATCHES IN A GAME", "19", "M. MITTEN", "1994" }, { "HARDEST THROW", "71 mph", "B. BONNER", "2008" }, { "LONGEST DODGE", "4:12", "P. SWIFT", "2016" }, { "MOST BALLS HELD AT ONCE", "6", "O. HUGGINS", "2003" }, { "FASTEST OUT", "0.8 s", "S. SLOW", "2011" }, { "MOST BALLS LOST ON THE ROOF", "14", "B. BONNER", "2008" }, { "HITS TAKEN, CAREER", "2 306", "COACH", "-" } };
            for (int k = 0; k < 7; k++) { float y = 168 + k * 65; Rect(c, 34, y - 42, w - 68, 54, k % 2 == 0 ? C(0x2c4080) : C(0x283a74)); Write(c, all[k, 0], "SairaCondensed-Bold", 52, y, 34, Cream, SKTextAlign.Left); Write(c, all[k, 1], "Graduate", 600, y, 34, Gold); Write(c, all[k, 2], "SairaCondensed-Bold", 700, y, 34, Cream, SKTextAlign.Left); Write(c, all[k, 3], "SairaCondensed-Medium", w - 50, y, 32, Cream, SKTextAlign.Right); } Grain(c, w, h, 61, 0.25f);
        });
    }

    // ---- posters and photographs ----

    static void Posters(Action<string, int, int, Action<SKCanvas, float, float>> add)
    {
        add("tryouts", 520, 720, (c, _, _) =>
        {
            c.Scale(2f); const float w = 260f, h = 360f; c.Clear(C(0xce3c2e)); Dot(c, w / 2f, 214, 84, C(0xf0ba46)); for (int k = 0; k < 24; k++) { float a = k * MathF.Tau / 24f; Poly(c, C(0xf0ba46, 0.32f), w / 2f + MathF.Sin(a) * 88, 214 - MathF.Cos(a) * 88, w / 2f + MathF.Sin(a - 0.05f) * 260, 214 - MathF.Cos(a - 0.05f) * 260, w / 2f + MathF.Sin(a + 0.05f) * 260, 214 - MathF.Cos(a + 0.05f) * 260); } Rect(c, 0, 0, w, 124, C(0xce3c2e)); Rect(c, 0, 296, w, 64, C(0xce3c2e)); Ball(c, w / 2f, 214, 58);
            Text(c, "DODGEBALL", "Slab", 18, 22, w - 36, 42, Cream); Text(c, "TRYOUTS", "Slab", 42, 76, w - 84, 40, Cream); Text(c, "TUESDAY 3:30", "BarlowBold", 28, 304, w - 56, 26, Cream); Text(c, "BRING SHOES. NOT SKATES.", "BarlowMedium", 60, 338, w - 120, 11, Cream); Atlas.Grain(c, w, h, 7, 0.07f, 0.008f);
        });
        add("poster five", 420, 594, (c, w, h) =>
        {
            Rect(c, 0, 0, w, h, C(0xf2ead4)); Rect(c, 0, 0, w, 92, Navy); Text(c, "THE FIVE D'S", "Graduate", 40, 24, w - 80, 46, Gold); string[] what = ["DODGE", "DUCK", "DIP", "DIVE", "DODGE"]; int[] pose = [2, 3, 3, 2, 2]; string[] note = ["left or right. pick one.", "(the verb)", "like a chip", "mind the pads", "again, but better"];
            for (int k = 0; k < 5; k++) { float y = 104 + k * 97; Rect(c, 16, y, w - 32, 90, k % 2 == 0 ? C(0xe4d8b4) : C(0xdccda2)); Write(c, (k + 1).ToString(), "Graduate", 46, y + 62, 48, Crimson); if (k == 1) Duck(c, 126, y + 76, 32, C(0xf0b428), C(0xd8641e), Ink); else if (k == 3) { Turned(c, -78f, 126, y + 50, () => Player(c, 126, y + 88, 74, Royal, 5)); } else Player(c, 126, y + 84, 78, k == 4 ? Crimson : Royal, pose[k], k == 4); Text(c, what[k], "BarlowBold", 196, y + 16, 190, 36, Ink, align: SKTextAlign.Left); Write(c, note[k], "Marker", 198, y + 76, 17, C(0x2642a0), SKTextAlign.Left); } Grain(c, w, h, 62, 0.25f);
        });
        add("poster ball", 420, 594, (c, w, h) =>
        {
            Rect(c, 0, 0, w, h, C(0xe8eef0)); Text(c, "KNOW YOUR BALL", "BarlowBold", 30, 28, w - 60, 44, Ink); Line(c, 30, 88, w - 30, 88, Crimson, 5); Ball(c, w / 2f, 300, 116); (float x, float y, float tx, float ty, string text, SKTextAlign side)[] all = [(170, 214, 24, 134, "THE FAST SIDE", SKTextAlign.Left), (292, 246, w - 24, 160, "THE LOUD SIDE", SKTextAlign.Right), (150, 356, 24, 470, "VALVE: DO NOT CHEW", SKTextAlign.Left), (286, 372, w - 24, 446, "WHERE IT HITS YOU", SKTextAlign.Right)];
            foreach (var (x, y, tx, ty, text, side) in all) { Write(c, text, "BarlowBold", tx, ty, 21, Ink, side); float from = tx + (side == SKTextAlign.Left ? 1f : -1f) * Width(text, "BarlowBold", 21) * 0.5f; Line(c, from, ty < 300 ? ty + 7 : ty - 20, x, y, Ink, 2.4f); Dot(c, x, y, 5, Ink); } Text(c, "IF FOUND, THROW BACK.", "BarlowMedium", 60, 520, w - 120, 28, Crimson); Grain(c, w, h, 63, 0.25f);
        });
        add("poster duck", 420, 594, (c, w, h) =>
        {
            Down(c, 0, 0, w, h, C(0x2e7fa8), C(0x9ed2d8)); Text(c, "SEE A BALL?", "Slab", 34, 30, w - 68, 54, Snow); Flying(c, 306, 172, 38, Snow); Rect(c, 0, 440, w, 154, C(0x1d5c80)); for (int k = 0; k < 9; k++) Line(c, 20 + k * 44, 466 + k % 3 * 18, 48 + k * 44, 466 + k % 3 * 18, C(0x9ed2d8), 3); Duck(c, 190, 462, 126, C(0xf4bd34), C(0xd8641e), Ink, false, Crimson); Text(c, "BE A DUCK.", "Slab", 34, 516, w - 68, 54, Snow); Grain(c, w, h, 64, 0.25f);
        });
        add("poster play", 420, 594, (c, w, h) =>
        {
            Down(c, 0, 0, w, h, C(0x1a1440), C(0x4a3a88)); Dot(c, 306, 124, 54, C(0xf4ecc8)); for (int k = 0; k < 40; k++) Dot(c, Model.Random(k, 1) * w, Model.Random(k, 2) * 280, 1f + 1.6f * Model.Random(k, 3), C(0xfff8dc, 0.8f)); Text(c, "THE SCHOOL PLAY", "BarlowBold", 26, 30, 210, 26, C(0xe8c9f0), align: SKTextAlign.Left); Text(c, "SWAN", "Lobster", 34, 74, 220, 90, Snow); Text(c, "LAKE", "Lobster", 34, 176, 220, 84, Snow); Oval(c, w / 2f, 448, 240, 74, C(0x2c5f8e));
            Duck(c, 150, 446, 58, Snow, C(0xd8641e), Ink); Duck(c, 300, 464, 44, Snow, C(0xd8641e), Ink, true); Duck(c, 226, 486, 30, Snow, C(0xd8641e), Ink); Text(c, "ALL PARTS PLAYED BY DUCKS", "BarlowBold", 34, 530, w - 68, 26, C(0xf4d060)); Write(c, "in the gym, after the match, if the floor is dry", "BarlowMedium", w / 2f, 578, 16, Snow); Grain(c, w, h, 65, 0.25f);
        });
        add("poster dance", 420, 594, (c, w, h) =>
        {
            Rect(c, 0, 0, w, h, C(0x18283c)); for (int k = 0; k < 60; k++) { float x = Model.Random(k, 5) * w, y = Model.Random(k, 6) * h, r = 3f + 6f * Model.Random(k, 7); for (int a = 0; a < 3; a++) { float t = a * MathF.PI / 3f; Line(c, x - MathF.Cos(t) * r, y - MathF.Sin(t) * r, x + MathF.Cos(t) * r, y + MathF.Sin(t) * r, C(0xdcecf6, 0.5f), 1.3f); } } Text(c, "Winter", "Pacifico", 50, 50, w - 100, 130, C(0xf4f8fa)); Text(c, "DANCE", "Righteous", 50, 196, w - 100, 100, C(0xffb43c)); Text(c, "FRIDAY 19:00 · HERE", "BarlowBold", 54, 336, w - 108, 34, Snow); Text(c, "SOCKS ONLY. WE JUST DID THE FLOOR.", "BarlowBold", 40, 392, w - 80, 22, C(0xff8c96));
            foreach (var (x, s, color) in new[] { (140f, 1f, C(0xc22630)), (272f, -1f, C(0x2f8f5a)) }) { c.Save(); c.Translate(x, 448); c.Scale(s, 1f); Curve(c, "M -26 0 L 26 0 L 26 62 C 26 78 60 80 62 100 C 62 114 -20 114 -26 96 Z", color, 0, 0, 1); Rect(c, -26, 0, 52, 13, Snow); Rect(c, -26, 26, 52, 8, Snow); c.Restore(); } Grain(c, w, h, 66, 0.25f);
        });
        add("fixtures", 420, 594, (c, w, h) =>
        {
            Rect(c, 0, 0, w, h, Paper); Rect(c, 0, 0, w, 78, Red); Text(c, "WINTER LEAGUE", "Graduate", 30, 20, w - 60, 40, Cream); string[] team = ["DUCKS", "GEESE", "EAST SIDE MOLES", "ST. BERNARDS", "HARBOR GULLS", "NIGHT SCHOOL", "THE FACULTY", "CHESS CLUB"]; Write(c, "W", "BarlowBold", 284, 110, 20, Ink); Write(c, "L", "BarlowBold", 330, 110, 20, Ink); Write(c, "PTS", "BarlowBold", 384, 110, 20, Ink);
            for (int k = 0; k < 8; k++) { float y = 146 + k * 42; if (k % 2 == 0) Rect(c, 16, y - 29, w - 32, 40, C(0xe2dfd2)); Write(c, (k + 1) + ".", "BarlowBold", 26, y, 23, Red, SKTextAlign.Left); Write(c, team[k], "BarlowBold", 56, y, 23, k == 0 ? Navy : Ink, SKTextAlign.Left); int won = 11 - k - (k > 4 ? 1 : 0); Write(c, MathF.Max(0, won).ToString(), "BarlowMedium", 284, y, 23, Ink); Write(c, (11 - MathF.Max(0, won)).ToString(), "BarlowMedium", 330, y, 23, Ink); Write(c, (won * 2).ToString(), "BarlowBold", 384, y, 23, Ink); }
            Text(c, "NEXT: DUCKS v GEESE", "BarlowBold", 40, 492, w - 80, 34, Red); Turned(c, -3f, 200, 560, () => Write(c, "they honk. ignore it.", "Marker", 96, 566, 22, C(0x2642a0), SKTextAlign.Left)); Grain(c, w, h, 67, 0.25f);
        });
        // The teams of the banners, as the photographer saw them
        (string name, string text, SKColor shirt, int seed, bool grey)[] photos = [("photo 1994", "CITY CHAMPIONS 1994", Navy, 4, true), ("photo 1999", "REGIONAL FINALISTS 1999", Red, 9, false), ("photo 2008", "LEAGUE CHAMPIONS 2008", C(0x3a60b0), 18, false), ("photo 2016", "UNDEFEATED 2016 (14-0)", Navy, 26, false)];
        foreach (var (name, text, shirt, seed, grey) in photos) add(name, 512, 360, (c, w, h) =>
        {
            Down(c, 0, 0, w, 236, C(0xb9b39c), C(0xd6cfb6)); Rect(c, 0, 150, w, 86, C(0x5c6f84)); Rect(c, 0, 142, w, 8, shirt); Down(c, 0, 226, w, 134, C(0xc79c66), C(0xe0bb85)); SKColor[] skins = [C(0xf0c8a4), C(0xc98f62), C(0x8a5a3c), C(0xe2b48c), C(0x6b4430)];
            for (int row = 0; row < 2; row++) for (int k = 0; k < 6 - row; k++) { float x = 76 + k * 72 + row * 36, y = row == 0 ? 268 : 306; Player(c, x + 6f * (Model.Random(seed + k, row) - 0.5f), y, (row == 0 ? 176 : 118) * (0.94f + 0.12f * Model.Random(seed + k, row + 4)), shirt, row == 0 ? (k == 3 ? 5 : 0) : 3, k % 2 == 1, skins[(seed + k * 3 + row) % 5]); } for (int k = 0; k < 3; k++) Ball(c, 200 + k * 56, 312, 15);
            Rect(c, 0, 322, w, 38, C(0xf4f1e6)); Text(c, text, "BarlowBold", 40, 331, w - 80, 20, Ink); if (grey) { using var fade = new SKPaint { Color = C(0x8a6a40, 0.42f), BlendMode = SKBlendMode.Color }; c.DrawRect(0, 0, w, 322, fade); } Grain(c, w, h, seed, 0.35f);
        });
    }

    // ---- what the snack bar has to say ----

    static void Shop(Action<string, int, int, Action<SKCanvas, float, float>> add)
    {
        add("stop", 1400, 300, (c, w, h) =>
        {
            Rect(c, 0, 0, w, h, C(0xb52a2a)); Frame(c, 14, 14, w - 28, h - 28, 26, C(0xf4dfa8), 7); Text(c, "THE DUCK STOP", "Righteous", 300, 46, 1020, 142, C(0xfbf0d0), 0f); Text(c, "POPCORN · HOT DOGS · SLUSH · WISE WORDS", "SairaCondensed-Bold", 306, 214, 1008, 40, C(0xf4c84a)); Dot(c, 160, 150, 108, C(0xf4dfa8)); Duck(c, 152, 222, 74, C(0xf4bd34), C(0xd8641e), Ink, false, C(0x2450b4)); Grain(c, w, h, 71, 0.2f);
        });
        add("menu", 960, 600, (c, w, h) =>
        {
            Rect(c, 0, 0, w, h, C(0x1d2a24)); Grain(c, w, h, 40, 0.9f); var chalk = C(0xeef2f0); var pink = C(0xffb0a0); var lime = C(0xffe08a); Text(c, "What we have", "Lobster", 280, 18, 400, 66, chalk); Curve(c, "M 60 108 C 260 98 680 122 900 106", lime, 0, 0, 1, 4f); (string, string)[] left = [("Popcorn, small", "1.0"), ("Popcorn, silly", "2.5"), ("Hot dog", "2.0"), ("Hot dog, no dog", "1.0"), ("Nachos", "2.5"), ("Cheese? on them", "0.5")], right = [("Slush, blue", "1.5"), ("Slush, red", "1.5"), ("Cocoa", "1.2"), ("Quack Cola", "1.5"), ("Doughnut", "1.0"), ("Apple (untouched)", "0.5")];
            for (int side = 0; side < 2; side++) for (int k = 0; k < 6; k++) { var (what, price) = (side == 0 ? left : right)[k]; float x = 50 + side * 456; Write(c, what, "KaushanScript", x, 170 + k * 58, 37, chalk, SKTextAlign.Left); Write(c, price, "KaushanScript", x + 404, 170 + k * 58, 37, lime, SKTextAlign.Right); }
            Frame(c, 50, 500, 860, 72, 12, pink, 3.4f); Write(c, "Out in the first minute? Next popcorn is half price.", "KaushanScript", w / 2f, 548, 33, pink); Duck(c, 154, 90, 32, chalk, lime, C(0x1d2a24)); Ball(c, 806, 58, 28, true, C(0xd86a5a));
        });
        add("cola", 600, 1040, (c, w, h) =>
        {
            Down(c, 0, 0, w, h, C(0x0f3f9a), C(0x2f8fe0), C(0x0f3f9a)); for (int k = 0; k < 90; k++) { float r = 3f + 13f * Model.Random(k, 13); Hoop(c, Model.Random(k, 11) * w, Model.Random(k, 12) * h, r, C(0xe8f6ff, 0.35f), 1.6f); Dot(c, Model.Random(k, 11) * w - r * 0.3f, Model.Random(k, 12) * h - r * 0.3f, r * 0.22f, C(0xffffff, 0.6f)); }
            Curve(c, "M -40 640 C 160 520 380 780 660 600 L 660 720 C 400 900 160 640 -40 770 Z", Snow, 0, 0, 1); Turned(c, -11f, w / 2f, 330, () => { Text(c, "Quack", "Pacifico", 40, 160, w - 80, 220, Snow, 9f, C(0x0a2a6a)); Text(c, "COLA", "Righteous", 150, 396, w - 300, 110, C(0xffc93c), 6f, C(0x0a2a6a)); }); Duck(c, 236, 962, 122, C(0xf4bd34), C(0xd8641e), Ink, false, Crimson); Turned(c, 5f, 430, 700, () => Text(c, "BITES BACK", "Bangers", 300, 676, 250, 58, C(0x0f3f9a)));
        });
        add("snacks top", 700, 180, (c, w, h) => { Down(c, 0, 0, w, h, C(0xe85a2a), C(0xb0301c)); Text(c, "HALF TIME", "Bangers", 40, 24, w - 80, 92, C(0xfff0c0), 5f, C(0x501408)); Text(c, "PICK ONE. IT WILL PICK ANOTHER.", "SairaCondensed-Bold", 90, 132, w - 180, 26, C(0xffd46a)); });
        add("popcorn", 700, 190, (c, w, h) => { Rect(c, 0, 0, w, h, C(0xb51e22)); Frame(c, 10, 10, w - 20, h - 20, 18, C(0xffd46a), 5); Text(c, "POPCORN", "Lobster", 60, 26, w - 120, 132, C(0xfff2cc), 4f, C(0x4a0a0c)); });
        // Quack, quack: over the way in
    }
}
