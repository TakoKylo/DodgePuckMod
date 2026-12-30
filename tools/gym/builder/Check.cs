using System.Collections.Concurrent;
using System.Numerics;

/// <summary>
/// Looks around from everywhere a player or a spectator can be, and says what is wrong: surfaces seen from behind (the
/// game doesn't draw those, so one would see through them), holes, and two surfaces in one place, which flicker.
/// </summary>
static class Check
{
    static bool ThroughWindow(Vector3 eye, Vector3 d) { var at = eye + d * (((d.X > 0f ? Hall.HX : -Hall.HX) - eye.X) / d.X); return at.Y > Hall.Sill && at.Y < Hall.Head && Hall.Panes.Any(p => at.Z > p.from && at.Z < p.to); }

    /// <summary>
    /// Looks out of the windows from everywhere inside. What the mod leaves out for somebody there (Export.Seen) must never be what
    /// they see, and nothing outside may be in sight without a pane in front of it (but through a vent that stands open).
    /// </summary>
    public static int Windows(Model model, int eyes)
    {
        var a = new List<Vector3>(); var b = new List<Vector3>(); var c = new List<Vector3>(); var kind = new List<string>(); var of = new List<string>(); var line = new List<int>();
        foreach (var part in model.Parts.Values.Where(p => !p.IsRough && p.Mat is not (Mat.Clear or Mat.Net or Mat.Bars or Mat.Letters or Mat.Lettering or Mat.Stencil or Mat.Halo or Mat.Flake or Mat.Proxy or Mat.Sky)))     // the sky is a small dome in the middle of the court, only its shader puts it far away
            for (int i = 0; i < part.Indices.Count; i += 3) { Vector3 P(int k) => part.Vertices[part.Indices[i + k]].P; a.Add(P(0)); b.Add(P(1)); c.Add(P(2)); kind.Add(part.Zone == Zone.Hall ? "the hall" : part.Own == "Shell" ? Export.SeenOfWalls(P(0), P(1), P(2)) : Export.Seen(P(0), P(1), P(2))); of.Add(part.Name); line.Add(i / 3 < part.Made.Count ? part.Made[i / 3] : -1); }
        var pa = new List<Vector3>(); var pb = new List<Vector3>(); var pc = new List<Vector3>(); foreach (var part in model.Parts.Values.Where(p => p.Mat == Mat.Clear)) for (int i = 0; i < part.Indices.Count; i += 3) { pa.Add(part.Vertices[part.Indices[i]].P); pb.Add(part.Vertices[part.Indices[i + 1]].P); pc.Add(part.Vertices[part.Indices[i + 2]].P); }
        var panes = new Rays(pa.ToArray(), pb.ToArray(), pc.ToArray()); var past = new ConcurrentDictionary<(string where, float up), (int times, Vector3 at, Vector3 from)>();
        var rays = new Rays(a.ToArray(), b.ToArray(), c.ToArray()); var seen = new ConcurrentDictionary<(bool high, string what), int>(); var wall = new ConcurrentDictionary<string, (int times, Vector3 at, Vector3 from)>(); int wrong = 0;
        Parallel.For(0, eyes, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount - 4) }, n =>
        {
            float R(int k) => Model.Random(n * 5 + 3, k); bool high = n % 2 == 1; var eye = new Vector3((2f * R(1) - 1f) * (Hall.HX - 0.02f), high ? Hall.Sill + R(3) * (Hall.Roof - 0.1f - Hall.Sill) : 0.1f + R(3) * (Hall.Sill - 0.1f), (2f * R(2) - 1f) * (Hall.HZ - 0.02f)); if (n % 8 >= 6) eye.X = MathF.CopySign(Hall.HX - 0.15f - 3f * MathF.Pow(R(4), 2f), eye.X); if (MathF.Abs(eye.Z) > Hall.HL && eye.Y < Hall.Gallery + 0.22f) return;     // nothing but solid there; some stand right at a window
            for (int k = 0; k < 200; k++)
            {
                // One in three to a place in a window, one to a window's edge, the others anywhere
                var pane = Hall.Panes[(int)(R(10 + 4 * k) * 0.999f * Hall.Panes.Length)]; var to = new Vector3(R(11 + 4 * k) < 0.5f ? Hall.HX : -Hall.HX, Hall.Sill + R(12 + 4 * k) * (Hall.Head - Hall.Sill), pane.from + R(13 + 4 * k) * (pane.to - pane.from)); if (k % 3 == 0) to = eye + new Vector3(R(10 + 4 * k) - 0.5f, R(12 + 4 * k) - 0.5f, R(13 + 4 * k) - 0.5f);
                if (k % 3 == 1) { float along = R(13 + 4 * k), off = 0.08f * R(12 + 4 * k) - 0.03f; to.X = MathF.CopySign(Hall.HX + 0.07f, n % 8 >= 6 ? eye.X : to.X); if (k % 4 == 0) to.Z = pane.from + off; else if (k % 4 == 1) to.Z = pane.to - off; else to.Y = k % 4 == 2 ? Hall.Sill + off : Hall.Head - off; }
                var way = Vector3.Normalize(to - eye); float far = 900f; int hit = rays.Hit(eye, way, ref far, out _, out _);
                if (hit < 0 || kind[hit] != "the hall") { float before = far; if (panes.Hit(eye, way, ref before, out _, out _) < 0) { var at = eye + way * ((MathF.CopySign(Hall.HX + 0.07f, way.X) - eye.X) / way.X); float up = at.Y - Hall.Sill; if (up is < 0.94f or > 1.9f) past.AddOrUpdate((at.X > 0f ? "east" : "west", MathF.Round(up, 2)), (1, at, eye), (_, was) => (was.times + 1, was.at, was.from)); } }
                string what = hit < 0 ? "the sky" : kind[hit]; seen.AddOrUpdate((high, what), 1, (_, was) => was + 1);
                if (what == "Shell") wall.AddOrUpdate((line[hit] < 0 ? "?" : model.Lines[line[hit]]) + " " + of[hit], (1, eye + Vector3.Normalize(to - eye) * far, eye), (_, was) => (was.times + 1, was.at, was.from));
                if (what == "Shell" || what == "Low" && !high) { if (Interlocked.Increment(ref wrong) <= 12) Console.WriteLine($"  from {eye:0.00} at {eye + Vector3.Normalize(to - eye) * far:0.00}: {what}"); }
            }
        });
        foreach (bool high in new[] { false, true }) Console.WriteLine($"{(high ? "higher" : "lower")} than the sills: " + string.Join(", ", seen.Where(s => s.Key.high == high).OrderByDescending(s => s.Value).Select(s => $"{s.Value} times {s.Key.what}")));
        foreach (var w in wall.OrderByDescending(w => w.Value.times).Take(24)) Console.WriteLine($"  {w.Value.times,6} {w.Key} at {w.Value.at:0.00} from {w.Value.from:0.0}");
        foreach (var p in past.OrderByDescending(p => p.Value.times).Take(16)) Console.WriteLine($"  past the glass: {p.Value.times,6} times {p.Key.where}, {p.Key.up:0.00} m above the sill, like at {p.Value.at:0.000} from {p.Value.from:0.00}");
        Console.WriteLine($"{wrong} times something that is left out, {past.Values.Sum(p => p.times)} times past the glass"); return wrong;
    }

    /// <summary>With <paramref name="aim"/> everybody looks at the surroundings of that one place.</summary>
    public static int Run(Model model, int eyes, Zone zone = Zone.Hall, Vector3? aim = null)
    {
        var parts = model.Parts.Values.Where(p => p.Zone == zone && !p.IsRough && p.Mat is not (Mat.Clear or Mat.Net or Mat.Bars or Mat.Letters or Mat.Lettering or Mat.Stencil or Mat.Halo or Mat.Proxy)).ToArray();
        var a = new List<Vector3>(); var b = new List<Vector3>(); var c = new List<Vector3>(); var of = new List<int>(); var made = new List<int>(); var first = new int[parts.Length];
        for (int k = 0; k < parts.Length; k++) { first[k] = a.Count; for (int i = 0; i < parts[k].Indices.Count; i += 3) { a.Add(parts[k].Vertices[parts[k].Indices[i]].P); b.Add(parts[k].Vertices[parts[k].Indices[i + 1]].P); c.Add(parts[k].Vertices[parts[k].Indices[i + 2]].P); of.Add(k); made.Add(i / 3 < parts[k].Made.Count ? parts[k].Made[i / 3] : -1); } }
        string Line(int hit) => (made[hit] < 0 ? "?" : model.Lines[made[hit]]) + " " + parts[of[hit]].Name; var rays = new Rays(a.ToArray(), b.ToArray(), c.ToArray());
        // Of two sheets back to back in one place the game draws the one that faces you
        int Look(Vector3 eye, Vector3 d, out float far, out bool behind)
        {
            far = 400f; behind = false; int hit = rays.Hit(eye, d, ref far, out _, out _); if (hit < 0 || Vector3.Dot(Vector3.Cross(b[hit] - a[hit], c[hit] - a[hit]), d) <= 0f) return hit;
            float to = far + 0.002f; int front = rays.Hit(eye, d, ref to, out _, out _, false, true); if (front >= 0) { far = to; return front; } behind = true; return hit;
        }
        // In the same place, facing the same way, and not alike
        int Fighting(Vector3 eye, Vector3 d, int hit, float far)
        {
            Vector3 N(int t) => Vector3.Normalize(Vector3.Cross(b[t] - a[t], c[t] - a[t])); Vertex First(int t) => parts[of[t]].Vertices[parts[of[t]].Indices[(t - first[of[t]]) * 3]];
            float to = far + 0.004f; int other = rays.Hit(eye, d, ref to, out _, out _, false, true, hit); if (other < 0 || (to - far) * MathF.Abs(Vector3.Dot(N(hit), d)) > 0.00012f || Vector3.Dot(N(hit), N(other)) < 0.999f) return -1;
            return parts[of[hit]].Mat == parts[of[other]].Mat && (First(hit).Tint - First(other).Tint).Length() < 0.03f ? -1 : other;
        }
        Vector3 Way(int n, int k, int seed) { float up = 2f * Model.Random(n * 7 + seed, 10 + 2 * k) - 1f, turn = Model.Random(n * 7 + seed, 11 + 2 * k) * MathF.Tau, r = MathF.Sqrt(1f - up * up); return new(r * MathF.Cos(turn), up, r * MathF.Sin(turn)); }
        var found = new ConcurrentDictionary<(string what, string part, int x, int y, int z), (int times, Vector3 from, Vector3 at)>(); int looks = 0;
        Parallel.For(0, eyes, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount - 4) }, n =>
        {
            float R(int k) => Model.Random(n * 7 + 1, k); bool playing = n % 3 != 0; float x = (2f * R(1) - 1f) * (playing ? Hall.HW - 0.3f : Hall.HX - 1.2f), z = (2f * R(2) - 1f) * (playing ? Hall.HL - 0.3f : Hall.HZ - 0.6f);
            // Not in the solid part under the galleries, nor in the bleachers
            float y = playing ? 0.15f + R(3) * 2.6f : 0.4f + R(3) * 11f; if (y > Hall.Roof - 0.4f || MathF.Abs(z) > Hall.HL - 0.2f && y < Hall.Gallery + 0.5f || MathF.Abs(x) > 27.9f && MathF.Abs(z) < 32f && y < 0.7f + 0.5f * MathF.Floor(MathF.Abs(x) - 28f)) return; var eye = new Vector3(x, y, z); if (zone == Zone.Outside) { eye = new((2f * R(1) - 1f) * 95f, 1f + R(3) * 18f, (2f * R(2) - 1f) * 110f); if (MathF.Abs(eye.X) < 36f && MathF.Abs(eye.Z) < 55f) return; }
            // Not where it touches something, and not inside of things
            int behind = 0; float nearest = 9f; for (int k = 0; k < 64; k++) { int hit = Look(eye, Way(n, k, 3), out float far, out bool back); if (hit < 0) continue; nearest = MathF.Min(nearest, far); if (back) behind++; } if (nearest < 0.25f || behind > 24) return;
            for (int k = 0; k < 256; k++)
            {
                var d = Way(n, k, 1); if (aim is { } place) { d = place + d * (0.25f * Model.Random(n * 7 + 5, k)) - eye; if (d.Length() > 14f) return; d = Vector3.Normalize(d); } int hit = Look(eye, d, out float far, out bool back); Interlocked.Increment(ref looks); if (hit < 0 && (zone == Zone.Outside || ThroughWindow(eye, d))) continue; var at = eye + d * (hit < 0 ? 3f : far); int other = -1; if (hit >= 0 && !back && (other = Fighting(eye, d, hit, far)) < 0) continue;
                found.AddOrUpdate((hit < 0 ? "hole" : other >= 0 ? "two in one place" : "from behind", hit < 0 ? "nothing" : other >= 0 ? string.Join(" and ", new[] { Line(hit), Line(other) }.Order()) : Line(hit), (int)MathF.Round(at.X / 3f), (int)MathF.Round(at.Y / 3f), (int)MathF.Round(at.Z / 3f)), (1, eye, at), (_, was) => (was.times + 1, was.from, was.at));
            }
        });
        Console.WriteLine($"{looks} looks at {a.Count} triangles: {found.Values.Sum(f => f.times)} wrong, in {found.Count} places");
        foreach (var group in found.GroupBy(f => (f.Key.what, f.Key.part)).OrderByDescending(g => g.Sum(f => f.Value.times)).GroupBy(g => g.Key.what).SelectMany(g => g.Take(120))) { var f = group.OrderByDescending(f => f.Value.times).First().Value; Console.WriteLine($"{group.Sum(g => g.Value.times),6} {group.Key.what}: {group.Key.part}, at {f.at.X:0.00},{f.at.Y:0.00},{f.at.Z:0.00} seen from {f.from.X:0.0},{f.from.Y:0.0},{f.from.Z:0.0}"); }
        return found.Count;
    }
}
