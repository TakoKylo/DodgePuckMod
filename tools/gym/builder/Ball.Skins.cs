using System.Numerics;
using SkiaSharp;

/// <summary>The balls that lie around in the gym: eight skins in one picture, each unrolled around its ball like a map of the world.</summary>
static partial class Ball
{
    public enum Kind { Dodge, Blue, Basket, Volley, Foot, Medicine, Foam, Duck }
    const int TileW = 1024, TileH = 512, Margin = 8, Wide = 2, High = 4;

    /// <summary>Where a place on the ball is in the picture. u: once around, v: from its lower to its upper pole.</summary>
    public static Vector2 Place(Kind kind, float u, float v)
    {
        int k = (int)kind; float x = k % Wide * TileW + Margin + u * (TileW - 2 * Margin), y = k / Wide * TileH + Margin + (1f - v) * (TileH - 2 * Margin);
        return new(x / (Wide * TileW), 1f - y / (High * TileH));
    }
    /// <summary>The way that place faces. u = 0.75 looks to -z.</summary>
    public static Vector3 Globe(float u, float v) { float a = u * MathF.Tau, b = (v - 0.5f) * MathF.PI, c = MathF.Cos(b); return new(c * MathF.Cos(a), MathF.Sin(b), c * MathF.Sin(a)); }
    public static float Size(Kind kind) => kind switch { Kind.Dodge or Kind.Blue or Kind.Duck => Radius, Kind.Basket => 0.12f, Kind.Volley => 0.105f, Kind.Foot => 0.11f, Kind.Medicine => 0.15f, _ => 0.09f };

    struct Skin { public Vector3 Color; public float Smooth, Height, Open; }

    /// <summary>What is printed on them.</summary>
    static Dictionary<string, float[]> Printed() => new Dictionary<string, float[]> { ["basket"] = Draw(c => { Atlas.Text(c, "MITTEN", "Collegiate", new SKRect(-420, -190, 420, 60), SKColors.White, 0f); Atlas.Text(c, "INDOOR · SIZE 7", "BarlowBold", new SKRect(-330, 90, 330, 190), SKColors.White, 0f); }), ["volley"] = Draw(c => { Atlas.Text(c, "DIPPER", "Righteous", new SKRect(-420, -150, 420, 90), SKColors.White, 0f); Atlas.Text(c, "SOFT TOUCH", "BarlowBold", new SKRect(-300, 110, 300, 190), SKColors.White, 0f); }), ["kilos"] = Draw(c => { Atlas.Text(c, "3 KG", "Slab", new SKRect(-330, -170, 330, 170), SKColors.White, 0f); using var ring = Atlas.Line(SKColors.White, 16f); c.DrawCircle(0f, 0f, 430f, ring); }), ["foot"] = Draw(c => { Atlas.Text(c, "QUACK UTD", "Bebas", new SKRect(-400, -110, 400, 110), SKColors.White, 0f); }) };

