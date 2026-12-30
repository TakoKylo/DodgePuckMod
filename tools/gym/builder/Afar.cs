using System.Collections.Concurrent;
using System.Numerics;

/// <summary>
/// What things look like from afar, made from the full ones: corners are merged as long as nothing ends up further off than
/// <see cref="Off"/>, and what would be smaller than a pixel is left out. That way nothing vanishes or changes when the game
/// goes from one to the other. "Poc Pops" in the lab shows what still does.
/// </summary>
static class Afar
{
    /// <summary>In metres, for being seen from 24 m away: a pixel is 3.3 cm there, on a screen of 1440 lines.</summary>
    const double Off = 0.008;
    /// <summary>How far a flat face may move towards what it lies on, or away from it: paint is only a millimetre above its board.</summary>
    const double Level = 0.0004;
    /// <summary>Square metres: what covers less than this, seen from anywhere, is left out.</summary>
    const double Least = 0.0008;
    /// <summary>Light is kept in the corners, so large surfaces need some in between.</summary>
    const double Longest = 1.5;

    /// <summary>These hardly look different as they were built by hand, with far fewer triangles.</summary>
    static readonly string[] ByHand = ["duct ", "truss ", "corridor ", "heater ", "tray ", "gallery radiator ", "climbing rope ", "bracing ", "rack ", "store", "stop back", "snack", "springboard", "shutter", "broom"];

    /// <summary>What needs more care than the rest, or less: how far off it may be, and how much may be left out.</summary>
    static (double off, double least) Care(string own) => own switch
    {
        _ when own.StartsWith("lockers") => (0.7, 0.25), _ when own.StartsWith("castle") => (0.4, 1), _ when own.StartsWith("basket") => (1, 0.05),
        // Hundreds of cords and ribbons, a pixel each
        _ when own.StartsWith("net ") => (1, 1.7), _ when own.StartsWith("flag") => (1, 1.8), _ => (1, 1)
    };

    /// <summary>For the list of what is lost, by piece: how much surface it had, how much of it is left, and where.</summary>
    static ConcurrentBag<(string own, Mat mat, Vector3 at, int n, double before, double after, string why, int kept)> lost;

    /// <summary>In place of what was built by hand, for these groups. "said" writes a list.</summary>
    public static void Run(Model model, Func<string, bool> which, float off = 1f, bool said = false)
    {
        var from = model.Parts.Values.Where(p => p.Own != null && p.Own.StartsWith("Near ") && p.Indices.Count > 0 && !ByHand.Any(p.Own[5..].StartsWith) && which(p.Own[5..])).ToArray(); var names = from.Select(p => Builder.Far + p.Own[5..]).ToHashSet();
        lost = said ? new() : null; var made = from.AsParallel().AsOrdered().Select(p => Thin(p, model.Traced, Off * off)).ToArray(); var before = model.Parts.Values.Where(p => p.Own != null && names.Contains(p.Own)).GroupBy(p => p.Own).ToDictionary(g => g.Key, g => g.Sum(p => p.Indices.Count / 3));
        foreach (var key in model.Parts.Where(p => p.Key.Item3 != null && names.Contains(p.Key.Item3)).Select(p => p.Key).ToArray()) model.Parts.Remove(key);
        foreach (var part in made.Where(p => p.Indices.Count > 0)) { model.Parts[(part.Zone, part.Mat, part.Own)] = part; model.Pivots[part.Own] = model.Pivots["Near " + part.Own[Builder.Far.Length..]]; }
        if (!said) return;
        var rows = names.Select(n => (n, full: from.Where(p => Builder.Far + p.Own[5..] == n).Sum(p => p.Indices.Count / 3), hand: before.GetValueOrDefault(n), now: made.Where(p => p.Own == n).Sum(p => p.Indices.Count / 3))).OrderByDescending(r => r.now).ToArray();
        Console.WriteLine($"{rows.Length} groups: {rows.Sum(r => r.full) / 1000}k in full, by hand {rows.Sum(r => r.hand) / 1000}k, now {rows.Sum(r => r.now) / 1000}k"); foreach (var r in rows) Console.WriteLine($"{r.n[Builder.Far.Length..]}: {r.full} in full, by hand {r.hand}, now {r.now}");
        Console.WriteLine("Where the triangles are: material, in full and now, how many such pieces"); string Family(string own) => string.Join(' ', own.Split(' ').Where(w => !int.TryParse(w, out _) && w is not ("east" or "west" or "red" or "blue" or "left" or "right" or "-")));
        foreach (var g in lost.GroupBy(l => Family(l.own)).OrderByDescending(g => g.Sum(l => l.kept)).Take(60)) Console.WriteLine($"  {g.Key}: {g.Sum(l => l.kept)} in {g.Count(l => l.kept > 0)} pieces: " + string.Join("; ", g.Where(l => l.kept > 0).GroupBy(l => (l.mat, l.n)).OrderByDescending(p => p.Sum(l => l.kept)).Take(7).Select(p => $"{p.Key.mat} {p.Key.n} to {p.Average(l => l.kept):0} x {p.Count()} ({p.Average(l => l.before) * 1e4:0} cm2)")));
        Console.WriteLine("Surface lost, by group, in square centimetres: by merging, by leaving out");
        foreach (var g in lost.GroupBy(l => l.own).Select(g => (g.Key, merged: g.Where(l => l.why == "merged").Sum(l => Math.Max(0, l.before - l.after)), left: g.Where(l => l.why != "merged").Sum(l => l.before), all: g)).OrderByDescending(g => g.merged + g.left).Take(60)) Console.WriteLine($"  {g.Key}: {g.merged * 1e4:0} and {g.left * 1e4:0}. " + string.Join("; ", g.all.OrderByDescending(l => l.before - l.after).Take(4).Select(l => $"{l.mat} {l.at.X:0.00},{l.at.Y:0.00},{l.at.Z:0.00} {l.n} triangles {l.before * 1e4:0} to {l.after * 1e4:0} {l.why}")));
    }

