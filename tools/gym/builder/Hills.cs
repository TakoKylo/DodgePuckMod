using System.Numerics;

/// <summary>
/// The country around, from 330 to 900 metres off: wooded hills, and mountains behind them. Its heights, and a picture of
/// what lies on it in the last light: by direction (across) and by distance (up).
/// </summary>
static class Hills
{
    public const float From = 330f, To = 900f;

    static float Smooth(float a, float b, float v) { float t = Math.Clamp((v - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
    public static float Noise(float x, float z, int seed)
    {
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(z); float u = x - i, v = z - j; u = u * u * u * (u * (u * 6f - 15f) + 10f); v = v * v * v * (v * (v * 6f - 15f) + 10f); float H(int a, int b) => Model.Random(a * 7919 + seed * 131, b * 104729 + seed);
        return (H(i, j) * (1f - u) + H(i + 1, j) * u) * (1f - v) + (H(i, j + 1) * (1f - u) + H(i + 1, j + 1) * u) * v;
    }
    // Every layer twice as fine as the one before, and turned, so that no lines show
    static (float, float) Next(float x, float z) => (x * 1.62f - z * 1.18f + 3.1f, x * 1.18f + z * 1.62f - 7.7f);
    static float Soft(float x, float z, int seed, int layers = 5) { float sum = 0f, k = 0.5f, all = 0f; for (int o = 0; o < layers; o++) { sum += k * Noise(x, z, seed + o); all += k; k *= 0.5f; (x, z) = Next(x, z); } return sum / all; }
    static float Ridged(float x, float z, int seed) { float sum = 0f, k = 0.5f, weight = 1f; for (int o = 0; o < 8; o++) { float n = 1f - MathF.Abs(2f * Noise(x, z, seed + o) - 1f); n *= n * weight; weight = Math.Clamp(n * 2.2f, 0f, 1f); sum += n * k; k *= 0.52f; (x, z) = Next(x, z); } return sum; }

    public static float Height(float x, float z)
    {
        float r = MathF.Sqrt(x * x + z * z), west = (-0.9439f * x + 0.3304f * z) / MathF.Max(1f, r) * 0.5f + 0.5f;
        float near = (8f + 58f * MathF.Pow(Soft(x / 170f, z / 170f, 45), 1.5f)) * Smooth(320f, 440f, r), far = (22f + 250f * MathF.Pow(Ridged(x / 300f, z / 300f, 63), 1.12f)) * Smooth(520f, 800f, r) * (1f - 0.45f * west * west * west);
        // The moon rises where they are low
        float moon = (0.9425f * x - 0.3344f * z) / MathF.Max(1f, r); far *= 1f - 0.62f * Smooth(0.955f, 0.995f, moon);
        float d = Math.Clamp(0.5f + 0.5f * (far - near) / 14f, 0f, 1f); return 12f + near * (1f - d) + far * d + 14f * d * (1f - d) * 0.5f;
    }

    static readonly Vector3 Low = Vector3.Normalize(new(-0.93f, 0.20f, 0.33f)), Moon = Vector3.Normalize(new(0.93f, 0.165f, -0.33f));

    public static Img Picture(int w, int h)
    {
        var y = new float[w * h]; float R(int j) => From + (To - From) * (1f - (j + 0.5f) / h); (float, float) At(int i, int j) { float a = MathF.Tau * (i + 0.5f) / w, r = R(j); return (MathF.Cos(a) * r, MathF.Sin(a) * r); }
        Parallel.For(0, h, j => { for (int i = 0; i < w; i++) { var (x, z) = At(i, j); y[j * w + i] = Height(x, z); } });
        var made = new Img(w, h); float along = (To - From) / h; Parallel.For(0, h, j =>
        {
            for (int i = 0; i < w; i++)
            {
                var (x, z) = At(i, j); float r = R(j), a = MathF.Tau * (i + 0.5f) / w, high = y[j * w + i]; int up = Math.Max(0, j - 1), down = Math.Min(h - 1, j + 1);
                float out1 = (y[up * w + i] - y[down * w + i]) / (along * (down - up)), side = (y[j * w + (i + 1) % w] - y[j * w + (i + w - 1) % w]) / (2f * MathF.Tau * r / w);
                var o = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)); var s = new Vector3(-o.Z, 0f, o.X); var n = Vector3.Normalize(Vector3.UnitY - o * out1 - s * side); float steep = 1f - n.Y;
                float rock = Smooth(0.26f, 0.42f, steep + 0.24f * (Soft(x / 16f, z / 16f, 71, 3) - 0.5f)), grain = Noise(x / 4f, z / 4f, 74), wood = Smooth(0.40f, 0.56f, Soft(x / 80f, z / 80f, 47)) * (1f - Smooth(46f, 84f, high + 30f * (Noise(x / 26f, z / 26f, 49) - 0.5f))) * (1f - Smooth(0.42f, 0.55f, steep));
                var color = Vector3.Lerp(new(0.86f, 0.90f, 0.97f), new Vector3(0.150f, 0.148f, 0.160f) * (0.65f + 0.7f * grain), rock); float tree = Noise(x / 2.1f, z / 2.1f, 48); color = Vector3.Lerp(color, Vector3.Lerp(new(0.030f, 0.046f, 0.044f), new(0.34f, 0.39f, 0.46f), 0.55f * Smooth(0.5f, 0.95f, tree)), wood * Smooth(0.16f, 0.42f, Noise(x / 3.3f, z / 3.3f, 50)));
                var light = new Vector3(0.082f, 0.118f, 0.235f) * (0.62f + 0.46f * n.Y) + new Vector3(0.88f, 0.36f, 0.24f) * (0.80f * MathF.Max(0f, Vector3.Dot(n, Low)) * Smooth(28f, 120f, high)) + new Vector3(0.050f, 0.056f, 0.072f) * MathF.Max(0f, Vector3.Dot(n, Moon));
                made.P[j * w + i] = new Vector4(Vector3.Clamp(color * light, Vector3.Zero, Vector3.One), 1f);
            }
        });
        return made;
    }
}