    public static void Skins(string sources, string to)
    {
        var maps = Read(sources); var words = Printed();
        var skin = new Img(Wide * TileW, High * TileH); var relief = new Img(skin.W, skin.H);
        Parallel.For(0, skin.H, y =>
        {
            for (int x = 0; x < skin.W; x++)
            {
                var kind = (Kind)(y / TileH * Wide + x / TileW); float r = Size(kind); var color = Vector4.Zero; var slope = Vector2.Zero; float open = 0f; const int n = 2;
                for (int s = 0; s < n * n; s++)
                {
                    float u = (x % TileW + (s % n + 0.5f) / n - Margin) / (TileW - 2 * Margin), v = Math.Clamp(1f - (y % TileH + (s / n + 0.5f) / n - Margin) / (TileH - 2 * Margin), 0.0004f, 0.9996f); var d = Globe(u, v); var east = new Vector3(-MathF.Sin(u * MathF.Tau), 0f, MathF.Cos(u * MathF.Tau)); var north = Vector3.Normalize(Vector3.Cross(d, east)); if (north.Y < 0f) north = -north;
                    const float e = 0.004f; var here = Of(maps, words, kind, d); float dx = (Of(maps, words, kind, Vector3.Normalize(d + east * e)).Height - here.Height) / (e * r), dy = (Of(maps, words, kind, Vector3.Normalize(d + north * e)).Height - here.Height) / (e * r);
                    color += new Vector4(here.Color, here.Smooth); slope += new Vector2(dx, dy); open += here.Open;
                }
                color /= n * n; slope /= n * n; if (slope.Length() > Steepest) slope *= Steepest / slope.Length(); var normal = Vector3.Normalize(new Vector3(-slope.X, -slope.Y, 1f));
                skin.P[y * skin.W + x] = Vector4.Clamp(color, Vector4.Zero, Vector4.One); relief.P[y * skin.W + x] = new Vector4(normal.X * 0.5f + 0.5f, normal.Y * 0.5f + 0.5f, open / (n * n), 1f);
            }
        });
        skin.Save(Path.Combine(to, "balls.png")); relief.Save(Path.Combine(to, "balls_n.png"), true);
    }

