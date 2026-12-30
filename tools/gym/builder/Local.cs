using System.Numerics;
using System.Runtime.CompilerServices;

/// <summary>
/// Small things are built in a measure of their own: x to the right, y up, z away from whoever uses them. "In" puts them
/// into place. A group of them is built twice ("Twice"): rough, for the game to draw from afar, and in full for close by.
/// What is too fine to be seen from afar ("Fine") is left out of the rough one.
/// </summary>
abstract partial class Builder
{
    protected Matrix4x4 here = Matrix4x4.Identity;
    string group;
    bool rough;

    protected static Matrix4x4 Move(float x, float y, float z) => Matrix4x4.CreateTranslation(x, y, z);
    /// <summary>Degrees, seen from above clockwise.</summary>
    protected static Matrix4x4 Turn(float a) => Matrix4x4.CreateRotationY(a * MathF.PI / 180f);
    /// <summary>Degrees: its top goes away.</summary>
    protected static Matrix4x4 Tip(float a) => Matrix4x4.CreateRotationX(a * MathF.PI / 180f);
    /// <summary>Degrees: its right side goes up.</summary>
    protected static Matrix4x4 Roll(float a) => Matrix4x4.CreateRotationZ(a * MathF.PI / 180f);
    /// <summary>Degrees: its top goes away, but its foot stays flat on the ground, as with something soft.</summary>
    protected static Matrix4x4 Lean(float a) => new(1f, 0f, 0f, 0f, 0f, 1f, MathF.Tan(a * MathF.PI / 180f), 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f);
    /// <summary>Where something stands in the hall, and which way its user looks at it.</summary>
    protected static Matrix4x4 Stand(Vector3 foot, Vector3 away)
    {
        away = Vector3.Normalize(away); var right = Vector3.Normalize(Vector3.Cross(Y, away)); var up = Vector3.Cross(away, right);
        return new(right.X, right.Y, right.Z, 0f, up.X, up.Y, up.Z, 0f, away.X, away.Y, away.Z, 0f, foot.X, foot.Y, foot.Z, 1f);
    }

