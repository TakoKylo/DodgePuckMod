using System.Collections;
using System.Numerics;

/// <summary>Finds what touches nothing: the hall is cut into cubes of 4 cm (the outside: 8 cm), and from the floor on every cube that is taken wakes its neighbours. What stays asleep hangs in the air.</summary>
static class Loose
{
    static float Cube = 0.04f; const int Nx = 1960, Ny = 400, Nz = 2680;
    static int At(Vector3 p) { int x = (int)(p.X / Cube + Nx / 2), y = (int)(p.Y / Cube + 40), z = (int)(p.Z / Cube + Nz / 2); return x < 1 || y < 1 || z < 1 || x >= Nx - 1 || y >= Ny - 1 || z >= Nz - 1 ? -1 : (z * Ny + y) * Nx + x; }

    static IEnumerable<Vector3> Spots(Vector3 a, Vector3 b, Vector3 c)
    {
        float longest = MathF.Sqrt(MathF.Max(Vector3.DistanceSquared(a, b), MathF.Max(Vector3.DistanceSquared(b, c), Vector3.DistanceSquared(a, c)))); int n = Math.Max(1, (int)MathF.Ceiling(longest / (Cube * 0.7f)));
        for (int i = 0; i <= n; i++) for (int j = 0; j <= n - i; j++) yield return a + (b - a) * (i / (float)n) + (c - a) * (j / (float)n);
    }

    public static void Run(Model model, Zone zone)
    {
        if (zone == Zone.Outside) Cube = 0.08f; var parts = model.Parts.Values.Where(p => p.Zone == zone && p.Own?.StartsWith("Far ") != true && p.Mat is not (Mat.Flake or Mat.Sky or Mat.Hill or Mat.Halo or Mat.Proxy)).ToArray();
        var taken = new BitArray(Nx * Ny * Nz); var awake = new BitArray(Nx * Ny * Nz);
        foreach (var part in parts) for (int i = 0; i + 2 < part.Indices.Count; i += 3) foreach (var p in Spots(part.Vertices[part.Indices[i]].P, part.Vertices[part.Indices[i + 1]].P, part.Vertices[part.Indices[i + 2]].P)) { int at = At(p); if (at >= 0) taken[at] = true; }
        var next = new Stack<int>(); foreach (var from in zone == Zone.Hall ? new[] { new Vector3(0f, 0f, 0f) } : new[] { new Vector3(45f, 0f, 0f), new Vector3(-45f, 0f, 0f), new Vector3(0f, 0f, 75f), new Vector3(0f, 0f, -75f) })
            for (float y = -1.5f; y < 1.5f; y += Cube / 2f) { int at = At(from + new Vector3(0f, y, 0f)); if (at < 0 || !taken[at] || awake[at]) continue; awake[at] = true; next.Push(at); break; }
        while (next.TryPop(out int at)) for (int dz = -1; dz <= 1; dz++) for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int to = at + (dz * Ny + dy) * Nx + dx; if (to < 0 || to >= taken.Length || !taken[to] || awake[to]) continue; awake[to] = true; next.Push(to); }
        var found = new Dictionary<string, (int n, Vector3 low, Vector3 high)>();
        foreach (var part in parts) for (int i = 0; i + 2 < part.Indices.Count; i += 3)
        {
            var a = part.Vertices[part.Indices[i]].P; int at = At(a); if (at < 0 || awake[at]) continue; string key = $"{part.Name}  {(part.Made.Count > i / 3 && part.Made[i / 3] >= 0 ? model.Lines[part.Made[i / 3]] : "?")}";
            var had = found.GetValueOrDefault(key, (0, a, a)); found[key] = (had.Item1 + 1, Vector3.Min(had.Item2, a), Vector3.Max(had.Item3, a));
        }
        foreach (var (key, (n, low, high)) in found.OrderByDescending(f => f.Value.n).Take(60)) Console.WriteLine($"{n,6}  {key}   {(low.X + high.X) / 2f:0.00},{(low.Y + high.Y) / 2f:0.00},{(low.Z + high.Z) / 2f:0.00}  size {high.X - low.X:0.00} {high.Y - low.Y:0.00} {high.Z - low.Z:0.00}");
        Console.WriteLine(found.Values.Sum(f => f.n) + " triangles hang in the air");
    }
}
