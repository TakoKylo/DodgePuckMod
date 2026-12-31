using System.Numerics;
using System.Runtime.InteropServices;
using SkiaSharp;

/// <summary>
/// The ball: a rubber one from a school's gym, as two cube maps seen from its middle. Rows of little squares with four
/// ribs each, lying and standing by turns, as on the real ones; smooth caps at its poles, one with the print and one with
/// the valve; and a line around the middle where the two halves of the mould met. Worn, dusty and scuffed.
/// skin: colour, and how smooth. relief: its slopes as the ball sees them (xyz), and how open a spot is.
/// </summary>
static partial class Ball
{
    public const float Radius = 0.25f;                  // metres
    const int Fine = 1024, Coarse = 512, Canvas = 1024;
    const float Deg = MathF.PI / 180f;
    /// <summary>The slope at the end of the relief's scale; the shader multiplies by it.</summary>
    public const float Steepest = 0.8f;

    // Rows of squares from the middle to the caps: where a band starts (degrees), how many rows, how high, how many squares around
    static readonly (float start, int rows, float step, int around)[] Bands = { (1.7f, 5, 6f, 56), (32.9f, 3, 6f, 44), (52.1f, 2, 6.2f, 32) };
    const float Cap = 66f;                              // where the smooth caps begin

    static float Clamp(float v) => Math.Clamp(v, 0f, 1f);
    static float Smooth(float from, float to, float v) { v = Clamp((v - from) / (to - from)); return v * v * (3f - 2f * v); }
    static float Mix(float a, float b, float k) => a + (b - a) * k;
    static Vector3 Rgb(int r, int g, int b) => new(Img.FromSrgb[r], Img.FromSrgb[g], Img.FromSrgb[b]);

    // ---- noise around the ball ----

