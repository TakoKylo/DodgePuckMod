using System.Diagnostics;
using System.Numerics;

/// <summary>The hall, and what is seen through its windows.</summary>
enum Zone { Hall, Outside }

/// <summary>What a surface is made of. Each is one material, and so one draw call.</summary>
enum Mat
{
    /// <summary>The court's boards, with its lines.</summary>
    Floor,
    /// <summary>Painted blockwork, vinyl pads, the roof's steel sheets, rubber tiles, lacquered beech.</summary>
    Block, Vinyl, Deck, Tiles, Timber,
    Concrete, Corrugated, Paint, Steel, Cloth, Rubber, Wood,
    Print,
    /// <summary>The same prints on felt.</summary>
    Felt,
    /// <summary>Prints on small things, to be read from close by.</summary>
    Small,
    /// <summary>The skins of balls.</summary>
    Balls,
    /// <summary>Letters from distances to their edge: painted on a wall, sprayed on a pad, on anything else.</summary>
    Lettering, Stencil, Letters,
    /// <summary>The net above the low walls, and the bars of the railings: drawn, not built.</summary>
    Net, Bars,
    /// <summary>Lamps and lit panes: shine by themselves. The tint's alpha says how (see <see cref="Shine"/>).</summary>
    Glow,
    /// <summary>A soft glow laid over what is behind it.</summary>
    Halo,
    /// <summary>What one looks through.</summary>
    Clear,
    /// <summary>Only outside: snow, what grows (cut out of its picture), the sky, and flakes that fall.</summary>
    Snow, Leaf, Sky, Flake,
    /// <summary>The country far off, its light in its picture (Hills).</summary>
    Hill,
    /// <summary>What the arena leaves standing: it isn't written, but it stops light.</summary>
    Proxy,
}

/// <summary>What something that shines does.</summary>
enum Shine { Steady, Blink }

struct Vertex
{
    public Vector3 P, N;
    public Vector4 T;           // along the texture's u; w is the way v goes
    public Vector2 Uv, Uv1;     // texture, light map
    public Vector4 Tint;        // linear; w scales the gloss
    public Vector3 Light;       // for what is not in the light map
    public Vector3 Probe;       // where that light is measured
}

/// <summary>A piece of the light map: a corner, two edges, and how many texels to a metre.</summary>
sealed class Chart
{
    public string Name;
    public Zone Zone;
    public Vector3 O, U, V, N;          // U and V are unit vectors
    public float LengthU, LengthV, Density;
    public float Lift = 0.02f;          // light is measured this far in front of it
    public bool Turned;                 // lies on its side in the map
    public int W, H, X, Y;              // in the map, without the border
    public Vector3[] Light, Toward;     // light, and where it comes from (length: how much from there)

    public Vector2 Local(Vector3 p) => new((Vector3.Dot(p - O, U)) / LengthU, (Vector3.Dot(p - O, V)) / LengthV);
    public (Vector3 P, Vector3 N) Point(float u, float v) => (O + U * (u * LengthU) + V * (v * LengthV) + N * Lift, N);
}

sealed class Part
{
    public readonly Mat Mat;
    public readonly Zone Zone;
    /// <summary>Set for what is a thing of its own in the game, because it moves.</summary>
    public readonly string Own;
    public readonly List<Vertex> Vertices = new();
    public readonly List<int> Indices = new();
    public readonly List<bool> Hidden = new();      // per triangle: does not stop light
    public readonly List<int> ChartOf = new();      // per corner; -1: light in the corner
    public readonly List<int> Made = new();         // per triangle, while checking: by which line (Model.Lines)
    public readonly List<int> Placed = new();       // and as part of what (Model.Put_)
    /// <summary>Set for what was made from another part (Afar): which one, and per corner from which of its corners the light comes.</summary>
    public Part Full; public readonly List<(int of, float share)[]> Taken = new();
    public Part(Zone zone, Mat mat, string own) { Zone = zone; Mat = mat; Own = own; }
    public string Name => (Own ?? Zone.ToString()) + "-" + Mat;
    /// <summary>What the game draws of a group from afar. The full one stands in the same place.</summary>
    public bool IsRough => Own != null && Own.StartsWith(Builder.Far);
}

