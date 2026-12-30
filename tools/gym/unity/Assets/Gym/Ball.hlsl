// The ball: its skin and relief are cube maps seen from its middle, its light is what the builder worked out for the hall.
#define _Mirror _DodgeballMirror        // set for all balls at once, when the gym goes up
#include "Gym.hlsl"

TextureCube _Skin; SamplerState sampler_Skin;           // colour; how smooth
TextureCube _Relief; SamplerState sampler_Relief;       // slopes as the ball sees them; how open
Texture2D _Ink; SamplerState sampler_Ink;
float _Word, _Age, _BackLine, _LampPower;
float _DodgeballHall;       // 1 with the gym around it, 0 in the plain arena

#define STEEPEST 0.8        // the same as in Ball.cs

struct FromMesh { float3 position : POSITION; };
struct OnBall
{
    float4 clip : SV_POSITION;
    float3 world : TEXCOORD0;
    float3 own : TEXCOORD1;
    float lit : TEXCOORD2;      // 0 in somebody's shadow
};

float Floor() { return InWorld(float3(0, 0.03, 0)).y - 0.002; }        // how high things lie on it: the same as in Arena.cs
float3 Centre() { return float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23); }
float Size() { return length(float3(unity_ObjectToWorld._m00, unity_ObjectToWorld._m10, unity_ObjectToWorld._m20)); }     // the mesh is 1 in radius
float3 Turned(float3 own) { return normalize(mul((float3x3)unity_ObjectToWorld, own)); }

OnBall VertBall(FromMesh v)
{
    OnBall o;
    o.world = mul(unity_ObjectToWorld, float4(v.position, 1)).xyz;
    o.clip = mul(unity_MatrixVP, float4(o.world, 1));
    o.own = v.position;
    // The light comes from straight above: looked up over the ball, so that its own shadow isn't in it
    o.lit = Shadow(float3(o.world.x, Centre().y + Size() + 0.07, o.world.z));
    return o;
}

/// The light from all around, by the way a spot faces. Over the painted ends the floor gives back less.
float3 Around(float3 n, float3 p, float lit)
{
    // (What comes back from the wood is taken down: with all of it a red ball is as bright below as on top.)
    float3 up = float3(1.02, 0.91, 0.80), side = float3(0.60, 0.48, 0.38), down = float3(0.38, 0.25, 0.15);
    if (_DodgeballHall < 0.5) { up = 0.95; side = float3(0.62, 0.63, 0.65); down = float3(0.52, 0.54, 0.57); }     // over ice
    else
    {
        float painted = saturate((abs(p.z) - _BackLine) / 3.5 + 0.5);
        bool blue = p.z > 0;
        up = lerp(up, blue ? float3(0.95, 0.88, 0.81) : float3(0.98, 0.87, 0.78), painted);
        side = lerp(side, blue ? float3(0.42, 0.40, 0.41) : float3(0.48, 0.38, 0.34), painted);
        down = lerp(down, blue ? float3(0.12, 0.14, 0.23) : float3(0.33, 0.13, 0.11), painted);
    }
    float3 s = n * n;
    return (n.y > 0 ? up * lerp(0.42, 1, lit) : down * lerp(0.75, 1, lit)) * s.y + side * lerp(0.8, 1, lit) * (s.x + s.z);
}

