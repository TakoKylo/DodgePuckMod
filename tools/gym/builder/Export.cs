using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

/// <summary>What shiny things mirror: seen from where, in a box of what size.</summary>
readonly record struct Room(Vector3 From, Vector3 Min, Vector3 Max, int Pixels);

/// <summary>Packs the light maps and writes everything for Unity to pick up (unity\Assets\Editor\Gym.cs).</summary>
static class Export
{
    const int Border = 2;

    sealed class Map { public int Width, Height; }

    /// <summary>
    /// What small things are made of. For the game that is one material, "Things", so that it draws each thing in one go:
    /// every corner says which of these it is. In the order of the list in Surface.hlsl; the first six are the slices of
    /// stuff.png and stuff_n.png too (Textures.Stack), and all that there is of this outside.
    /// </summary>
    static readonly Mat[] Stuffs = [Mat.Paint, Mat.Steel, Mat.Rubber, Mat.Cloth, Mat.Wood, Mat.Vinyl, Mat.Small, Mat.Print, Mat.Felt, Mat.Balls, Mat.Glow];
    static int Stuff(Part part) { int k = Array.IndexOf(Stuffs, part.Mat); return part.Zone == Zone.Hall || k < 6 ? k : -1; }

    public static void Write(Model model, Baker baker, string to, Room room, int size)
    {
        if (Directory.Exists(to)) foreach (var old in Directory.EnumerateFiles(to)) File.Delete(old);
        Directory.CreateDirectory(to);
        var maps = new Dictionary<Zone, Map>(); var zones = new List<object>();
        foreach (var zone in model.Parts.Keys.Select(k => k.Item1).Distinct().OrderBy(z => z))
        {
            var charts = model.Charts.Where(c => c.Zone == zone).ToList();
            var map = new Map { Width = size }; map.Height = Pack(charts, size);
            maps[zone] = map;
            Light(charts, to, zone, map);
            zones.Add(new { name = zone.ToString(), width = map.Width, height = map.Height });
        }
        Cube(baker, to, room);
        var parts = new List<object>(); long bytes = 0;
        foreach (var same in model.Parts.Values.Where(p => p.Indices.Count > 0 && p.Mat != Mat.Proxy).GroupBy(p => (zone: p.Zone, own: p.Own, mat: Stuff(p) < 0 ? p.Mat.ToString() : "Things")))
        {
            var (zone, own, mat) = same.Key; var map = maps[zone]; var pivot = own != null && model.Pivots.TryGetValue(own, out var at) ? at : Vector3.Zero;
            var pieces = same.Select(p => { var (vertices, indices) = Weld(model, p, map.Width, map.Height); if (Repeats(p.Mat)) Closer(vertices, indices); return new Piece(vertices, indices, Math.Max(0, Stuff(p)) / 127f, Fine(p.Mat)); }).ToArray();
            // What lies all around the hall by sides, and by what can be seen of it from inside, so that the game can leave out what nobody sees
            if (zone == Zone.Outside && own == null && mat != nameof(Mat.Sky))
            {
                bool moves = mat is nameof(Mat.Flake) or nameof(Mat.Halo);       // in its shader: where it is here says little
                foreach (string side in Sides) foreach (string seen in new[] { "Outside", "Low", "Shell" }) Save($"{seen} {side}", pieces.Select(p => p.Of((a, b, c) => Side((a + b + c) / 3f) == side && (moves ? "Outside" : Seen(a, b, c)) == seen)).ToArray());
            }
            else if (own == "Shell") foreach (string seen in new[] { "Outside", "Low", "Shell" }) Save(seen == own ? own : seen + " walls", pieces.Select(p => p.Of((a, b, c) => SeenOfWalls(a, b, c) == seen)).ToArray());
            // The two heavy ones that reach through the whole hall, in quarters
            else if (zone == Zone.Hall && own == null && mat is "Things" or nameof(Mat.Tiles)) for (int k = 0; k < 4; k++) Save(null, pieces.Select(p => p.Of((a, b, c) => ((a + b + c).X > 0f ? 1 : 0) + ((a + b + c).Z > 0f ? 2 : 0) == k)).ToArray(), $"{zone} {k + 1}");
            else Save(own, pieces);

            void Save(string own, Piece[] pieces, string called = null)
            {
                int corners = pieces.Sum(p => p.Vertices.Count), count = pieces.Sum(p => p.Indices.Count); if (count == 0) return;
                string name = (called ?? own ?? zone.ToString()) + "-" + mat; var made = Mesh(pieces, pivot); File.WriteAllBytes(Path.Combine(to, name + ".mesh"), made); bytes += made.Length;
                parts.Add(new { name, zone = zone.ToString(), mat, own = own ?? "", corners, triangles = count / 3, pivot = V(pivot) });
            }
        }
        var places = model.Places.Select(p => new { p.name, at = V(p.at), towards = V(p.towards), size = new { x = p.size.X, y = p.size.Y, z = p.size.Z, w = p.size.W } }).ToArray();
        File.WriteAllText(Path.Combine(to, "gym.json"), JsonSerializer.Serialize(new { mirror = new { pixels = room.Pixels, from = V(room.From), min = V(room.Min), max = V(room.Max) }, zones, parts, places }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"{parts.Count} meshes, {model.Parts.Values.Sum(p => p.Indices.Count / 3)} triangles, {bytes / 1e6:0.0} MB");
        foreach (var (zone, map) in maps) Console.WriteLine($"  {zone}: light {map.Width} x {map.Height}, {model.Parts.Values.Where(p => p.Zone == zone).Sum(p => p.Indices.Count / 3)} triangles");
    }

    /// <summary>Only some things, to be put into a hall that is there already: with its materials, and in its light map they only use the white spot.</summary>
    public static void Set(Model model, string to, int width, int height, Func<string, bool> which)
    {
        if (Directory.Exists(to)) foreach (var old in Directory.EnumerateFiles(to, "*.mesh")) File.Delete(old);
        Directory.CreateDirectory(to); var parts = new List<object>(); long bytes = 0;
        foreach (var same in model.Parts.Values.Where(p => p.Indices.Count > 0 && p.Own != null && which(p.Own)).GroupBy(p => (own: p.Own, mat: Stuff(p) < 0 ? p.Mat.ToString() : "Things")))
        {
            var (own, mat) = same.Key; var pivot = model.Pivots.TryGetValue(own, out var at) ? at : Vector3.Zero; if (same.Any(p => p.ChartOf.Any(c => c >= 0))) throw new InvalidOperationException($"{own}-{mat} lies in the light map");
            var pieces = same.Select(p => { var (vertices, indices) = Weld(model, p, width, height); if (Repeats(p.Mat)) Closer(vertices, indices); return new Piece(vertices, indices, Math.Max(0, Stuff(p)) / 127f, Fine(p.Mat)); }).ToArray();
            string name = own + "-" + mat; var made = Mesh(pieces, pivot); File.WriteAllBytes(Path.Combine(to, name + ".mesh"), made); bytes += made.Length; int triangles = pieces.Sum(p => p.Indices.Count) / 3;
            parts.Add(new { name, zone = nameof(Zone.Hall), mat, own, corners = pieces.Sum(p => p.Vertices.Count), triangles, pivot = V(pivot) }); Console.WriteLine($"  {name}: {triangles} triangles");
        }
        File.WriteAllText(Path.Combine(to, "set.json"), JsonSerializer.Serialize(new { parts }, new JsonSerializerOptions { WriteIndented = true })); Console.WriteLine($"{parts.Count} meshes, {bytes / 1e6:0.0} MB");
    }

    static readonly string[] Sides = ["east", "west", "north", "south"];
    static string Side(Vector3 at) => MathF.Abs(at.X) / Hall.HX > MathF.Abs(at.Z) / Hall.HZ ? at.X > 0f ? "east" : "west" : at.Z > 0f ? "north" : "south";

    /// <summary>
    /// What somebody in the hall can see of a triangle outside. The only windows are high up in the long walls: what is straight behind
    /// the end walls can never be seen through them ("Shell", like the hall's own outer walls), what is lower than their sills only from
    /// higher than those ("Low"). The mod leaves the others out (Gym.cs, OnDrawing), "check windows" tries it.
    /// </summary>
    public static string Seen(Vector3 a, Vector3 b, Vector3 c) => MathF.Max(MathF.Abs(a.X), MathF.Max(MathF.Abs(b.X), MathF.Abs(c.X))) <= Hall.HX ? "Shell" : MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) <= Hall.Sill ? "Low" : "Outside";

