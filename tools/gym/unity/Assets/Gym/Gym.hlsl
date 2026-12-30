// What the gym's shaders share. Written without the render pipeline's own files, only against what it sets.
#ifndef DODGEBALL_GYM
#define DODGEBALL_GYM

// What the game sets for each thing it draws, and what a material sets, lie in blocks with these names: only so can its
// renderer draw many things in a row without setting everything up again (the "SRP Batcher"). A shader lists all the numbers
// of its material in OWN, the same for each of its passes. The ball's shaders do without.
cbuffer UnityPerDraw
{
    float4x4 unity_ObjectToWorld;
    float4x4 unity_WorldToObject;
    float4 unity_LODFade;
    float4 unity_WorldTransformParams;
};
#if defined(OWN)
cbuffer UnityPerMaterial { OWN };
#endif

float4x4 unity_MatrixVP;
float3 _WorldSpaceCameraPos;
float4 _Time;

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

// ---- small things ----

float Luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }

/// The game shows colours as they are, up to 1. What is brighter bends into it.
float3 Shown(float3 c)
{
    c = max(c, 0);
    float3 over = max(c - 0.7, 0);
    return min(c, 0.7) + 0.3 * (1 - exp(-over / 0.3));
}

/// Something that shines: very bright colours get whiter in the middle, as a camera sees them
float3 Burning(float3 color, float strength)
{
    float3 c = color * strength;
    float over = max(0, max(c.r, max(c.g, c.b)) - 0.85);
    return Shown(c + over * 0.55 * strength * 0.5);
}

