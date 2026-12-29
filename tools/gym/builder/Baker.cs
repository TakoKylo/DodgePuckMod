using System.Diagnostics;
using System.Numerics;

/// <summary>
/// Works out the light: what comes straight from the lamps, and what every surface passes on.
/// In units where a white surface with light 1 is white on screen.
/// </summary>
sealed class Baker
{
    public sealed record Lamp(Vector3 Centre, float Radius);

    public readonly List<Lamp> Lamps = new();
    public Vector3 LampColor = new(1f, 0.97f, 0.9f);
    public float LampRadiance = 18f;
    /// <summary>More than surfaces really pass on: a hall this size would be gloomy under its roof.</summary>
    public float Generous = 1.25f;
    public Vector3 Outside = new(0.03f, 0.05f, 0.1f);   // the night, through the windows
    public int DirectRays = 96, BounceRays = 144, Bounces = 3;
    public Func<Mat, Vector3, Vector2, Vector4> Albedo;     // material, place, texture coordinate: colour to multiply the tint by

    readonly Model model;
    readonly Part[] parts;
    readonly int[] partOf, indexOf;     // of each triangle
    readonly Rays rays;
    readonly Vector3[] normals;
    readonly ParallelOptions options = new() { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount - 4) };

    public Baker(Model model)
    {
        this.model = model;
        parts = model.Parts.Values.ToArray();
        var a = new List<Vector3>(); var b = new List<Vector3>(); var c = new List<Vector3>(); var n = new List<Vector3>();
        var p = new List<int>(); var x = new List<int>();
        for (int k = 0; k < parts.Length; k++)
        {
            var part = parts[k];
            if (part.Mat is Mat.Panes or Mat.Net or Mat.Bars or Mat.Glow or Mat.Lettering or Mat.Stencil) continue;
            for (int i = 0; i < part.Indices.Count; i += 3)
            {
                if (part.Hidden[i / 3]) continue;
                Vertex va = part.Vertices[part.Indices[i]], vb = part.Vertices[part.Indices[i + 1]], vc = part.Vertices[part.Indices[i + 2]];
                a.Add(va.P); b.Add(vb.P); c.Add(vc.P); n.Add(Vector3.Normalize(Vector3.Cross(vb.P - va.P, vc.P - va.P)));
                p.Add(k); x.Add(i);
            }
        }
        rays = new Rays(a.ToArray(), b.ToArray(), c.ToArray());
        partOf = p.ToArray(); indexOf = x.ToArray(); normals = n.ToArray();
        Console.WriteLine($"{a.Count} triangles stop light");
    }

    static float Halton(int i, int b) { float f = 1f, r = 0f; while (i > 0) { f /= b; r += f * (i % b); i /= b; } return r; }

    static (Vector3 t, Vector3 b) Frame(Vector3 n)
    {
        float s = n.Z >= 0f ? 1f : -1f, a = -1f / (s + n.Z), b = n.X * n.Y * a;
        return (new Vector3(1f + s * n.X * n.X * a, s * b, -s * n.X), new Vector3(b, s + n.Y * n.Y * a, -n.Y));
    }

    /// <summary>Straight from the lamps, with soft shadows.</summary>
    (Vector3 light, Vector3 toward) Direct(Vector3 p, Vector3 n, int seed)
    {
        Span<float> share = stackalloc float[Lamps.Count];
        float all = 0f;
        for (int i = 0; i < Lamps.Count; i++)
        {
            var d = Lamps[i].Centre - p;
            float r = Lamps[i].Radius, squared = d.LengthSquared(), distance = MathF.Sqrt(squared);
            share[i] = 0f;
            if (d.Y <= 0.02f) continue;     // they shine down
            float facing = Vector3.Dot(d, n) / distance;
            if (facing < -r / distance) continue;
            share[i] = MathF.Max(facing, 0.12f * r / distance) * (d.Y / distance) / (squared + r * r);
            all += share[i];
        }
        if (all <= 0f) return default;
        float sum = 0f; var toward = Vector3.Zero;
        float turnA = Model.Random(seed, 1), turnB = Model.Random(seed, 2), turnC = Model.Random(seed, 3);
        // Each ray to a lamp picked by how much it gives.
        int lamp = 0; float passed = share[0];
        for (int s = 0; s < DirectRays; s++)
        {
            float pick = (s + turnC) / DirectRays * all;
            while (passed < pick && lamp + 1 < Lamps.Count) passed += share[++lamp];
            float r = MathF.Sqrt((Halton(s + 1, 2) + turnA) % 1f) * Lamps[lamp].Radius, angle = ((Halton(s + 1, 3) + turnB) % 1f) * MathF.Tau;
            var at = Lamps[lamp].Centre + new Vector3(MathF.Cos(angle) * r, 0f, MathF.Sin(angle) * r);
            var d = at - p;
            float squared = d.LengthSquared(), distance = MathF.Sqrt(squared);
            float cos = Vector3.Dot(d, n) / distance, down = d.Y / distance;
            if (cos <= 0f || down <= 0f || share[lamp] <= 0f) continue;
            if (rays.Blocked(p, at)) continue;
            float area = MathF.PI * Lamps[lamp].Radius * Lamps[lamp].Radius;
            float value = LampRadiance * area * cos * down / (MathF.PI * squared) * (all / share[lamp]) / DirectRays;
            sum += value; toward += d / distance * value;
        }
        return (LampColor * sum, toward);
    }

    /// <summary>What the light is like where a ray ends.</summary>
    Vector3 Radiance(Vector3 p, Vector3 d, out bool behind)
    {
        float distance = 400f;
        behind = false;
        int hit = rays.Hit(p, d, ref distance, out float u, out float v);
        if (hit < 0) return Outside;
        if (Vector3.Dot(normals[hit], d) > 0f) { behind = true; return default; }
        var part = parts[partOf[hit]];
        int i = indexOf[hit];
        int ia = part.Indices[i], ib = part.Indices[i + 1], ic = part.Indices[i + 2];
        Vertex a = part.Vertices[ia], b = part.Vertices[ib], c = part.Vertices[ic];
        float w = 1f - u - v;
        var tint = a.Tint * w + b.Tint * u + c.Tint * v;
        var own = Albedo(part.Mat, p + d * distance, a.Uv * w + b.Uv * u + c.Uv * v);
        int chart = model.ChartOf[part.Mat][ia];
        var light = chart < 0 ? a.Light * w + b.Light * u + c.Light * v : At(model.Charts[chart], a.Uv1 * w + b.Uv1 * u + c.Uv1 * v);
        return new Vector3(tint.X * own.X, tint.Y * own.Y, tint.Z * own.Z) * light;
    }

    static Vector3 At(Chart chart, Vector2 uv)
    {
        int x = Math.Clamp((int)(uv.X * chart.W), 0, chart.W - 1), y = Math.Clamp((int)(uv.Y * chart.H), 0, chart.H - 1);
        return chart.Light[y * chart.W + x];
    }

    (Vector3 light, Vector3 toward, float behind) Gather(Vector3 p, Vector3 n, int seed, int count)
    {
        var (t, b) = Frame(n);
        var sum = Vector3.Zero; var toward = Vector3.Zero; int behind = 0;
        float turnA = Model.Random(seed, 4), turnB = Model.Random(seed, 5);
        for (int s = 0; s < count; s++)
        {
            float r2 = (Halton(s + 1, 2) + turnA) % 1f, r = MathF.Sqrt(r2), angle = ((Halton(s + 1, 3) + turnB) % 1f) * MathF.Tau;
            var d = t * (r * MathF.Cos(angle)) + b * (r * MathF.Sin(angle)) + n * MathF.Sqrt(MathF.Max(0f, 1f - r2));
            var light = Radiance(p, d, out bool back);
            if (back) behind++;
            sum += light; toward += d * (0.2126f * light.X + 0.7152f * light.Y + 0.0722f * light.Z);
        }
        return (sum * Generous / count, toward * Generous / count, behind / (float)count);
    }

    public void Run()
    {
        var watch = Stopwatch.StartNew();
        foreach (var chart in model.Charts)
        {
            chart.W = Math.Max(2, (int)MathF.Round(chart.LengthU * chart.Density));
            chart.H = Math.Max(2, (int)MathF.Round(chart.LengthV * chart.Density));
            chart.Light = new Vector3[chart.W * chart.H];
            chart.Toward = new Vector3[chart.W * chart.H];
        }
        // Everything light is worked out for: texels first, vertices after.
        var texels = new List<(int chart, int index)>();
        for (int c = 0; c < model.Charts.Count; c++) for (int i = 0; i < model.Charts[c].Light.Length; i++) texels.Add((c, i));
        var spots = new List<(int part, int index)>();
        for (int k = 0; k < parts.Length; k++)
        {
            var part = parts[k];
            if (part.Mat is Mat.Proxy or Mat.Glow) continue;
            var charts = model.ChartOf[part.Mat];
            for (int i = 0; i < part.Vertices.Count; i++) if (charts[i] < 0) spots.Add((k, i));
        }
        int count = texels.Count + spots.Count;
        var where = new Vector3[count]; var facing = new Vector3[count];
        for (int i = 0; i < texels.Count; i++)
        {
            var chart = model.Charts[texels[i].chart];
            where[i] = chart.Point((texels[i].index % chart.W + 0.5f) / chart.W, (texels[i].index / chart.W + 0.5f) / chart.H); facing[i] = chart.N;
        }
        for (int i = 0; i < spots.Count; i++) { var v = parts[spots[i].part].Vertices[spots[i].index]; where[texels.Count + i] = v.Probe; facing[texels.Count + i] = v.N; }

        var direct = new Vector3[count]; var directToward = new Vector3[count];
        var bounced = new Vector3[count]; var bouncedToward = new Vector3[count]; var inside = new float[count];
        long done = 0;
        void Each(Action<int> act)
        {
            const int block = 256;
            Parallel.For(0, (count + block - 1) / block, options, b => { for (int i = b * block; i < Math.Min(count, (b + 1) * block); i++) act(i); });
        }
        Each(i => (direct[i], directToward[i]) = Direct(where[i], facing[i], i));
        done += (long)count * DirectRays;
        Console.WriteLine($"{texels.Count} texels and {spots.Count} corners; from the lamps after {watch.Elapsed.TotalSeconds:0.0} s");

        void Store()
        {
            for (int i = 0; i < texels.Count; i++) { var chart = model.Charts[texels[i].chart]; chart.Light[texels[i].index] = direct[i] + bounced[i]; chart.Toward[texels[i].index] = directToward[i] + bouncedToward[i]; }
            for (int i = 0; i < spots.Count; i++)
            {
                var vertices = parts[spots[i].part].Vertices;
                var v = vertices[spots[i].index]; v.Light = direct[texels.Count + i] + bounced[texels.Count + i]; vertices[spots[i].index] = v;
            }
        }
        Store();
        for (int pass = 1; pass <= Bounces; pass++)
        {
            int n = pass == Bounces ? BounceRays : BounceRays / 2;
            Each(i => (bounced[i], bouncedToward[i], inside[i]) = Gather(where[i], facing[i], i, n));
            done += (long)count * n;
            Mend(texels, inside, direct, directToward, bounced, bouncedToward);
            Store();
            Console.WriteLine($"bounce {pass} after {watch.Elapsed.TotalSeconds:0.0} s");
        }
        Console.WriteLine($"{done / 1e6:0} million rays, {done / 1e6 / watch.Elapsed.TotalSeconds:0} million a second");
    }

    /// <summary>Texels that lie inside something get the light of those beside them, and the bounced light is smoothed.</summary>
    void Mend(List<(int chart, int index)> texels, float[] inside, Vector3[] direct, Vector3[] directToward, Vector3[] bounced, Vector3[] bouncedToward)
    {
        int first = 0;
        foreach (var chart in model.Charts)
        {
            int w = chart.W, h = chart.H, from = first;
            first += w * h;
            var good = new bool[w * h];
            for (int i = 0; i < w * h; i++) good[i] = inside[from + i] < 0.3f;
            // Smoothing: only between texels that lie open.
            var smooth = new Vector3[w * h]; var smoothToward = new Vector3[w * h];
            Parallel.For(0, h, options, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (!good[i]) continue;
                    var sum = Vector3.Zero; var toward = Vector3.Zero; float weight = 0f;
                    for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int xx = x + dx, yy = y + dy;
                        if (xx < 0 || yy < 0 || xx >= w || yy >= h || !good[yy * w + xx]) continue;
                        float k = MathF.Exp(-(dx * dx + dy * dy) / 2.6f);
                        sum += bounced[from + yy * w + xx] * k; toward += bouncedToward[from + yy * w + xx] * k; weight += k;
                    }
                    smooth[i] = sum / weight; smoothToward[i] = toward / weight;
                }
            });
            for (int i = 0; i < w * h; i++) if (good[i]) { bounced[from + i] = smooth[i]; bouncedToward[from + i] = smoothToward[i]; }
            for (int round = 0; round < 64; round++)
            {
                var fill = new List<int>();
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (good[i]) continue;
                    Vector3 a = default, b = default, c = default, d = default; int n = 0;
                    void Take(int xx, int yy)
                    {
                        if (xx < 0 || yy < 0 || xx >= w || yy >= h || !good[yy * w + xx]) return;
                        int k = from + yy * w + xx; a += direct[k]; b += directToward[k]; c += bounced[k]; d += bouncedToward[k]; n++;
                    }
                    Take(x - 1, y); Take(x + 1, y); Take(x, y - 1); Take(x, y + 1);
                    if (n == 0) continue;
                    direct[from + i] = a / n; directToward[from + i] = b / n; bounced[from + i] = c / n; bouncedToward[from + i] = d / n;
                    fill.Add(i);
                }
                if (fill.Count == 0) break;
                foreach (int i in fill) good[i] = true;
            }
        }
    }

    /// <summary>The light on something small.</summary>
    public Vector3 Lit(Vector3 p, Vector3 n) => Direct(p, n, 7).light + Gather(p, n, 7, 256).light;

    /// <summary>A picture of the hall as it will look, roughly: for checking, and for what the floor mirrors.</summary>
    public Vector3 Look(Vector3 from, Vector3 direction)
    {
        float distance = 400f;
        int hit = rays.Hit(from, direction, ref distance, out float u, out float v);
        // The lamps themselves
        foreach (var lamp in Lamps)
        {
            if (direction.Y <= 0f) break;
            float t = (lamp.Centre.Y - from.Y) / direction.Y;
            if (t <= 0f || (hit >= 0 && t > distance)) continue;
            var at = from + direction * t - lamp.Centre;
            if (at.X * at.X + at.Z * at.Z < lamp.Radius * lamp.Radius) return LampColor;
        }
        return hit < 0 ? Outside : Radiance(from, direction, out _);
    }
}
