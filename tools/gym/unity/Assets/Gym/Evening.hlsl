// The evening outside: the same sky as in Evening.cs of the builder, which works out the light with it.
#ifndef DODGEBALL_EVENING
#define DODGEBALL_EVENING

static const float3 Moon = float3(0.9296, 0.1649, -0.3299);
static const float3 LastSun = float3(-0.812, 0.500, 0.301);      // where what is left of its light comes from

float West(float3 d) { return dot(normalize(d.xz + float2(1e-5, 0)), float2(-0.94390, 0.33037)) * 0.5 + 0.5; }

/// The air in a direction, without clouds, stars and the moon
float3 Air(float3 d)
{
    float up = max(0, d.y), west = West(d);
    float3 low = lerp(float3(0.070, 0.118, 0.235), float3(0.400, 0.270, 0.300), west * west * west);
    float3 c = lerp(low, float3(0.032, 0.066, 0.170), smoothstep(0, 0.36, up));
    c = lerp(c, float3(0.009, 0.018, 0.055), smoothstep(0.22, 0.95, up));
    return c + float3(0.62, 0.23, 0.06) * (pow(west, 6) * exp(-up * 10));
}

/// What the cold air lays over something far away
float3 Hazy(float3 color, float3 d, float far)
{
    return lerp(Air(normalize(float3(d.x, max(d.y, 0.015), d.z))), color, exp(-far / 820));
}

#endif