    /// <summary>Pictures have to stay where they are on their surface; what repeats goes by the place in the hall.</summary>
    static bool Pictured(Mat mat) => mat is not (Mat.Paint or Mat.Steel or Mat.Rubber or Mat.Cloth or Mat.Wood or Mat.Vinyl or Mat.Concrete or Mat.Corrugated or Mat.Timber or Mat.Block);

    static Part Thin(Part part, bool traced, double off)
    {
        var (finer, smaller) = Care(part.Own[5..]); off *= finer; double least = Least * smaller * (part.Mat == Mat.Glow ? 0.15 : 1);
        var far = new Part(part.Zone, part.Mat, Builder.Far + part.Own[5..]) { Full = part };
        // What isn't a surface at all, or is as simple as can be
        if (part.Mat is Mat.Halo or Mat.Flake or Mat.Net or Mat.Bars or Mat.Letters or Mat.Lettering or Mat.Stencil) { for (int t = 0; t < part.Indices.Count; t += 3) Keep(part, far, t, traced); return far; }

        // Every triangle once, and those that have the same one looking the other way: thin things, seen from both sides
        var raw = new Raw(part); var once = new Dictionary<(int, int, int), int>(); var tris = new List<int>(); var both = new HashSet<int>();
        for (int t = 0; t < part.Indices.Count; t += 3)
        {
            int a = raw.Place[t], b = raw.Place[t + 1], c = raw.Place[t + 2]; if (a == b || b == c || a == c) continue;
            var key = Sorted(a, b, c); if (!once.TryGetValue(key, out int other)) { once[key] = t; tris.Add(t); continue; }
            if ((raw.At(t).Tint - raw.At(other).Tint).LengthSquared() < 1e-3f && Vector3.Dot(raw.Facing(t), raw.Facing(other)) < 0f) { both.Add(other); for (int k = 0; k < 3; k++) raw.Behind(raw.Place[t + k], part.Indices[t + k]); } else tris.Add(t);
        }
        raw.Join(tris, both);
        // What hangs together: over edges that belong to two triangles, one on either side
        var edges = new Dictionary<(int, int), (int first, int second, int n)>();
        for (int k = 0; k < tris.Count; k++) for (int e = 0; e < 3; e++) { int a = raw.Place[tris[k] + e], b = raw.Place[tris[k] + (e + 1) % 3]; var key = Key(a, b); int signed = a < b ? k + 1 : -(k + 1); edges[key] = edges.TryGetValue(key, out var had) ? (had.first, signed, had.n + 1) : (signed, 0, 1); }
        var root = Enumerable.Range(0, tris.Count).ToArray();
        foreach (var e in edges.Values) if (e.n == 2 && Math.Sign(e.first) != Math.Sign(e.second)) { int a = Math.Abs(e.first) - 1, b = Math.Abs(e.second) - 1; if (both.Contains(tris[a]) == both.Contains(tris[b])) root[Root(root, a)] = Root(root, b); }
        foreach (var piece in Enumerable.Range(0, tris.Count).GroupBy(k => Root(root, k)))
        {
            var shell = new Shell(raw, piece.Select(k => tris[k]).ToArray(), both.Contains(tris[piece.First()]), off, least); shell.Into(far, traced);
            if (lost != null) { var (before, after, where, why, kept) = shell.Loss(); lost.Add((part.Own[5..], part.Mat, where, piece.Count(), before, after, why, kept)); }
        }
        return far;
    }