    static Skin Of(Maps m, Dictionary<string, float[]> words, Kind kind, Vector3 d)
    {
        float grey = Cloud(d, 5f, 3, 41f), worn = Smooth(0.42f, 0.72f, Cloud(d, 2.6f, 3, 3f)), dirt = Smooth(0.5f, 0.78f, Cloud(d, 3.4f, 4, 91f)), grain = Scan(m.Grain, d, kind == Kind.Medicine ? 1.1f : 1.9f, 0.13f) / m.GrainAverage - 1f; var s = new Skin { Open = 1f };
        switch (kind)
        {
            case Kind.Dodge: case Kind.Blue:
            {
                var at = Shape(m, d); var c = Colour(m, d, at); s.Color = new(c.X, c.Y, c.Z); s.Smooth = c.W; s.Height = at.Height; s.Open = (at.Weave ? 0.42f + 0.58f * at.Top : 1f) * (1f - 0.4f * at.Seam) * (1f - 0.45f * at.Valve);
                if (kind == Kind.Blue) s.Color = new Vector3(s.Color.Y * 0.8f + s.Color.Z * 0.35f, s.Color.X * 0.16f + s.Color.Y * 0.9f, s.Color.X * 0.62f + s.Color.Z * 0.6f); return s;
            }
            case Kind.Basket:
            {
                float turn = MathF.Atan2(d.Y, d.Z), side = MathF.Abs(MathF.Acos(Math.Clamp(MathF.Abs(d.X), 0f, 1f)) - (51f + 7f * MathF.Cos(2f * turn)) * Deg), away = MathF.Min(side, MathF.Min(MathF.Abs(MathF.Asin(d.X)), MathF.Abs(MathF.Asin(d.Y)))) * 120f;      // mm to the next seam
                float seam = 1f - Smooth(2.3f, 3.1f, away), pebble = Smooth(0.34f, 0.7f, Noise(d * 46f)) * (1f - Smooth(-0.6f, 0.4f, 4.2f - away)), print = Stamp(words["basket"], d, Vector3.Normalize(new(0.3f, 0.28f, -1f)), 0.21f) * (1f - 0.75f * Smooth(0.5f, 0.7f, Cloud(d, 9f, 4, 23f)));
                s.Color = Vector3.Lerp(Rgb(196, 86, 34), Rgb(222, 128, 66), 0.5f * worn + 0.35f * pebble) * (0.86f + 0.28f * grey); s.Color = Vector3.Lerp(s.Color, Rgb(92, 52, 34), 0.45f * dirt * (1f - 0.6f * pebble)); s.Color = Vector3.Lerp(s.Color, Rgb(28, 24, 24), MathF.Max(0.93f * seam, 0.88f * print)); s.Smooth = 0.42f + 0.16f * worn - 0.12f * dirt - 0.05f * seam;
                s.Height = 0.00045f * pebble - 0.0011f * (1f - Smooth(1.6f, 3.6f, away)) + 0.0009f * (Cloud(d, 2.4f, 2, 19f) - 0.5f); s.Open = 1f - 0.45f * seam - 0.12f * (1f - pebble); return s;
            }
            case Kind.Volley:
            {
                var a = Vector3.Abs(d); float across, along; int face; if (a.X >= a.Y && a.X >= a.Z) { face = 0; across = d.Z / a.X; along = d.Y / a.X; } else if (a.Y >= a.Z) { face = 1; across = d.X / a.Y; along = d.Z / a.Y; } else { face = 2; across = d.Y / a.Z; along = d.X / a.Z; }
                float bend = 1f / (1f + across * across), away = MathF.Min(MathF.Abs(MathF.Abs(across) - 0.333f) * bend, (1f - MathF.Max(MathF.Abs(across), MathF.Abs(along))) * 0.7f) * 105f, seam = 1f - Smooth(0.5f, 1.3f, away); bool middle = MathF.Abs(across) < 0.333f; float print = middle ? Stamp(words["volley"], d, -Vector3.UnitZ, 0.33f) : 0f;
                s.Color = (middle ? Rgb(238, 232, 218) : face == 1 ? Rgb(236, 178, 40) : Rgb(32, 66, 158)) * (0.9f + 0.2f * grey); s.Color = Vector3.Lerp(s.Color, Rgb(120, 104, 84), 0.4f * dirt + 0.12f * worn); s.Color = Vector3.Lerp(s.Color, Rgb(40, 36, 34), MathF.Max(0.75f * seam, 0.8f * print)); s.Smooth = 0.5f - 0.18f * dirt - 0.1f * seam;
                s.Height = -0.0013f * MathF.Exp(-away * away / 5f) + 0.00005f * grain + 0.0007f * (Cloud(d, 2.4f, 2, 19f) - 0.5f); s.Open = 1f - 0.5f * MathF.Exp(-away * away / 4f); return s;
            }
            case Kind.Foot:
            {
                const float phi = 1.618034f; float first = -9f, second = -9f; bool dark = false; void Try(float x, float y, float z, float r, bool five) { float w = (d.X * x + d.Y * y + d.Z * z) / (MathF.Sqrt(x * x + y * y + z * z) * r); if (w > first) { second = first; first = w; dark = five; } else if (w > second) second = w; }
                foreach (float a in Both) foreach (float b in Both) { Try(0f, a, b * phi, 2.32744f, true); Try(a, b * phi, 0f, 2.32744f, true); Try(b * phi, 0f, a, 2.32744f, true); Try(0f, a * phi, b / phi, 2.26728f, false); Try(b / phi, 0f, a * phi, 2.26728f, false); Try(a * phi, b / phi, 0f, 2.26728f, false); foreach (float c in Both) Try(a, b, c, 2.26728f, false); }
                float away = (first - second) * 2.3f / 0.68f * 110f, seam = 1f - Smooth(0.5f, 1.4f, away), print = dark ? 0f : Stamp(words["foot"], d, Vector3.Normalize(new(1f, 1f, -1f)), 0.2f);
                s.Color = (dark ? Rgb(26, 28, 38) : Rgb(236, 234, 226)) * (0.92f + 0.16f * grey); s.Color = Vector3.Lerp(s.Color, Rgb(118, 104, 82), 0.5f * dirt + 0.14f * worn); s.Color = Vector3.Lerp(s.Color, Rgb(38, 35, 34), MathF.Max(0.7f * seam, 0.85f * print)); s.Smooth = 0.56f - 0.24f * dirt - 0.1f * seam;
                s.Height = -0.0014f * MathF.Exp(-away * away / 6f) + 0.00004f * grain + 0.0006f * (Cloud(d, 2.4f, 2, 19f) - 0.5f); s.Open = 1f - 0.5f * MathF.Exp(-away * away / 4f); return s;
            }
            case Kind.Medicine:
            {
                float lat = MathF.Asin(Math.Clamp(d.Y, -1f, 1f)) / Deg, lon = MathF.Atan2(d.Z, d.X) / MathF.Tau * 8f + 8.25f, q = lon - MathF.Floor(lon) - 0.5f, flat = MathF.Sqrt(MathF.Max(0f, 1f - d.Y * d.Y)); bool cap = MathF.Abs(lat) > 58f; float edge = MathF.Abs(MathF.Abs(lat) - 58f) * Deg * 150f, gore = (0.5f - MathF.Abs(q)) * MathF.Tau / 8f * flat * 150f, away = cap ? edge : MathF.Min(edge, gore), seam = 1f - Smooth(0.7f, 1.7f, away);
                // Thread along both sides of every seam
                float run = (edge < gore || cap ? lon / 8f * MathF.Tau * flat : lat * Deg) * 150f / 8f, stitch = (1f - Smooth(0.7f, 1.3f, MathF.Abs(away - 4.6f))) * (1f - Smooth(0.25f, 0.33f, MathF.Abs(run - MathF.Floor(run) - 0.5f))); float kilos = d.Y > 0f ? Stamp(words["kilos"], d, Vector3.UnitY, 0.42f) : 0f, crease = Smooth(0.52f, 0.62f, Cloud(new(d.X * 3f, d.Y * 1.2f, d.Z * 3f), 4f, 4, 13f));
                s.Color = Vector3.Lerp(Rgb(112, 58, 30), Rgb(170, 108, 62), 0.55f * worn + 0.5f * (grey - 0.3f)); s.Color = Vector3.Lerp(s.Color, Rgb(66, 34, 20), 0.4f * crease + 0.35f * dirt); s.Color = Vector3.Lerp(s.Color, Rgb(40, 22, 14), 0.85f * seam); s.Color = Vector3.Lerp(s.Color, Rgb(222, 200, 158), 0.9f * stitch); s.Color = Vector3.Lerp(s.Color, Rgb(38, 24, 18), 0.8f * kilos * (1f - 0.6f * worn)); s.Smooth = 0.5f + 0.14f * worn - 0.2f * dirt - 0.1f * seam;
                s.Height = -0.0024f * MathF.Exp(-away * away / 14f) + 0.0007f * stitch + 0.00016f * grain - 0.0004f * crease + 0.004f * (Cloud(d, 2.2f, 2, 19f) - 0.5f); s.Open = 1f - 0.5f * MathF.Exp(-away * away / 8f); return s;
            }
            case Kind.Foam:
            {
                float pit = Smooth(0.6f, 0.8f, Noise(d * 34f)) * Smooth(0.3f, 0.5f, Noise(d * 11f + new Vector3(7f))), small = Smooth(0.55f, 0.75f, Noise(d * 70f)); s.Color = Rgb(232, 232, 230) * (0.9f + 0.2f * grey) * (1f - 0.35f * pit - 0.08f * small); s.Color = Vector3.Lerp(s.Color, Rgb(120, 112, 100), 0.35f * dirt); s.Smooth = 0.12f; s.Height = -0.0016f * pit - 0.0003f * small + 0.0012f * (Cloud(d, 3f, 2, 19f) - 0.5f); s.Open = 1f - 0.4f * pit; return s;
            }
            default:
            {
                // The school's duck looks out of it
                float x = MathF.Atan2(d.X, -d.Z) / Deg, y = MathF.Asin(Math.Clamp(d.Y, -1f, 1f)) / Deg, polar = 90f - MathF.Abs(y); var yellow = Vector3.Lerp(Rgb(246, 192, 30), Rgb(252, 214, 84), 0.4f * worn) * (0.92f + 0.16f * grey); s.Color = yellow; s.Smooth = 0.74f - 0.2f * dirt - 0.08f * worn; float Oval(float cx, float cy, float rx, float ry, float soft) => 1f - Smooth(1f - soft, 1f, MathF.Sqrt((x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry)));
                float ax = MathF.Abs(x); foreach (float side in Both) { float white = Oval(side * 19f, 14f, 12.5f, 16f, 0.05f), rim = Oval(side * 19f, 14f, 14f, 17.6f, 0.05f); s.Color = Vector3.Lerp(s.Color, Rgb(24, 20, 20), rim); s.Color = Vector3.Lerp(s.Color, Rgb(250, 250, 246), white); s.Color = Vector3.Lerp(s.Color, Rgb(20, 18, 20), Oval(side * 16f, 12f, 6.4f, 9f, 0.08f)); s.Color = Vector3.Lerp(s.Color, Rgb(250, 250, 246), Oval(side * 16f - 2f, 16f, 2f, 2.6f, 0.2f)); }
                // A wide bill with a line where it opens
                float lip = -16f + 0.0045f * x * x, bill = Oval(0f, -15f, 31f, 13.5f, 0.05f), line = 1f - Smooth(0.7f, 1.3f, MathF.Abs(y - lip)); s.Color = Vector3.Lerp(s.Color, Rgb(24, 20, 20), Oval(0f, -15f, 32.8f, 15.2f, 0.05f)); s.Color = Vector3.Lerp(s.Color, Rgb(240, 120, 24) * (y < lip ? 0.78f : 1f), bill); s.Color = Vector3.Lerp(s.Color, Rgb(24, 20, 20), MathF.Max(line * bill * (ax < 27f ? 1f : 0f), MathF.Max(Oval(-5f, -8f, 1.5f, 2.2f, 0.2f), Oval(5f, -8f, 1.5f, 2.2f, 0.2f))));
                float band = 1f - Smooth(8.2f, 8.6f, MathF.Abs(y - 42f)), stripe = 1f - Smooth(1f, 1.4f, MathF.Abs(y - 42f)); s.Color = Vector3.Lerp(s.Color, Rgb(190, 28, 38), band); s.Color = Vector3.Lerp(s.Color, Rgb(246, 244, 238), band * stripe); float valve = d.Y < 0f ? 1f - Smooth(1.8f, 2.1f, polar) : 0f, seam = 1f - Smooth(0.2f, 0.5f, MathF.Abs(MathF.Atan2(d.Z, d.X) / Deg - 0f)); s.Color = Vector3.Lerp(s.Color, Rgb(40, 36, 36), valve);
                s.Color = Vector3.Lerp(s.Color, Rgb(126, 104, 70), 0.3f * dirt); s.Height = 0.0004f * seam - 0.002f * valve + 0.0011f * (Cloud(d, 3.1f, 2, 19f) - 0.5f) + 0.00003f * grain; s.Open = 1f - 0.5f * valve; return s;
            }
        }
    }
    static readonly float[] Both = { 1f, -1f };

    /// <summary>How much of something drawn covers this place: around "at", "size" to the edge of the canvas (1 = 45 degrees).</summary>
    static float Stamp(float[] drawn, Vector3 d, Vector3 at, float size)
    {
        float k = Vector3.Dot(d, at); if (k < 0.3f) return 0f; var right = Vector3.Normalize(Vector3.Cross(MathF.Abs(at.Y) > 0.95f ? Vector3.UnitZ : Vector3.UnitY, -at)); var up = Vector3.Cross(-at, right); float x = (Vector3.Dot(d, right) / k / size * 0.5f + 0.5f) * Canvas - 0.5f, y = (0.5f - Vector3.Dot(d, up) / k / size * 0.5f) * Canvas - 0.5f; int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
        if (x0 < 0 || y0 < 0 || x0 >= Canvas - 1 || y0 >= Canvas - 1) return 0f; float fx = x - x0, fy = y - y0; int i = y0 * Canvas + x0; return Mix(Mix(drawn[i], drawn[i + 1], fx), Mix(drawn[i + Canvas], drawn[i + Canvas + 1], fx), fy);
    }
}
