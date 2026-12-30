using System.Numerics;

/// <summary>The school's duck: made of rubber, of gold on the cup, and as big as a person for the one who wears it.</summary>
sealed partial class Hall
{
    static readonly Vector4 DuckYellow = Rgb(250, 204, 40, 1.4f), Bill = Rgb(236, 122, 26, 1.3f);

    /// <summary>A duck k long that looks at who stands in front. band: what it wears around its head.</summary>
    void Duck(float k, Vector4 body, Vector4 bill, Vector4? band = null, Mat mat = Mat.Paint)
    {
        On(mat, body); int around = Few(26), along = Few(18); Vector3 At(float u, float v)
        {
            float a = u * MathF.Tau, r = MathF.Pow(MathF.Max(0f, MathF.Sin(MathF.PI * MathF.Pow(v, 0.86f))), 0.62f), z = -0.5f + v, lift = 0.2f * MathF.Pow(MathF.Max(0f, v - 0.35f) / 0.65f, 2.4f); float x = MathF.Cos(a) * r * 0.31f, y = MathF.Sin(a) * r * (MathF.Sin(a) > 0f ? 0.25f : 0.24f) * (1f - 0.35f * MathF.Max(0f, v - 0.6f)); return P(V(x, MathF.Max(0f, 0.22f + y + lift), z * 0.98f + 0.03f) * k);
        }
        m.Sheet(around, along, (u, v) => At(1f - u, v), new(k, k)); foreach (int s in new[] { -1, 1 }) Lump(V(s * 0.292f, 0.27f, 0.08f) * k, V(0.055f, 0.13f, 0.235f) * k, -16f, s * 5f); In(Move(0f, 0.56f * k, -0.23f * k), () => DuckHead(0.225f * k, body, bill, band, mat));
    }

    /// <summary>An ellipsoid: half its size each way, tipped by degrees, turned by degrees.</summary>
    void Lump(Vector3 at, Vector3 half, float tip = 0f, float turn = 0f, int sides = 20) => In(Tip(tip) * Turn(turn) * Move(at.X, at.Y, at.Z), () => m.Sheet(Few(sides), Few(sides * 3 / 5), (u, v) => { float a = u * MathF.Tau, b = v * MathF.PI, r = MathF.Sin(b) + 1e-4f; return P(MathF.Cos(a) * r * half.X, -MathF.Cos(b) * half.Y, MathF.Sin(a) * r * half.Z); }, new(half.X * 4f, half.Y * 2f)));

    /// <summary>Its head, k from the middle to its cheeks.</summary>
    void DuckHead(float k, Vector4 body, Vector4 bill, Vector4? band = null, Mat mat = Mat.Paint)
    {
        On(mat, body); Lump(V(0f, 0f, 0f), V(1f, 1f, 1.02f) * k, 0f, 0f, 30); if (mat != Mat.Steel) foreach (int s in new[] { -1, 1 }) Lump(V(s * 0.5f, -0.22f, -0.52f) * k, V(0.42f, 0.38f, 0.42f) * k, 0f, 0f, 18);
        // A few feathers that stand up
        foreach (var (x, tall, lean) in new[] { (-0.1f, 0.42f, -0.25f), (0.02f, 0.56f, 0.05f), (0.12f, 0.38f, 0.32f) }) Loft(Rounded(0.15f * k, 0.09f * k, 0.044f * k, 3), 6, t => (V(x + lean * t * t, 0.93f + tall * t, 0.1f + 0.22f * t * t) * k, X * MathF.Sqrt(MathF.Max(0.02f, 1f - t * t)), Z * MathF.Sqrt(MathF.Max(0.02f, 1f - t * t))));
        // The bill, a little open
        On(mat == Mat.Cloth ? Mat.Cloth : mat, bill); foreach (int s in new[] { 1, -1 })
        {
            float wide = s > 0 ? 0.56f : 0.44f, reach = s > 0 ? 0.86f : 0.62f; Loft(Rounded(2f, 2f, 0.98f, 6), 12, t => { float end = t > 0.7f ? MathF.Sqrt(MathF.Max(0.012f, 1f - MathF.Pow((t - 0.7f) / 0.3f, 2f))) : 1f, w = (wide + 0.1f * MathF.Sin(t * 2.6f)) * end, h = (s > 0 ? 0.2f - 0.13f * MathF.Pow(t, 0.6f) : 0.085f - 0.03f * t) * (0.35f + 0.65f * end); return (V(0f, (s > 0 ? -0.13f - 0.1f * MathF.Sin(t * 2.2f) + 0.11f * t * t : -0.36f - 0.04f * MathF.Sin(t * 2.4f)), -0.78f - reach * t) * k, X * (w * k), Y * (h * k)); });
        }
        Fine(() => { On(Mat.Rubber, Rgb(90, 40, 12)); if (mat != Mat.Steel) foreach (int s in new[] { -1, 1 }) Lump(V(s * 0.13f, 0.0f, -1.13f) * k, V(0.035f, 0.02f, 0.06f) * k, -18f, s * 18f, 8); });
        // Eyes
        foreach (int s in new[] { -1, 1 }) { if (mat == Mat.Steel) { Lump(V(s * 0.4f, 0.34f, -0.8f) * k, V(0.13f, 0.17f, 0.1f) * k, 0f, 0f, 12); continue; } On(Mat.Paint, Snowy with { W = 1.7f }); Lump(V(s * 0.37f, 0.33f, -0.8f) * k, V(0.2f, 0.26f, 0.14f) * k, -8f, s * -14f, 18); On(Mat.Paint, Coal with { W = 1.8f }); Lump(V(s * 0.33f, 0.31f, -0.9f) * k, V(0.105f, 0.15f, 0.07f) * k, -8f, s * -10f, 14); if (!Rough) { On(Mat.Paint, Snowy); Lump(V(s * 0.33f - 0.04f, 0.38f, -0.962f) * k, V(0.032f, 0.04f, 0.02f) * k, 0f, 0f, 8); } }
        if (band is not { } color) return; On(mat == Mat.Steel ? Mat.Steel : Mat.Cloth, color); m.Sheet(Few(34), Rough ? 2 : 6, (u, v) => { float q = 0.42f + 0.34f * v, a = u * MathF.Tau, r = 1.0f + 0.055f * MathF.Pow(MathF.Max(0f, MathF.Sin(v * MathF.PI)), 0.4f), y = q - 0.05f * MathF.Sin(a) - 0.035f * MathF.Cos(3f * a) * (1f - v); float w = MathF.Sqrt(MathF.Max(0f, 1f - y * y)); return P(V(MathF.Cos(a) * w * r, y * r, MathF.Sin(a) * w * r * 1.02f) * k); }, new(6f * k, 0.4f * k));
        // Its knot, and two ends
        Lump(V(0f, 0.56f, 0.94f) * k, V(0.13f, 0.12f, 0.09f) * k, 0f, 0f, 12); foreach (int s in new[] { -1, 1 }) Band(V(1f, 0.2f * s, 0f), 0.2f * k, 0.03f * k, false, Smooth(4, V(s * 0.04f, 0.54f, 1.0f) * k, V(s * 0.16f, 0.36f, 1.14f) * k, V(s * 0.24f, 0.08f, 1.12f) * k, V(s * 0.34f, -0.2f - 0.1f * s, 1.2f) * k));
    }
}
