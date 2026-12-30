using System.Numerics;

/// <summary>What everything is built with: colours, prints, steel sections, sheeting, small things that stand around.</summary>
abstract partial class Builder
{
    /// <summary>One after the other. With STEPS set in the environment it says how many triangles each has made.</summary>
    protected void Steps(params (string name, Action act)[] all)
    {
        bool say = Environment.GetEnvironmentVariable("STEPS") != null; int Count() => m.Parts.Values.Sum(p => p.Indices.Count / 3);
        foreach (var (name, act) in all) { int before = Count(); act(); if (say) Console.WriteLine($"    {name}: {(Count() - before) / 1000f:0.0}k"); }
    }

    protected readonly Model m;
    protected readonly List<Lamp> lamps;
    protected readonly Art art;
    protected readonly Zone zone;

    protected static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    protected const float Split = 1.4f;

    protected Builder(Model model, List<Lamp> lamps, Art art, Zone zone) { m = model; this.lamps = lamps; this.art = art; this.zone = zone; m.Zone = zone; m.Split = Split; }

    // ---- colours ----

    protected static Vector4 Rgb(int r, int g, int b, float gloss = 1f) => Model.Rgb(r, g, b, gloss);
    protected static readonly Vector4 White = Rgb(238, 241, 244), Bright = Rgb(255, 252, 246), Black = Rgb(26, 27, 30), Iron = Rgb(66, 69, 74, 0.9f), Dark = Rgb(44, 46, 50, 0.9f), Alu = Rgb(196, 200, 206), Plated = Rgb(160, 165, 172, 0.9f);
    protected static readonly Vector4 Royal = Rgb(28, 63, 196), Navy = Rgb(20, 33, 63), Crimson = Rgb(205, 22, 44), Yellow = Rgb(250, 196, 18), Orange = Rgb(236, 98, 24), Cream = Rgb(232, 222, 196);

    protected static Vector3 L(Vector4 c, float strength) => new Vector3(c.X, c.Y, c.Z) * strength;
    protected static float R(int seed, int k) => Model.Random(seed, k);

    /// <summary>To the right for somebody who looks at a wall that faces n.</summary>
    protected static Vector3 Right(Vector3 n) => Vector3.Normalize(Vector3.Cross(n, Y));

    protected void On(Mat mat, Vector4 tint) { m.Mat = mat; m.Tint = tint; m.Chart = null; m.OwnUv = null; }
    protected void On(Mat mat) => On(mat, Vector4.One);

    // ---- pictures ----

    /// <summary>A print, h high, in the middle of its place. lit: with a lamp behind it, so bright.</summary>
    protected void Print(string name, Vector3 centre, Vector3 right, Vector3 up, float h, float lit = 0f, float w = 0f)
    {
        if (w <= 0f) w = h * art.PrintAspect(name); Print(art.Print(name), centre, right, up, w, h, lit);
    }

    protected void Print(Vector4 uv, Vector3 centre, Vector3 right, Vector3 up, float w, float h, float lit = 0f)
    {
        var (mat, tint, chart, own) = (m.Mat, m.Tint, m.Chart, m.OwnUv);
        On(Mat.Print, lit > 0f ? new Vector4(lit, lit, lit, 0f) : Vector4.One);
        m.Picture(centre - right * (w / 2f) - up * (h / 2f), right * w, up * h, uv);
        (m.Mat, m.Tint, m.Chart, m.OwnUv) = (mat, tint, chart, own);
    }

    /// <summary>How wide painted letters come out, for each metre of their height: their place in the picture has a margin all around.</summary>
    protected float Wide(string name) { var uv = art.Sign(name); float px = (uv.W - uv.Y) * Letters.High, margin = 2f * Letters.Reach; return (px * art.SignAspect(name) - margin) / (px - margin); }

    /// <summary>Painted letters, h high.</summary>
    protected void Painted(string name, Vector3 centre, Vector3 right, Vector3 up, float h, Vector4 color, float fat = 0.5f)
    {
        var (mat, tint, chart, own, split) = (m.Mat, m.Tint, m.Chart, m.OwnUv, m.Split); m.Split = 0f;
        On(Mat.Letters, new Vector4(color.X, color.Y, color.Z, fat)); var uv = art.Sign(name); float px = (uv.W - uv.Y) * Letters.High; h *= px / (px - 2f * Letters.Reach); float w = h * art.SignAspect(name);
        m.Picture(centre - right * (w / 2f) - up * (h / 2f), right * w, up * h, uv);
        (m.Mat, m.Tint, m.Chart, m.OwnUv, m.Split) = (mat, tint, chart, own, split);
    }

    // ---- sheeting and steel ----