float4 FragBall(OnBall i) : SV_Target
{
    float3 d = normalize(i.own), flat = Turned(d), view = normalize(_WorldSpaceCameraPos - i.world);
    float4 skin = _Skin.Sample(sampler_Skin, d), relief = _Relief.Sample(sampler_Relief, d);
    float3 slope = (relief.xyz * 2 - 1.004) * STEEPEST;
    float3 n = Turned(d - slope);
    float open = relief.a, smooth = skin.a;
    float3 albedo = skin.rgb;

    // An older ball is paler, a newer one deeper red
    float age = _Age * 2 - 1;
    albedo = lerp(albedo, albedo * float3(1.12, 1.45, 1.4) + float3(0.012, 0.012, 0.01), saturate(age) * 0.7);
    albedo *= 1 - 0.16 * saturate(-age);

    // What somebody wrote on it, on top of the ribs only
    const float3 middle = float3(0.9563, 0.2924, 0), written = float3(-0.2924, 0.9563, 0), along = float3(0, 0, 1);      // 17 degrees up; to the right as one reads
    float2 at = float2(dot(d, along), dot(d, written)) / float2(0.8, 0.4);
    float2 cell = float2(fmod(_Word, 2), floor(_Word / 2));
    float2 uv = float2((cell.x + 0.5 + at.x) / 2, 1 - (cell.y + 0.5 - at.y) / 4);
    float ink = _Ink.SampleGrad(sampler_Ink, uv, ddx(at) / float2(2, 4), ddy(at) / float2(2, 4)).r * step(max(abs(at.x), abs(at.y)), 0.49) * step(0, dot(d, middle));
    ink = smoothstep(0.25, 0.7, ink) * saturate((open - 0.5) * 3.2) * (0.92 - 0.4 * saturate(1 - smooth * 1.9));
    albedo = lerp(albedo, float3(0.012, 0.011, 0.016), ink * 0.9);

    // Close to the floor the ball stands in its own light
    float size = Size(), gap = max(0, Centre().y - size - Floor()), low = saturate(0.32 - flat.y * 0.78);
    float hidden = exp(-gap / (0.7 * size)) * low * (0.35 + 0.65 * low);

    float3 place = InHall(i.world);
    float3 light = Around(n, place, i.lit) * lerp(0.3, 1, open) * (1 - 0.93 * hidden);

    float nv = saturate(dot(n, view)), rough = 1 - smooth, a = max(0.03, rough * rough);
    float mirror = Fresnel(nv, smooth) * open * open;
    float3 r = reflect(-view, n), shine;
    float under = 1 - hidden * saturate(0.5 - r.y * 1.5);
    [branch] if (_DodgeballHall > 0.5) shine = Mirror(place, r, a * 2.2) * under;
    else shine = lerp(float3(0.5, 0.52, 0.56), 0.3, saturate(r.y * 2 + 0.5)) * under;
    [branch] if (r.y > 0.01) shine += Lamps(place, n, view, a) * (_LampPower * float3(1, 0.97, 0.9)) * lerp(0.35, 1, i.lit);
    return float4(Shown(albedo * light * (1 - mirror) + shine * mirror), 1);
}

// ---- what it keeps from the floor: exactly what a ball hides of the light from all around ----

struct Spot { float4 clip : SV_POSITION; float2 off : TEXCOORD0; nointerpolation float2 ball : TEXCOORD1; };

#define REACH 3.2       // in sizes of the ball

Spot VertSpot(FromMesh v)
{
    // The mesh is a flat disc of radius 1; it lies on the floor however the ball is turned
    float3 centre = Centre(); float size = Size(), ground = Floor();
    float2 at = v.position.xz * REACH * size;
    Spot o;
    o.off = at;
    o.ball = float2(size, max(size * 0.6, centre.y - ground));
    o.clip = mul(unity_MatrixVP, float4(centre.x + at.x, ground + 0.004, centre.z + at.y, 1));
    if (centre.y < ground || centre.y > ground + 6 * size) o.clip = 0;
    return o;
}

float4 FragSpot(Spot i) : SV_Target
{
    float size = i.ball.x, high = i.ball.y, away = dot(i.off, i.off);
    float hides = size * size * high * pow(away + high * high, -1.5);
    float edge = saturate(1 - sqrt(away) / (REACH * size));
    hides *= smoothstep(0, 0.35, edge);
    // The ball gives back a little of its red
    return float4(1 - hides * float3(0.76, 0.95, 0.96), 1);
}

// ---- its shadow, and depth for effects that ask for it ----

float4 _ShadowBias;
float3 _LightDirection;

float4 VertShadow(FromMesh v) : SV_POSITION
{
    float3 p = mul(unity_ObjectToWorld, float4(v.position, 1)).xyz, n = Turned(v.position);
    p += _LightDirection * _ShadowBias.x + n * ((1 - saturate(dot(_LightDirection, n))) * _ShadowBias.y);
    float4 clip = mul(unity_MatrixVP, float4(p, 1));
    #if defined(UNITY_REVERSED_Z)
        clip.z = min(clip.z, clip.w);
    #else
        clip.z = max(clip.z, 0);
    #endif
    return clip;
}

struct Plain { float4 clip : SV_POSITION; float3 facing : TEXCOORD0; };

Plain VertPlain(FromMesh v)
{
    Plain o;
    o.clip = mul(unity_MatrixVP, mul(unity_ObjectToWorld, float4(v.position, 1)));
    o.facing = Turned(v.position);
    return o;
}

float4 FragNothing() : SV_Target { return 0; }
float4 FragFacing(Plain i) : SV_Target { return float4(normalize(i.facing), 0); }
