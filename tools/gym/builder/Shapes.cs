using System.Numerics;
using SkiaSharp;

/// <summary>Outlines: letters that stand off a wall, stars, crests.</summary>
sealed class Outline
{
    /// <summary>Closed lines, in the units of what made them; y up.</summary>
    public readonly List<Vector2[]> Lines = new();
    public Vector2 Min, Max;
    public Vector2 Size => Max - Min;

    Outline Measure()
    {
        Min = new Vector2(float.MaxValue); Max = new Vector2(float.MinValue);
        foreach (var line in Lines) foreach (var p in line) { Min = Vector2.Min(Min, p); Max = Vector2.Max(Max, p); }
        return this;
    }

    /// <summary>Text with capitals 1 high, starting at 0.</summary>
    public static Outline Text(string text, string face, float spacing = 0f, int steps = 7)
    {
        using var path = Letters.Text(text, face, spacing); using var capital = Letters.Text("H", face);
        return From(path, 1f / capital.TightBounds.Height, steps);
    }

    public static Outline From(SKPath path, float scale, int steps = 7)
    {
        var made = new Outline(); var line = new List<Vector2>();
        void Close()
        {
            for (int i = line.Count - 1; i > 0; i--) if ((line[i] - line[i - 1]).Length() < 1e-4f) line.RemoveAt(i);
            while (line.Count > 1 && (line[^1] - line[0]).Length() < 1e-4f) line.RemoveAt(line.Count - 1);
            if (line.Count > 2) made.Lines.Add(line.ToArray());
            line.Clear();
        }
        Vector2 P(SKPoint p) => new(p.X * scale, -p.Y * scale);
        using var iterator = path.CreateIterator(false); var points = new SKPoint[4]; SKPathVerb verb;
        while ((verb = iterator.Next(points)) != SKPathVerb.Done)
        {
            Vector2 a = P(points[0]), b = P(points[1]), c = P(points[2]), d = P(points[3]);
            switch (verb)
            {
                case SKPathVerb.Move: Close(); line.Add(a); break;
                case SKPathVerb.Line: line.Add(b); break;
                case SKPathVerb.Quad: case SKPathVerb.Conic: for (int i = 1; i <= steps; i++) { float t = i / (float)steps, s = 1f - t; line.Add(a * (s * s) + b * (2f * s * t) + c * (t * t)); } break;
                case SKPathVerb.Cubic: for (int i = 1; i <= steps; i++) { float t = i / (float)steps, s = 1f - t; line.Add(a * (s * s * s) + b * (3f * s * s * t) + c * (3f * s * t * t) + d * (t * t * t)); } break;
                case SKPathVerb.Close: Close(); break;
            }
        }
        Close();
        return made.Measure();
    }

    public static Outline Shape(params Vector2[] line) => Of(line);
    public static Outline Of(params Vector2[][] lines) { var made = new Outline(); made.Lines.AddRange(lines); return made.Measure(); }

    public static Vector2[] Star(int points, float outer, float inner, float turn = 0f) =>
        Enumerable.Range(0, points * 2).Select(i => { float a = MathF.PI * i / points + turn, r = i % 2 == 0 ? outer : inner; return new Vector2(MathF.Sin(a) * r, MathF.Cos(a) * r); }).ToArray();

    public bool Inside(Vector2 p)
    {
        bool inside = false;
        foreach (var line in Lines)
            for (int i = 0, j = line.Length - 1; i < line.Length; j = i++)
                if (line[i].Y > p.Y != line[j].Y > p.Y && p.X < (line[j].X - line[i].X) * (p.Y - line[i].Y) / (line[j].Y - line[i].Y) + line[i].X) inside = !inside;
        return inside;
    }

}