    /// <summary>A flat wall with its own piece of the light map, its texture running along right and up, and rectangular holes (metres along both).</summary>
    /// <summary>A floor whose light is worked out finer where things stand on it. near, holes: x0, z0, x1, z1 in the hall.</summary>
    protected void Floor(string name, float x0, float z0, float x1, float z1, float y, float density, float fine, IEnumerable<Vector4> near, params Vector4[] holes)
    {
        var spots = near.Select(n => new Vector4(MathF.Max(n.X, x0), MathF.Max(n.Y, z0), MathF.Min(n.Z, x1), MathF.Min(n.W, z1))).Where(n => n.Z - n.X > 0.05f && n.W - n.Y > 0.05f).ToArray(); float tile = 1f / Model.Tile[m.Mat]; var rest = m.NewChart(name, new(x0, y, z0), X * (x1 - x0), Z * (z1 - z0), Y, density); var charts = spots.Select(n => m.NewChart(name + " near", new(n.X, y, n.Y), X * (n.Z - n.X), Z * (n.W - n.Y), Y, fine)).ToArray();
        float[] Lines(float a, float b, Func<Vector4, float> low, Func<Vector4, float> high) => spots.Concat(holes).SelectMany(o => new[] { low(o), high(o) }).Where(v => v > a && v < b).Append(a).Append(b).Distinct().OrderBy(v => v).ToArray(); var xs = Lines(x0, x1, o => o.X, o => o.Z); var zs = Lines(z0, z1, o => o.Y, o => o.W);
        for (int i = 0; i + 1 < xs.Length; i++) for (int j = 0; j + 1 < zs.Length; j++)
        {
            float x = (xs[i] + xs[i + 1]) / 2f, z = (zs[j] + zs[j + 1]) / 2f; bool Over(Vector4 o) => x > o.X && x < o.Z && z > o.Y && z < o.W; if (holes.Any(Over)) continue; int k = Array.FindIndex(spots, Over); m.Chart = k < 0 ? rest : charts[k]; Model.Corner C(float a, float b) => new(new(a, y, b), Y, new Vector2(a - x0, b - z0) * tile); m.Quad(C(xs[i], zs[j]), C(xs[i + 1], zs[j]), C(xs[i + 1], zs[j + 1]), C(xs[i], zs[j + 1]), Y);
        }
        m.Chart = null;
    }

    protected void Clad(string name, Vector3 lowerLeft, Vector3 right, Vector3 up, float density, params Vector4[] holes)
    {
        var n = Vector3.Normalize(Vector3.Cross(up, right)); float w = right.Length(), h = up.Length(), tile = 1f / Model.Tile[m.Mat]; Vector3 r = right / w, u = up / h;
        m.Chart = m.NewChart(name, lowerLeft, right, up, n, density);
        var xs = new List<float> { 0f, w }; var ys = new List<float> { 0f, h }; foreach (var o in holes) { xs.Add(Math.Clamp(o.X, 0f, w)); xs.Add(Math.Clamp(o.Z, 0f, w)); ys.Add(Math.Clamp(o.Y, 0f, h)); ys.Add(Math.Clamp(o.W, 0f, h)); }
        xs = xs.Distinct().OrderBy(v => v).ToList(); ys = ys.Distinct().OrderBy(v => v).ToList();
        for (int i = 0; i + 1 < xs.Count; i++) for (int j = 0; j + 1 < ys.Count; j++)
        {
            float x = (xs[i] + xs[i + 1]) / 2f, y = (ys[j] + ys[j + 1]) / 2f; if (holes.Any(o => x > o.X && x < o.Z && y > o.Y && y < o.W)) continue;
            Model.Corner C(float a, float b) => new(lowerLeft + r * a + u * b, n, new Vector2(a, b) * tile);
            m.Quad(C(xs[i], ys[j]), C(xs[i + 1], ys[j]), C(xs[i + 1], ys[j + 1]), C(xs[i], ys[j + 1]), n);
        }
        m.Chart = null;
    }

    /// <summary>A rolled steel section shaped like an I between two points. "deep": the way its web stands.</summary>
    protected void Section(Vector3 from, Vector3 to, Vector3 deep, float depth, float width, float flange, float web)
    {
        var along = Vector3.Normalize(to - from); deep = Vector3.Normalize(deep - along * Vector3.Dot(deep, along)); var side = Vector3.Normalize(Vector3.Cross(along, deep)); float d = depth / 2f, w = width / 2f, t = web / 2f;
        m.Extrude(from, to, side, deep, [new(-w, -d), new(w, -d), new(w, -d + flange), new(t, -d + flange), new(t, d - flange), new(w, d - flange), new(w, d), new(-w, d), new(-w, d - flange), new(-t, d - flange), new(-t, -d + flange), new(-w, -d + flange)]);
    }

    /// <summary>A steel plate with bolts. n: the way it faces.</summary>
    protected void Plate(Vector3 centre, Vector3 right, Vector3 up, float w, float h, float thick, int across, int high, float bolt = 0.028f)
    {
        var n = Vector3.Normalize(Vector3.Cross(up, right)); m.Oriented(centre, right, up, n, new(w / 2f, h / 2f, thick / 2f), 0.006f);
        for (int i = 0; i < across; i++) for (int j = 0; j < high; j++) m.Lathe(centre + right * ((i + 0.5f) / across - 0.5f) * w * 1.0f * 0.86f + up * ((j + 0.5f) / high - 0.5f) * h * 0.9f + n * (thick / 2f), n, [new(bolt, 0f), new(bolt, bolt * 0.7f), new(0f, bolt * 0.75f)], 6);
    }

}