/// <summary>Modelling. Metres, Unity's axes: x to the right, y up, z away.</summary>
sealed class Model
{
    public readonly Dictionary<(Zone, Mat, string), Part> Parts = new();
    public readonly List<Chart> Charts = new();
    /// <summary>What a thing of its own turns or moves around.</summary>
    public readonly Dictionary<string, Vector3> Pivots = new();
    /// <summary>Which way the front of a group looks, for taking its picture.</summary>
    public readonly Dictionary<string, Vector3> Fronts = new();
    /// <summary>Points the game needs: where a sound comes from, where letters go.</summary>
    public readonly List<(string name, Vector3 at, Vector3 towards, Vector4 size)> Places = new();

    /// <summary>All triangles so far.</summary>
    public int Count => Parts.Values.Sum(p => p.Indices.Count) / 3;

    /// <summary>How many metres one repeat of each texture covers.</summary>
    public static readonly Dictionary<Mat, float> Tile = new()
    {
        [Mat.Floor] = 1f, [Mat.Block] = 2.4f, [Mat.Vinyl] = 0.6f, [Mat.Deck] = 1.6f, [Mat.Tiles] = 1.5f, [Mat.Timber] = 1f,
        [Mat.Concrete] = 3f, [Mat.Corrugated] = 1.2f, [Mat.Paint] = 1f, [Mat.Steel] = 0.5f, [Mat.Cloth] = 0.35f, [Mat.Rubber] = 0.5f, [Mat.Wood] = 0.8f,
        [Mat.Print] = 1f, [Mat.Felt] = 1f, [Mat.Small] = 1f, [Mat.Balls] = 1f, [Mat.Lettering] = 1f, [Mat.Stencil] = 1f, [Mat.Letters] = 1f, [Mat.Net] = 1f, [Mat.Bars] = 1f, [Mat.Glow] = 1f, [Mat.Halo] = 1f, [Mat.Clear] = 1f,
        [Mat.Snow] = 2.6f, [Mat.Leaf] = 1f, [Mat.Sky] = 1f, [Mat.Flake] = 1f, [Mat.Hill] = 1f, [Mat.Proxy] = 1f,
    };

    public Zone Zone;
    public string Own;
    public Mat Mat = Mat.Paint;
    public Vector4 Tint = Vector4.One;
    public Chart Chart;                 // set: goes to the light map, else its light is kept in the vertices
    public bool LetsLightBy;            // set: casts no shadow in the bake
    public float Split = 1.4f;          // longest edge of something with its light in the vertices
    public Vector2? OwnUv;              // set: every corner gets this instead of a place on the texture. What shines: its phase, and how bright

    /// <summary>From here on things shine.</summary>
    public void Shining(Vector4 color, float strength, Shine shine = Shine.Steady, float phase = 0f)
    {
        Mat = Mat.Glow; Chart = null; Tint = Kind(color, shine); OwnUv = new Vector2(phase, strength);
    }

    public static Vector4 Kind(Vector4 color, Shine shine) => new(color.X, color.Y, color.Z, 2f * (int)shine / 255f);

    /// <summary>A soft glow that always looks at you, or only from the front of what it belongs to.</summary>
    public void Halo(Vector3 at, float radius, Vector4 color, float strength, Shine shine = Shine.Steady, float phase = 0f, Vector3 facing = default)
    {
        var (mat, own) = (Mat, Own); Mat = Mat.Halo;
        var part = Part; int first = part.Vertices.Count;
        for (int i = 0; i < 4; i++)
        {
            part.Vertices.Add(new Vertex { P = at, N = facing, T = new Vector4(1f, 0f, 0f, 1f), Uv = new Vector2(i is 1 or 2 ? 1f : -1f, i >= 2 ? 1f : -1f), Tint = Kind(color, shine), Light = new Vector3(radius, phase, strength), Uv1 = new Vector2(-1f, -1f), Probe = at });
            part.ChartOf.Add(-1);
        }
        foreach (int i in new[] { 0, 2, 1, 0, 3, 2 }) part.Indices.Add(first + i);
        part.Hidden.Add(true); part.Hidden.Add(true);
        Mat = mat; Own = own;
    }

    /// <summary>A flake of snow. The shader lets it fall, from anywhere in its column of air and again and again.</summary>
    public void Flake(Vector3 at, float size, float speed, float phase, Vector4 color)
    {
        var (mat, own) = (Mat, Own); Mat = Mat.Flake; var part = Part; int first = part.Vertices.Count;
        for (int i = 0; i < 4; i++)
        {
            part.Vertices.Add(new Vertex { P = at, N = Vector3.UnitY, T = new Vector4(1f, 0f, 0f, 1f), Uv = new Vector2(i is 1 or 2 ? 1f : -1f, i >= 2 ? 1f : -1f), Tint = color, Light = new Vector3(size, speed, phase), Uv1 = new Vector2(-1f, -1f), Probe = at });
            part.ChartOf.Add(-1);
        }
        foreach (int i in new[] { 0, 2, 1, 0, 3, 2 }) part.Indices.Add(first + i);
        part.Hidden.Add(true); part.Hidden.Add(true);
        Mat = mat; Own = own;
    }

