using System.Collections.Concurrent;
using System.Numerics;

/// <summary>Finds what goes through what: things of two different groups whose surfaces cross, such as a crank inside a wall bar. Things that only touch, or stand up to "Deep" inside each other, are left out.</summary>
static class Through
{
    const float Cube = 0.1f, Deep = 0.004f; const int Nx = 720, Ny = 150, Nz = 1100;
    readonly record struct Tri(Vector3 A, Vector3 B, Vector3 C, Vector3 N, ushort Group, int Line);

    static IEnumerable<int> Cubes(Tri t)
    {
        Vector3 low = Vector3.Min(t.A, Vector3.Min(t.B, t.C)), high = Vector3.Max(t.A, Vector3.Max(t.B, t.C)); float reach = Cube / 2f * (MathF.Abs(t.N.X) + MathF.Abs(t.N.Y) + MathF.Abs(t.N.Z)) + 1e-4f;
        int x0 = (int)(low.X / Cube + Nx / 2), x1 = (int)(high.X / Cube + Nx / 2), y0 = (int)(low.Y / Cube + 5), y1 = (int)(high.Y / Cube + 5), z0 = (int)(low.Z / Cube + Nz / 2), z1 = (int)(high.Z / Cube + Nz / 2);
        if (x0 < 0 || y0 < 0 || z0 < 0 || x1 >= Nx || y1 >= Ny || z1 >= Nz) yield break;
        for (int z = z0; z <= z1; z++) for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            var middle = new Vector3((x + 0.5f - Nx / 2) * Cube, (y + 0.5f - 5) * Cube, (z + 0.5f - Nz / 2) * Cube);
            if (MathF.Abs(Vector3.Dot(t.N, middle - t.A)) <= reach) yield return (z * Ny + y) * Nx + x;
        }
    }

    /// <summary>How deep the side a-b goes through the triangle, 0 if it doesn't.</summary>
    static float Crosses(Vector3 a, Vector3 b, in Tri t, out Vector3 at)
    {
        at = default; float da = Vector3.Dot(t.N, a - t.A), db = Vector3.Dot(t.N, b - t.A); if (da * db >= 0f || MathF.Min(MathF.Abs(da), MathF.Abs(db)) < Deep) return 0f;
        at = Vector3.Lerp(a, b, da / (da - db)); var p = at; float Inside(Vector3 from, Vector3 to, Vector3 n) => Vector3.Dot(Vector3.Cross(to - from, p - from), n) / (to - from).Length();
        float margin = MathF.Min(Inside(t.A, t.B, t.N), MathF.Min(Inside(t.B, t.C, t.N), Inside(t.C, t.A, t.N))); return margin < 0.001f ? 0f : MathF.Min(2f * margin, MathF.Min(MathF.Abs(da), MathF.Abs(db)));
    }

    /// <summary>
    /// With "level" 0 things are told apart by the group they belong to. From 1 on also what was put next to each other inside a
    /// group: the first place where its things part, the second one, and so on.
    /// </summary>
    public static void Run(Model model, Zone zone, int level, string[] only)
    {
        var places = model.Put_; var kids = new int[places.Count]; var used = new bool[places.Count]; foreach (var part in model.Parts.Values.Where(p => !p.IsRough)) foreach (int k in part.Placed) for (int at = k; at >= 0 && !used[at]; at = places[at].In) { used[at] = true; if (places[at].In >= 0) kids[places[at].In]++; }
        string Which(int place) { var path = new List<int>(); for (int at = place; at > 0; at = places[at].In) { path.Add(at); if (places[at].What[0] == '<') break; } path.Reverse(); string name = path.Count > 0 ? places[path[0]].What : "the hall"; int left = level; for (int k = 1; k < path.Count && left > 0; k++) if (kids[path[k - 1]] > 1) { left--; string what = places[path[k]].What; name += $" #{path[k]} {(what.Length > 70 ? what[..70] : what).Replace('\n', ' ').Replace('\r', ' ')}"; } return name; }
        var known = new Dictionary<int, ushort>(); var names = new List<string> { "" }; var ids = new Dictionary<string, ushort>(); var all = new List<Tri>();
        foreach (var part in model.Parts.Values.Where(p => p.Zone == zone && !p.IsRough && p.Mat is not (Mat.Flake or Mat.Sky or Mat.Hill or Mat.Halo or Mat.Proxy or Mat.Clear)))
        {
            if (part.Own == null && part.Mat is Mat.Block or Mat.Tiles or Mat.Floor) continue;
            string name = part.Own == null ? "the hall" : part.Own.StartsWith("Near ") ? part.Own[5..] : part.Own; ushort Id(string one) { if (!ids.TryGetValue(one, out ushort had)) { ids[one] = had = checked((ushort)names.Count); names.Add(one); } return had; } ushort whole = level == 0 ? Id(name) : (ushort)0;
            for (int i = 0; i + 2 < part.Indices.Count; i += 3)
            {
                Vector3 a = part.Vertices[part.Indices[i]].P, b = part.Vertices[part.Indices[i + 1]].P, c = part.Vertices[part.Indices[i + 2]].P, n = Vector3.Cross(b - a, c - a); if (n.Length() < 1e-9f) continue;
                ushort id = whole; if (level > 0) { int place = part.Placed[i / 3]; if (!known.TryGetValue(place, out id)) known[place] = id = Id(Which(place)); }
                all.Add(new(a, b, c, Vector3.Normalize(n), id, part.Made.Count > i / 3 ? part.Made[i / 3] : -1));
            }
        }
        // Cubes that hold things of more than one group, and what is in them
        var first = new ushort[Nx * Ny * Nz]; var several = new System.Collections.BitArray(first.Length); foreach (var t in all) foreach (int at in Cubes(t)) { if (first[at] == 0) first[at] = t.Group; else if (first[at] != t.Group) several[at] = true; }
        var inside = new Dictionary<int, List<int>>(); for (int k = 0; k < all.Count; k++) foreach (int at in Cubes(all[k])) if (several[at]) { if (!inside.TryGetValue(at, out var list)) inside[at] = list = new(); list.Add(k); }
        Console.WriteLine($"{all.Count / 1000}k triangles of {names.Count - 1} groups, {inside.Count} cubes with more than one of them");
        var found = new ConcurrentDictionary<(ushort, ushort), ConcurrentDictionary<(int, int), (int n, float deep, Vector3 at)>>();
        Parallel.ForEach(inside.Values, list =>
        {
            foreach (var one in list.GroupBy(k => all[k].Group)) foreach (var two in list.GroupBy(k => all[k].Group)) if (one.Key != two.Key) foreach (int i in one)
            {
                var a = all[i]; Vector3 low = Vector3.Min(a.A, Vector3.Min(a.B, a.C)), high = Vector3.Max(a.A, Vector3.Max(a.B, a.C));
                foreach (int j in two)
                {
                    var b = all[j]; if (MathF.Min(b.A.X, MathF.Min(b.B.X, b.C.X)) > high.X || MathF.Max(b.A.X, MathF.Max(b.B.X, b.C.X)) < low.X || MathF.Min(b.A.Y, MathF.Min(b.B.Y, b.C.Y)) > high.Y || MathF.Max(b.A.Y, MathF.Max(b.B.Y, b.C.Y)) < low.Y || MathF.Min(b.A.Z, MathF.Min(b.B.Z, b.C.Z)) > high.Z || MathF.Max(b.A.Z, MathF.Max(b.B.Z, b.C.Z)) < low.Z) continue;
                    foreach (var (p, q) in new[] { (a.A, a.B), (a.B, a.C), (a.C, a.A) })
                    {
                        float deep = Crosses(p, q, b, out var at); if (deep == 0f) continue; bool swap = a.Group > b.Group; var key = swap ? (b.Group, a.Group) : (a.Group, b.Group); var lines = swap ? (b.Line, a.Line) : (a.Line, b.Line);
                        found.GetOrAdd(key, _ => new()).AddOrUpdate(lines, (1, deep, at), (_, had) => (had.n + 1, MathF.Max(had.deep, deep), deep > had.deep ? at : had.at));
                    }
                }
            }
        });
        string Line(int k) => k >= 0 ? model.Lines[k] : "?"; int shown = 0;
        foreach (var (key, lines) in found.OrderByDescending(f => f.Value.Values.Max(v => v.deep)).Where(f => only.Length == 0 || only.Any(o => names[f.Key.Item1].Contains(o) || names[f.Key.Item2].Contains(o))))
        {
            if (++shown > 4000) break; var worst = lines.OrderByDescending(l => l.Value.deep).First(); var at = worst.Value.at;
            Console.WriteLine($"{lines.Values.Sum(l => l.n),6}  {names[key.Item1]} | {names[key.Item2]}   {worst.Value.deep * 1000f:0} mm deep at {at.X:0.00},{at.Y:0.00},{at.Z:0.00}   {Line(worst.Key.Item1)} | {Line(worst.Key.Item2)}");
        }
        Console.WriteLine(found.Count + " pairs of groups go through each other");
    }
}
