// Walls, pads, steel, signs: one picture for colour (alpha: how smooth), one for relief (blue: how open), dirt over both.
#include "Gym.hlsl"

Texture2D _Color; SamplerState sampler_Color;
Texture2D _Relief; SamplerState sampler_Relief;
Texture2D _Marks; SamplerState sampler_Marks;
float _Scale;           // what to multiply the picture by to get the tint as its average
float _Smooth;
float _Depth;           // of the relief
float _Grime;
float _World;           // over 0: relief is laid on by place, one repeat in so many metres
#if defined(PAINTED)
Texture2D _Letters; SamplerState sampler_Letters;
float4 _Letters_TexelSize;
#endif

/// Looking straight at the side a surface faces: the same as Model.Project
void Lay(float3 p, float3 n, out float2 uv, out float3 right, out float3 up)
{
    float3 a = abs(n);
    if (a.y >= a.x && a.y >= a.z) { uv = p.xz; right = float3(1, 0, 0); up = float3(0, 0, 1); }
    else if (a.x >= a.z) { float s = n.x > 0 ? 1 : -1; uv = float2(p.z * s, p.y); right = float3(0, 0, s); up = float3(0, 1, 0); }
    else { float s = n.z > 0 ? -1 : 1; uv = float2(p.x * s, p.y); right = float3(s, 0, 0); up = float3(0, 1, 0); }
}

float4 Frag(Between i) : SV_Target
{
    float3 flat = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
    float2 place; float3 right, up;
    Lay(i.world, flat, place, right, up);

    float4 color;
    float alpha = 1;
    float3 tint = i.tint.rgb;
    float gloss = i.tint.a, lit = 1;
    #if defined(PAINTED)
        // Letters as distances to their edge (0.5). The tint's alpha is where to cut: lower is fatter.
        float distance = _Letters.Sample(sampler_Letters, i.uv).r;
        float across = max(1e-4, fwidth(distance));
        alpha = saturate((distance - i.tint.a) / across + 0.5);
        gloss = 1;
        color = _Color.Sample(sampler_Color, place / _World);
    #else
        color = _Color.Sample(sampler_Color, i.uv);
    #endif
    #if defined(PICTURE)
        lit = step(0.02, i.tint.a);     // without gloss: a lamp of its own
        gloss = max(1, gloss);
        color.a = 1;
    #endif

    float3 relief;
    float3 t, b;
    if (_World > 0) { relief = _Relief.Sample(sampler_Relief, place / _World).rgb; t = right; b = up; }
    else { relief = _Relief.Sample(sampler_Relief, i.uv).rgb; t = normalize(i.tangent.xyz); b = cross(flat, t) * i.tangent.w; }
    float2 slope = (relief.xy * 2 - 1.004) * _Depth;
    float3 n = normalize(t * slope.x + b * slope.y + flat * sqrt(max(0.05, 1 - dot(slope, slope))));

    // Dirt in two sizes that never line up
    float3 fine = _Marks.Sample(sampler_Marks, place / 2.9).rgb, wide = _Marks.Sample(sampler_Marks, place.yx / 9.7 + 0.37).rgb;
    float dirt = saturate(fine.g * 0.55 + wide.b * 0.75 - 0.35);
    // More of it low on the walls, where shoes and mops reach
    dirt = saturate(dirt + saturate(1 - i.world.y / 0.45) * (1 - abs(flat.y)) * (0.15 + 0.9 * fine.g * wide.g)) * _Grime;
    float3 albedo = color.rgb * _Scale * tint;
    albedo = lerp(albedo, albedo * float3(0.74, 0.69, 0.62), dirt);
    float smooth = saturate(color.a * _Smooth * gloss - 0.35 * dirt - 0.12 * fine.r * _Grime);

    #if defined(PAINTED)
        // Old paint: thin where the wall sticks out, gone here and there
        alpha *= 0.93 - 0.35 * saturate(fine.r * wide.g * 1.6) * _Grime;
    #endif

    float3 toward;
    float3 light = Baked(i.light, i.corner, n, flat, toward);
    float open = lerp(1, relief.b, 0.9);
    float down = saturate(flat.y * 4 - 1);
    light *= open;
    [branch] if (down > 0) light *= lerp(1, Shadow(i.world), 0.62 * down);
    if (lit < 0.5) light = 1.25;

    float nv = saturate(dot(n, view)), rough = 1 - smooth, a = max(0.02, rough * rough);
    float mirror = Fresnel(nv, smooth) * open;
    float reached = saturate(Luma(light) * 1.6);       // what no light gets to mirrors little
    float3 r = reflect(-view, n);
    float3 shine = Mirror(i.world + flat * 0.02, r, a * 2.2);
    [branch] if (a < 0.45 && r.y > 0.01) shine += Lamps(i.world, n, view, a) * (saturate((0.45 - a) * 8) * float3(1, 0.97, 0.9));       // on what is dull they don't show
    // The rest of the lamps' light, from where most of it comes
    float3 l = normalize(toward + flat * 0.05);
    float nh = saturate(dot(n, normalize(l + view))), under = nh * nh * (a * a - 1) + 1;
    shine += light * (length(toward) * min(6, a * a / (under * under)) * 0.25);

    return float4(Shown(albedo * light * (1 - mirror) + shine * mirror * reached), alpha);
}