    /// <summary>The same for the hall's own outer walls: one sees what stands out next to the windows, and from high up the equipment room's roof.</summary>
    public static string SeenOfWalls(Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 low = Vector3.Min(a, Vector3.Min(b, c)), high = Vector3.Max(a, Vector3.Max(b, c)); float beyond = MathF.Max(-low.X, high.X) - Hall.HX;
        return beyond > 0.6f || beyond > 0f && high.Y > Hall.Sill - 0.05f && low.Y < Hall.Head + 1.2f && Hall.Panes.Any(p => high.Z > p.from - 1.3f && low.Z < p.to + 1.3f) ? Seen(a, b, c) : "Shell";
    }

    /// <summary>Something of one kind. Fine: how finely its places on the texture are kept.</summary>
    readonly record struct Piece(List<Vertex> Vertices, List<int> Indices, float Stuff, float Fine)
    {
        /// <summary>Only some of the triangles.</summary>
        public Piece Of(Func<Vector3, Vector3, Vector3, bool> which)
        {
            var number = new Dictionary<int, int>(); var kept = new List<Vertex>(); var made = new List<int>();
            for (int i = 0; i < Indices.Count; i += 3)
            {
                if (!which(Vertices[Indices[i]].P, Vertices[Indices[i + 1]].P, Vertices[Indices[i + 2]].P)) continue;
                for (int k = 0; k < 3; k++) { int from = Indices[i + k]; if (!number.TryGetValue(from, out int to)) { number[from] = to = kept.Count; kept.Add(Vertices[from]); } made.Add(to); }
            }
            return this with { Vertices = kept, Indices = made };
        }
    }

