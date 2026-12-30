using System.Collections.Concurrent;
using System.Numerics;

/// <summary>
/// Finds what doesn't rest on anything: things that touch nothing at all, such as a can a few millimetres above its table, and
/// things that would tip over, because all they touch lies to one side of their middle, such as a cone lying on the edge of its foot
/// with its top in the air. Every place where something was put is looked at. What is held higher up, on a wall or by a hook, is left alone.
/// </summary>
static class Rests
{
    const float Cube = 0.1f, Near = 0.0025f; const int Buckets = 1 << 24;
    readonly record struct Tri(Vector3 A, Vector3 B, Vector3 C, Vector3 N, int Place) { public Vector3 Low => Vector3.Min(A, Vector3.Min(B, C)); public Vector3 High => Vector3.Max(A, Vector3.Max(B, C)); }

    static int At(float v) => (int)MathF.Floor(v / Cube);
    static int Bucket(int x, int y, int z) => (int)((uint)(x * 73856093 ^ y * 19349663 ^ z * 83492791) & Buckets - 1);
    static IEnumerable<int> Cubes(Tri t)
    {
        Vector3 low = t.Low, high = t.High; float reach = Cube / 2f * (MathF.Abs(t.N.X) + MathF.Abs(t.N.Y) + MathF.Abs(t.N.Z)) + 1e-4f;
        for (int z = At(low.Z); z <= At(high.Z); z++) for (int y = At(low.Y); y <= At(high.Y); y++) for (int x = At(low.X); x <= At(high.X); x++) if (MathF.Abs(Vector3.Dot(t.N, new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) * Cube - t.A)) <= reach) yield return Bucket(x, y, z);
    }

    /// <summary>How far a point is from a triangle.</summary>
    static float Away(Vector3 p, in Tri t) => MathF.Abs(Vector3.Dot(t.N, p - t.A)) > Near ? 1f : Whole(p, t);
    static float Whole(Vector3 p, in Tri t)
    {
        float d = Vector3.Dot(t.N, p - t.A); bool In(Vector3 a, Vector3 b, Vector3 n) => Vector3.Dot(Vector3.Cross(b - a, p - a), n) >= 0f; if (In(t.A, t.B, t.N) && In(t.B, t.C, t.N) && In(t.C, t.A, t.N)) return MathF.Abs(d);
        float Side(Vector3 a, Vector3 b) { var s = b - a; float k = Math.Clamp(Vector3.Dot(p - a, s) / MathF.Max(1e-12f, s.LengthSquared()), 0f, 1f); return (a + s * k - p).Length(); } return MathF.Min(Side(t.A, t.B), MathF.Min(Side(t.B, t.C), Side(t.C, t.A)));
    }
    /// <summary>Where two edges come closest to each other, if that is close enough to touch.</summary>
    static bool Meet(Vector3 a, Vector3 b, Vector3 u, Vector3 v, out Vector3 at)
    {
        Vector3 d = b - a, e = v - u, r = a - u; float dd = d.LengthSquared(), ee = e.LengthSquared(), f = Vector3.Dot(e, r), c = Vector3.Dot(d, r), de = Vector3.Dot(d, e), den = dd * ee - de * de; at = a; if (dd < 1e-10f || ee < 1e-10f) return false;
        float s = den > 1e-12f ? Math.Clamp((de * f - c * ee) / den, 0f, 1f) : 0f, t = (de * s + f) / ee; if (t < 0f) { t = 0f; s = Math.Clamp(-c / dd, 0f, 1f); } else if (t > 1f) { t = 1f; s = Math.Clamp((de - c) / dd, 0f, 1f); }
        at = a + d * s; return (at - (u + e * t)).LengthSquared() < Near * Near;
    }
    static bool Crosses(Vector3 a, Vector3 b, in Tri t, out Vector3 at)
    {
        at = default; float da = Vector3.Dot(t.N, a - t.A), db = Vector3.Dot(t.N, b - t.A); if (da * db >= 0f) return false; var p = at = Vector3.Lerp(a, b, da / (da - db)); var n = t.N; bool In(Vector3 u, Vector3 v) => Vector3.Dot(Vector3.Cross(v - u, p - u), n) >= 0f; return In(t.A, t.B) && In(t.B, t.C) && In(t.C, t.A);
    }

    public static void Run(Model model, Zone zone, string[] only)
    {
        var places = model.Put_; int count = places.Count; var last = new int[count]; for (int k = 0; k < count; k++) last[k] = k; for (int k = count - 1; k > 0; k--) { int up = places[k].In; if (up >= 0) last[up] = Math.Max(last[up], last[k]); }
        var list = new List<Tri>(); foreach (var part in model.Parts.Values.Where(p => p.Zone == zone && !p.IsRough && p.Mat is not (Mat.Flake or Mat.Sky or Mat.Hill or Mat.Halo or Mat.Proxy))) for (int i = 0; i + 2 < part.Indices.Count; i += 3)
        {
            Vector3 a = part.Vertices[part.Indices[i]].P, b = part.Vertices[part.Indices[i + 1]].P, c = part.Vertices[part.Indices[i + 2]].P, n = Vector3.Cross(b - a, c - a); if (n.Length() < 1e-10f) continue; list.Add(new(a, b, c, Vector3.Normalize(n), part.Placed[i / 3]));
        }
        var all = list.OrderBy(t => t.Place).ToArray(); var from = new int[count + 1]; foreach (var t in all) from[t.Place + 1]++; for (int k = 0; k < count; k++) from[k + 1] += from[k];
        var begin = new int[Buckets + 1]; foreach (var t in all) foreach (int c in Cubes(t)) begin[c + 1]++; for (int k = 0; k < Buckets; k++) begin[k + 1] += begin[k]; var inside = new int[begin[Buckets]]; var fill = (int[])begin.Clone(); for (int k = 0; k < all.Length; k++) foreach (int c in Cubes(all[k])) inside[fill[c]++] = k;
        Console.WriteLine($"{all.Length / 1000}k triangles, {count} places, {inside.Length / 1000}k entries");
        // The next surface below a point
        float Below(Vector3 p, int one)
        {
            float best = 9f; for (int y = At(p.Y), n = 0; n < 12; y--, n++) { int c = Bucket(At(p.X), y, At(p.Z)); for (int k = begin[c]; k < begin[c + 1]; k++) { var t = all[inside[k]]; if (t.Place >= one && t.Place <= last[one] || MathF.Abs(t.N.Y) < 0.05f) continue; float h = Vector3.Dot(t.N, p - t.A) / t.N.Y; if (h < -0.0001f || h > best) continue; var q = p - Vector3.UnitY * h; bool In(Vector3 u, Vector3 v) => Vector3.Dot(Vector3.Cross(v - u, q - u), t.N) >= 0f; if (In(t.A, t.B) && In(t.B, t.C) && In(t.C, t.A)) best = h; } if (best < 9f) break; } return best;
        }
        // How far it is from a thing to the next one, whichever way, and where
        (float gap, Vector3 at) Next(int one)
        {
            int a = from[one], b = from[last[one] + 1], step = Math.Max(1, (b - a) / 1500); float best = 0.09f; Vector3 where = default; for (int k = a; k < b; k += step) foreach (var p in new[] { all[k].A, all[k].B, all[k].C, (all[k].A + all[k].B + all[k].C) / 3f })
                for (int z = At(p.Z - best); z <= At(p.Z + best); z++) for (int y = At(p.Y - best); y <= At(p.Y + best); y++) for (int x = At(p.X - best); x <= At(p.X + best); x++) { int c = Bucket(x, y, z); for (int i = begin[c]; i < begin[c + 1]; i++) { ref var o = ref all[inside[i]]; if (o.Place >= one && o.Place <= last[one]) continue; float d = Vector3.Dot(o.N, p - o.A); if (MathF.Abs(d) >= best) continue; float away = Whole(p, o); if (away < best) (best, where) = (away, p); } } return (best, where);
        }
        var bad = new ConcurrentBag<(string kind, bool hovers, float much, Vector3 at, string whole)>();
        Parallel.For(1, count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount - 4) }, one =>
        {
            int a = from[one], b = from[last[one] + 1]; if (b - a < 2 || b - a > 90000 || places[one].What[0] == '<') return; if (only.Length > 0 && !only.Any(o => Path_(one).Contains(o))) return;
            Vector3 low = new(1e9f), high = new(-1e9f), sum = default; float area = 0f; for (int k = a; k < b; k++) { ref var t = ref all[k]; low = Vector3.Min(low, t.Low); high = Vector3.Max(high, t.High); float s = Vector3.Cross(t.B - t.A, t.C - t.A).Length(); sum += (t.A + t.B + t.C) / 3f * s; area += s; }
            var size = high - low; if (size.Length() is < 0.02f or > 3.5f) return; var middle = sum / area; float foot = low.Y + 0.004f + 0.12f * size.Y; var touch = new List<Vector3>(); var had = new HashSet<(int, int, int)>(); int looked = 0; var pad = new Vector3(Near);
            // How far its middle lies beside what it touches
            float Over() { float over = -1f; for (int k = 0; k < 72; k++) { float w = k * MathF.Tau / 72f, c = MathF.Cos(w), s = MathF.Sin(w), far = -9f; foreach (var p in touch) far = MathF.Max(far, (p.X - middle.X) * c + (p.Z - middle.Z) * s); over = MathF.Max(over, -far); } return over; }
            for (int k = a; k < b; k++)
            {
                var t = all[k]; Vector3 l = t.Low - pad, h = t.High + pad;
                for (int z = At(l.Z); z <= At(h.Z); z++) for (int y = At(l.Y); y <= At(h.Y); y++) for (int x = At(l.X); x <= At(h.X); x++)
                {
                    int c = Bucket(x, y, z); for (int i = begin[c]; i < begin[c + 1]; i++)
                    {
                        ref var o = ref all[inside[i]]; if (o.Place >= one && o.Place <= last[one]) continue; Vector3 ol = o.Low, oh = o.High; if (ol.X > h.X || ol.Y > h.Y || ol.Z > h.Z || oh.X < l.X || oh.Y < l.Y || oh.Z < l.Z) continue;
                        void Add(Vector3 p) { if (had.Add(((int)MathF.Round(p.X * 250f), (int)MathF.Round(p.Y * 250f), (int)MathF.Round(p.Z * 250f)))) touch.Add(p); }
                        if (Away(t.A, o) < Near) Add(t.A); if (Away(t.B, o) < Near) Add(t.B); if (Away(t.C, o) < Near) Add(t.C); if (Away(o.A, t) < Near) Add(o.A); if (Away(o.B, t) < Near) Add(o.B); if (Away(o.C, t) < Near) Add(o.C);
                        foreach (var (p, q) in new[] { (t.A, t.B), (t.B, t.C), (t.C, t.A) }) if (Crosses(p, q, o, out var w)) Add(w); foreach (var (p, q) in new[] { (o.A, o.B), (o.B, o.C), (o.C, o.A) }) if (Crosses(p, q, t, out var w)) Add(w);
                        foreach (var (p, q) in new[] { (t.A, t.B), (t.B, t.C), (t.C, t.A) }) foreach (var (u, v) in new[] { (o.A, o.B), (o.B, o.C), (o.C, o.A) }) if (Meet(p, q, u, v, out var w)) Add(w);
                        if (touch.Count > 0 && touch[^1].Y > foot) return; if (touch.Count > looked + 200) { looked = touch.Count; if (Over() <= 0.004f) return; }
                    }
                }
            }
            string kind = places[one].What;
            if (touch.Count == 0) { var lowest = Vector3.Zero; float least = 9f; for (int k = a; k < b; k++) foreach (var p in new[] { all[k].A, all[k].B, all[k].C }) if (p.Y < low.Y + 0.002f + 0.03f * size.Y) { float gap = Below(p, one) ; if (gap < least) (least, lowest) = (gap, p); } bad.Add((kind, true, least, lowest == Vector3.Zero ? middle : lowest, Path_(one) + Tell(Next(one)))); return; }
            static string Tell((float gap, Vector3 at) next) => next.gap < 0.09f ? $"   ({next.gap * 1000f:0.0} mm from the next thing at {next.at.X:0.00},{next.at.Y:0.00},{next.at.Z:0.00})" : "   (far from anything)";
            float over = Over(); if (Environment.GetEnvironmentVariable("TOUCH") != null && over > 0.004f) Console.WriteLine($"{Path_(one)}\n    middle {middle.X:0.000},{middle.Y:0.000},{middle.Z:0.000}, touches from {touch.Min(p => p.X):0.000},{touch.Min(p => p.Y):0.000},{touch.Min(p => p.Z):0.000} to {touch.Max(p => p.X):0.000},{touch.Max(p => p.Y):0.000},{touch.Max(p => p.Z):0.000}");
            if (over > 0.004f && over > 0.03f * MathF.Max(size.X, size.Z)) bad.Add((kind, false, over, middle, Path_(one)));
        });
        string Path_(int place) { string path = ""; for (int at = place; at > 0; at = places[at].In) { string what = places[at].What; path = (what.Length > 70 ? what[..70] : what).Replace('\n', ' ').Replace('\r', ' ') + (path == "" ? "" : " > " + path); if (what[0] == '<') break; } return path; }
        foreach (var (hovers, title) in new[] { (true, "TOUCH NOTHING"), (false, "WOULD TIP OVER") })
        {
            Console.WriteLine(title); foreach (var g in bad.Where(o => o.hovers == hovers).GroupBy(o => o.kind).OrderByDescending(g => hovers ? -g.Min(o => o.much) : g.Max(o => o.much))) { var w = hovers ? g.MinBy(o => o.much) : g.MaxBy(o => o.much); Console.WriteLine($"{g.Count(),5} x {w.much * 1000f,6:0.0} mm {(hovers ? "above" : "beside")} at {w.at.X:0.00},{w.at.Y:0.00},{w.at.Z:0.00}  {w.whole}"); }
        }
    }
}