    protected void In(Matrix4x4 place, Action build, [CallerFilePath] string file = null, [CallerLineNumber] int line = 0, [CallerArgumentExpression(nameof(build))] string what = null)
    {
        var (was, split, held) = (here, m.Split, m.Now); int before = Costs == null ? 0 : m.Count; if (m.Traced) { m.Put_.Add((held, $"{Path.GetFileName(file)}:{line} {what}")); m.Now = m.Put_.Count - 1; }
        here = place * was; m.Split = 0f; build(); here = was; m.Split = split; m.Now = held; if (Costs == null) return;
        what = what.Length > 60 ? what[..60] : what; string key = $"{(rough ? "far " : "near")} {Path.GetFileName(file)}:{line} {what.Replace('\n', ' ').Replace('\r', ' ')}"; Costs.TryGetValue(key, out var had); Costs[key] = (had.times + 1, had.triangles + m.Count - before);
    }
    /// <summary>With COSTS set: how many triangles each thing takes that is put somewhere, and how often it is built.</summary>
    public static readonly Dictionary<string, (int times, int triangles)> Costs = Environment.GetEnvironmentVariable("COSTS") != null ? new() : null;
    /// <summary>In a frame of the hall's own, whatever is being built around it.</summary>
    protected void Within(Matrix4x4 frame, Action build) { var was = here; here = frame; build(); here = was; }
    protected Vector3 P(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), here);
    protected Vector3 P(Vector3 p) => Vector3.Transform(p, here);
    protected Vector3 D(Vector3 d) => Vector3.Normalize(Vector3.TransformNormal(d, here));
    protected static Vector3 V(float x, float y, float z) => new(x, y, z);
    protected static Vector2 V(float x, float y) => new(x, y);

    /// <summary>The fine parts of what is built now belong together, around this middle.</summary>
    protected void Group(string name, Vector3 middle, Action build)
    {
        var (was, held) = (group, m.Now); group = "Near " + name; m.Pivots[group] = middle; m.Fronts[group] = D(-Z); if (m.Traced) { m.Put_.Add((held, "<" + name + ">")); m.Now = m.Put_.Count - 1; }
        build(); group = was; m.Now = held;
    }
    protected void Fine(Action build) { if (rough) return; var was = m.Own; m.Own = group ?? was; build(); m.Own = was; }
    /// <summary>Rough for far away, and in full for close by. The rough one stops no light.</summary>
    protected void Twice(Action build)
    {
        if (group == null || rough || m.Own == group) { build(); return; }
        var was = m.Own; string far = Far + group["Near ".Length..]; m.Pivots[far] = m.Pivots[group]; (rough, m.Own) = (true, far); build(); (rough, m.Own) = (false, group); build(); m.Own = was;
    }
    /// <summary>The lamp in something: there once, though the thing is built twice.</summary>
    protected void Light(Lamp lamp) { if (!rough) lamps.Add(lamp); }
    /// <summary>How the rough ones are called.</summary>
    public const string Far = "Far ";
    /// <summary>Building the rough version now.</summary>
    protected bool Rough => rough;
    /// <summary>How many sides something round gets: from afar a few will do.</summary>
    protected int Few(int sides) => rough ? Math.Max(sides < 7 ? 3 : 5, (sides * 2 + 2) / 5) : sides;
    protected float Edge(float bevel) => rough && bevel < 0.012f ? 0f : bevel;

    // ---- solids ----

    /// <summary>A box from one corner to the other.</summary>
    protected void Block(float x0, float y0, float z0, float x1, float y1, float z1, float bevel = 0f, Model.Side sides = Model.Side.All) =>
        m.Oriented(P((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), D(X), D(Y), D(Z), new(MathF.Abs(x1 - x0) / 2f, MathF.Abs(y1 - y0) / 2f, MathF.Abs(z1 - z0) / 2f), Edge(bevel), sides);
    /// <summary>A flat bar from a to b.</summary>
    protected void Strip(Vector3 a, Vector3 b, float w, float h, float bevel = 0f) => m.Beam(P(a), P(b), w, h, Edge(bevel));
    protected void Bar(Vector3 a, Vector3 b, float r, int sides = 8, bool caps = true) => m.Rod(P(a), P(b), r, Few(sides), caps);
    protected void Pipe(float r, int sides, bool closed, params Vector3[] path) => m.Tube(Thin(path, closed).Select(P).ToArray(), r, Few(sides), closed, !closed);
    /// <summary>A bent pipe or cable in a smooth line through these points.</summary>
    protected void Cable(float r, int sides, params Vector3[] through) => m.Tube(Smooth(6, through).Select(P).ToArray(), r, Few(sides), false, true);

    /// <summary>From afar every second point of a long line is enough.</summary>
    Vector3[] Thin(Vector3[] path, bool closed) => !rough || path.Length < 9 ? path : path.Where((_, i) => i % 2 == 0 || !closed && i == path.Length - 1).ToArray();

    protected Vector3[] Smooth(int steps, params Vector3[] p)
    {
        var made = new List<Vector3>(); if (p.Length < 3) return p; if (rough) steps = Math.Max(2, steps / 3);
        for (int i = 0; i + 1 < p.Length; i++) for (int k = 0; k < steps; k++)
        {
            float f = k / (float)steps; Vector3 b = p[i], c = p[i + 1], a = i > 0 ? p[i - 1] : b * 2f - c, d = i + 2 < p.Length ? p[i + 2] : c * 2f - b;
            made.Add(0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f));
        }
        made.Add(p[^1]); return made.ToArray();
    }

    /// <summary>A cable wound like a spring, along a line.</summary>
    protected void Coil(float wide, float r, int turns, params Vector3[] through)
    {
        const int around = 9; var line = Smooth(12, through); float length = 0f; var gone = new float[line.Length]; for (int i = 1; i < line.Length; i++) gone[i] = length += (line[i] - line[i - 1]).Length();
        var made = new List<Vector3>(); int count = turns * around;
        for (int k = 0; k <= count; k++)
        {
            float at = k / (float)count * length; int i = Math.Clamp(Array.FindIndex(gone, g => g >= at), 1, line.Length - 1); float f = (at - gone[i - 1]) / MathF.Max(1e-6f, gone[i] - gone[i - 1]);
            var (_, side, up) = Model.Axes(line[i] - line[i - 1]); float a = k * MathF.Tau / around, ends = Math.Clamp(MathF.Min(k, count - k) / (float)around, 0f, 1f); made.Add(Vector3.Lerp(line[i - 1], line[i], f) + (side * MathF.Cos(a) + up * MathF.Sin(a)) * (wide * ends));
        }
        m.Tube(made.Select(P).ToArray(), r, 4, false, true);
    }

    /// <summary>A cable that lies on the floor in loops, none of them quite on top of the last.</summary>
    protected void Loops(float x, float y, float z, float wide, float r, int turns, int seed)
    {
        int around = Rough ? 8 : 26; if (Rough) turns = 2; float J(int n, int k) => Model.Random(seed * 17 + n, k) - 0.5f; float At(float t, int k) { int n = (int)t; float f = t - n; return J(n, k) + (J(n + 1, k) - J(n, k)) * f * f * (3f - 2f * f); }
        m.Tube(Enumerable.Range(0, turns * around + 1).Select(i => { float t = i / (float)around, a = t * MathF.Tau, w = wide * (1f + 0.16f * At(t, 1)); return P(x + wide * 0.3f * At(t, 2) + MathF.Cos(a) * w, y + r + MathF.Max(0f, t - 0.8f) * r * 1.3f, z + wide * 0.3f * At(t, 3) + MathF.Sin(a) * w * (1f + 0.1f * At(t, 4))); }).ToArray(), r, Few(8), false, true);
    }

    /// <summary>Turned on a lathe: distance from its axis, height. Points given twice make a sharp edge.</summary>
    protected void Turned(Vector3 foot, Vector3 axis, int sides, params Vector2[] line) => m.Lathe(P(foot), D(axis), line, Few(sides), true);
    protected void Turned(float x, float y, float z, int sides, params Vector2[] line) => m.Lathe(P(x, y, z), D(Y), line, Few(sides), true);
    /// <summary>A cylinder with rounded rims.</summary>
    protected void Disc(Vector3 foot, Vector3 axis, float r, float high, float soft = 0.002f, int sides = 16) => Turned(foot, axis, sides, Soft(soft, V(0f, 0f), V(r, 0f), V(r, high), V(0f, high)));

    /// <summary>An outline with its corners rounded.</summary>
    protected Vector2[] Soft(float r, params Vector2[] line)
    {
        if (rough) return line.SelectMany((p, i) => i > 0 && i + 1 < line.Length ? new[] { p, p } : new[] { p }).ToArray();
        var made = new List<Vector2> { line[0] };
        for (int i = 1; i + 1 < line.Length; i++)
        {
            Vector2 a = line[i] - line[i - 1], b = line[i + 1] - line[i]; float la = a.Length(), lb = b.Length(); if (la < 1e-6f || lb < 1e-6f || Vector2.Dot(a / la, b / lb) > 0.96f) { made.Add(line[i]); continue; }
            float cut = MathF.Min(r, 0.48f * MathF.Min(la, lb)); Vector2 p = line[i] - a / la * cut, q = line[i] + b / lb * cut; made.Add(p); made.Add(line[i] * 0.5f + (p + q) * 0.25f); made.Add(q);
        }
        made.Add(line[^1]); return made.ToArray();
    }

    // ---- plates ----

    /// <summary>A rectangle with round corners.</summary>
    protected Vector2[] Rounded(float w, float h, float r, int steps = 3)
    {
        r = MathF.Min(r, 0.499f * MathF.Min(w, h)); if (rough) steps = 1; if (r <= (rough ? 0.012f : 1e-5f)) return [new(-w / 2f, -h / 2f), new(w / 2f, -h / 2f), new(w / 2f, h / 2f), new(-w / 2f, h / 2f)];
        var made = new List<Vector2>(); for (int c = 0; c < 4; c++) for (int k = 0; k <= steps; k++) { float a = (c + k / (float)steps) * MathF.PI / 2f; made.Add(new((c is 0 or 3 ? 1f : -1f) * (w / 2f - r) + MathF.Cos(a) * r, (c < 2 ? 1f : -1f) * (h / 2f - r) + MathF.Sin(a) * r)); }
        return made.ToArray();
    }

    /// <summary>A plate lying flat: a rounded rectangle around (x, z), from y0 to y1.</summary>
    protected void Plate(float x, float z, float w, float d, float r, float y0, float y1, float bevel = 0f, bool under = true) => Cut(Rounded(w, d, r), P(x, 0f, z), D(X), D(Z), D(Y), y0, y1, bevel, under, true);
    /// <summary>A plate standing upright: around (x, y), from its front z0 to its back z1.</summary>
    protected void Panel(float x, float y, float w, float h, float r, float z0, float z1, float bevel = 0f, bool back = true) => Cut(Rounded(w, h, r), P(x, y, 0f), D(X), D(Y), -D(Z), -z1, -z0, bevel, back, true);
    protected void Flat(Vector2[] line, float y0, float y1, float bevel = 0f, bool under = true) => Cut(line, P(0f, 0f, 0f), D(X), D(Z), D(Y), y0, y1, bevel, under, true);
    protected void Upright(Vector2[] line, float z0, float z1, float bevel = 0f, bool back = true) => Cut(line, P(0f, 0f, 0f), D(X), D(Y), -D(Z), -z1, -z0, bevel, back, true);

    /// <summary>A flat piece in the shape of an outline (along ex and ey), from "low" to "high" along en.</summary>
    protected void Cut(Vector2[] line, Vector3 o, Vector3 ex, Vector3 ey, Vector3 en, float low, float high, float bevel, bool under, bool over)
    {
        int n = line.Length; float area = 0f; for (int i = 0; i < n; i++) { var p = line[i]; var q = line[(i + 1) % n]; area += p.X * q.Y - q.X * p.Y; } if (area < 0f) line = line.Reverse().ToArray();
        float tile = 1f / Model.Tile[m.Mat]; bevel = MathF.Min(Edge(bevel), (high - low) * 0.49f); var edge = new Vector2[n]; for (int i = 0; i < n; i++) { var d = line[(i + 1) % n] - line[i]; edge[i] = Vector2.Normalize(new Vector2(d.Y, -d.X)); }
        var inner = new Vector2[n]; bool round = true; for (int i = 0; i < n; i++) { Vector2 a = edge[(i + n - 1) % n], b = edge[i]; inner[i] = line[i] - (a + b) / MathF.Max(0.3f, 1f + Vector2.Dot(a, b)) * bevel; if (a.X * b.Y - a.Y * b.X < -1e-3f) round = false; }
        Vector3 At(Vector2 p, float h) => o + ex * p.X + ey * p.Y + en * h; Vector3 W(Vector2 p) => ex * p.X + ey * p.Y; var gone = 0f; bool lengthways = m.Mat == Mat.Wood && high - low > 0.12f && Enumerable.Range(0, n).Sum(i => (line[(i + 1) % n] - line[i]).Length()) < high - low; Vector2 U(float u, float v) => lengthways ? new(v, u) : new(u, v);
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n; Vector2 before = edge[(i + n - 1) % n], mine = edge[i], after = edge[j]; Vector3 na = W(Vector2.Dot(before, mine) > 0.7f ? Vector2.Normalize(before + mine) : mine), nb = W(Vector2.Dot(after, mine) > 0.7f ? Vector2.Normalize(after + mine) : mine); float l = (line[j] - line[i]).Length();
            void Rim(bool in0, float h0, float lean0, bool in1, float h1, float lean1)
            {
                Vector2 p0 = in0 ? inner[i] : line[i], q0 = in0 ? inner[j] : line[j], p1 = in1 ? inner[i] : line[i], q1 = in1 ? inner[j] : line[j]; Vector3 N(Vector3 s, float lean) => lean == 0f ? s : en * lean; float u0 = gone * tile, u1 = (gone + l) * tile;
                m.Quad(new(At(p0, h0), N(na, lean0), U(u0, h0 * tile)), new(At(q0, h0), N(nb, lean0), U(u1, h0 * tile)), new(At(q1, h1), N(nb, lean1), U(u1, h1 * tile)), new(At(p1, h1), N(na, lean1), U(u0, h1 * tile)), W(mine) + en * (lean0 + lean1) * 0.5f);
            }
            if (bevel <= 0f) Rim(false, low, 0f, false, high, 0f); else { if (under) Rim(true, low, -1f, false, low + bevel, 0f); else Rim(false, low, 0f, false, low + bevel, 0f); Rim(false, low + bevel, 0f, false, high - bevel, 0f); Rim(false, high - bevel, 0f, true, high, 1f); } gone += l;
        }
        if (over) Lid(inner, p => At(p, high), en, round); if (under) Lid(inner, p => At(p, low), -en, round);
    }

    /// <summary>The flat face of a plate.</summary>
    protected void Lid(Vector2[] line, Func<Vector2, Vector3> at, Vector3 normal, bool round, Vector2? size = null)
    {
        float tile = 1f / Model.Tile[m.Mat]; int n = line.Length; if (!round) { var s = (size ?? Vector2.One) * 100f; m.Fill(Outline.Of(line.Select(p => p * s).ToArray()), p => at(p / s), normal, 0.01f); return; }
        Model.Corner C(int i) => new(at(line[i]), normal, line[i] * (size ?? Vector2.One) * tile);
        for (int a = 0, b = n - 1; a + 1 < b; a++, b--) if (a + 1 == b - 1) m.Three(C(a), C(a + 1), C(b), normal); else m.Quad(C(a), C(a + 1), C(b - 1), C(b), normal);
    }

    /// <summary>A board seen from the front, with rectangular holes (left, bottom, right, top).</summary>
    protected void Board(float x0, float y0, float x1, float y1, float z, params Vector4[] holes)
    {
        var xs = holes.SelectMany(o => new[] { o.X, o.Z }).Append(x0).Append(x1).Where(x => x >= x0 && x <= x1).Distinct().OrderBy(x => x).ToArray(); var ys = holes.SelectMany(o => new[] { o.Y, o.W }).Append(y0).Append(y1).Where(y => y >= y0 && y <= y1).Distinct().OrderBy(y => y).ToArray(); var n = -D(Z); float tile = 1f / Model.Tile[m.Mat];
        for (int j = 0; j + 1 < ys.Length; j++) for (int i = 0, k; i + 1 < xs.Length; i = k)
        {
            bool Hole(int c) { float x = (xs[c] + xs[c + 1]) / 2f, y = (ys[j] + ys[j + 1]) / 2f; return holes.Any(o => x > o.X && x < o.Z && y > o.Y && y < o.W); }
            k = i + 1; if (Hole(i)) continue; while (k + 1 < xs.Length && !Hole(k)) k++;
            Model.Corner C(float x, float y) => new(P(x, y, z), n, new Vector2(x, y) * tile); m.Quad(C(xs[i], ys[j]), C(xs[k], ys[j]), C(xs[k], ys[j + 1]), C(xs[i], ys[j + 1]), n);
        }
    }

    /// <summary>The inside of a hole in a board: its four walls and, if it has one, its floor.</summary>
    protected void Hollow(float x0, float y0, float x1, float y1, float z0, float z1, bool floor = true)
    {
        m.Flat(P(x0, y0, z0), P(x0, y1, z0), P(x0, y1, z1), P(x0, y0, z1), D(X)); m.Flat(P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1), -D(X));
        m.Flat(P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1), D(Y)); m.Flat(P(x0, y1, z0), P(x1, y1, z0), P(x1, y1, z1), P(x0, y1, z1), -D(Y)); if (floor) m.Flat(P(x0, y0, z1), P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1), -D(Z));
    }

    /// <summary>Drawing on something that lies: up on it is away from its user, and what stands out of it goes up.</summary>
    protected void OnTop(float y, Action build) => In(Tip(90f) * Move(0f, y, 0f), build);

    /// <summary>A strap or a hoop: flat, "across" wide, along a line. Closed: back to where it began.</summary>
    protected void Band(Vector3 across, float wide, float thick, bool closed, params Vector3[] path)
    {
        int n = path.Length; var side = D(across) * (wide / 2f); var p = path.Select(P).ToArray(); var up = new Vector3[n]; float tile = 1f / Model.Tile[m.Mat], gone = 0f;
        for (int i = 0; i < n; i++) { var along = (closed || i + 1 < n ? p[(i + 1) % n] : p[i]) - (closed || i > 0 ? p[(i + n - 1) % n] : p[i]); up[i] = Vector3.Normalize(Vector3.Cross(along, side)); }
        for (int i = 0; i < (closed ? n : n - 1); i++)
        {
            int j = (i + 1) % n; float l = (p[j] - p[i]).Length(); Vector3 a = p[i] + up[i] * (thick / 2f), b = p[j] + up[j] * (thick / 2f), c = p[i] - up[i] * (thick / 2f), d = p[j] - up[j] * (thick / 2f); Vector2 U(float x, float y) => new(x * tile, y * tile); var s = Vector3.Normalize(side);
            m.Quad(new(a - side, up[i], U(gone, 0f)), new(b - side, up[j], U(gone + l, 0f)), new(b + side, up[j], U(gone + l, wide)), new(a + side, up[i], U(gone, wide)), up[i] + up[j]); m.Quad(new(c - side, -up[i], U(gone, 0f)), new(d - side, -up[j], U(gone + l, 0f)), new(d + side, -up[j], U(gone + l, wide)), new(c + side, -up[i], U(gone, wide)), -up[i] - up[j]);
            m.Quad(new(a + side, s, U(gone, 0f)), new(b + side, s, U(gone + l, 0f)), new(d + side, s, U(gone + l, thick)), new(c + side, s, U(gone, thick)), s); m.Quad(new(a - side, -s, U(gone, 0f)), new(b - side, -s, U(gone + l, 0f)), new(d - side, -s, U(gone + l, thick)), new(c - side, -s, U(gone, thick)), -s); gone += l;
        }
        if (closed) return; foreach (int i in new[] { 0, n - 1 }) { var o = Vector3.Normalize(i == 0 ? p[0] - p[1] : p[^1] - p[^2]); var t = up[i] * (thick / 2f); m.Flat(p[i] - side - t, p[i] + side - t, p[i] + side + t, p[i] - side + t, o); }
    }

    /// <summary>A soft body: an outline carried along a way, turning and changing its size as it goes. at: middle, the outline's two directions with their lengths.</summary>
    protected void Loft(Vector2[] outline, int rings, Func<float, (Vector3 o, Vector3 ex, Vector3 ey)> at, bool caps = true)
    {
        if (rough) rings = Math.Max(1, (rings + 1) / 2); int n = outline.Length; var p = new Vector3[rings + 1, n]; var middle = new Vector3[rings + 1]; for (int i = 0; i <= rings; i++) { var (o, ex, ey) = at(i / (float)rings); middle[i] = P(o); for (int k = 0; k < n; k++) p[i, k] = P(o + ex * outline[k].X + ey * outline[k].Y); }
        var normal = new Vector3[rings + 1, n]; float tile = 1f / Model.Tile[m.Mat]; Vector2 Size(int i) { var (_, ex, ey) = at(i / (float)rings); return new(Vector3.TransformNormal(ex, here).Length(), Vector3.TransformNormal(ey, here).Length()); }
        for (int i = 0; i <= rings; i++) for (int k = 0; k < n; k++) { var c = Vector3.Cross(p[i, (k + 1) % n] - p[i, (k + n - 1) % n], p[Math.Min(rings, i + 1), k] - p[Math.Max(0, i - 1), k]); normal[i, k] = c.LengthSquared() < 1e-18f ? Vector3.Zero : Vector3.Normalize(c); }
        float sign = 0f; int half = rings / 2; for (int k = 0; k < n; k++) sign += Vector3.Dot(normal[half, k], p[half, k] - middle[half]); sign = sign < 0f ? -1f : 1f; for (int i = 0; i <= rings; i++) for (int k = 0; k < n; k++) normal[i, k] = normal[i, k] == Vector3.Zero ? Vector3.Normalize(middle[i] - middle[i == 0 ? 1 : i - 1] + (p[i, k] - middle[i]) * 0.01f) : normal[i, k] * sign;
        bool grain = m.Mat == Mat.Wood; Vector2 U(float u, float v) => grain ? new(v, u) : new(u, v);
        float along = 0f; for (int i = 0; i < rings; i++) { float l = 0f, grows = 0f, around = 0f; for (int k = 0; k < n; k++) { var d = p[i + 1, k] - p[i, k]; l += d.Length() / n; grows += (d - middle[i + 1] + middle[i]).Length() / n; } /* where it grows more than it goes on, its picture is laid flat */ bool level = grows > (middle[i + 1] - middle[i]).Length(); Vector2 s0 = Size(i) * tile, s1 = Size(i + 1) * tile; for (int k = 0; k < n; k++) { int j = (k + 1) % n; float w = (p[i, j] - p[i, k]).Length(); if ((p[i, j] - p[i, k]).LengthSquared() + (p[i + 1, j] - p[i + 1, k]).LengthSquared() < 1e-12f) continue; Vector2 On_(int at, Vector2 size, float u, float v) => level ? outline[at] * size : U(u * tile, v * tile); m.Quad(new(p[i, k], normal[i, k], On_(k, s0, around, along)), new(p[i, j], normal[i, j], On_(j, s0, around + w, along)), new(p[i + 1, j], normal[i + 1, j], On_(j, s1, around + w, along + l)), new(p[i + 1, k], normal[i + 1, k], On_(k, s1, around, along + l)), normal[i, k] + normal[i, j] + normal[i + 1, k] + normal[i + 1, j]); around += w; } along += l; }
        if (!caps) return; foreach (int i in new[] { 0, rings }) { var o = Vector3.Normalize(middle[i] - middle[i == 0 ? 1 : i - 1]); var (_, ex, ey) = at(i / (float)rings); if (ex.Length() * ey.Length() < 1e-8f) continue; Lid(outline, q => middle[i] + (Vector3.TransformNormal(ex, here) * q.X + Vector3.TransformNormal(ey, here) * q.Y), o, true, Size(i)); }
    }

    /// <summary>A round picture: the middle of a square print.</summary>
    protected void Coin(string name, Vector3 centre, Vector3 right, Vector3 up, float r, Vector4? tint = null, int sides = 20)
    {
        sides = Few(sides); var (mat, was, chart, own) = (m.Mat, m.Tint, m.Chart, m.OwnUv); On(Mat.Small, tint ?? Vector4.One); var uv = art.Small(name); Vector3 x = D(right), y = D(up), n = Vector3.Normalize(Vector3.Cross(y, x)), o = P(centre);
        Model.Corner C(int k) { float a = k * MathF.Tau / sides, c = MathF.Cos(a), s = MathF.Sin(a); return new(o + x * (c * r) + y * (s * r), n, new(uv.X + (uv.Z - uv.X) * (0.5f + 0.49f * c), uv.Y + (uv.W - uv.Y) * (0.5f + 0.49f * s))); } for (int a = 0, b = sides - 1; a + 1 < b; a++, b--) if (a + 1 == b - 1) m.Three(C(a), C(a + 1), C(b), n); else m.Quad(C(a), C(a + 1), C(b - 1), C(b), n);
        (m.Mat, m.Tint, m.Chart, m.OwnUv) = (mat, was, chart, own);
    }

    // ---- small fittings ----

    /// <summary>The head of a screw or a rivet.</summary>
    protected void Screw(float x, float y, float z, Vector3 facing, float r, int sides = 6) => Turned(V(x, y, z), facing, sides, V(r, 0f), V(r * 0.82f, r * 0.45f), V(0f, r * 0.62f));
    /// <summary>Dark slits, as over a fan: n of them from the left to the right, or one above the other.</summary>
    protected void Slits(float x0, float y0, float x1, float y1, float z, int n, bool level = false)
    {
        On(Mat.Rubber, Rgb(10, 10, 12)); for (int k = 0; k < n; k++) { float a = (k + 0.25f) / n, b = (k + 0.75f) / n; if (level) Block(x0, y0 + (y1 - y0) * a, z, x1, y0 + (y1 - y0) * b, z + 0.0004f, 0f, Model.Side.Back); else Block(x0 + (x1 - x0) * a, y0, z, x0 + (x1 - x0) * b, y1, z + 0.0004f, 0f, Model.Side.Back); }
    }
    /// <summary>A cylinder with ridges around it, for fingers: caps, knobs.</summary>
    protected void Ridged(Vector3 foot, Vector3 axis, float r, float high, int ridges, float deep = 0.0008f)
    {
        if (rough) { Turned(foot, axis, ridges, V(r, 0f), V(r, high), V(r, high), V(0f, high)); return; }
        var (along, side, up) = Model.Axes(D(axis)); var o = P(foot); float tile = 1f / Model.Tile[m.Mat];
        for (int k = 0; k < ridges * 2; k++)
        {
            float a = k * MathF.PI / ridges, b = (k + 1) * MathF.PI / ridges, ra = k % 2 == 0 ? r : r - deep, rb = k % 2 == 0 ? r - deep : r; Vector3 da = side * MathF.Cos(a) + up * MathF.Sin(a), db = side * MathF.Cos(b) + up * MathF.Sin(b); Vector3 p = o + da * ra, q = o + db * rb, top = along * high; var n = Vector3.Normalize(Vector3.Cross(q - p, along)); if (Vector3.Dot(n, da) < 0f) n = -n;
            m.Quad(new(p, n, new(a * r * tile, 0f)), new(q, n, new(b * r * tile, 0f)), new(q + top, n, new(b * r * tile, high * tile)), new(p + top, n, new(a * r * tile, high * tile)), n);
        }
        Turned(foot + Vector3.Normalize(axis) * high, axis, ridges, V(r, 0f), V(r, 0f), V(0f, 0.0002f));
    }

    // ---- pictures ----

    /// <summary>A small print, w wide. lit: shines by itself.</summary>
    protected void Small(string name, Vector3 centre, Vector3 right, Vector3 up, float w, float lit = 0f, float h = 0f)
    {
        var (mat, tint, chart, own) = (m.Mat, m.Tint, m.Chart, m.OwnUv); if (h <= 0f) h = w / art.SmallAspect(name); Vector3 r = D(right), u = D(up);
        On(Mat.Small, lit > 0f ? new Vector4(lit, lit, lit, 0f) : Vector4.One); m.Picture(P(centre) - r * (w / 2f) - u * (h / 2f), r * w, u * h, art.Small(name)); (m.Mat, m.Tint, m.Chart, m.OwnUv) = (mat, tint, chart, own);
    }
    /// <summary>On a side that faces whoever uses the thing.</summary>
    protected void Front(string name, float x, float y, float z, float w, float lit = 0f, float h = 0f) => Small(name, V(x, y, z), X, Y, w, lit, h);
    protected void Rear(string name, float x, float y, float z, float w, float lit = 0f) => Small(name, V(x, y, z), -X, Y, w, lit);
    /// <summary>Lying, to be read from the front; turn: degrees clockwise.</summary>
    protected void Lying(string name, float x, float y, float z, float w, float turn = 0f, float lit = 0f, float h = 0f) { float a = turn * MathF.PI / 180f; Small(name, V(x, y, z), V(MathF.Cos(a), 0f, -MathF.Sin(a)), V(MathF.Sin(a), 0f, MathF.Cos(a)), w, lit, h); }

    /// <summary>A label around an upright round thing, from an angle to another (degrees, 0 at the front, growing to the right).</summary>
    protected void Wrap(string name, float x, float z, float y0, float y1, float r0, float r1, float from = -180f, float to = 180f, int sides = 18)
    {
        sides = Few(sides); var (mat, tint, chart, own) = (m.Mat, m.Tint, m.Chart, m.OwnUv); On(Mat.Small); var uv = art.Small(name); float lean = (r0 - r1) / MathF.Max(1e-4f, y1 - y0);
        for (int k = 0; k < sides; k++)
        {
            Model.Corner C(int i, bool top) { float t = i / (float)sides, a = (from + (to - from) * t) * MathF.PI / 180f, r = top ? r1 : r0; return new(P(x + MathF.Sin(a) * r, top ? y1 : y0, z - MathF.Cos(a) * r), D(V(MathF.Sin(a), lean, -MathF.Cos(a))), new(uv.X + (uv.Z - uv.X) * t, top ? uv.W : uv.Y)); }
            var p = C(k, false); m.Quad(p, C(k + 1, false), C(k + 1, true), C(k, true), p.N);
        }
        (m.Mat, m.Tint, m.Chart, m.OwnUv) = (mat, tint, chart, own);
    }

    /// <summary>A print on something bent: its points by how far across and up (0 to 1), off: how far in front of them.</summary>
    protected void Bent(string name, int across, int rows, Func<float, float, Vector3> at, float off = 0.0006f)
    {
        var (mat, tint, chart, own) = (m.Mat, m.Tint, m.Chart, m.OwnUv); On(Mat.Small); var uv = art.Small(name);
        Model.Corner C(int i, int j) { float u = i / (float)across, v = j / (float)rows; const float e = 0.01f; Vector3 p = P(at(u, v)), du = P(at(u + e, v)) - P(at(u - e, v)), dv = P(at(u, v + e)) - P(at(u, v - e)); var n = Vector3.Normalize(Vector3.Cross(dv, du)); return new(p + n * off, n, new(uv.X + (uv.Z - uv.X) * u, uv.Y + (uv.W - uv.Y) * v)); }
        for (int i = 0; i < across; i++) for (int j = 0; j < rows; j++) { var c = C(i, j); m.Quad(c, C(i + 1, j), C(i + 1, j + 1), C(i, j + 1), c.N); } (m.Mat, m.Tint, m.Chart, m.OwnUv) = (mat, tint, chart, own);
    }

    /// <summary>A small lamp that shows something is on.</summary>
    protected void Led(float x, float y, float z, Vector3 facing, float r, Vector4 color, Shine shine = Shine.Steady, float phase = 0f, float halo = 0f)
    {
        var (mat, tint, chart, own) = (m.Mat, m.Tint, m.Chart, m.OwnUv); m.Shining(color, 1.7f, shine, phase); Turned(V(x, y, z), facing, 7, V(r, 0f), V(r * 0.8f, r * 0.5f), V(0f, r * 0.7f)); if (halo > 0f) m.Halo(P(x, y, z) + D(facing) * r, halo, color, 0.4f, shine, phase, D(facing)); (m.Mat, m.Tint, m.Chart, m.OwnUv) = (mat, tint, chart, own);
    }
}