    /// <summary>If its picture goes on and on. (The others' places are those on a sheet of many pictures, or in metres, or say something else altogether.)</summary>
    static bool Repeats(Mat mat) => mat is Mat.Block or Mat.Vinyl or Mat.Deck or Mat.Tiles or Mat.Timber or Mat.Concrete or Mat.Corrugated or Mat.Paint or Mat.Steel or Mat.Cloth or Mat.Rubber or Mat.Wood or Mat.Snow;

    /// <summary>
    /// Where a picture repeats, places on it are metres from the middle of the hall: far out, a number of sixteen bits keeps no more
    /// than centimetres of them. So whatever hangs together moves as near to nought as whole repeats bring it. By twos: the shaders
    /// take some pictures at half the size.
    /// </summary>
    static void Closer(List<Vertex> vertices, List<int> indices)
    {
        var root = new int[vertices.Count]; for (int i = 0; i < root.Length; i++) root[i] = i;
        int Root(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
        for (int i = 0; i < indices.Count; i += 3) { int a = Root(indices[i]); root[Root(indices[i + 1])] = a; root[Root(indices[i + 2])] = a; }
        var low = new Vector2[root.Length]; var high = new Vector2[root.Length]; Array.Fill(low, new Vector2(1e9f)); Array.Fill(high, new Vector2(-1e9f));
        for (int i = 0; i < root.Length; i++) { int r = Root(i); low[r] = Vector2.Min(low[r], vertices[i].Uv); high[r] = Vector2.Max(high[r], vertices[i].Uv); }
        for (int i = 0; i < root.Length; i++) { int r = Root(i); var middle = (low[r] + high[r]) / 4f; var v = vertices[i]; v.Uv -= new Vector2(MathF.Round(middle.X), MathF.Round(middle.Y)) * 2f; vertices[i] = v; }
    }

    /// <summary>How much of it (square metres) would show its picture noticeably out of shape if the places on it were kept in sixteen bits.</summary>
    static double Bent(Piece[] pieces, double much = 0.06)
    {
        double bent = 0.0;
        foreach (var p in pieces) for (int i = 0; i < p.Indices.Count; i += 3)
        {
            Vertex a = p.Vertices[p.Indices[i]], b = p.Vertices[p.Indices[i + 1]], c = p.Vertices[p.Indices[i + 2]]; Vector2 S(Vector2 v) => new((float)(Half)v.X, (float)(Half)v.Y);
            Vector2 u = b.Uv - a.Uv, v = c.Uv - a.Uv, w = c.Uv - b.Uv, sa = S(a.Uv), sb = S(b.Uv), sc = S(c.Uv);
            float size = MathF.Max(u.Length(), MathF.Max(v.Length(), w.Length())), off = MathF.Max((sb - sa - u).Length(), MathF.Max((sc - sa - v).Length(), (sc - sb - w).Length()));
            if (size > 1e-6f && off > size * much) bent += Vector3.Cross(b.P - a.P, c.P - a.P).Length() / 2f;
        }
        return bent;
    }

    /// <summary>For trying out: what keeping places on textures in 16 or in 32 bits would mean, by how much bent is too much.</summary>
    public static void Formats(Model model)
    {
        var all = model.Parts.Values.Where(p => p.Indices.Count > 0 && p.Mat != Mat.Proxy).GroupBy(p => (zone: p.Zone, own: p.Own, mat: Stuff(p) < 0 ? p.Mat.ToString() : "Things")).AsParallel().Select(same =>
        {
            Piece[] Of(bool closer) => same.Select(p => { var (vertices, indices) = Weld(model, p, 1, 1); if (closer && Repeats(p.Mat)) Closer(vertices, indices); return new Piece(vertices, indices, 0f, Fine(p.Mat)); }).ToArray();
            var before = Of(false); var now = Of(true);
            return (same.Key, corners: now.Sum(p => p.Vertices.Count), before: Bent(before), now: Bent(now), most: now.Max(p => p.Vertices.Max(v => MathF.Max(MathF.Abs(v.Uv.X), MathF.Abs(v.Uv.Y)))), prints: same.Zip(now).Where(x => !Repeats(x.First.Mat)).Sum(x => Bent([x.Second])));
        }).OrderByDescending(x => x.now).ToArray();
        long corners = all.Sum(x => (long)x.corners); Console.WriteLine($"{corners / 1e6:0.00}M corners in {all.Length} pieces. Out of shape in 16 bits: {all.Sum(x => x.before):0.0} m2 before, {all.Sum(x => x.now):0.00} m2 now ({all.Sum(x => x.prints):0.00} of it prints and the like)");
        foreach (float least in new[] { 0f, 0.0001f, 0.0003f, 0.001f, 0.003f, 0.01f, 0.1f }) { var wide = all.Where(x => x.now > least).ToArray(); Console.WriteLine($"  more than {least * 1e4f,6:0} cm2: {wide.Length} pieces, {100.0 * wide.Sum(x => (long)x.corners) / corners:0.0} % of the corners; the others leave {all.Where(x => x.now <= least).Sum(x => x.now) * 1e4:0} cm2 out of shape"); }
        foreach (var x in all.Take(70)) Console.WriteLine($"{x.now * 1e4,9:0} cm2 (before {x.before * 1e4,9:0}, prints {x.prints * 1e4,7:0})  up to {x.most,6:0.0}  {x.corners,8}  {x.Key.own ?? x.Key.zone.ToString()}-{x.Key.mat}");
    }

    static float Fine(Mat mat) => mat is Mat.Balls or Mat.Print or Mat.Felt or Mat.Small or Mat.Letters or Mat.Lettering or Mat.Stencil or Mat.Leaf ? 65536f : 8192f;

    /// <summary>
    /// Rounded to what still matters, and one kind of number after the other: that way a bundle packs them far better.
    /// Places to a sixteenth of a millimetre, textures finer where they are pictures, light to seven bits.
    /// Places on textures in sixteen bits wherever that does (the third number in the file: 1 if they are in 32).
    /// </summary>
    static byte[] Mesh(Piece[] pieces, Vector3 pivot)
    {
        using var stream = new MemoryStream(); using var file = new BinaryWriter(stream); bool wide = Bent(pieces) > 0.001; file.Write(pieces.Sum(p => p.Vertices.Count)); file.Write(pieces.Sum(p => p.Indices.Count)); file.Write(wide ? 1 : 0);
        void All(Action<Vertex, Piece> write) { foreach (var p in pieces) foreach (var v in p.Vertices) write(v, p); }
        float To(float v, float k) => MathF.Round(v * k) / k; Half Dim(float v) => BitConverter.UInt16BitsToHalf((ushort)((BitConverter.HalfToUInt16Bits((Half)MathF.Max(0f, v)) + 4) & ~7)); ushort Sixteen(float v) => (ushort)Math.Clamp(v * 65535f + 0.5f, 0f, 65535f);
        All((v, _) => { file.Write(To(v.P.X - pivot.X, 16384f)); file.Write(To(v.P.Y - pivot.Y, 16384f)); file.Write(To(v.P.Z - pivot.Z, 16384f)); });
        // Tints as square roots: eight bits go further that way in the dark
        All((v, p) => { Signed(file, new Vector4(v.N, p.Stuff)); Signed(file, v.T); file.Write(Byte(MathF.Sqrt(v.Tint.X))); file.Write(Byte(MathF.Sqrt(v.Tint.Y))); file.Write(Byte(MathF.Sqrt(v.Tint.Z))); file.Write(Byte(v.Tint.W / 2f)); });
        All((v, p) => { float x = To(v.Uv.X, p.Fine), y = To(v.Uv.Y, p.Fine); if (wide) { file.Write(x); file.Write(y); } else { file.Write((Half)x); file.Write((Half)y); } file.Write(Sixteen(v.Uv1.X)); file.Write(Sixteen(v.Uv1.Y)); });
        All((v, _) => { file.Write(Dim(v.Light.X)); file.Write(Dim(v.Light.Y)); file.Write(Dim(v.Light.Z)); file.Write((Half)1f); });
        int first = 0; foreach (var p in pieces) { foreach (int i in p.Indices) file.Write(first + i); first += p.Vertices.Count; }
        file.Flush(); return stream.ToArray();
    }

    static object V(Vector3 v) => new { x = v.X, y = v.Y, z = v.Z };
    static byte Byte(float v) => (byte)Math.Clamp(v * 255f + 0.5f, 0f, 255f);
    static void Signed(BinaryWriter file, Vector4 v) { for (int i = 0; i < 4; i++) file.Write((sbyte)Math.Clamp(MathF.Round(v[i] * 127f), -127f, 127f)); }

    /// <summary>Corners that are the same become one, with the average of their light.</summary>
    static (List<Vertex>, List<int>) Weld(Model model, Part part, int width, int height)
    {
        var charts = part.ChartOf;
        var seen = new Dictionary<(int, int, int, int, int, int, int, int, int, int), int>();
        var made = new List<Vertex>(); var count = new List<int>(); var where = new int[part.Vertices.Count];
        for (int i = 0; i < part.Vertices.Count; i++)
        {
            var v = part.Vertices[i]; int at = -1; if (part.Mat == Mat.Timber) v.Uv.Y *= 4f;     // its picture is a quarter as high as it is long
            int R(float f, float k) => (int)MathF.Round(f * k);
            // Around something round the texture's direction turns with it: those that go nearly the same way become one, with their mean
            for (int turn = 0; turn < 8; turn++)
            {
                var key = (R(v.P.X, 4000f), R(v.P.Y, 4000f), R(v.P.Z, 4000f), R(v.N.X, 60f) * 1000 + R(v.N.Y, 60f), R(v.N.Z, 60f), R(v.Uv.X, 2000f), R(v.Uv.Y, 2000f), turn * 2 + (v.T.W > 0f ? 1 : 0), HashCode.Combine(v.Tint), charts[i]);
                if (seen.TryGetValue(key, out at))
                {
                    var old = made[at]; Vector3 one = new(old.T.X, old.T.Y, old.T.Z), two = new(v.T.X, v.T.Y, v.T.Z); if (Vector3.Dot(Vector3.Normalize(one), two) < 0.5f) continue;
                    old.Light += v.Light; old.T = new Vector4(one + two, old.T.W); made[at] = old; count[at]++; break;
                }
                at = made.Count; seen[key] = at;
                if (charts[i] < 0) v.Uv1 = new Vector2(2f / width, 2f / height);     // the white spot
                else
                {
                    var chart = model.Charts[charts[i]];
                    float x = v.Uv1.X * chart.W, y = v.Uv1.Y * chart.H;
                    x = Math.Clamp(x, -1f, chart.W + 1f); y = Math.Clamp(y, -1f, chart.H + 1f);
                    v.Uv1 = chart.Turned ? new Vector2((chart.X + y) / width, (chart.Y + x) / height) : new Vector2((chart.X + x) / width, (chart.Y + y) / height);
                    v.Light = Vector3.One;
                }
                made.Add(v); count.Add(1); break;
            }
            where[i] = at;
        }
        for (int i = 0; i < made.Count; i++) { var v = made[i]; v.Light /= count[i]; if (count[i] > 1) { var along = new Vector3(v.T.X, v.T.Y, v.T.Z); along -= v.N * Vector3.Dot(v.N, along); v.T = new Vector4(along.LengthSquared() > 1e-10f ? Vector3.Normalize(along) : Vector3.Normalize(new Vector3(v.T.X, v.T.Y, v.T.Z)), v.T.W); } made[i] = v; }
        var kept = new List<int>(part.Indices.Count);
        for (int i = 0; i < part.Indices.Count; i += 3)
        {
            int a = where[part.Indices[i]], b = where[part.Indices[i + 1]], c = where[part.Indices[i + 2]];
            if (a != b && a != c && b != c || part.Mat == Mat.Halo) { kept.Add(a); kept.Add(b); kept.Add(c); }
        }
        return (made, kept);
    }

    /// <summary>Longest first, each into the lowest gap along a skyline. Returns the height used.</summary>
    static int Pack(List<Chart> charts, int size)
    {
        var line = new int[size]; for (int i = 0; i < 6; i++) line[i] = 6;     // the white spot, in the corner
        foreach (var chart in charts.OrderByDescending(c => Math.Max(c.W, c.H)))
        {
            int Try(int w, int h, out int bx)
            {
                w += 2 * Border; int best = int.MaxValue; bx = -1;
                if (w > size) return best;
                for (int x = 0; x + w <= size; x += 2) { int top = 0; for (int k = x; k < x + w; k++) if (line[k] > top) { top = line[k]; if (top >= best) break; } if (top < best) { best = top; bx = x; } }
                return best;
            }
            int a = Try(chart.W, chart.H, out int ax), b = Try(chart.H, chart.W, out int bx2);
            long costA = a == int.MaxValue ? long.MaxValue : a + chart.H, costB = b == int.MaxValue ? long.MaxValue : b + chart.W;
            chart.Turned = costB < costA;
            int x0 = chart.Turned ? bx2 : ax, y0 = chart.Turned ? b : a, w2 = chart.Turned ? chart.H : chart.W, h2 = chart.Turned ? chart.W : chart.H;
            if (x0 < 0) throw new InvalidOperationException($"{chart.Name} ({chart.W} x {chart.H}) does not fit the light map");
            chart.X = x0 + Border; chart.Y = y0 + Border;
            for (int k = x0; k < x0 + w2 + 2 * Border; k++) line[k] = y0 + h2 + 2 * Border;
        }
        return Math.Max(16, (line.Max() + 3) / 4 * 4);
    }

    static void Light(List<Chart> charts, string to, Zone zone, Map map)
    {
        int width = map.Width, height = map.Height;
        var light = new Half[width * height * 4]; var toward = new byte[width * height * 4];
        for (int i = 0; i < width * height; i++) { light[i * 4 + 3] = (Half)1f; toward[i * 4] = toward[i * 4 + 1] = toward[i * 4 + 2] = 128; toward[i * 4 + 3] = 255; }
        for (int y = 0; y < 6; y++) for (int x = 0; x < 6; x++) for (int k = 0; k < 4; k++) light[(y * width + x) * 4 + k] = (Half)1f;
        Parallel.ForEach(charts, chart =>
        {
            int w = chart.Turned ? chart.H : chart.W, h = chart.Turned ? chart.W : chart.H;
            for (int y = -Border; y < h + Border; y++)
            for (int x = -Border; x < w + Border; x++)
            {
                int cx = Math.Clamp(chart.Turned ? y : x, 0, chart.W - 1), cy = Math.Clamp(chart.Turned ? x : y, 0, chart.H - 1), from = cy * chart.W + cx;
                int px = chart.X + x, py = chart.Y + y;
                if (px < 0 || py < 0 || px >= width || py >= height) continue;
                int i = (py * width + px) * 4;
                var l = chart.Light[from]; var d = chart.Toward[from] / MathF.Max(1e-5f, Baker.Luma(l));
                if (d.Length() > 1f) d = Vector3.Normalize(d);
                light[i] = (Half)l.X; light[i + 1] = (Half)l.Y; light[i + 2] = (Half)l.Z;
                toward[i] = Byte(d.X * 0.5f + 0.5f); toward[i + 1] = Byte(d.Y * 0.5f + 0.5f); toward[i + 2] = Byte(d.Z * 0.5f + 0.5f);
            }
        });
        File.WriteAllBytes(Path.Combine(to, $"light-{zone}.bin"), MemoryMarshal.AsBytes(light.AsSpan()).ToArray());
        File.WriteAllBytes(Path.Combine(to, $"toward-{zone}.bin"), toward);
        var img = new Img(width, height); for (int i = 0; i < width * height; i++) img.P[(height - 1 - i / width) * width + i % width] = new Vector4((float)light[i * 4], (float)light[i * 4 + 1], (float)light[i * 4 + 2], 1f);
        img.Save(Path.Combine(to, $"light-{zone}.png"));
    }

    /// <summary>Without the big lamps: the shaders work out where those are mirrored.</summary>
    static void Cube(Baker baker, string to, Room room)
    {
        int n = room.Pixels;
        var data = new Half[6 * n * n * 4];
        Parallel.For(0, 6 * n, line =>
        {
            int face = line / n, y = line % n;
            for (int x = 0; x < n; x++)
            {
                var sum = Vector3.Zero;
                for (int s = 0; s < 4; s++)
                {
                    float u = (x + 0.25f + 0.5f * (s & 1)) / n * 2f - 1f, v = (y + 0.25f + 0.5f * (s >> 1)) / n * 2f - 1f;
                    var d = face switch { 0 => new Vector3(1f, -v, -u), 1 => new Vector3(-1f, -v, u), 2 => new Vector3(u, 1f, v), 3 => new Vector3(u, -1f, -v), 4 => new Vector3(u, -v, 1f), _ => new Vector3(-u, -v, -1f) };
                    sum += Vector3.Min(baker.Look(room.From, Vector3.Normalize(d), false), new Vector3(12f));
                }
                int i = (line * n + x) * 4; sum /= 4f;
                data[i] = (Half)sum.X; data[i + 1] = (Half)sum.Y; data[i + 2] = (Half)sum.Z; data[i + 3] = (Half)1f;
            }
        });
        File.WriteAllBytes(Path.Combine(to, "mirror.bin"), MemoryMarshal.AsBytes(data.AsSpan()).ToArray());
    }
}
