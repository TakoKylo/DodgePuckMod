using System.Numerics;
using System.Text.Json;

/// <summary>Packs the light map and writes everything for Unity to pick up (unity\Assets\Editor\Gym.cs).</summary>
static class Export
{
    const int Border = 2;

    public static void Write(Model model, Baker baker, string to, int size)
    {
        Directory.CreateDirectory(to);
        int height = Pack(model.Charts, size);
        Light(model, to, size, height);
        var parts = new List<object>();
        foreach (var (mat, part) in model.Parts)
        {
            if (mat == Mat.Proxy) continue;
            var (vertices, indices) = Weld(model, mat, part, size, height);
            using var file = new BinaryWriter(File.Create(Path.Combine(to, mat + ".mesh")));
            file.Write(vertices.Count); file.Write(indices.Count);
            foreach (var v in vertices)
            {
                file.Write(v.P.X); file.Write(v.P.Y); file.Write(v.P.Z);
                Signed(file, new Vector4(v.N, 0f)); Signed(file, v.T);
                // Tints as square roots: eight bits go further that way in the dark
                file.Write(Byte(MathF.Sqrt(v.Tint.X))); file.Write(Byte(MathF.Sqrt(v.Tint.Y))); file.Write(Byte(MathF.Sqrt(v.Tint.Z))); file.Write(Byte(v.Tint.W / 2f));
                file.Write(v.Uv.X); file.Write(v.Uv.Y);
                file.Write((ushort)Math.Clamp(v.Uv1.X * 65535f + 0.5f, 0f, 65535f)); file.Write((ushort)Math.Clamp(v.Uv1.Y * 65535f + 0.5f, 0f, 65535f));
                file.Write((Half)v.Light.X); file.Write((Half)v.Light.Y); file.Write((Half)v.Light.Z); file.Write((Half)1f);
            }
            foreach (int i in indices) file.Write(i);
            parts.Add(new { name = mat.ToString(), corners = vertices.Count, triangles = indices.Count / 3 });
        }
        Cube(baker, to);
        var clocks = Hall.Clocks.Select(c => new { x = c.at.X, y = c.at.Y, z = c.at.Z, nx = c.outwards.X, ny = c.outwards.Y, nz = c.outwards.Z, radius = c.radius, light = Luma(baker.Lit(c.at + c.outwards * 0.05f, c.outwards)) }).ToArray();
        File.WriteAllText(Path.Combine(to, "gym.json"), JsonSerializer.Serialize(new { lightWidth = size, lightHeight = height, parts, clocks }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"light map {size} x {height}; {parts.Count} meshes: " + string.Join(", ", parts));
    }

    static float Luma(Vector3 c) => 0.2126f * c.X + 0.7152f * c.Y + 0.0722f * c.Z;
    static byte Byte(float v) => (byte)Math.Clamp(v * 255f + 0.5f, 0f, 255f);
    static void Signed(BinaryWriter file, Vector4 v) { for (int i = 0; i < 4; i++) file.Write((sbyte)Math.Clamp(MathF.Round(v[i] * 127f), -127f, 127f)); }

    /// <summary>Corners that are the same become one, with the average of their light.</summary>
    static (List<Vertex>, List<int>) Weld(Model model, Mat mat, Part part, int width, int height)
    {
        var charts = model.ChartOf[mat];
        var seen = new Dictionary<(int, int, int, int, int, int, int, int, int, int), int>();
        var made = new List<Vertex>(); var count = new List<int>(); var where = new int[part.Vertices.Count];
        for (int i = 0; i < part.Vertices.Count; i++)
        {
            var v = part.Vertices[i];
            if (mat == Mat.Timber) v.Uv.Y *= 4f;        // its picture is a quarter as high as it is long
            int R(float f, float k) => (int)MathF.Round(f * k);
            var key = (R(v.P.X, 4000f), R(v.P.Y, 4000f), R(v.P.Z, 4000f), R(v.N.X, 60f) * 1000 + R(v.N.Y, 60f), R(v.N.Z, 60f), R(v.Uv.X, 2000f), R(v.Uv.Y, 2000f),
                HashCode.Combine(R(v.T.X, 20f), R(v.T.Y, 20f), R(v.T.Z, 20f), v.T.W > 0f), HashCode.Combine(v.Tint), charts[i]);
            if (seen.TryGetValue(key, out int at)) { var old = made[at]; old.Light += v.Light; made[at] = old; count[at]++; }
            else
            {
                at = made.Count; seen[key] = at;
                if (charts[i] < 0) v.Uv1 = new Vector2(2f / width, 2f / height);     // the white spot
                else
                {
                    var chart = model.Charts[charts[i]];
                    float x = v.Uv1.X * chart.W, y = v.Uv1.Y * chart.H;
                    // Half a texel in, so that no edge of the chart is mixed with what lies beside it
                    x = Math.Clamp(x, -1f, chart.W + 1f); y = Math.Clamp(y, -1f, chart.H + 1f);
                    v.Uv1 = chart.Turned ? new Vector2((chart.X + y) / width, (chart.Y + x) / height) : new Vector2((chart.X + x) / width, (chart.Y + y) / height);
                    v.Light = Vector3.One;
                }
                made.Add(v); count.Add(1);
            }
            where[i] = at;
        }
        for (int i = 0; i < made.Count; i++) { var v = made[i]; v.Light /= count[i]; made[i] = v; }
        var indices = part.Indices.Select(i => where[i]).ToList();
        var kept = new List<int>();
        for (int i = 0; i < indices.Count; i += 3) if (indices[i] != indices[i + 1] && indices[i] != indices[i + 2] && indices[i + 1] != indices[i + 2]) { kept.Add(indices[i]); kept.Add(indices[i + 1]); kept.Add(indices[i + 2]); }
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
                for (int x = 0; x + w <= size; x += 2) { int top = 0; for (int k = x; k < x + w; k++) if (line[k] > top) top = line[k]; if (top < best) { best = top; bx = x; } }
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
        return (line.Max() + 3) / 4 * 4;
    }

    static void Light(Model model, string to, int width, int height)
    {
        var light = new Half[width * height * 4]; var toward = new byte[width * height * 4];
        for (int i = 0; i < width * height; i++) { light[i * 4 + 3] = (Half)1f; toward[i * 4] = toward[i * 4 + 1] = toward[i * 4 + 2] = 128; toward[i * 4 + 3] = 255; }
        for (int y = 0; y < 6; y++) for (int x = 0; x < 6; x++) for (int k = 0; k < 3; k++) light[(y * width + x) * 4 + k] = (Half)1f;
        foreach (var chart in model.Charts)
        {
            int w = chart.Turned ? chart.H : chart.W, h = chart.Turned ? chart.W : chart.H;
            for (int y = -Border; y < h + Border; y++)
            for (int x = -Border; x < w + Border; x++)
            {
                int cx = Math.Clamp(chart.Turned ? y : x, 0, chart.W - 1), cy = Math.Clamp(chart.Turned ? x : y, 0, chart.H - 1), from = cy * chart.W + cx;
                int px = chart.X + x, py = chart.Y + y;
                if (px < 0 || py < 0 || px >= width || py >= height) continue;
                int i = (py * width + px) * 4;
                var l = chart.Light[from]; var d = chart.Toward[from] / MathF.Max(1e-5f, Luma(l));
                if (d.Length() > 1f) d = Vector3.Normalize(d);
                light[i] = (Half)l.X; light[i + 1] = (Half)l.Y; light[i + 2] = (Half)l.Z;
                toward[i] = Byte(d.X * 0.5f + 0.5f); toward[i + 1] = Byte(d.Y * 0.5f + 0.5f); toward[i + 2] = Byte(d.Z * 0.5f + 0.5f);
            }
        }
        File.WriteAllBytes(Path.Combine(to, "light.bin"), System.Runtime.InteropServices.MemoryMarshal.AsBytes(light.AsSpan()).ToArray());
        File.WriteAllBytes(Path.Combine(to, "toward.bin"), toward);
        // To look at
        var img = new Img(width, height); for (int i = 0; i < width * height; i++) img.P[(height - 1 - i / width) * width + i % width] = new Vector4((float)light[i * 4], (float)light[i * 4 + 1], (float)light[i * 4 + 2], 1f) * new Vector4(0.6f, 0.6f, 0.6f, 1f);
        img.Save(Path.Combine(to, "light.png"));
    }

    public static readonly Vector3 CubeAt = new(0f, 2f, 0f);

    /// <summary>What the floor mirrors: the hall seen from the middle of the court.</summary>
    static void Cube(Baker baker, string to)
    {
        const int n = 256;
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
                    sum += baker.Look(CubeAt, Vector3.Normalize(d));
                }
                int i = (line * n + x) * 4; sum /= 4f;
                data[i] = (Half)sum.X; data[i + 1] = (Half)sum.Y; data[i + 2] = (Half)sum.Z; data[i + 3] = (Half)1f;
            }
        });
        File.WriteAllBytes(Path.Combine(to, "cube.bin"), System.Runtime.InteropServices.MemoryMarshal.AsBytes(data.AsSpan()).ToArray());
    }
}