    static float Hash(int x, int y, int z)
    {
        unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 2147483647); h = (h ^ h >> 13) * 1274126177u; return ((h ^ h >> 16) & 0xffffff) / 16777215f; }
    }

    static float Noise(Vector3 p)
    {
        int x = (int)MathF.Floor(p.X), y = (int)MathF.Floor(p.Y), z = (int)MathF.Floor(p.Z);
        float fx = p.X - x, fy = p.Y - y, fz = p.Z - z;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy); fz = fz * fz * (3f - 2f * fz);
        float Row(int yy, int zz) => Mix(Hash(x, yy, zz), Hash(x + 1, yy, zz), fx);
        return Mix(Mix(Row(y, z), Row(y + 1, z), fy), Mix(Row(y, z + 1), Row(y + 1, z + 1), fy), fz);
    }

    /// <summary>Several sizes of it, 0 to 1 with most around 0.5.</summary>
    static float Cloud(Vector3 d, float size, int octaves, float seed)
    {
        float sum = 0f, weight = 0f, w = 1f; var p = d * size + new Vector3(seed, seed * 1.7f, -seed);
        for (int i = 0; i < octaves; i++) { sum += Noise(p) * w; weight += w; w *= 0.5f; p = p * 2.03f + new Vector3(11.3f, 5.1f, 7.7f); }
        return sum / weight;
    }

    /// <summary>A scanned picture laid around the ball from three sides.</summary>
    static float Scan(Img img, Vector3 d, float times, float shift)
    {
        var w = Vector3.Abs(d); w *= w; w *= w; w /= w.X + w.Y + w.Z;
        return w.X * img.Uv(d.Y * times + shift, d.Z * times).X + w.Y * img.Uv(d.Z * times, d.X * times + shift).X + w.Z * img.Uv(d.X * times, d.Y * times + shift).X;
    }

    // ---- what is printed and moulded on the caps ----

    /// <summary>Drawn white on black; the circle touches the edge of the canvas.</summary>
    static float[] Draw(Action<SKCanvas> draw, float blur = 0f)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(Canvas, Canvas, SKColorType.Gray8, SKAlphaType.Opaque));
        using (var c = new SKCanvas(bitmap)) { c.Clear(SKColors.Black); c.Translate(Canvas / 2f, Canvas / 2f); draw(c); }
        if (blur > 0f)
        {
            using var from = bitmap.Copy(); using var image = SKImage.FromBitmap(from);
            using var c = new SKCanvas(bitmap); using var filter = SKImageFilter.CreateBlur(blur, blur); using var paint = new SKPaint { ImageFilter = filter };
            c.Clear(SKColors.Black); c.DrawImage(image, 0, 0, paint);
        }
        var bytes = bitmap.Bytes; var made = new float[Canvas * Canvas];
        for (int y = 0; y < Canvas; y++) for (int x = 0; x < Canvas; x++) made[y * Canvas + x] = bytes[y * bitmap.RowBytes + x] / 255f;
        return made;
    }

    /// <summary>Letters along a circle around the middle; from below they are read the right way up as well.</summary>
    static void Around(SKCanvas c, string text, string face, float size, float radius, float middle, float spacing, bool below)
    {
        using var font = new SKFont(Atlas.Face(face), size) { Subpixel = true, Edging = SKFontEdging.Antialias };
        using var ink = Atlas.Fill(SKColors.White);
        float turn = below ? -1f : 1f, all = 0f;
        foreach (var letter in text) all += font.MeasureText(letter.ToString()) + spacing;
        float at = -(all - spacing) / 2f;
        foreach (var letter in text)
        {
            float wide = font.MeasureText(letter.ToString()), angle = middle + turn * (at + wide / 2f) / radius / Deg;
            c.Save(); c.RotateDegrees(angle); c.Translate(0f, -radius); if (below) c.RotateDegrees(180f);
            c.DrawText(letter.ToString(), 0f, below ? size * 0.36f : size * 0.36f, SKTextAlign.Center, font, ink);
            c.Restore();
            at += wide + spacing;
        }
    }

    static void Print(SKCanvas c)
    {
        const float r = Canvas / 2f;
        using (var ring = Atlas.Line(SKColors.White, 13f)) c.DrawCircle(0f, 0f, r * 0.885f, ring);
        using (var ring = Atlas.Line(SKColors.White, 5f)) c.DrawCircle(0f, 0f, r * 0.835f, ring);
        Around(c, "DODGEBALL", "Graduate", 132f, r * 0.635f, 0f, 9f, false);
        Around(c, "OFFICIAL SIZE", "BarlowBold", 74f, r * 0.665f, 180f, 9f, true);
        // Two crossed sticks and a ball
        foreach (float side in new[] { 1f, -1f })
        {
            c.Save(); c.Scale(side, 1f);
            using var shaft = Atlas.Line(SKColors.White, 23f); shaft.StrokeCap = SKStrokeCap.Butt;
            c.DrawLine(-128f, -122f, 92f, 118f, shaft);
            using var blade = Atlas.Line(SKColors.White, 31f); blade.StrokeCap = SKStrokeCap.Round;
            using var path = new SKPath(); path.MoveTo(86f, 114f); path.QuadTo(112f, 141f, 168f, 130f);
            c.DrawPath(path, blade); c.Restore();
        }
        // The ball between them, cut free of the sticks
        using (var cut = Atlas.Fill(SKColors.Black)) c.DrawCircle(0f, -106f, 55f, cut);
        using (var fill = Atlas.Fill(SKColors.White)) c.DrawCircle(0f, -106f, 43f, fill);
        foreach (float x in new[] { -1f, 1f }) Star(c, x * r * 0.665f, r * 0.02f, 34f);
    }

    static void Star(SKCanvas c, float x, float y, float size)
    {
        using var path = new SKPath();
        for (int i = 0; i < 10; i++)
        {
            float a = i * 36f * Deg, r = i % 2 == 0 ? size : size * 0.42f; var p = new SKPoint(x + MathF.Sin(a) * r, y - MathF.Cos(a) * r);
            if (i == 0) path.MoveTo(p); else path.LineTo(p);
        }
        path.Close(); using var fill = Atlas.Fill(SKColors.White); c.DrawPath(path, fill);
    }

    static void Moulded(SKCanvas c)
    {
        const float r = Canvas / 2f;
        Around(c, "INFLATE TO 2 LBS.", "BarlowBold", 80f, r * 0.6f, 0f, 11f, false);
        Around(c, "MOISTEN NEEDLE", "BarlowBold", 80f, r * 0.6f, 180f, 11f, true);
        foreach (float x in new[] { -1f, 1f }) Star(c, x * r * 0.6f, 0f, 30f);
    }

    static float OnCap(float[] drawn, Vector3 d, float polar)
    {
        // The angle from the pole becomes the distance from the middle. Seen from outside, so mirrored at one of them.
        float r = polar / ((90f - Cap) * Deg) * Canvas / 2f, flat = MathF.Max(1e-6f, MathF.Sqrt(d.X * d.X + d.Z * d.Z));
        float x = d.X / flat * r * (d.Y > 0f ? 1f : -1f) + Canvas / 2f - 0.5f, y = -d.Z / flat * r + Canvas / 2f - 0.5f;
        int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
        if (x0 < 0 || y0 < 0 || x0 >= Canvas - 1 || y0 >= Canvas - 1) return 0f;
        float fx = x - x0, fy = y - y0; int i = y0 * Canvas + x0;
        return Mix(Mix(drawn[i], drawn[i + 1], fx), Mix(drawn[i + Canvas], drawn[i + Canvas + 1], fx), fy);
    }

    // ---- the shape ----

    sealed class Maps
    {
        public float[] Print, Moulded;
        public Img Scuffs, Smears, Grain, Blotches;
        public float ScuffAverage, SmearAverage, GrainAverage, BlotchAverage;
    }

    struct Spot { public float Height, Top, Print, Letters, Seam, Valve; public bool Weave; }

    /// <summary>Metres above the smooth rubber, and what is there.</summary>
    static Spot Shape(Maps m, Vector3 d)
    {
        float polar = MathF.Acos(Math.Clamp(MathF.Abs(d.Y), 0f, 1f)), lat = 90f - polar / Deg;
        var s = new Spot { Top = 1f };
        float worn = Smooth(0.42f, 0.72f, Cloud(d, 2.6f, 3, 3f));        // where many hands and floors have been
        foreach (var (start, rows, step, around) in Bands)
        {
            float y = (lat - start) / step;
            if (y < 0f || y >= rows) continue;
            int row = (int)y; y -= row;
            float x = (MathF.Atan2(d.Z, d.X) / (2f * MathF.PI) + 0.5f) * around; int column = (int)MathF.Floor(x); x -= column;
            bool lying = (row + column + (d.Y > 0f ? 0 : 1)) % 2 == 0;
            float along = lying ? x : y, across = (lying ? y : x) * 4f;
            float q = across - MathF.Floor(across) - 0.5f, past = MathF.Max(0f, MathF.Abs(along - 0.5f) - 0.385f) * 4f;
            float away = MathF.Sqrt(q * q + past * past);
            s.Top = 1f - Smooth(0.2f, 0.47f, away);
            s.Height = 0.00078f * s.Top * (1f - 0.45f * worn) - 0.0002f * s.Top * away * away;
            s.Weave = true;
            break;
        }
        float mm = lat * Deg * Radius * 1000f;      // from the middle line
        if (mm < 7.4f)
        {
            // The mould's line: a fin that was cut off, in a shallow channel that keeps its dirt
            s.Seam = 1f - Smooth(4.6f, 6f, mm);
            s.Height = 0.00042f * (1f - Smooth(0.5f, 1.3f, mm)) - 0.0005f * (1f - Smooth(4.6f, 6.4f, mm));
        }
        if (lat > Cap - 1.3f && lat < Cap + 1.2f) s.Height += 0.0006f * MathF.Exp(-MathF.Pow((lat - Cap) / 0.42f, 2f));     // a bead around the caps
        if (lat > Cap)
        {
            float out_ = polar * Radius * 1000f;        // mm from the pole
            if (d.Y > 0f) s.Print = OnCap(m.Print, d, polar);
            else
            {
                s.Letters = OnCap(m.Moulded, d, polar); s.Height += 0.0006f * s.Letters;
                s.Valve = 1f - Smooth(8.2f, 9f, out_);
                s.Height += 0.0009f * MathF.Exp(-MathF.Pow((out_ - 11f) / 1.3f, 2f)) - 0.0007f * s.Valve - 0.003f * (1f - Smooth(0.9f, 2.2f, out_));
            }
        }
        // Rubber isn't smooth up close, and an old ball isn't quite round
        s.Height += 0.00011f * (Scan(m.Grain, d, 3.1f, 0.13f) / m.GrainAverage - 1f) + 0.0011f * (Cloud(d, 3.1f, 2, 19f) - 0.5f);
        return s;
    }

    // ---- how it looks ----

    static readonly Vector3 Rubber = Rgb(198, 32, 30), Faded = Rgb(214, 88, 74), Deep = Rgb(96, 12, 14), Dust = Rgb(140, 112, 94), Ink = Rgb(26, 22, 25), Sole = Rgb(52, 26, 26), Valve = Rgb(34, 31, 32);

    static Vector4 Colour(Maps m, Vector3 d, in Spot s)
    {
        float scuff = Scan(m.Scuffs, d, 0.62f, 0.31f) / m.ScuffAverage - 1f, smear = Scan(m.Smears, d, 0.5f, 0.12f) / m.SmearAverage - 1f, blotch = Scan(m.Blotches, d, 0.55f, 0.4f) / m.BlotchAverage - 1f;
        float worn = Smooth(0.42f, 0.72f, Cloud(d, 2.6f, 3, 3f)), grey = Cloud(d, 5f, 4, 41f), hollow = 1f - s.Top;
        var c = Rubber * (1f + 0.5f * Math.Clamp(blotch, -0.4f, 0.4f) + 0.16f * (grey - 0.5f));
        c = Vector3.Lerp(c, Faded, Clamp(0.1f + 0.4f * worn + 0.5f * (grey - 0.5f)) * (s.Weave ? 0.35f + 0.65f * s.Top : 0.8f));
        float smooth = 0.72f - 0.1f * worn + 0.08f * (grey - 0.5f);

        // Between the ribs it is darker, and what lies there comes off nobody's hands
        float dirt = Clamp(0.35f + 1.5f * (Cloud(d, 2.1f, 3, 77f) - 0.45f) + 0.6f * smear);
        c = Vector3.Lerp(c, Deep, 0.42f * hollow);
        c = Vector3.Lerp(c, Dust * 0.4f, 0.34f * hollow * dirt);
        smooth -= 0.3f * hollow;
        if (s.Seam > 0f) { c = Vector3.Lerp(c, Deep * 0.3f, s.Seam * (0.86f + 0.1f * dirt)); smooth -= 0.2f * s.Seam; }

        // A film of dust on top, thicker here and there
        float film = Clamp(0.05f + 0.34f * smear + 0.3f * (grey - 0.5f)) * 0.3f;
        c = Vector3.Lerp(c, Dust, film * 0.5f); smooth -= film * 0.7f;

        // Scuffs: the floor takes some red with it, soles leave black
        float mark = Smooth(0.35f, 1.4f, scuff);
        c = Vector3.Lerp(c, Faded * 1.12f, 0.45f * mark * s.Top); smooth -= 0.14f * mark;
        float soles = Smooth(0.655f, 0.74f, Cloud(new Vector3(d.X * 1.6f + d.Y * 0.8f, d.Y * 5.2f - d.X, d.Z * 1.7f), 2.3f, 3, 9f)) * Smooth(0.3f, 0.62f, Cloud(d, 19f, 3, 5f));
        c = Vector3.Lerp(c, Sole, 0.62f * soles * s.Top);

        if (s.Print > 0f)
        {
            // Rubbed off where it was touched most, and cracked
            float gone = Clamp(Smooth(0.54f, 0.72f, Cloud(d, 9f, 4, 23f)) * 0.8f + 0.4f * mark + 0.3f * Smooth(0.62f, 0.78f, Cloud(d, 46f, 2, 61f)));
            float ink = s.Print * (1f - gone) * 0.93f;
            c = Vector3.Lerp(c, Ink, ink); smooth -= 0.05f * ink;
        }
        // The raised letters are rubbed paler than what lies around them
        if (s.Letters > 0f) c = Vector3.Lerp(c, Faded * 1.1f, 0.42f * s.Letters);
        if (s.Valve > 0f) { c = Vector3.Lerp(c, Valve, s.Valve); smooth = Mix(smooth, 0.42f, s.Valve); }
        return new Vector4(Vector3.Clamp(c, Vector3.Zero, Vector3.One), Clamp(smooth));
    }

    // ---- the two maps ----

    /// <summary>Where a texel of a cube map looks to: the way Unity and the graphics card have it.</summary>
    static Vector3 Direction(int face, float x, float y, int n)
    {
        float u = x / n * 2f - 1f, v = y / n * 2f - 1f;
        return Vector3.Normalize(face switch { 0 => new Vector3(1f, -v, -u), 1 => new Vector3(-1f, -v, u), 2 => new Vector3(u, 1f, v), 3 => new Vector3(u, -1f, -v), 4 => new Vector3(u, -v, 1f), _ => new Vector3(-u, -v, -1f) });
    }

    static Vector4[] Halve(Vector4[] from, int n)
    {
        int h = n / 2; var made = new Vector4[6 * h * h];
        Parallel.For(0, 6 * h, line =>
        {
            int face = line / h, y = line % h;
            for (int x = 0; x < h; x++) { int i = (face * n + y * 2) * n + x * 2; made[line * h + x] = (from[i] + from[i + 1] + from[i + n] + from[i + n + 1]) / 4f; }
        });
        return made;
    }

    static Maps Read(string sources)
    {
        Img Read(string id, string what) => Img.Load(Directory.EnumerateFiles(Path.Combine(sources, id), $"*_{what}.jpg").First(), true).Resize(1024, 1024);
        var m = new Maps { Print = Draw(Print), Moulded = Draw(Moulded, 2.5f), Scuffs = Read("SurfaceImperfections013", "Color"), Smears = Read("SurfaceImperfections003", "Color"), Grain = Read("Rubber001", "Displacement"), Blotches = Read("Concrete046", "Roughness").Blur(8) };
        m.ScuffAverage = m.Scuffs.Average().X; m.SmearAverage = m.Smears.Average().X; m.GrainAverage = m.Grain.Average().X; m.BlotchAverage = m.Blotches.Average().X; return m;
    }

    public static void Make(string sources, string to)
    {
        var m = Read(sources); Directory.CreateDirectory(to);

        // Slopes and openness; in a second set the square of the slope, for how rough the ribs look once they are too small to see
        var slopes = new Vector4[6 * Fine * Fine]; var square = new Vector4[slopes.Length];
        const float e = 0.0008f; const int fine = 2;
        Parallel.For(0, 6 * Fine, line =>
        {
            int face = line / Fine, y = line % Fine;
            for (int x = 0; x < Fine; x++)
            {
                var sum = Vector3.Zero; float squares = 0f, open = 0f;
                for (int s = 0; s < fine * fine; s++)
                {
                    var d = Direction(face, x + (s % fine + 0.5f) / fine, y + (s / fine + 0.5f) / fine, Fine);
                    var t = Vector3.Normalize(MathF.Abs(d.Y) < 0.9f ? Vector3.Cross(Vector3.UnitY, d) : Vector3.Cross(Vector3.UnitX, d)); var b = Vector3.Cross(d, t);
                    var here = Shape(m, d);
                    float dt = (Shape(m, Vector3.Normalize(d + t * e)).Height - here.Height) / (e * Radius), db = (Shape(m, Vector3.Normalize(d + b * e)).Height - here.Height) / (e * Radius);
                    var slope = t * dt + b * db;
                    float steep = slope.Length(); if (steep > Steepest) slope *= Steepest / steep;
                    sum += slope; squares += slope.LengthSquared();
                    open += (here.Weave ? 0.42f + 0.58f * here.Top : 1f) * (1f - 0.4f * here.Seam) * (1f - 0.45f * here.Valve);
                }
                slopes[line * Fine + x] = new Vector4(sum, open) / (fine * fine); square[line * Fine + x] = new Vector4(squares / (fine * fine));
            }
        });
        Console.WriteLine("shape done");
        var skin = new Vector4[6 * Coarse * Coarse];
        Parallel.For(0, 6 * Coarse, line =>
        {
            int face = line / Coarse, y = line % Coarse;
            for (int x = 0; x < Coarse; x++)
            {
                var sum = Vector4.Zero; const int n = 3;
                for (int s = 0; s < n * n; s++) { var d = Direction(face, x + (s % n + 0.5f) / n, y + (s / n + 0.5f) / n, Coarse); sum += Colour(m, d, Shape(m, d)); }
                skin[line * Coarse + x] = sum / (n * n);
            }
        });
        Console.WriteLine($"colour done, average {ToRgb(skin)}");

        Files(slopes, square, skin, to);
        Writing().Save(Path.Combine(to, "ink.png"), true);
        Look(skin, slopes, Path.Combine(to, "look.png"));
    }

    /// <summary>All sizes of both maps, largest first, face by face.</summary>
    static void Files(Vector4[] slopes, Vector4[] square, Vector4[] skin, string to)
    {
        using (var file = File.Create(Path.Combine(to, "relief.bin")))
            for (var (level, n) = (slopes, Fine); ; level = Halve(level, n), n /= 2)
            {
                file.Write(Bytes(level, v => new Vector4(v.X / Steepest * 0.5f + 0.5f, v.Y / Steepest * 0.5f + 0.5f, v.Z / Steepest * 0.5f + 0.5f, v.W)));
                if (n == 1) break;
            }
        using (var file = File.Create(Path.Combine(to, "skin.bin")))
        {
            var s1 = Halve(slopes, Fine); var s2 = Halve(square, Fine);
            for (var (level, n) = (skin, Coarse); ; level = Halve(level, n), s1 = Halve(s1, n), s2 = Halve(s2, n), n /= 2)
            {
                var rougher = new Vector4[level.Length];
                for (int i = 0; i < level.Length; i++)
                {
                    var v = s1[i]; float lost = MathF.Max(0f, s2[i].X - (v.X * v.X + v.Y * v.Y + v.Z * v.Z)), a = (1f - level[i].W) * (1f - level[i].W);
                    rougher[i] = level[i] with { W = 1f - MathF.Sqrt(MathF.Sqrt(a * a + 0.16f * lost)) };
                }
                file.Write(Bytes(rougher, v => new Vector4(Img.ToSrgb(v.X), Img.ToSrgb(v.Y), Img.ToSrgb(v.Z), v.W)));
                if (n == 1) break;
            }
        }
    }

    static string ToRgb(Vector4[] p) { double r = 0, g = 0, b = 0, a = 0; foreach (var v in p) { r += v.X; g += v.Y; b += v.Z; a += v.W; } double n = p.Length; return $"{Img.ToSrgb((float)(r / n)) * 255:0} {Img.ToSrgb((float)(g / n)) * 255:0} {Img.ToSrgb((float)(b / n)) * 255:0}, smooth {a / n:0.00}"; }

    static byte[] Bytes(Vector4[] p, Func<Vector4, Vector4> to)
    {
        var made = new byte[p.Length * 4];
        Parallel.For(0, (p.Length + 4095) / 4096, block =>
        {
            for (int i = block * 4096; i < Math.Min(p.Length, (block + 1) * 4096); i++)
            {
                var v = to(p[i]);
                for (int k = 0; k < 4; k++) made[i * 4 + k] = (byte)Math.Clamp(v[k] * 255f + 0.5f, 0f, 255f);
            }
        });
        return made;
    }

    // ---- what somebody wrote on them with a marker ----

    public static readonly string[] Words = { "GYM 1", "#2", "P.E.", "4", "MR. K", "RM 6", "7", "GYM 8" };

    /// <summary>Eight of them, two across and four down.</summary>
    static Img Writing()
    {
        const int w = 512, h = 512;
        using var bitmap = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var c = new SKCanvas(bitmap))
        {
            c.Clear(SKColors.Black);
            for (int i = 0; i < Words.Length; i++)
            {
                c.Save(); c.Translate((i % 2 + 0.5f) * w / 2f, (i / 2 + 0.5f) * h / 4f); c.RotateDegrees(-5f + 13f * Hash(i, 3, 1));
                Atlas.Text(c, Words[i], "Marker", new SKRect(-104, -42, 104, 42), SKColors.White, Words[i].Length < 3 ? 104f : 0f);
                c.Restore();
            }
        }
        return Img.From(bitmap, true);
    }

    // ---- a quick picture, without the game ----

    static void Look(Vector4[] skin, Vector4[] slopes, string file)
    {
        const int n = 620; var img = new Img(n * 3, n);
        var views = new[] { Quaternion.CreateFromYawPitchRoll(0.6f, 0.35f, 0.25f), Quaternion.CreateFromYawPitchRoll(0f, 1.25f, 0f), Quaternion.CreateFromYawPitchRoll(0f, -1.25f, 0f) };
        Parallel.For(0, n, y =>
        {
            for (int x = 0; x < n * 3; x++)
            {
                float u = (x % n + 0.5f) / n * 2.1f - 1.05f, v = 1.05f - (y + 0.5f) / n * 2.1f, rr = u * u + v * v;
                var back = new Vector4(0.32f, 0.3f, 0.28f, 1f);
                if (rr > 1f) { img.P[y * img.W + x] = back; continue; }
                var turn = views[x / n]; var world = new Vector3(u, v, -MathF.Sqrt(1f - rr)); var d = Vector3.Transform(world, turn);
                var c = Sample(skin, Coarse, d); var s = Sample(slopes, Fine, d);
                var normal = Vector3.Transform(Vector3.Normalize(d - new Vector3(s.X, s.Y, s.Z)), Quaternion.Inverse(turn));
                var view = new Vector3(0f, 0f, -1f);
                float light = (0.42f + 0.62f * MathF.Max(0f, normal.Y) + 0.18f * MathF.Max(0f, Vector3.Dot(normal, Vector3.Normalize(new Vector3(-0.6f, 0.2f, -0.7f))))) * (0.35f + 0.65f * s.W);
                var half = Vector3.Normalize(view + Vector3.Normalize(new Vector3(-0.3f, 0.8f, -0.55f))); float a = (1f - c.W) * (1f - c.W), nh = MathF.Max(0f, Vector3.Dot(normal, half)), under = nh * nh * (a * a - 1f) + 1f;
                float shine = 0.05f * a * a / (MathF.PI * under * under) * 1.4f;
                img.P[y * img.W + x] = new Vector4(c.X * light + shine, c.Y * light + shine, c.Z * light + shine, 1f);
            }
        });
        img.Save(file);
    }

    static Vector4 Sample(Vector4[] cube, int n, Vector3 d)
    {
        var a = Vector3.Abs(d); int face; float u, v;
        if (a.X >= a.Y && a.X >= a.Z) { face = d.X > 0f ? 0 : 1; u = (d.X > 0f ? -d.Z : d.Z) / a.X; v = -d.Y / a.X; }
        else if (a.Y >= a.Z) { face = d.Y > 0f ? 2 : 3; u = d.X / a.Y; v = (d.Y > 0f ? d.Z : -d.Z) / a.Y; }
        else { face = d.Z > 0f ? 4 : 5; u = (d.Z > 0f ? d.X : -d.X) / a.Z; v = -d.Y / a.Z; }
        float x = (u * 0.5f + 0.5f) * n - 0.5f, y = (v * 0.5f + 0.5f) * n - 0.5f; int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y); float fx = x - x0, fy = y - y0;
        Vector4 At(int xx, int yy) => cube[(face * n + Math.Clamp(yy, 0, n - 1)) * n + Math.Clamp(xx, 0, n - 1)];
        return Vector4.Lerp(Vector4.Lerp(At(x0, y0), At(x0 + 1, y0), fx), Vector4.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), fx), fy);
    }
}