static class Shapes
{
    /// <summary>An outline standing off a surface: its front and, if deep, its sides. "scale" is the size of 1.</summary>
    public static void Raise(this Model m, Outline outline, Vector3 origin, Vector3 right, Vector3 up, float scale, float depth, Action front, Action sides)
    {
        var n = Vector3.Normalize(Vector3.Cross(up, right));        // towards who reads it
        Vector3 At(Vector2 p, float d) => origin + right * (p.X * scale) + up * (p.Y * scale) + n * d;
        if (front != null)
        {
            front();
            Fill(m, outline, p => At(p, depth), n, scale);
        }
        if (sides == null || depth <= 0f) return;
        sides();
        float tile = 1f / Model.Tile[m.Mat];
        foreach (var line in outline.Lines)
        {
            int count = line.Length; var flat = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                var d = line[(i + 1) % count] - line[i]; var middle = (line[(i + 1) % count] + line[i]) / 2f; var side = Vector2.Normalize(new Vector2(d.Y, -d.X));
                if (outline.Inside(middle + side * 0.004f)) side = -side;
                flat[i] = Vector3.Normalize(right * side.X + up * side.Y);
            }
            float gone = 0f;
            for (int i = 0; i < count; i++)
            {
                Vector2 a = line[i], b = line[(i + 1) % count]; float l = (b - a).Length() * scale;
                // Round where the outline is round, sharp at its corners
                Vector3 before = flat[(i + count - 1) % count], after = flat[(i + 1) % count], here = flat[i];
                var na = Vector3.Dot(before, here) > 0.8f ? Vector3.Normalize(before + here) : here; var nb = Vector3.Dot(after, here) > 0.8f ? Vector3.Normalize(after + here) : here;
                m.Quad(new(At(a, 0f), na, new(gone * tile, 0f)), new(At(b, 0f), nb, new((gone + l) * tile, 0f)), new(At(b, depth), nb, new((gone + l) * tile, depth * tile)), new(At(a, depth), na, new(gone * tile, depth * tile)), here);
                gone += l;
            }
        }
    }

    /// <summary>A flat piece in the shape of an outline: cut into bands between the heights of its corners.</summary>
    public static void Fill(this Model m, Outline outline, Func<Vector2, Vector3> at, Vector3 normal, float scale = 1f)
    {
        float tile = scale / Model.Tile[m.Mat], split = m.Split; m.Split = 0f;
        // Heights close to each other become one. But not where an edge runs level or a line turns back: there it would leave a gap
        var level = new HashSet<float>(); foreach (var line in outline.Lines) for (int i = 0, j = line.Length - 1; i < line.Length; j = i++) { float y = line[i].Y, before = line[j].Y - y, after = line[(i + 1) % line.Length].Y - y; if (MathF.Abs(before) < 1e-4f || before * after > 0f) level.Add(MathF.Round(y, 4)); if (MathF.Abs(before) < 1e-4f) level.Add(MathF.Round(line[j].Y, 4)); }
        var all = outline.Lines.SelectMany(l => l).Select(p => MathF.Round(p.Y, 4)).Distinct().OrderBy(y => y).ToList(); level.Add(all[0]); level.Add(all[^1]); var heights = new List<float>();
        foreach (float y in all)
        {
            bool fixedHere = level.Contains(y); if (heights.Count == 0 || y - heights[^1] >= 0.0015f) { heights.Add(y); continue; }
            if (!fixedHere) continue; if (level.Contains(heights[^1])) heights.Add(y); else heights[^1] = y;
        }
        for (int band = 0; band + 1 < heights.Count; band++)
        {
            float y0 = heights[band], y1 = heights[band + 1], middle = (y0 + y1) / 2f;
            var cuts = new List<(float x, float x0, float x1)>();
            foreach (var line in outline.Lines)
                for (int i = 0, j = line.Length - 1; i < line.Length; j = i++)
                {
                    Vector2 a = line[j], b = line[i]; if (a.Y > middle == b.Y > middle) continue;
                    float X(float y) => a.X + (b.X - a.X) * Math.Clamp((y - a.Y) / (b.Y - a.Y), 0f, 1f);
                    cuts.Add((X(middle), X(y0), X(y1)));
                }
            cuts.Sort((a, b) => a.x.CompareTo(b.x));
            for (int i = 0; i + 1 < cuts.Count; i += 2)
            {
                Model.Corner C(float x, float y) => new(at(new Vector2(x, y)), normal, new Vector2(x, y) * tile);
                m.Quad(C(cuts[i].x0, y0), C(cuts[i + 1].x0, y0), C(cuts[i + 1].x1, y1), C(cuts[i].x1, y1), normal);
            }
        }
        m.Split = split;
    }

    /// <summary>A round lamp, the half of it that shows. Few sides: there are hundreds.</summary>
    public static void Bulb(this Model m, Vector3 at, Vector3 facing, float radius, Vector4 color, float strength, Shine shine = Shine.Steady, float phase = 0f, float halo = 0f, int sides = 6)
    {
        var (mat, chart, tint, own, split) = (m.Mat, m.Chart, m.Tint, m.OwnUv, m.Split);
        m.Shining(color, strength, shine, phase); m.Split = 0f;
        m.Lathe(at, facing, [new(radius * 0.8f, -radius * 0.1f), new(radius, radius * 0.45f), new(radius * 0.72f, radius * 1.05f), new(0f, radius * 1.38f)], sides);
        (m.Mat, m.Chart, m.Tint, m.OwnUv, m.Split) = (mat, chart, tint, own, split);
        if (halo > 0f) m.Halo(at + facing * radius, halo, color, 0.35f, shine, phase, facing);
    }

    /// <summary>A flat rectangle with its own piece of the light map, and rectangular holes (in metres along right and up).</summary>
    public static Chart Panel(this Model m, string name, Vector3 lowerLeft, Vector3 right, Vector3 up, float density, params Vector4[] holes)
    {
        var n = Vector3.Normalize(Vector3.Cross(up, right)); float w = right.Length(), h = up.Length(); Vector3 r = right / w, u = up / h;
        var chart = m.NewChart(name, lowerLeft, right, up, n, density); m.Chart = chart;
        var xs = new List<float> { 0f, w }; var ys = new List<float> { 0f, h };
        foreach (var o in holes) { xs.Add(Math.Clamp(o.X, 0f, w)); xs.Add(Math.Clamp(o.Z, 0f, w)); ys.Add(Math.Clamp(o.Y, 0f, h)); ys.Add(Math.Clamp(o.W, 0f, h)); }
        xs = xs.Distinct().OrderBy(v => v).ToList(); ys = ys.Distinct().OrderBy(v => v).ToList();
        for (int i = 0; i + 1 < xs.Count; i++) for (int j = 0; j + 1 < ys.Count; j++)
        {
            float x = (xs[i] + xs[i + 1]) / 2f, y = (ys[j] + ys[j + 1]) / 2f;
            if (holes.Any(o => x > o.X && x < o.Z && y > o.Y && y < o.W)) continue;
            Vector3 At(float a, float b) => lowerLeft + r * a + u * b;
            m.Flat(At(xs[i], ys[j]), At(xs[i + 1], ys[j]), At(xs[i + 1], ys[j + 1]), At(xs[i], ys[j + 1]), n);
        }
        m.Chart = null;
        return chart;
    }

    /// <summary>
    /// A sheet bent any way: its points by how far across and up (0 to 1). repeat: how often its picture fits on it. What the small things
    /// are made of knows its own size instead: there it goes by how long the sheet's lines are, on the average.
    /// </summary>
    public static void Sheet(this Model m, int across, int rows, Func<float, float, Vector3> at, Vector2 repeat, Vector3 hint = default)
    {
        const float e = 1e-3f;
        Model.Corner Make(int i, int j)
        {
            float u = i / (float)across, v = j / (float)rows; Vector3 p = at(u, v);
            Vector3 du = at(MathF.Min(1f, u + e), v) - at(MathF.Max(0f, u - e), v), dv = at(u, MathF.Min(1f, v + e)) - at(u, MathF.Max(0f, v - e));
            var n = Vector3.Cross(dv, du);
            // Where a whole row comes together in one point, it faces away from the row before it. What is left of its size there is rounding
            bool point = (at(0f, v) - at(0.5f, v)).Length() < 5e-4f && (at(0.25f, v) - at(0.75f, v)).Length() < 5e-4f;
            if (point || n.LengthSquared() < 1e-20f) { float before = v > 0.5f ? v - 0.02f : v + 0.02f; n = p; for (int k = 0; k < 8; k++) n -= at(k / 8f, before) / 8f; if (n.LengthSquared() < 1e-16f) n = Vector3.UnitY; }
            n = Vector3.Normalize(n);
            if (hint != default && Vector3.Dot(n, hint) < 0f) n = -n;
            return new(p, n, new Vector2(u * repeat.X, v * repeat.Y));
        }
        var corners = new Model.Corner[across + 1, rows + 1];
        for (int i = 0; i <= across; i++) for (int j = 0; j <= rows; j++) corners[i, j] = Make(i, j);
        if (m.Mat is Mat.Paint or Mat.Steel or Mat.Rubber or Mat.Cloth or Mat.Wood or Mat.Vinyl)
        {
            float tile = 1f / Model.Tile[m.Mat]; float[] x = new float[across + 1], y = new float[rows + 1];
            for (int i = 1; i <= across; i++) x[i] = x[i - 1] + Enumerable.Range(0, rows + 1).Average(j => (corners[i, j].P - corners[i - 1, j].P).Length()) * tile;
            for (int j = 1; j <= rows; j++) y[j] = y[j - 1] + Enumerable.Range(0, across + 1).Average(i => (corners[i, j].P - corners[i, j - 1].P).Length()) * tile;
            for (int i = 0; i <= across; i++) for (int j = 0; j <= rows; j++) corners[i, j] = corners[i, j] with { Uv = new(x[i], y[j]) };
        }
        for (int i = 0; i < across; i++) for (int j = 0; j < rows; j++)
            m.Quad(corners[i, j], corners[i + 1, j], corners[i + 1, j + 1], corners[i, j + 1], corners[i, j].N + corners[i + 1, j + 1].N);
    }

    /// <summary>A flat ring, or a piece of one, lying in the plane of two directions.</summary>
    public static void Ring(this Model m, Vector3 centre, Vector3 x, Vector3 y, float inner, float outer, int sides, Vector3 normal, float from = 0f, float to = MathF.Tau)
    {
        for (int i = 0; i < sides; i++)
        {
            float a = from + (to - from) * i / sides, b = from + (to - from) * (i + 1) / sides;
            Vector3 P(float r, float t) => centre + x * (MathF.Cos(t) * r) + y * (MathF.Sin(t) * r);
            Vector3 p = P(inner, a), q = P(outer, a), r2 = P(outer, b), s = P(inner, b); var n = Vector3.Normalize(normal);
            m.Quad(new(p, n, m.Project(p, n)), new(q, n, m.Project(q, n)), new(r2, n, m.Project(r2, n)), new(s, n, m.Project(s, n)), n);
        }
    }
}
