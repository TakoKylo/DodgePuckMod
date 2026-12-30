using System.Numerics;

/// <summary>
/// The sky over the hall on a winter's evening: the sun has gone down behind the woods (-x), it is night already over the
/// street (+x). The same as in Evening.hlsl.
/// </summary>
static class Evening
{
    static readonly Vector2 Sunset = Vector2.Normalize(new(-1f, 0.35f));

    static float Smooth(float a, float b, float v) { float t = Math.Clamp((v - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }

    /// <summary>What the air looks like in a direction, without clouds, stars and the moon.</summary>
    public static Vector3 Air(Vector3 d)
    {
        float up = MathF.Max(0f, d.Y), west = Vector2.Dot(Vector2.Normalize(new Vector2(d.X, d.Z) + new Vector2(1e-5f, 0f)), Sunset) * 0.5f + 0.5f;
        var low = Vector3.Lerp(new(0.070f, 0.118f, 0.235f), new(0.400f, 0.270f, 0.300f), west * west * west);
        var c = Vector3.Lerp(low, new(0.032f, 0.066f, 0.170f), Smooth(0f, 0.36f, up)); c = Vector3.Lerp(c, new(0.009f, 0.018f, 0.055f), Smooth(0.22f, 0.95f, up));
        return c + new Vector3(0.62f, 0.23f, 0.06f) * (MathF.Pow(west, 6f) * MathF.Exp(-up * 10f));
    }

    /// <summary>The light it gives. More than it looks like: eyes and cameras get used to the dark.</summary>
    public static Vector3 Light(Vector3 d) => d.Y < -0.01f ? new(0.07f, 0.10f, 0.19f) : Air(d) * 2.3f;
}