/// How bright a lamp is at this moment: Shine in the builder
float Moment(float kind, float phase)
{
    if (kind < 0.5) return 1;
    return frac(_Time.y * 0.72 + phase) < 0.5 ? 1 : 0.12;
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
    toward = _Toward.SampleLevel(sampler_LinearClamp, uv, 0).rgb * 2 - 1.004;
    float3 light = _Light.SampleLevel(sampler_LinearClamp, uv, 0).rgb * corner;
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

/// The lamps in something shiny, for a power of 1. a: how rough, squared
#ifndef LAMP_ROWS
#define LAMP_ROWS 3
#endif
float Lamps(float3 p, float3 n, float3 v, float a)
{
    float3 r = reflect(-v, n);
    if (r.y < 0.01) return 0;
    // Written for few steps: a floor asks sixteen lamps at every pixel. With l to the lamp and v to the eye, both of length 1, the
    // direction halfway needn't be worked out: (l + v)(l + v) is 2 + 2 l v, and n (l + v) is n l + n v
    float facing = dot(n, v), nv = max(0.03, facing), w = nv * nv, less = 1 - a * a, power = a * a * LAMP_RADIUS * LAMP_RADIUS / (4 * nv), sum = 0;
    [unroll] for (int k = 0; k < 2; k++)
    {
        float up = LampPlace[k].y - p.y;
        float2 way = r.xz * (up / r.y);        // to where the mirrored line of sight is as high as the lamps
        float reach = max(1e-3, length(way));
        float2 d = way / reach;
        float ny = n.y * up, vy = v.y * up, up2 = up * up, much = power * max(0, up), over = 1 / (d.x * d.x + w * d.y * d.y + 1e-5);
        [unroll] for (int side = -1; side <= 1; side += 2)
        {
            // The lamp of this column that lies best. A streak is long towards the eye and narrow across, so across counts more.
            float x = side * LampPlace[k].x - p.x;
            float row = (p.z + (x * d.x * d.y * (1 - w) + w * d.y * reach) * over - LAMP_FIRST_Z) / LAMP_STEP, first = floor(row + (LAMP_ROWS & 1) * 0.5) - (LAMP_ROWS - 1) / 2;
            float offX = way.x - x, offX2 = offX * offX + 1e-6;
            [unroll] for (int j = 0; j < LAMP_ROWS; j++)
            {
                float number = first + j;
                float weight = saturate((LAMP_ROWS * 0.5 - abs(number - row)) * 2) * step(0, number) * step(number, 9);
                float z = LAMP_FIRST_Z + number * LAMP_STEP - p.z, offZ = way.y - z;
                float onto = min(1, LAMP_RADIUS * rsqrt(offX2 + offZ * offZ));
                float lx = x + offX * onto, lz = z + offZ * onto;      // its nearest point
                float near = rsqrt(up2 + lx * lx + lz * lz);
                float nh = (ny + n.x * lx + n.z * lz) * near + facing, hh = 2 + 2 * (vy + v.x * lx + v.z * lz) * near, t = hh / (hh - nh * nh * less);
                sum += weight * min(1, much * near * near * near * t * t);
            }
        }
    }
    return sum * saturate(r.y * 25);
}

/// The same lamps in the windows, a soft gleam each. With their faces sharp they look as if they hung in the sky outside
float3 LampGleams(float3 p, float3 r)
{
    if (r.y < 0.02) return 0;
    float sum = 0;
    [unroll] for (int k = 0; k < 4; k++)
    {
        float2 place = LampPlace[k >> 1] * float2(k & 1 ? 1 : -1, 1);
        float t = max(0, place.y - p.y) / r.y;
        float2 at = p.xz + r.xz * t;
        float first = clamp(floor((at.y - LAMP_FIRST_Z) / LAMP_STEP), 0, 8);
        [unroll] for (int i = 0; i < 2; i++)
        {
            float2 off = (at - float2(place.x, LAMP_FIRST_Z + (first + i) * LAMP_STEP)) / LAMP_RADIUS;
            sum += t > 0.4 ? exp(-0.9 * dot(off, off)) : 0;
        }
    }
    return float3(30.0, 29.2, 27.6) * (sum * smoothstep(0.05, 0.30, r.y));
}

float Fresnel(float nv, float smooth) { float k = 1 - saturate(nv), k2 = k * k; return 0.04 + (max(smooth, 0.04) - 0.04) * k2 * k2 * k; }

// ---- vertices ----

struct Corner
{
    float3 position : POSITION;
    float4 normal : NORMAL;     // and what it is made of: Export.Stuffs in the builder
    float4 tangent : TANGENT;
    float4 tint : COLOR;        // square root of the colour; gloss / 2
    float2 uv : TEXCOORD0;
    float2 light : TEXCOORD1;
    float4 corner : TEXCOORD2;  // light kept in the corners
};

struct Between
{
    float4 clip : SV_POSITION;
    // centroid: at the edge of something thin the others would run away from it, and sparkle
    centroid float3 hall : TEXCOORD0;    // the place in it
    centroid float3 normal : TEXCOORD1;
    float4 tangent : TEXCOORD2;
    float2 uv : TEXCOORD3;
    centroid float2 light : TEXCOORD4;
    centroid float3 corner : TEXCOORD5;
    float4 tint : TEXCOORD6;
    nointerpolation float stuff : TEXCOORD7;
};

Between Vert(Corner v)
{
    Between o;
    float3 world = mul(unity_ObjectToWorld, float4(v.position, 1)).xyz;
    o.hall = InHall(world);
    o.clip = mul(unity_MatrixVP, float4(world, 1));
    o.normal = mul((float3x3)unity_ObjectToWorld, v.normal.xyz) * (1 + _DodgeballShrink);
    o.tangent = float4(mul((float3x3)unity_ObjectToWorld, v.tangent.xyz) * (1 + _DodgeballShrink), v.tangent.w);
    o.uv = v.uv;
    o.light = v.light;
    o.corner = v.corner.rgb;
    o.tint = float4(v.tint.rgb * v.tint.rgb, v.tint.a * 2);
    o.stuff = v.normal.w * 127;
    return o;
}

// ---- depth only, for effects that ask for it ----

float4 FragDepth(Between i) : SV_Target { return 0; }
float4 FragNormal(Between i) : SV_Target { return float4(normalize(i.normal), 0); }

#endif
