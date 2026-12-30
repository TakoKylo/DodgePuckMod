using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

/// <summary>
/// Finds textures that are drawn out: "stretch [how much]" measures for every triangle how long a metre along and across comes out on its
/// picture, and lists where the two differ by more than that (3), or where both are far off, one line for each line of code.
/// Pictures that have no size of their own (prints, letters, what shines) are left out.
/// </summary>
static class Stretch
{
    static readonly HashSet<Mat> Looked = [Mat.Floor, Mat.Block, Mat.Vinyl, Mat.Deck, Mat.Tiles, Mat.Timber, Mat.Concrete, Mat.Corrugated, Mat.Paint, Mat.Steel, Mat.Cloth, Mat.Rubber, Mat.Wood, Mat.Snow];

    /// <summary>What lies here is told in full.</summary>
    static readonly Vector3? Spot = Environment.GetEnvironmentVariable("AT") is { } at ? Read(at) : null;
    static Vector3 Read(string at) { var n = at.Split(',').Select(float.Parse).ToArray(); return new(n[0], n[1], n[2]); }

    public static void Run(Model model, Zone zone, float limit)
    {
        var found = new Dictionary<(Mat, int), (float area, float worst, Vector3 at, float along, float across, int count, string name)>(); double all = 0, bad = 0;
        foreach (var part in model.Parts.Values.Where(p => p.Zone == zone && !p.Name.StartsWith("Far ") && Looked.Contains(p.Mat)))
            for (int i = 0; i + 2 < part.Indices.Count; i += 3)
            {
                Vertex a = part.Vertices[part.Indices[i]], b = part.Vertices[part.Indices[i + 1]], c = part.Vertices[part.Indices[i + 2]];
                Vector3 e1 = b.P - a.P, e2 = c.P - a.P, n = Vector3.Cross(e1, e2); float area = n.Length() / 2f; if (area < 2e-5f) continue; all += area;
                var x = Vector3.Normalize(e1); var y = Vector3.Normalize(Vector3.Cross(n, x)); float tile = Model.Tile[part.Mat];
                // The picture's place as a function of the place on the triangle
                float p1 = e1.Length(), q1 = Vector3.Dot(e2, x), q2 = Vector3.Dot(e2, y); Vector2 d1 = (b.Uv - a.Uv) * tile, d2 = (c.Uv - a.Uv) * tile;
                Vector2 jx = d1 / p1, jy = (d2 - jx * q1) / q2;
                if (Spot is { } spot && Vector3.Distance(Vector3.Clamp(spot, Vector3.Min(a.P, Vector3.Min(b.P, c.P)), Vector3.Max(a.P, Vector3.Max(b.P, c.P))), spot) < 0.01f) Console.WriteLine($"{part.Name} {(part.Made.Count > i / 3 && part.Made[i / 3] >= 0 ? model.Lines[part.Made[i / 3]] : "?")}\n   {a.P} {a.Uv} | {b.P} {b.Uv} | {c.P} {c.Uv}   along {jx} across {jy}");
                float s = jx.LengthSquared() + jy.LengthSquared(), d = MathF.Abs(jx.X * jy.Y - jx.Y * jy.X), r = MathF.Sqrt(MathF.Max(0f, s * s / 4f - d * d)), most = MathF.Sqrt(s / 2f + r), least = MathF.Sqrt(MathF.Max(0f, s / 2f - r));
                if (most <= limit * MathF.Max(least, 1e-4f) && most < limit * 1.5f && most > 0.4f / limit) continue;
                bad += area; int line = part.Made.Count > i / 3 ? part.Made[i / 3] : -1; var key = (part.Mat, line); float worst = most / MathF.Max(least, 1e-3f); var had = found.GetValueOrDefault(key);
                found[key] = had.count == 0 || worst * area > had.worst ? (had.area + area, worst * area, (a.P + b.P + c.P) / 3f, most, least, had.count + 1, part.Name) : (had.area + area, had.worst, had.at, had.along, had.across, had.count + 1, had.name);
            }
        foreach (var ((mat, line), o) in found.OrderByDescending(f => f.Value.area).Take(90)) Console.WriteLine($"{o.area * 1e4f,9:0} cm2 {o.count,6} x  {o.along,6:0.00} : {o.across,5:0.00}  {mat,-10} at {o.at.X:0.00},{o.at.Y:0.00},{o.at.Z:0.00}  {o.name}  {(line >= 0 ? model.Lines[line] : "?")}");
        Console.WriteLine($"{bad:0.0} of {all:0} square metres");
    }
}