    /// <summary>While checking: remember which line of the builders each triangle comes from.</summary>
    public bool Traced;
    /// <summary>While checking: everything that was put somewhere, and in what.</summary>
    public readonly List<(int In, string What)> Put_ = [(-1, "the hall")];
    public int Now;
    public readonly List<string> Lines = new();
    readonly Dictionary<(IntPtr, int, IntPtr, int), int> known = new(); int line;

    void Trace()
    {
        if (!Traced) return;
        static Type Outer(StackFrame f) { var t = f.GetMethod()?.DeclaringType; while (t?.DeclaringType != null) t = t.DeclaringType; return t; }
        static bool Ours(StackFrame f) { var t = Outer(f); return t != null && typeof(Builder).IsAssignableFrom(t); }
        var frames = new StackTrace(2, false).GetFrames(); int one = Array.FindIndex(frames, Ours), two = Array.FindIndex(frames, f => Ours(f) && Outer(f) != typeof(Builder)); if (one < 0) { line = -1; return; }
        (IntPtr, int) Key(int i) => i < 0 ? default : (frames[i].GetMethod().MethodHandle.Value, frames[i].GetNativeOffset()); var (a, b) = Key(one); var (c, d) = two == one ? default : Key(two);
        if (known.TryGetValue((a, b, c, d), out line)) return;
        var full = new StackTrace(2, true).GetFrames(); string Say(int i) => Path.GetFileName(full[i].GetFileName()) + ":" + full[i].GetFileLineNumber() + ":" + full[i].GetFileColumnNumber();
        Lines.Add(Say(one) + (two >= 0 && two != one ? " by " + Say(two) : "")); known[(a, b, c, d)] = line = Lines.Count - 1;
    }

    Part Part => Parts.TryGetValue((Zone, Mat, Own), out var part) ? part : Parts[(Zone, Mat, Own)] = new Part(Zone, Mat, Own);

    public Chart NewChart(string name, Vector3 origin, Vector3 u, Vector3 v, Vector3 normal, float density)
    {
        var chart = new Chart
        {
            Name = name, Zone = Zone, O = origin, U = Vector3.Normalize(u), V = Vector3.Normalize(v), N = Vector3.Normalize(normal),
            LengthU = u.Length(), LengthV = v.Length(), Density = density,
        };
        Charts.Add(chart);
        return chart;
    }

    // ---- polygons ----

    /// <summary>A corner with its own normal and texture coordinate, and on a bent piece of the light map its place there.</summary>
    public readonly record struct Corner(Vector3 P, Vector3 N, Vector2 Uv);

