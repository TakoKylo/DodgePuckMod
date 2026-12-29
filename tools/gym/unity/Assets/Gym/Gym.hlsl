// What the gym's shaders share. Written without the render pipeline's own files, only against what it sets.
#ifndef DODGEBALL_GYM
#define DODGEBALL_GYM

float4x4 unity_ObjectToWorld;
float4x4 unity_MatrixVP;
float3 _WorldSpaceCameraPos;

// ---- the place in the hall ----

// A server can have Competitive Adjustments stretch its arena or move it, and the gym with it. The lamps, the lines,
// the pictures and the light go by the place in the hall as it was made. Both are 0 when it still is like that.
float3 _DodgeballShrink, _DodgeballShift;

float3 InHall(float3 world) { return world * (1 + _DodgeballShrink) + _DodgeballShift; }
float3 InWorld(float3 hall) { return (hall - _DodgeballShift) / (1 + _DodgeballShrink); }
float3 Eye() { return InHall(_WorldSpaceCameraPos); }

SamplerState sampler_LinearClamp;
SamplerState sampler_TrilinearClamp;

// ---- the arena's lamps and the size of the hall (metres) ----

#define LAMP_FIRST_Z -46.91
#define LAMP_STEP 10.425
#define LAMP_RADIUS 1.25
static const float2 LampPlace[2] = { float2(22.5, 8.6), float2(7.58, 11.27) };     // to the side, height
float _LampPower;

// ---- small things ----

float Luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }

/// The game shows colours as they are, up to 1. What is brighter bends into it.
float3 Shown(float3 c)
{
    c = max(c, 0);
    float3 over = max(c - 0.7, 0);
    return min(c, 0.7) + 0.3 * (1 - exp(-over / 0.3));
}

// ---- shadows of players and balls: the arena's one live light, straight from above ----

float4x4 _MainLightWorldToShadow[5];
float4 _CascadeShadowSplitSpheres0, _CascadeShadowSplitSpheres1, _CascadeShadowSplitSpheres2, _CascadeShadowSplitSpheres3, _CascadeShadowSplitSphereRadii;
float4 _MainLightShadowParams;      // strength, soft, fade by distance
float4 _MainLightShadowmapSize;     // 1/w, 1/h, w, h
Texture2D _MainLightShadowmapTexture;
SamplerComparisonState sampler_LinearClampCompare;

/// p: in the world, as everything the game has
float Shadow(float3 p)
{
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    int cascade = 0;
    #if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
        float3 a = p - _CascadeShadowSplitSpheres0.xyz, b = p - _CascadeShadowSplitSpheres1.xyz, c = p - _CascadeShadowSplitSpheres2.xyz, d = p - _CascadeShadowSplitSpheres3.xyz;
        float4 inside = float4(dot(a, a), dot(b, b), dot(c, c), dot(d, d)) < _CascadeShadowSplitSphereRadii;
        inside.yzw = saturate(inside.yzw - inside.xyz);
        cascade = (int)(4 - dot(inside, float4(4, 3, 2, 1)));
        if (cascade > 3) return 1;
    #endif
    float3 at = mul(_MainLightWorldToShadow[cascade], float4(p, 1)).xyz;
    if (at.z <= 0 || at.z >= 1) return 1;
    float3 away = p - _WorldSpaceCameraPos;
    float fade = saturate(dot(away, away) * _MainLightShadowParams.z + _MainLightShadowParams.w);
    if (fade >= 1) return 1;
    // Four softened samples, turned a little, so that they don't line up with the shadow map
    float2 texel = _MainLightShadowmapSize.xy, a1 = float2(1.35, 0.55) * texel, b1 = float2(-0.55, 1.35) * texel;
    float lit = 0.25 * (_MainLightShadowmapTexture.SampleCmpLevelZero(sampler_LinearClampCompare, at.xy + a1, at.z) + _MainLightShadowmapTexture.SampleCmpLevelZero(sampler_LinearClampCompare, at.xy - a1, at.z)
        + _MainLightShadowmapTexture.SampleCmpLevelZero(sampler_LinearClampCompare, at.xy + b1, at.z) + _MainLightShadowmapTexture.SampleCmpLevelZero(sampler_LinearClampCompare, at.xy - b1, at.z));
    return lerp(1, lerp(lit, 1, fade), _MainLightShadowParams.x);
#else
    return 1;
#endif
}

// ---- light worked out beforehand ----

Texture2D _Light;
Texture2D _Toward;

/// n: the normal with its relief, flat: without
float3 Baked(float2 uv, float3 corner, float3 n, float3 flatNormal, out float3 toward)
{
    toward = _Toward.Sample(sampler_LinearClamp, uv).rgb * 2 - 1.004;
    float3 light = _Light.Sample(sampler_LinearClamp, uv).rgb * corner;
    return light * max(0, dot(n, toward) + 0.5) / max(0.15, dot(flatNormal, toward) + 0.5);
}

// ---- reflections ----

TextureCube _Mirror;        // the hall from the middle of the court, 2 m up
#define MIRROR_FROM float3(0, 2, 0)
#define MIRROR_SIZE 256