    static int Root(int[] root, int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
    static (int, int) Key(int a, int b) => a < b ? (a, b) : (b, a);
    static (int, int, int) Sorted(int a, int b, int c) { if (a > b) (a, b) = (b, a); if (b > c) (b, c) = (c, b); if (a > b) (a, b) = (b, a); return (a, b, c); }

    static void Keep(Part part, Part far, int t, bool traced)
    {
        for (int k = 0; k < 3; k++) { far.Indices.Add(far.Vertices.Count); far.Vertices.Add(part.Vertices[part.Indices[t + k]]); far.ChartOf.Add(-1); far.Taken.Add([(part.Indices[t + k], 1f)]); }
        far.Hidden.Add(true); if (traced) Trace(part, far, t / 3);
    }

    /// <summary>Which line of the builder it comes from, for the checks. Not every kind of part says so.</summary>
    static void Trace(Part part, Part far, int triangle) { far.Made.Add(triangle < part.Made.Count ? part.Made[triangle] : -1); far.Placed.Add(triangle < part.Placed.Count ? part.Placed[triangle] : -1); }

    readonly record struct D3(double X, double Y, double Z)
    {
        public D3(Vector3 v) : this(v.X, v.Y, v.Z) { }
        public static D3 operator +(D3 a, D3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static D3 operator -(D3 a, D3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static D3 operator *(D3 a, double k) => new(a.X * k, a.Y * k, a.Z * k);
        public double Dot(D3 b) => X * b.X + Y * b.Y + Z * b.Z;
        public D3 Cross(D3 b) => new(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X);
        public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
        public Vector3 To => new((float)X, (float)Y, (float)Z);
    }

    /// <summary>The triangles of a part, with corners at the same place known as the same. A triangle goes by the number of its first corner.</summary>
    sealed class Raw
    {
        public readonly Part Part; readonly List<Vertex> more = new(); readonly List<(int a, int b, float s)> parents = new(); readonly List<int> corners;
        /// <summary>By corner: which place it is at. By place: where that is. By triangle: which one of the part it comes from.</summary>
        public readonly List<int> Place; public readonly List<D3> Places = new(); readonly List<int> from = new(); readonly Dictionary<(int, int, int), int> number = new(); readonly Dictionary<int, List<int>> behind = new();
        public Raw(Part part)
        {
            Part = part; corners = new(part.Indices); var place = new int[part.Vertices.Count]; for (int i = 0; i < place.Length; i++) place[i] = Number(part.Vertices[i].P);
            Place = new(corners.Count); foreach (int c in corners) Place.Add(place[c]);
        }
        int Number(Vector3 p) { var key = ((int)MathF.Round(p.X * 10000f), (int)MathF.Round(p.Y * 10000f), (int)MathF.Round(p.Z * 10000f)); if (!number.TryGetValue(key, out int n)) { number[key] = n = Places.Count; Places.Add(new D3(p)); } return n; }
        public Vertex At(int corner) => Of(corners[corner]);
        public Vertex Of(int vertex) => vertex < Part.Vertices.Count ? Part.Vertices[vertex] : more[vertex - Part.Vertices.Count];
        public int Vertex(int corner) => corners[corner];
        public int From(int t) => t < Part.Indices.Count ? t / 3 : from[(t - Part.Indices.Count) / 3];
        public Vector3 Facing(int t) => Vector3.Cross(At(t + 1).P - At(t).P, At(t + 2).P - At(t).P);
        /// <summary>The corners on the other side of something seen from both.</summary>
        public void Behind(int place, int vertex) { if (!behind.TryGetValue(place, out var list)) behind[place] = list = new(1); if (!list.Contains(vertex)) list.Add(vertex); }
        public IEnumerable<int> Behind(int place) => behind.TryGetValue(place, out var list) ? list : [];
        /// <summary>Which corners of the part one stands for: itself, unless it was put in.</summary>
        public void Stands(int vertex, float share, Dictionary<int, float> of)
        {
            if (vertex < Part.Vertices.Count) { of[vertex] = of.GetValueOrDefault(vertex) + share; return; }
            var (a, b, s) = parents[vertex - Part.Vertices.Count]; Stands(a, share * (1f - s), of); Stands(b, share * s, of);
        }

        /// <summary>
        /// Flat shapes are cut into bands, boards with holes into fields: one's corner lies on the other's edge. That edge gets a
        /// corner there too, or they would be loose pieces to be merged each by itself, and there would be gaps.
        /// </summary>
        public void Join(List<int> tris, HashSet<int> both)
        {
            const double cell = 0.05, near = 0.0002; var used = new Dictionary<(int, int), int>();
            foreach (int t in tris) for (int k = 0; k < 3; k++) { var key = Key(Place[t + k], Place[t + (k + 1) % 3]); used[key] = used.GetValueOrDefault(key) + 1; }
            var open = used.Where(u => u.Value == 1).Select(u => u.Key).ToArray(); if (open.Length == 0) return;
            var ends = new Dictionary<(int, int, int), List<int>>(); (int, int, int) Cell(D3 p) => ((int)Math.Floor(p.X / cell), (int)Math.Floor(p.Y / cell), (int)Math.Floor(p.Z / cell));
            foreach (int p in open.SelectMany(e => new[] { e.Item1, e.Item2 }).Distinct()) { var key = Cell(Places[p]); if (!ends.TryGetValue(key, out var list)) ends[key] = list = new(); list.Add(p); }
            var cuts = new Dictionary<(int, int), List<int>>(); var seen = new HashSet<(int, int, int)>();
            foreach (var (a, b) in open)
            {
                D3 from = Places[a], way = Places[b] - from; double length = way.Length; if (length < 3 * near) continue; seen.Clear(); List<(double, int)> found = null; int steps = (int)Math.Ceiling(length / (cell / 2));
                for (int s = 0; s <= steps; s++)
                {
                    // The eight cells round a place on it hold all that is near
                    var p = from + way * (s / (double)steps); var (x, y, z) = Cell(p - new D3(cell / 2, cell / 2, cell / 2));
                    for (int k = 0; k < 8; k++)
                    {
                        var key = (x + (k & 1), y + (k >> 1 & 1), z + (k >> 2)); if (!seen.Add(key) || !ends.TryGetValue(key, out var list)) continue;
                        foreach (int c in list) { if (c == a || c == b) continue; var o = Places[c] - from; double t = o.Dot(way) / (length * length); if (t * length < near || (1 - t) * length < near || (o - way * t).Length > near) continue; (found ??= new()).Add((t, c)); }
                    }
                }
                if (found != null) { found.Sort(); cuts[(a, b)] = found.Select(f => f.Item2).ToList(); }
            }
            if (cuts.Count == 0) return;
            var todo = new Stack<int>(tris); tris.Clear();
            while (todo.TryPop(out int t))
            {
                int side = -1; List<int> cut = null; for (int k = 0; k < 3 && side < 0; k++) if (cuts.TryGetValue(Key(Place[t + k], Place[t + (k + 1) % 3]), out cut)) side = k; if (side < 0) { tris.Add(t); continue; }
                // A fan from the corner on the other side
                int a = t + side, b = t + (side + 1) % 3, c = t + (side + 2) % 3; Vertex va = At(a), vb = At(b); var row = new List<(int vertex, int place)> { (corners[a], Place[a]) }; var way = Places[Place[b]] - Places[Place[a]]; double length = way.Dot(way);
                foreach (int p in Place[a] < Place[b] ? cut : Enumerable.Reverse(cut)) { float s = (float)((Places[p] - Places[Place[a]]).Dot(way) / length); more.Add(Between(va, vb, s, Places[p].To)); parents.Add((corners[a], corners[b], s)); row.Add((Part.Vertices.Count + more.Count - 1, p)); }
                row.Add((corners[b], Place[b])); var tip = (vertex: corners[c], place: Place[c]); int source = From(t); bool twice = both.Remove(t);
                for (int i = 0; i + 1 < row.Count; i++) { if (row[i].place == row[i + 1].place || row[i].place == tip.place || row[i + 1].place == tip.place) continue; int made = corners.Count; foreach (var (v, p) in new[] { row[i], row[i + 1], tip }) { corners.Add(v); Place.Add(p); } from.Add(source); if (twice) both.Add(made); todo.Push(made); }
            }
        }

        static Vertex Between(in Vertex a, in Vertex b, float s, Vector3 at)
        {
            var n = Vector3.Lerp(a.N, b.N, s); return new Vertex { P = at, N = n.LengthSquared() > 1e-8f ? Vector3.Normalize(n) : a.N, T = a.T, Uv = Vector2.Lerp(a.Uv, b.Uv, s), Uv1 = a.Uv1, Tint = Vector4.Lerp(a.Tint, b.Tint, s), Light = a.Light, Probe = at };
        }
    }

    /// <summary>How far a place is from many planes, squared and added up (Garland and Heckbert).</summary>
    struct Planes
    {
        double xx, xy, xz, xd, yy, yz, yd, zz, zd, dd;
        public void Add(D3 n, double d, double w) { xx += w * n.X * n.X; xy += w * n.X * n.Y; xz += w * n.X * n.Z; xd += w * n.X * d; yy += w * n.Y * n.Y; yz += w * n.Y * n.Z; yd += w * n.Y * d; zz += w * n.Z * n.Z; zd += w * n.Z * d; dd += w * d * d; }
        public static Planes operator +(Planes a, Planes b) => new() { xx = a.xx + b.xx, xy = a.xy + b.xy, xz = a.xz + b.xz, xd = a.xd + b.xd, yy = a.yy + b.yy, yz = a.yz + b.yz, yd = a.yd + b.yd, zz = a.zz + b.zz, zd = a.zd + b.zd, dd = a.dd + b.dd };
        public readonly double At(D3 p) => p.X * p.X * xx + 2 * p.X * p.Y * xy + 2 * p.X * p.Z * xz + 2 * p.X * xd + p.Y * p.Y * yy + 2 * p.Y * p.Z * yz + 2 * p.Y * yd + p.Z * p.Z * zz + 2 * p.Z * zd + dd;
        /// <summary>Where it is least. Along a line or a plane where it is the same everywhere: next to "near".</summary>
        public readonly D3 Best(D3 near)
        {
            double pull = 1e-6 * (xx + yy + zz) + 1e-30, XX = xx + pull, YY = yy + pull, ZZ = zz + pull, x = pull * near.X - xd, y = pull * near.Y - yd, z = pull * near.Z - zd;
            double a = YY * ZZ - yz * yz, b = xz * yz - xy * ZZ, c = xy * yz - xz * YY, e = XX * ZZ - xz * xz, f = xy * xz - XX * yz, g = XX * YY - xy * xy, det = XX * a + xy * b + xz * c; return new((a * x + b * y + c * z) / det, (b * x + e * y + f * z) / det, (c * x + f * y + g * z) / det);
        }
    }

    /// <summary>A place of the full one that has to stay covered: by anything, by what faces its way, or by that and on its level.</summary>
    readonly record struct Mark(D3 At, D3 Way, bool Level);

    /// <summary>One piece that hangs together.</summary>
    sealed class Shell
    {
        readonly Raw raw; readonly bool both, pictured; readonly double off; readonly bool left; readonly D3 center;
        readonly List<D3> at = new(); readonly List<int> tri = new(), corner = new(), source = new(); readonly List<bool> gone = new();     // corners of a triangle: which place, and as which corner of the full one
        readonly List<List<int>> around = new(); readonly List<Planes> planes = new(); readonly List<int> stamp = new(); readonly List<bool> dead = new();
        readonly List<D3> first = new();            // which way it faced in the full one
        readonly List<List<Mark>> held = new();     // places of the full one, by the triangle they are nearest to
        readonly List<List<D3>> line = new();       // the same for its edges and for where its colour changes, by corner
        readonly List<List<(Vector3 n, float area)>> facing = new();
        readonly List<List<int>> origin = new(), behind = new();        // corners of the full one that have gone into this one
        readonly Dictionary<int, float> large = new();                  // and how much surface each of those has round it
        readonly HashSet<(int, int)> seams = new(); readonly List<int> seamed = new();

        public Shell(Raw raw, int[] tris, bool both, double off, double least)
        {
            this.raw = raw; this.both = both; pictured = Pictured(raw.Part.Mat); var number = new Dictionary<int, int>(); double area = 0, inside = 0; D3 sum = default, middle = default;
            foreach (int t in tris) for (int k = 0; k < 3; k++)
            {
                int p = raw.Place[t + k]; if (!number.TryGetValue(p, out int n)) { number[p] = n = at.Count; at.Add(raw.Places[p]); around.Add(new()); planes.Add(default); stamp.Add(0); dead.Add(false); line.Add(new()); facing.Add(new()); seamed.Add(0); origin.Add(new(2)); behind.Add(both ? raw.Behind(p).ToList() : null); }
                int v = raw.Vertex(t + k); around[n].Add(tri.Count / 3); tri.Add(n); corner.Add(v); if (!origin[n].Contains(v)) origin[n].Add(v); if (k == 2) { source.Add(t); gone.Add(false); held.Add(new()); }
            }
            foreach (var p in at) middle += p * (1.0 / at.Count); center = middle; for (int i = 0; i < at.Count; i++) at[i] -= center;
            for (int t = 0; t < source.Count; t++) { D3 n = Normal(t); double a = n.Length / 2; area += a; sum += n * 0.5; for (int k = 0; k < 3; k++) large[corner[3 * t + k]] = large.GetValueOrDefault(corner[3 * t + k]) + (float)a; inside += at[tri[3 * t]].Dot(n) / 6; }
            bool body = area > 0 && sum.Length / area < 0.3; if (area / (body ? 4 : 2) < least) { left = true; return; }
            var flat = Flat(out double wide);
            // A thin body with curved sides, such as a rod, may be off by less, or it would be nothing any more. Flat faces stay where they are anyway
            this.off = body && wide < 0.6 * area ? Math.Clamp(1.2 * Math.Abs(inside) / area, 0.0015, off) : off; if (source.Count <= 2) return;
            Prepare(flat); Merge();
        }

        public (double before, double after, Vector3 at, string why, int kept) Loss()
        {
            var all = Enumerable.Range(0, source.Count); return (all.Sum(t => raw.Facing(source[t]).Length() / 2), all.Sum(t => left || gone[t] ? 0 : Normal(t).Length / 2), center.To, left ? "left out" : "merged", left ? 0 : gone.Count(g => !g));
        }

        D3 Normal(int t) => (at[tri[3 * t + 1]] - at[tri[3 * t]]).Cross(at[tri[3 * t + 2]] - at[tri[3 * t]]);
        double Side(int t) => Math.Max((at[tri[3 * t]] - at[tri[3 * t + 1]]).Length, Math.Max((at[tri[3 * t + 1]] - at[tri[3 * t + 2]]).Length, (at[tri[3 * t + 2]] - at[tri[3 * t]]).Length));
        Vertex Corner(int t, int v) { for (int k = 0; k < 3; k++) if (tri[3 * t + k] == v) return raw.Of(corner[3 * t + k]); throw new InvalidOperationException(); }
        bool Same(in Vertex a, in Vertex b) => (a.Tint - b.Tint).LengthSquared() < 4e-4f && (!pictured || (a.Uv - b.Uv).LengthSquared() < 1e-8f);

        /// <summary>Which triangles belong to a flat face of some size, one that isn't shaded as if it were round. "wide": how much of the surface that is.</summary>
        bool[] Flat(out double wide)
        {
            int n = source.Count; var way = new D3[n]; var area = new double[n]; var flat = new bool[n]; var root = Enumerable.Range(0, n).ToArray(); wide = 0;
            for (int t = 0; t < n; t++) { var u = Normal(t); double size = u.Length; if (size < 1e-14) continue; way[t] = u * (1 / size); area[t] = size / 2; flat[t] = true; for (int k = 0; k < 3; k++) if (way[t].Dot(new D3(raw.Of(corner[3 * t + k]).N)) < 0.9995) flat[t] = false; }
            for (int v = 0; v < around.Count; v++) foreach (int t in around[v]) if (flat[t]) foreach (int o in around[v]) if (o < t && flat[o] && way[t].Dot(way[o]) > 0.99999) { root[Root(root, t)] = Root(root, o); break; }
            var whole = new double[n]; for (int t = 0; t < n; t++) if (flat[t]) whole[Root(root, t)] += area[t]; for (int t = 0; t < n; t++) if (flat[t] && !(flat[t] = whole[Root(root, t)] > 0.0015)) continue; else if (flat[t]) wide += area[t]; return flat;
        }

        void Prepare(bool[] flat)
        {
            var edges = new Dictionary<(int, int), List<int>>(); var marked = new bool[at.Count];
            for (int t = 0; t < source.Count; t++)
            {
                var n = Normal(t); double size = n.Length; first.Add(n * (1 / Math.Max(size, 1e-14))); if (size < 1e-14) continue; var u = n * (1 / size); double d = -u.Dot(at[tri[3 * t]]);
                // Places within it, if it could be missed: across flat faces, however thin the bands they are cut into, and on other large ones
                D3 a = at[tri[3 * t]], b = at[tri[3 * t + 1]], c = at[tri[3 * t + 2]]; double side = Side(t), high = size / side;
                if (flat[t] && high < 0.02) { if ((b - c).Length >= side - 1e-9) (a, b, c) = (b, c, a); else if ((c - a).Length >= side - 1e-9) (a, b, c) = (c, a, b); int fields = Math.Clamp((int)Math.Ceiling(side / 0.08), 1, 16); for (int i = 0; i < fields; i++) { double x = (i + 0.5) / fields; var low = a + (b - a) * x; held[t].Add(new(low + ((x < 0.5 ? a : b) * (2 * Math.Abs(x - 0.5)) + c * (1 - 2 * Math.Abs(x - 0.5)) - low) * 0.4, u, true)); } }
                else if (flat[t] || high > 1.5 * off) { int fields = Math.Clamp((int)Math.Ceiling(side / 0.3), 1, 4); for (int i = 0; i < fields; i++) for (int j = 0; i + j < fields; j++) { double x = (i + 1.0 / 3) / fields, y = (j + 1.0 / 3) / fields; held[t].Add(new(a + (b - a) * x + (c - a) * y, u, flat[t])); } }
                for (int k = 0; k < 3; k++)
                {
                    int v = tri[3 * t + k], w = tri[3 * t + (k + 1) % 3]; var q = planes[v]; q.Add(u, d, size / 6 * (flat[t] ? 100 : 1)); planes[v] = q; Face(facing[v], raw.Of(corner[3 * t + k]).N, (float)size / 6f);
                    if (flat[t]) { if (!around[v].Any(o => o < t && flat[o] && first[o].Dot(u) > 0.9999)) held[t].Add(new(at[v], u, true)); marked[v] = true; }
                    if (!edges.TryGetValue(Key(v, w), out var of)) edges[Key(v, w)] = of = new(2); of.Add(t);
                }
            }
            for (int v = 0; v < marked.Length; v++) if (!marked[v]) held[around[v][0]].Add(new(at[v], default, false));
            foreach (var ((a, b), of) in edges)
            {
                bool seam = of.Count != 2 || !Same(Corner(of[0], a), Corner(of[1], a)) || !Same(Corner(of[0], b), Corner(of[1], b)); if (!seam) continue;
                seams.Add((a, b)); foreach (int v in new[] { a, b }) if (seamed[v]++ == 0) line[v].Add(at[v]);
                foreach (int t in of) { var n = Normal(t); var along = at[b] - at[a]; var across = n.Cross(along); double size = across.Length; if (size < 1e-14) continue; across *= 1 / size; double w = along.Dot(along); foreach (int v in new[] { a, b }) { var q = planes[v]; q.Add(across, -across.Dot(at[v]), w); planes[v] = q; } }
            }
        }

        static void Face(List<(Vector3 n, float area)> list, Vector3 n, float area)
        {
            for (int i = 0; i < list.Count; i++) if (Vector3.Dot(Vector3.Normalize(list[i].n), n) > 0.999f) { list[i] = (list[i].n + n * area, list[i].area + area); return; }
            list.Add((n * area, area));
        }

        readonly PriorityQueue<(int u, int v, int su, int sv), double> queue = new();

        void Merge()
        {
            for (int t = 0; t < source.Count; t++) for (int k = 0; k < 3; k++) { int a = tri[3 * t + k], b = tri[3 * t + (k + 1) % 3]; if (a < b || seams.Contains(Key(a, b)) && a > b) Offer(a, b); }
            while (queue.TryDequeue(out var e, out _))
            {
                if (dead[e.u] || dead[e.v] || stamp[e.u] != e.su || stamp[e.v] != e.sv) continue;
                foreach (var (to, _) in Targets(e.u, e.v)) if (Try(e.u, e.v, to)) break;
            }
        }

        void Offer(int u, int v) { var t = Targets(u, v); if (t.Count > 0) queue.Enqueue((u, v, stamp[u], stamp[v]), t[0].cost + 1e-9 * (at[u] - at[v]).Length); }

        /// <summary>Where these two could meet, best first.</summary>
        List<(D3 to, double cost)> Targets(int u, int v)
        {
            var list = new List<(D3, double)>(4); bool su = seamed[u] > 0, sv = seamed[v] > 0, seam = seams.Contains(Key(u, v)); if (su && sv && !seam) return list;
            bool fixedU = seamed[u] is not (0 or 2), fixedV = seamed[v] is not (0 or 2); if (fixedU && fixedV) return list;
            var q = planes[u] + planes[v]; void Add(D3 p) => list.Add((p, q.At(p)));
            bool onlyU = fixedU || su && !sv, onlyV = fixedV || sv && !su;
            if (!onlyV) Add(at[u]); if (!onlyU) Add(at[v]);
            if (!onlyU && !onlyV && !pictured) { var middle = (at[u] + at[v]) * 0.5; Add(middle); var best = q.Best(middle); if ((best - middle).Length < 1.5 * (at[u] - at[v]).Length + off) Add(best); }
            list.Sort((a, b) => a.Item2.CompareTo(b.Item2)); return list;
        }

        bool Try(int u, int v, D3 to)
        {
            // Which triangles go, and which move
            var shared = new List<int>(2); var moved = new List<int>(); foreach (int t in around[u]) if (tri[3 * t] == v || tri[3 * t + 1] == v || tri[3 * t + 2] == v) shared.Add(t); else moved.Add(t); foreach (int t in around[v]) if (!shared.Contains(t)) moved.Add(t);
            if (moved.Count == 0 || shared.Count == 0) return false;
            // It has to stay a surface: only those next to the edge may know both
            var next = new HashSet<int>(); foreach (int t in around[u]) for (int k = 0; k < 3; k++) next.Add(tri[3 * t + k]); int common = 0; var seen = new HashSet<int>(); foreach (int t in around[v]) for (int k = 0; k < 3; k++) { int w = tri[3 * t + k]; if (w != u && w != v && seen.Add(w) && next.Contains(w)) common++; } if (common != shared.Count) return false;
            var corners = new (int t, int corner)[pictured ? moved.Count : 0]; var ways = new D3[moved.Count];
            // The way all of it faces, if it is about flat here: low ribs and steps may be pressed into that
            D3 flat = default; double all = 0; foreach (int t in shared) { var n = Normal(t); flat += n; all += n.Length; } foreach (int t in moved) { var n = Normal(t); flat += n; all += n.Length; } bool level = flat.Length > 0.6 * all; List<int> pressed = null;
            double longest = Longest; foreach (int t in moved) longest = Math.Max(longest, Side(t));
            for (int i = 0; i < moved.Count; i++)
            {
                int t = moved[i]; var p = new D3[3]; int own = -1; for (int k = 0; k < 3; k++) { int w = tri[3 * t + k]; p[k] = w == u || w == v ? to : at[w]; if (w == u || w == v) own = k; }
                D3 before = Normal(t), after = (p[1] - p[0]).Cross(p[2] - p[0]); double a = before.Length, b = after.Length; if (b < 1e-10) return false; ways[i] = after * (1 / b);
                if (after.Dot(before) < 0.35 * a * b || after.Dot(first[t]) < 0.2 * b) { if (!level || a > 1.5 * off * Side(t) || after.Dot(flat) < 0.5 * b * flat.Length) return false; (pressed ??= new()).Add(i); }
                for (int k = 0; k < 3; k++) if ((p[k] - p[(k + 1) % 3]).Length > longest + 1e-6) return false;
                if (!pictured) continue;
                // Its place on the picture: that of the other end, on the same side of any seam
                int from = tri[3 * t + own], end = from == u ? v : u; if ((at[end] - to).Length > 1e-9) { if ((at[from] - to).Length > 1e-9) return false; corners[i] = (t, corner[3 * t + own]); continue; }
                var mine = raw.Of(corner[3 * t + own]); int found = -1; foreach (int s in shared) if (Same(Corner(s, from), mine)) for (int k = 0; k < 3; k++) if (tri[3 * s + k] == end) found = corner[3 * s + k]; if (found < 0) return false; corners[i] = (t, found);
            }
            // Nothing of the full one may end up too far away. A flat face may lose a bit at its edge, but not its level
            var points = new List<Mark>(); foreach (int t in shared) points.AddRange(held[t]); foreach (int t in moved) points.AddRange(held[t]); var nearest = new int[points.Count]; double steep = off / Level - 1;
            for (int i = 0; i < points.Count; i++)
            {
                var (point, way, flush) = points[i]; bool face = way != default; double least = double.MaxValue;
                for (int j = 0; j < moved.Count; j++)
                {
                    if (face && way.Dot(ways[j]) < (flush ? 0.9 : 0.5)) continue; int t = moved[j]; D3 a = Put(tri[3 * t]) - point, b = Put(tri[3 * t + 1]) - point, c = Put(tri[3 * t + 2]) - point;
                    if (flush) { a += way * (a.Dot(way) * steep); b += way * (b.Dot(way) * steep); c += way * (c.Dot(way) * steep); }
                    double d = Away(a, b, c); if (d < least) { least = d; nearest[i] = t; if (d < 1e-12) break; }
                }
                if (least > off * off) return false;
            }
            D3 Put(int w) => w == u || w == v ? to : at[w];
            // Nor may its edges, and the lines where its colour changes
            if (seamed[u] > 0 || seamed[v] > 0)
            {
                var ends = new List<int>(); foreach (int w in new[] { u, v }) foreach (int t in around[w]) for (int k = 0; k < 3; k++) { int o = tri[3 * t + k]; if (o != u && o != v && seams.Contains(Key(o, w)) && !ends.Contains(o)) ends.Add(o); }
                var lines = new List<D3>(line[u]); lines.AddRange(line[v]);
                foreach (var p in lines) { double least = (p - to).Dot(p - to); foreach (int o in ends) least = Math.Min(least, Along(to - p, at[o] - p)); if (least > off * off) return false; }
                line[u] = lines;
            }

            // Done: v becomes u
            if (pressed != null) foreach (int i in pressed) first[moved[i]] = ways[i];
            foreach (int t in shared) { gone[t] = true; for (int k = 0; k < 3; k++) around[tri[3 * t + k]].Remove(t); held[t] = null; }
            var rim = new HashSet<int>(); foreach (int t in moved) for (int k = 0; k < 3; k++) { int w = tri[3 * t + k]; if (w != u && w != v) rim.Add(w); }
            foreach (int w in rim.Append(v).ToArray()) if (seams.Remove(Key(v, w)) && w != u) { if (seams.Add(Key(u, w))) { } else seamed[w]--; }
            seams.Remove(Key(u, v)); foreach (int t in around[v]) for (int k = 0; k < 3; k++) if (tri[3 * t + k] == v) tri[3 * t + k] = u; around[u].AddRange(around[v].Where(t => !around[u].Contains(t))); around[v].Clear(); dead[v] = true;
            seamed[u] = rim.Count(w => seams.Contains(Key(u, w))); at[u] = to; planes[u] += planes[v]; foreach (var (n, area) in facing[v]) Face(facing[u], Vector3.Normalize(n), area); stamp[u]++; origin[u].AddRange(origin[v]); if (both) behind[u].AddRange(behind[v]);
            foreach (var (t, c) in corners) for (int k = 0; k < 3; k++) if (tri[3 * t + k] == u) corner[3 * t + k] = c;
            foreach (int t in moved) held[t].Clear(); for (int i = 0; i < points.Count; i++) held[nearest[i]].Add(points[i]); foreach (int w in rim) if (!dead[w]) Offer(u, w); return true;
        }

        /// <summary>The square of how far it is from here to a line, or to a triangle.</summary>
        static double Along(D3 a, D3 b) { var d = b - a; double t = Math.Clamp(-a.Dot(d) / Math.Max(1e-18, d.Dot(d)), 0, 1); var o = a + d * t; return o.Dot(o); }
        static double Away(D3 a, D3 b, D3 c)
        {
            D3 ab = b - a, ac = c - a, n = ab.Cross(ac); double size = n.Dot(n);
            if (size > 1e-22) { double w = a.Cross(ab).Dot(n) / size, v = ac.Cross(a).Dot(n) / size; if (v >= 0 && w >= 0 && v + w <= 1) { double d = a.Dot(n); return d * d / size; } }
            return Math.Min(Along(a, b), Math.Min(Along(b, c), Along(c, a)));
        }

        /// <summary>What is left of it, as corners with their light still to be taken from the full one.</summary>
        public void Into(Part far, bool traced)
        {
            if (left) return; var part = raw.Part; float tile = 1f / Model.Tile[part.Mat];
            for (int t = 0; t < source.Count; t++)
            {
                if (gone[t]) continue; var n = Normal(t); if (n.Length < 1e-12) continue; var face = Vector3.Normalize(n.To); var p = new Vector3[3]; var uv = new Vector2[3]; var up = new Vector3[3];
                for (int k = 0; k < 3; k++)
                {
                    int v = tri[3 * t + k]; p[k] = (at[v] + center).To; uv[k] = pictured ? raw.Of(corner[3 * t + k]).Uv : Project(p[k], face) * tile;
                    // What it faced, with all that has gone into this corner. Not what lies round an edge
                    var sum = Vector3.Zero; foreach (var (way, area) in facing[v]) if (Vector3.Dot(way, face) > 0.6f * way.Length()) sum += way; up[k] = sum.LengthSquared() > 1e-16f ? Vector3.Normalize(sum) : face;
                }
                var middle = (p[0] + p[1] + p[2]) / 3f; var along = Model.Tangent(p[0], p[1], p[2], uv[0], uv[1], uv[2], face);
                for (int side = 0; side < (both ? 2 : 1); side++)
                {
                    int start = far.Vertices.Count; float s = side == 0 ? 1f : -1f;
                    for (int k = 0; k < 3; k++)
                    {
                        var from = raw.Of(corner[3 * t + k]); var way = up[k] * s; var tangent = new Vector3(along.X, along.Y, along.Z); tangent -= way * Vector3.Dot(way, tangent); tangent = tangent.LengthSquared() > 1e-8f ? Vector3.Normalize(tangent) : Vector3.Normalize(Vector3.Cross(MathF.Abs(way.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX, way));
                        far.Vertices.Add(new Vertex { P = p[k], N = way, T = new Vector4(tangent, along.W * s), Uv = uv[k], Tint = from.Tint, Light = Vector3.One, Uv1 = new Vector2(-1f, -1f), Probe = Vector3.Lerp(p[k], middle, 0.06f) + face * (0.012f * s) }); far.ChartOf.Add(-1);
                        int v = tri[3 * t + k]; bool front = side == 0 || behind[v].Count == 0; far.Taken.Add(Taken(p[k], way, front ? origin[v] : behind[v], front ? origin : behind));
                    }
                    far.Indices.Add(start); far.Indices.Add(start + (side == 0 ? 1 : 2)); far.Indices.Add(start + (side == 0 ? 2 : 1)); far.Hidden.Add(true); if (traced) Trace(part, far, raw.From(source[t]));
                }
            }
        }

        /// <summary>
        /// Whose light a corner gets: of all that went into it, what was close by and faces the same way, large surfaces before
        /// small ones. If nothing does, because a rim has been pressed flat, then the nearest of the whole piece that does.
        /// </summary>
        (int, float)[] Taken(Vector3 p, Vector3 way, List<int> from, List<List<int>> all)
        {
            var share = new Dictionary<int, float>(); void Add(IEnumerable<int> of, float least, bool near)
            {
                foreach (int o in of) { var v = raw.Of(o); float facing = Vector3.Dot(v.N, way) - least, far = (v.P - p).LengthSquared() + 1e-4f; if (facing > 0f) raw.Stands(o, (large.GetValueOrDefault(o) + 1e-9f) * facing * facing / (near ? far * far : far), share); }
            }
            Add(from, 0.5f, false); if (share.Count == 0) Add(all.Where(a => a != null).SelectMany(a => a).Distinct(), 0.5f, true); if (share.Count == 0) Add(from, -2f, false);
            float most = share.Values.Max(); var kept = share.Where(x => x.Value > 0.02f * most).ToArray(); float sum = kept.Sum(x => x.Value); return kept.Select(x => (x.Key, x.Value / sum)).ToArray();
        }

        static Vector2 Project(Vector3 p, Vector3 n)
        {
            float x = MathF.Abs(n.X), y = MathF.Abs(n.Y), z = MathF.Abs(n.Z); if (y >= x && y >= z) return new(p.X, p.Z);
            return x >= z ? new(n.X > 0f ? p.Z : -p.Z, p.Y) : new(n.Z > 0f ? -p.X : p.X, p.Y);
        }
    }

    /// <summary>After the bake: every corner of these gets the light of those it was made from.</summary>
    public static void Light(Part part)
    {
        for (int i = 0; i < part.Vertices.Count; i++) { var v = part.Vertices[i]; v.Light = Vector3.Zero; foreach (var (of, share) in part.Taken[i]) v.Light += part.Full.Vertices[of].Light * share; part.Vertices[i] = v; }
    }
}