    public static Vector4 Tangent(Vector3 a, Vector3 b, Vector3 c, Vector2 ta, Vector2 tb, Vector2 tc, Vector3 n)
    {
        Vector3 e1 = b - a, e2 = c - a;
        Vector2 d1 = tb - ta, d2 = tc - ta;
        float det = d1.X * d2.Y - d2.X * d1.Y;
        Vector4 Any() { var any = MathF.Abs(n.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX; return new Vector4(Vector3.Normalize(Vector3.Cross(any, n)), 1f); }
        if (MathF.Abs(det) < 1e-12f) return Any();
        Vector3 t = (e1 * d2.Y - e2 * d1.Y) / det, bt = (e2 * d1.X - e1 * d2.X) / det;
        // At a tip two corners are one, but for the last digit: no direction comes out of that, and what has none is drawn black
        t -= n * Vector3.Dot(n, t); if (!(t.LengthSquared() > 1e-10f) || !float.IsFinite(t.LengthSquared())) return Any();
        t = Vector3.Normalize(t);
        // Unity: bitangent = cross(normal, tangent) * w
        return new Vector4(t, Vector3.Dot(Vector3.Cross(n, t), bt) < 0f ? -1f : 1f);
    }

    int Put(Corner c, Vector4 tangent, Vector3 middle)
    {
        var part = Part;
        if (!float.IsFinite(c.P.X + c.P.Y + c.P.Z) || !float.IsFinite(c.N.X + c.N.Y + c.N.Z)) throw new InvalidOperationException($"{part.Name}: a corner at {c.P} facing {c.N}");
        if (!float.IsFinite(tangent.X + tangent.Y + tangent.Z)) throw new InvalidOperationException($"{part.Name}: a corner at {c.P} without a direction for its texture");
        var v = new Vertex { P = c.P, N = c.N, T = tangent, Uv = OwnUv ?? c.Uv, Tint = Tint, Light = Vector3.One, Uv1 = new Vector2(-1f, -1f) };
        if (Chart != null) v.Uv1 = Chart.Local(c.P);
        v.Probe = Vector3.Lerp(c.P, middle, 0.06f) + c.N * 0.012f;
        part.Vertices.Add(v);
        return part.Vertices.Count - 1;
    }

    Chart lastChart; int lastNumber;

    void Mark(int count)
    {
        if (Chart != null && Chart != lastChart) { lastChart = Chart; lastNumber = Charts.IndexOf(Chart); }
        int chart = Chart == null ? -1 : lastNumber;
        var list = Part.ChartOf;
        for (int i = 0; i < count; i++) list.Add(chart);
    }

    /// <summary>Four corners in order around the edge, seen from the side <paramref name="out"/> points to.</summary>
    public void Quad(Corner a, Corner b, Corner c, Corner d, Vector3 @out)
    {
        Trace(); if (Vector3.Dot(Vector3.Cross(b.P - a.P, c.P - a.P) + Vector3.Cross(c.P - a.P, d.P - a.P), @out) < 0f) (b, d) = (d, b);
        var middle = (a.P + b.P + c.P + d.P) / 4f;
        int nu = 1, nv = 1;
        if (Chart == null && Split > 0f)
        {
            nu = Math.Max(1, (int)MathF.Ceiling(MathF.Max((b.P - a.P).Length(), (c.P - d.P).Length()) / Split - 0.001f));
            nv = Math.Max(1, (int)MathF.Ceiling(MathF.Max((d.P - a.P).Length(), (c.P - b.P).Length()) / Split - 0.001f));
        }
        // The larger of its two halves says which way its texture runs: at a tip the other one is nothing
        bool other = Vector3.Cross(b.P - a.P, c.P - a.P).LengthSquared() < Vector3.Cross(c.P - a.P, d.P - a.P).LengthSquared() * 0.01f; var facing = Vector3.Normalize(a.N + b.N + c.N + d.N);
        var tangent = other ? Tangent(a.P, c.P, d.P, a.Uv, c.Uv, d.Uv, facing) : Tangent(a.P, b.P, c.P, a.Uv, b.Uv, c.Uv, facing);
        var part = Part;
        int first = part.Vertices.Count;
        for (int j = 0; j <= nv; j++)
        for (int i = 0; i <= nu; i++)
        {
            float s = i / (float)nu, t = j / (float)nv;
            Corner Mix(Corner p, Corner q, float k) => new(Vector3.Lerp(p.P, q.P, k), Vector3.Lerp(p.N, q.N, k), Vector2.Lerp(p.Uv, q.Uv, k));
            var corner = Mix(Mix(a, b, s), Mix(d, c, s), t);
            corner = corner with { N = Vector3.Normalize(corner.N) };
            Put(corner, tangent, middle);
        }
        Mark((nu + 1) * (nv + 1));
        for (int j = 0; j < nv; j++)
        for (int i = 0; i < nu; i++)
        {
            int k = first + j * (nu + 1) + i, up = k + nu + 1;
            Triangle(k, k + 1, up + 1);
            Triangle(k, up + 1, up);
        }
    }

    void Triangle(int a, int b, int c)
    {
        var part = Part;
        var va = part.Vertices[a].P; var vb = part.Vertices[b].P; var vc = part.Vertices[c].P;
        if (Vector3.Cross(vb - va, vc - va).LengthSquared() < 1e-14f) return;
        part.Indices.Add(a); part.Indices.Add(b); part.Indices.Add(c);
        part.Hidden.Add(LetsLightBy); if (Traced) { part.Made.Add(line); part.Placed.Add(Now); }
    }

    /// <summary>For thin things seen from both sides, since only fronts are drawn: builds them, and then the same once more facing the other way.</summary>
    public void BothSides(Action build)
    {
        var before = Parts.ToDictionary(p => p.Key, p => (p.Value.Vertices.Count, p.Value.Indices.Count)); build();
        foreach (var (key, part) in Parts)
        {
            if (part.Mat is Mat.Halo or Mat.Letters or Mat.Lettering or Mat.Stencil or Mat.Clear or Mat.Flake) continue;
            var (vertex, index) = before.GetValueOrDefault(key); int vertices = part.Vertices.Count, indices = part.Indices.Count, further = vertices - vertex;
            if (indices == index) continue;
            for (int i = vertex; i < vertices; i++) { var v = part.Vertices[i]; v.Probe -= v.N * 0.024f; v.N = -v.N; v.T.W = -v.T.W; v.Uv1 = new Vector2(-1f, -1f); part.Vertices.Add(v); part.ChartOf.Add(-1); }
            for (int i = index; i < indices; i += 3) { part.Indices.Add(part.Indices[i] + further); part.Indices.Add(part.Indices[i + 2] + further); part.Indices.Add(part.Indices[i + 1] + further); part.Hidden.Add(part.Hidden[i / 3]); if (Traced) { part.Made.Add(part.Made[i / 3]); part.Placed.Add(part.Placed[i / 3]); } }
        }
    }

    /// <summary>Texture coordinates in metres, looking straight at the side a surface faces.</summary>
    public Vector2 Project(Vector3 p, Vector3 n)
    {
        float k = 1f / Tile[Mat];
        float x = MathF.Abs(n.X), y = MathF.Abs(n.Y), z = MathF.Abs(n.Z);
        if (y >= x && y >= z) return new Vector2(p.X, p.Z) * k;
        if (x >= z) return new Vector2(n.X > 0f ? p.Z : -p.Z, p.Y) * k;
        return new Vector2(n.Z > 0f ? -p.X : p.X, p.Y) * k;
    }

    /// <summary>A flat four-cornered surface.</summary>
    public void Flat(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
    {
        var n = Vector3.Normalize(normal);
        Quad(new(a, n, Project(a, n)), new(b, n, Project(b, n)), new(c, n, Project(c, n)), new(d, n, Project(d, n)), n);
    }

    /// <summary>A flat rectangle with a picture on it: from its lower left corner, seen from the front.</summary>
    public void Picture(Vector3 lowerLeft, Vector3 right, Vector3 up, Vector4 uv)
    {
        var n = Vector3.Normalize(Vector3.Cross(up, right));
        Vector3 a = lowerLeft, b = a + up, c = b + right, d = a + right;
        Quad(new(a, n, new(uv.X, uv.Y)), new(b, n, new(uv.X, uv.W)), new(c, n, new(uv.Z, uv.W)), new(d, n, new(uv.Z, uv.Y)), n);
    }

    // ---- solids ----

    [Flags] public enum Side { None = 0, Left = 1, Right = 2, Bottom = 4, Top = 8, Back = 16, Front = 32, All = 63 }

    /// <summary>A box, with its edges cut off by <paramref name="bevel"/>: real ones catch the light there.</summary>
    public void Box(Vector3 p, Vector3 q, float bevel = 0f, Side sides = Side.All)
    {
        Vector3 min = Vector3.Min(p, q), max = Vector3.Max(p, q);
        Oriented((min + max) / 2f, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, (max - min) / 2f, bevel, sides, true);
    }

    /// <summary>
    /// A box along any three axes at right angles. <paramref name="h"/>: half its size along each. Towards a side that is left out it
    /// has no cut edge but goes all the way: something else is there, and one would see through the gap.
    /// </summary>
    public void Oriented(Vector3 centre, Vector3 ax, Vector3 ay, Vector3 az, Vector3 h, float bevel = 0f, Side sides = Side.All, bool world = false)
    {
        bevel = MathF.Min(bevel, 0.45f * MathF.Min(h.X, MathF.Min(h.Y, h.Z)) * 2f);
        Vector3 At(float x, float y, float z) => centre + ax * x + ay * y + az * z;
        Span<(Side side, int axis, int sign)> faces = [(Side.Left, 0, -1), (Side.Right, 0, 1), (Side.Bottom, 1, -1), (Side.Top, 1, 1), (Side.Back, 2, -1), (Side.Front, 2, 1)];
        float[] half = [h.X, h.Y, h.Z];
        Vector3[] axes = [ax, ay, az];
        Side One(int a, int s) => a switch { 0 => s < 0 ? Side.Left : Side.Right, 1 => s < 0 ? Side.Bottom : Side.Top, _ => s < 0 ? Side.Back : Side.Front };
        float To(int a, float s) => s * ((sides & One(a, s < 0f ? -1 : 1)) == 0 ? half[a] : half[a] - bevel);
        float tile = 1f / Tile[Mat];
        // The texture runs along the longest side.
        int longest = h.X >= h.Y && h.X >= h.Z ? 0 : h.Y >= h.Z ? 1 : 2;
        foreach (var (side, axis, sign) in faces)
        {
            if ((sides & side) == 0) continue;
            int u = (axis + 1) % 3, v = (axis + 2) % 3;
            if (v == longest) (u, v) = (v, u);
            var n = axes[axis] * sign;
            Corner Make(float s, float t)
            {
                float[] c = new float[3]; c[axis] = sign * half[axis]; c[u] = To(u, s); c[v] = To(v, t);
                var at = At(c[0], c[1], c[2]);
                return new Corner(at, n, world ? Project(at, n) : new Vector2((c[u] + half[u]) * tile + centre.X * 0.37f + centre.Z * 0.21f, (c[v] + half[v]) * tile + axis * 0.31f + centre.Y * 0.43f));
            }
            Quad(Make(-1, -1), Make(1, -1), Make(1, 1), Make(-1, 1), n);
        }
        if (bevel <= 0f) return;
        // Twelve edges. Their normals are the faces' own, so the edge looks round.
        float split = Split; 
        for (int axis = 0; axis < 3; axis++)
        {
            int u = (axis + 1) % 3, v = (axis + 2) % 3;
            foreach (int su in new[] { -1, 1 })
            foreach (int sv in new[] { -1, 1 })
            {
                if ((sides & One(u, su)) == 0 || (sides & One(v, sv)) == 0) continue;
                Vector3 nu = axes[u] * su, nv = axes[v] * sv;
                Corner Make(int end, bool onU)
                {
                    float[] c = new float[3];
                    c[axis] = To(axis, end);
                    c[u] = su * (onU ? half[u] : half[u] - bevel);
                    c[v] = sv * (onU ? half[v] - bevel : half[v]);
                    var at = At(c[0], c[1], c[2]);
                    var n = onU ? nu : nv;
                    return new Corner(at, n, world ? Project(at, nu) : new Vector2((c[axis] + half[axis]) * tile, (onU ? 0f : bevel) * tile));
                }
                Quad(Make(-1, true), Make(1, true), Make(1, false), Make(-1, false), nu + nv);
            }
        }
        foreach (int sx in new[] { -1, 1 })
        foreach (int sy in new[] { -1, 1 })
        foreach (int sz in new[] { -1, 1 })
        {
            if ((sides & (sx < 0 ? Side.Left : Side.Right)) == 0 || (sides & (sy < 0 ? Side.Bottom : Side.Top)) == 0 || (sides & (sz < 0 ? Side.Back : Side.Front)) == 0) continue;
            Vector3 X = At(sx * h.X, sy * (h.Y - bevel), sz * (h.Z - bevel)), Y = At(sx * (h.X - bevel), sy * h.Y, sz * (h.Z - bevel)), Z = At(sx * (h.X - bevel), sy * (h.Y - bevel), sz * h.Z);
            Three(new(X, ax * sx, default), new(Y, ay * sy, default), new(Z, az * sz, default), ax * sx + ay * sy + az * sz);
        }
    }

    public void Three(Corner a, Corner b, Corner c, Vector3 @out)
    {
        Trace(); if (Vector3.Dot(Vector3.Cross(b.P - a.P, c.P - a.P), @out) < 0f) (b, c) = (c, b);
        var middle = (a.P + b.P + c.P) / 3f;
        var tangent = Tangent(a.P, b.P, c.P, a.Uv, b.Uv, c.Uv, Vector3.Normalize(@out));
        int first = Put(a, tangent, middle);
        Put(b, tangent, middle);
        Put(c, tangent, middle);
        Mark(3);
        Triangle(first, first + 1, first + 2);
    }

    /// <summary>A straight bar from one point to another, w wide and h high.</summary>
    public void Beam(Vector3 from, Vector3 to, float w, float h, float bevel = 0f, bool ends = true)
    {
        var (along, side, up) = Axes(to - from);
        Oriented((from + to) / 2f, side, up, along, new Vector3(w / 2f, h / 2f, (to - from).Length() / 2f), bevel, ends ? Side.All : Side.All & ~(Side.Back | Side.Front));
    }

    public static (Vector3 along, Vector3 side, Vector3 up) Axes(Vector3 direction)
    {
        var along = Vector3.Normalize(direction);
        var help = MathF.Abs(along.Y) > 0.99f ? Vector3.UnitZ : Vector3.UnitY;
        var side = Vector3.Normalize(Vector3.Cross(help, along));
        return (along, side, Vector3.Cross(along, side));
    }

    /// <summary>A flat outline (around the edge, in side/up coordinates) pulled out from one point to another: rolled steel, mouldings.</summary>
    public void Extrude(Vector3 from, Vector3 to, Vector3 side, Vector3 up, Vector2[] outline, bool closed = true)
    {
        float area = 0f;
        for (int i = 0; i < outline.Length; i++) { var p = outline[i]; var q = outline[(i + 1) % outline.Length]; area += p.X * q.Y - q.X * p.Y; }
        float tile = 1f / Tile[Mat], length = (to - from).Length(), around = 0f;
        for (int i = 0; i < outline.Length; i++)
        {
            if (!closed && i == outline.Length - 1) break;
            var p = outline[i]; var q = outline[(i + 1) % outline.Length];
            var edge = q - p;
            var n2 = Vector2.Normalize(new Vector2(edge.Y, -edge.X)) * (area >= 0f ? 1f : -1f);
            var n = side * n2.X + up * n2.Y;
            Vector3 a = from + side * p.X + up * p.Y, b = from + side * q.X + up * q.Y, c = to + side * q.X + up * q.Y, d = to + side * p.X + up * p.Y;
            float v0 = around * tile, v1 = (around + edge.Length()) * tile;
            around += edge.Length();
            Quad(new(a, n, new(0f, v0)), new(b, n, new(0f, v1)), new(c, n, new(length * tile, v1)), new(d, n, new(length * tile, v0)), n);
        }
    }

    /// <summary>A round bar or pipe along a path. Closed: back to where it began. size: how thick it is at each point of the path.</summary>
    public void Tube(IReadOnlyList<Vector3> path, float radius, int sides = 8, bool closed = false, bool caps = false, Func<int, float> size = null)
    {
        int count = path.Count, rings = closed ? count + 1 : count;
        var corners = new Corner[rings, sides + 1];
        float tile = 1f / Tile[Mat], gone = 0f;
        Vector3 up = default, was = default;
        for (int i = 0; i < rings; i++)
        {
            var here = path[i % count];
            Vector3 comes = closed || i > 0 ? Vector3.Normalize(here - path[(i - 1 + count) % count]) : default, goes = closed || i < count - 1 ? Vector3.Normalize(path[(i + 1) % count] - here) : comes;
            if (comes == default) comes = goes;
            var along = comes + goes; along = along.LengthSquared() < 1e-6f ? goes : Vector3.Normalize(along);
            // The way up is turned with the path, never just flattened: at a corner it can point along it
            if (i == 0) up = Axes(along).up;
            else { var axis = Vector3.Cross(was, along); float sin = axis.Length(), cos = Vector3.Dot(was, along); if (sin > 1e-6f) { axis /= sin; up = up * cos + Vector3.Cross(axis, up) * sin + axis * (Vector3.Dot(axis, up) * (1f - cos)); } up = Vector3.Normalize(up - along * Vector3.Dot(up, along)); }
            was = along;
            var side = Vector3.Normalize(Vector3.Cross(up, along));
            // Cut slantwise at a corner it is wider towards the inside and the outside
            var bend = goes - comes; bend -= along * Vector3.Dot(bend, along); float wider = 0f; if (bend.LengthSquared() > 1e-8f) { bend = Vector3.Normalize(bend); wider = 1f / MathF.Max(0.45f, Vector3.Dot(along, goes)) - 1f; }
            if (i > 0) gone += (here - path[(i - 1) % count]).Length();
            for (int k = 0; k <= sides; k++)
            {
                float a = MathF.Tau * k / sides;
                var n = side * MathF.Cos(a) + up * MathF.Sin(a);
                corners[i, k] = new Corner(here + (n + bend * (Vector3.Dot(n, bend) * wider)) * (size == null ? radius : radius * size(i)), n, new Vector2(gone * tile, k / (float)sides * MathF.Tau * radius * tile));
            }
        }
        for (int i = 0; i + 1 < rings; i++)
        for (int k = 0; k < sides; k++)
            Quad(corners[i, k], corners[i, k + 1], corners[i + 1, k + 1], corners[i + 1, k], corners[i, k].N + corners[i, k + 1].N);
        if (!caps || closed) return;
        foreach (int end in new[] { 0, rings - 1 })
        {
            var n = Vector3.Normalize(end == 0 ? path[0] - path[1] : path[^1] - path[^2]);
            Corner Face(int k) { float a = MathF.Tau * k / sides, r = (size == null ? radius : radius * size(end)) * tile; return corners[end, k] with { N = n, Uv = new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r) }; }
            for (int k = 1; k + 1 < sides; k++) Three(Face(0), Face(k), Face(k + 1), n);
        }
    }

    public void Rod(Vector3 from, Vector3 to, float radius, int sides = 8, bool caps = false) => Tube([from, to], radius, sides, false, caps);

    /// <summary>An outline (distance from the axis, height) turned around an axis. Smooth, unless a step of it is marked sharp by being given twice. even: long steps count for more, so that they look straight.</summary>
    public void Lathe(Vector3 foot, Vector3 axis, Vector2[] profile, int sides = 16, bool even = false)
    {
        var (along, side, up) = Axes(axis);
        float tile = 1f / Tile[Mat];
        var normals = new Vector2[profile.Length];
        for (int i = 0; i < profile.Length; i++)
        {
            Vector2 before = i > 0 ? profile[i] - profile[i - 1] : default, after = i + 1 < profile.Length ? profile[i + 1] - profile[i] : default;
            Vector2 Out(Vector2 e) => e.LengthSquared() < 1e-12f ? default : even ? new Vector2(e.Y, -e.X) : Vector2.Normalize(new Vector2(e.Y, -e.X));
            var sum = Out(before) + Out(after);
            normals[i] = sum.LengthSquared() < 1e-14f ? new Vector2(1f, 0f) : Vector2.Normalize(sum);
        }
        // Wood that is turned has its grain along the axis
        bool grain = Mat == Mat.Wood && profile[^1].Y - profile[0].Y > 0.05f;
        // Its picture: laid flat on what faces along the axis, rolled off everything else. All of a stretch is rolled off by the same radius, or
        // the picture would be sheared, and from the far side on it goes back again: that way there is no seam
        int steps = profile.Length - 1; var level = new bool[steps]; var way = new float[steps + 1]; var wide = new float[steps];
        for (int i = 0; i < steps; i++) { var d = profile[i + 1] - profile[i]; level[i] = MathF.Abs(d.X) > MathF.Abs(d.Y); way[i + 1] = way[i] + d.Length(); }
        for (int i = 0, j; i < steps; i = j)
        {
            float sum = 0f, length = 0f; for (j = i; j < steps && (grain || !level[j] || way[j + 1] - way[j] < 1e-6f); j++) { float l = way[j + 1] - way[j]; sum += (profile[j].X + profile[j + 1].X) / 2f * l; length += l; }
            for (int k = i; k < j; k++) wide[k] = MathF.Max(0.004f, length > 0f ? sum / length : profile[k].X); if (j == i) j++;
        }
        Corner At(int i, int k, int step)
        {
            float a = MathF.Tau * k / sides, r = profile[i].X, back = sides % 2 == 0 && k * 2 > sides ? MathF.Tau - a : a;
            var outwards = side * MathF.Cos(a) + up * MathF.Sin(a); float u = back * wide[step] * tile, v = way[i] * tile;
            return new Corner(foot + along * profile[i].Y + outwards * r, Vector3.Normalize(outwards * normals[i].X + along * normals[i].Y),
                level[step] ? new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r) * tile : grain ? new Vector2(v, u) : new Vector2(u, v));
        }
        for (int i = 0; i + 1 < profile.Length; i++)
        {
            if ((profile[i + 1] - profile[i]).LengthSquared() < 1e-12f) continue;
            for (int k = 0; k < sides; k++)
            {
                Corner a = At(i, k, i), b = At(i, k + 1, i), c = At(i + 1, k + 1, i), d = At(i + 1, k, i);
                Quad(a, b, c, d, a.N + b.N + c.N + d.N);
            }
        }
    }

    public void Ball(Vector3 centre, float radius, int sides = 16, int rings = 10)
    {
        var profile = new Vector2[rings + 1];
        for (int i = 0; i <= rings; i++) { float a = MathF.PI * i / rings; profile[i] = new Vector2(MathF.Sin(a) * radius, -MathF.Cos(a) * radius); }
        Lathe(centre, Vector3.UnitY, profile, sides);
    }

    // ---- colour ----

    /// <summary>A colour as you would pick it on screen. gloss scales the material's own.</summary>
    public static Vector4 Rgb(int r, int g, int b, float gloss = 1f) => new(Img.FromSrgb[r], Img.FromSrgb[g], Img.FromSrgb[b], gloss);
    public static Vector4 Dim(Vector4 c, float k) => new(c.X * k, c.Y * k, c.Z * k, c.W);

    public static float Random(int x, int y)
    {
        unchecked
        {
            uint h = (uint)x * 374761393u + (uint)y * 668265263u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
        }
    }
}