/// What is seen from p in direction r, blurred by the angle "wide" (radians, across)
float3 Mirror(float3 p, float3 r, float wide)
{
    float3 safe = float3(abs(r.x) < 1e-4 ? 1e-4 : r.x, abs(r.y) < 1e-4 ? 1e-4 : r.y, abs(r.z) < 1e-4 ? 1e-4 : r.z);
    float3 away = float3(r.x > 0 ? 33.7 : -33.7, r.y > 0 ? 13.2 : 0, r.z > 0 ? 52.55 : -52.55);
    float3 t = (away - p) / safe;
    float far = min(t.x, min(t.y, t.z));
    // On the court, its own low walls come first
    if (abs(p.x) < 22.6 && abs(p.z) < 45.9)
    {
        float2 wall = (float2(r.x > 0 ? 22.5 : -22.5, r.z > 0 ? 45.75 : -45.75) - p.xz) / safe.xz;
        if (p.y + r.y * wall.x < 1.32) far = min(far, wall.x);
        if (p.y + r.y * wall.y < 3.9) far = min(far, wall.y);
    }
    far = max(far, 0.05);
    float3 seen = p + r * far - MIRROR_FROM;
    float level = log2(max(1, wide * far / length(seen) * (MIRROR_SIZE / 1.5708)));
    return _Mirror.SampleLevel(sampler_TrilinearClamp, seen, level).rgb;
}

/// The lamps in something shiny. a: how rough, squared
#ifndef LAMP_ROWS
#define LAMP_ROWS 3
#endif
float Lamps(float3 p, float3 n, float3 v, float a)
{
    float3 r = reflect(-v, n);
    float nv = max(0.03, dot(n, v)), a2 = a * a, sum = 0;
    if (r.y < 0.01) return 0;
    [unroll] for (int k = 0; k < 2; k++)
    {
        float2 place = LampPlace[k];
        float2 way = r.xz * ((place.y - p.y) / r.y);        // to where the mirrored line of sight is as high as the lamps
        float reach = max(1e-3, length(way)), w = nv * nv;
        float2 d = way / reach;
        [unroll] for (int side = -1; side <= 1; side += 2)
        {
            // The lamp of this column that lies best. A streak is long towards the eye and narrow across, so across counts more.
            float x = side * place.x - p.x;
            float z = (x * d.x * d.y * (1 - w) + w * d.y * reach) / (d.x * d.x + w * d.y * d.y + 1e-5);
            float row = (p.z + z - LAMP_FIRST_Z) / LAMP_STEP, first = floor(row + (LAMP_ROWS & 1) * 0.5) - (LAMP_ROWS - 1) / 2;
            [unroll] for (int j = 0; j < LAMP_ROWS; j++)
            {
                float number = first + j;
                float weight = saturate((LAMP_ROWS * 0.5 - abs(number - row)) * 2) * step(0, number) * step(number, 9);
                float3 lamp = float3(x, place.y - p.y, LAMP_FIRST_Z + number * LAMP_STEP - p.z);
                float2 off = way - lamp.xz;
                float3 l = lamp + float3(off.x, 0, off.y) * min(1, LAMP_RADIUS * rsqrt(dot(off, off) + 1e-6));    // its nearest point
                float squared = dot(l, l);
                l *= rsqrt(squared);
                float3 h = l + v;
                float along = dot(n, h), nh = along * along / dot(h, h), under = nh * (a2 - 1) + 1;
                float size = 3.14159 * LAMP_RADIUS * LAMP_RADIUS * max(0, l.y) / squared;
                sum += weight * min(1, a2 * size / (3.14159 * under * under * 4 * nv));
            }
        }
    }
    return sum * _LampPower * saturate(r.y * 25);
}

float Fresnel(float nv, float smooth) { float k = 1 - saturate(nv), k2 = k * k; return 0.04 + (max(smooth, 0.04) - 0.04) * k2 * k2 * k; }

// ---- vertices ----

struct Corner
{
    float3 position : POSITION;
    float3 normal : NORMAL;
    float4 tangent : TANGENT;
    float4 tint : COLOR;        // square root of the colour; gloss / 2
    float2 uv : TEXCOORD0;
    float2 light : TEXCOORD1;
    float4 corner : TEXCOORD2;  // light kept in the corners
};

struct Between
{
    float4 clip : SV_POSITION;
    float3 hall : TEXCOORD0;    // the place in it
    float3 normal : TEXCOORD1;
    float4 tangent : TEXCOORD2;
    float2 uv : TEXCOORD3;
    float2 light : TEXCOORD4;
    float3 corner : TEXCOORD5;
    float4 tint : TEXCOORD6;
};

Between Vert(Corner v)
{
    Between o;
    float3 world = mul(unity_ObjectToWorld, float4(v.position, 1)).xyz;
    o.hall = InHall(world);
    o.clip = mul(unity_MatrixVP, float4(world, 1));
    o.normal = mul((float3x3)unity_ObjectToWorld, v.normal) * (1 + _DodgeballShrink);
    o.tangent = float4(mul((float3x3)unity_ObjectToWorld, v.tangent.xyz) * (1 + _DodgeballShrink), v.tangent.w);
    o.uv = v.uv;
    o.light = v.light;
    o.corner = v.corner.rgb;
    o.tint = float4(v.tint.rgb * v.tint.rgb, v.tint.a * 2);
    return o;
}

// ---- depth only, for effects that ask for it ----

float4 FragDepth(Between i) : SV_Target { return 0; }
float4 FragNormal(Between i) : SV_Target { return float4(normalize(i.normal), 0); }

#endif
