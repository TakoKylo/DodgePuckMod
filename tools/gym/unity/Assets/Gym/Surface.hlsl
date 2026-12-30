// Walls, pads, steel, signs: one picture for colour (alpha: how smooth), one for relief (blue: how open), dirt over both.
//   STACK: small things of all kinds. Every corner says which it is of, and the game draws each thing in one go
//   PAINTED: letters on something, with the colour and the relief of what is under them. SLICED: which is in the stack too
#include "Gym.hlsl"

Texture2D _Marks; SamplerState sampler_Marks;

struct Kind
{
    float scale;        // what to multiply the picture by to get the tint as its average
    float smooth;
    float depth;        // of the relief
    float grime, metal;
    float sheen;        // cloth: bright where you look along it
    float world;        // over 0: relief is laid on by place, one repeat in so many metres
};

#if defined(STACK) || defined(SLICED)
    // Paint, steel, rubber, cloth, wood, vinyl; of the reliefs also felt. All but the wood's colours lie twice across their slice.
    Texture2DArray _Stuffs; SamplerState sampler_Stuffs;
    Texture2DArray _Reliefs; SamplerState sampler_Reliefs;
#else
    Texture2D _Color; SamplerState sampler_Color;
    Texture2D _Relief; SamplerState sampler_Relief;
#endif

#if defined(STACK)
    Texture2D _Small; SamplerState sampler_Small;
    Texture2D _Print; SamplerState sampler_Print;
    Texture2D _Balls; SamplerState sampler_Balls;
    Texture2D _BallsRelief; SamplerState sampler_BallsRelief;

    #define WOOD 4
    #define SMALL 6
    #define PRINT 7
    #define FELT 8
    #define BALLS 9
    #define GLOW 10
    static const Kind Kinds[11] =
    {
        // scale    smooth  depth  grime  metal  sheen  world
        { 1 / 0.6,  1.00,   1.00,  0.50,  0,     0,     0 },        // paint
        { 1 / 0.6,  1.00,   0.60,  0.20,  1,     0,     0 },        // steel
        { 1 / 0.6,  1.00,   1.00,  0.10,  0,     0,     0 },        // rubber
        { 1 / 0.6,  1.00,   1.00,  0.05,  0,     0.10,  0 },        // cloth
        { 1 / 0.6,  1.00,   0.80,  0.12,  0,     0,     0 },        // wood
        { 1 / 0.6,  1.05,   0.80,  0.40,  0,     0,     0 },        // vinyl
        { 1,        0.45,   0.35,  0.05,  0,     0,     0.4 },      // pictures of small things
        { 1,        0.45,   0.50,  0.25,  0,     0,     0.6 },      // posters and signs
        { 1,        0.12,   0.90,  0.20,  0,     0,     0.5 },      // banners
        { 1,        1.00,   1.00,  0.10,  0,     0,     0 },        // balls
        { 1,        0,      0,     0,     0,     0,     0 },        // what shines by itself
    };
#endif

#if defined(PAINTED)
Texture2D _Letters; SamplerState sampler_Letters;

// How much of a pixel a letter covers. The picture holds distances to the letter's edge (0.5 is the edge, 20 pixels the whole
// scale). Small on the screen, one look would cut the strokes out of a picture that is blurred already, and they would come and
// go as the eye moves: so it is looked at in sixteen places within the pixel, no two in the same row or column.
float Covered(float2 uv, float cut)
{
    float2 size; _Letters.GetDimensions(size.x, size.y);
    float2 x = ddx(uv), y = ddy(uv);
    float distance = _Letters.Sample(sampler_Letters, uv).r, width = fwidth(distance);
    float2 pixel = float2(length(x * size), length(y * size));
    float covered = saturate((distance - cut) / max(1e-4, width) + 0.5);
    [branch] if (max(pixel.x, pixel.y) >= 1.5)
    {
        float soft = max(1e-3, max(min(pixel.x, pixel.y), max(pixel.x, pixel.y) / 4) / 4 / 20);
        covered = 0;
        [loop] for (uint n = 0; n < 16; n++)
        {
            float2 at = (float2(n, (n * 7 + 3) % 16) + 0.5) / 16 - 0.5;
            covered += saturate((_Letters.SampleGrad(sampler_Letters, uv + at.x * x + at.y * y, x / 4, y / 4).r - cut) / soft + 0.5) / 16;
        }
    }
    return covered;
}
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
    float3 flat = normalize(i.normal), view = normalize(Eye() - i.hall);
    float2 place; float3 right, up;
    Lay(i.hall, flat, place, right, up);
    // Dirt in two sizes that never line up
    float3 fine = _Marks.Sample(sampler_Marks, place / 2.9).rgb, wide = _Marks.Sample(sampler_Marks, place.yx / 9.7 + 0.37).rgb;

    float4 color;
    float3 relief, tint = i.tint.rgb;
    float gloss = i.tint.a, alpha = 1, behind = 0;
    #if defined(STACK)
        int k = (int)round(i.stuff);
        Kind kind = Kinds[k];
        float2 uv = i.uv, x = ddx(uv), y = ddy(uv), laid = kind.world > 0 ? place / kind.world : uv;
        relief = _Reliefs.Sample(sampler_Reliefs, float3(laid, k < SMALL ? k : k == FELT ? 6 : 0)).rgb;
        [branch] if (k == GLOW)
        {
            // As in Glow.shader: a little darker towards its edge, so that a ball looks round
            return float4(Burning(tint, uv.y * Moment(round(gloss * 127.5), uv.x)) * (0.72 + 0.28 * sqrt(saturate(dot(flat, view)))), 1);
        }
        [branch] if (k < SMALL) { float often = k == WOOD ? 1 : 0.5; color = _Stuffs.SampleGrad(sampler_Stuffs, float3(uv * often, k), x * often, y * often); }
        else if (k == BALLS) { color = _Balls.SampleGrad(sampler_Balls, uv, x, y); relief = _BallsRelief.SampleGrad(sampler_BallsRelief, uv, x, y).rgb; }
        else
        {
            [branch] if (k == SMALL) color = _Small.SampleGrad(sampler_Small, uv, x, y); else color = _Print.SampleGrad(sampler_Print, uv, x, y);
            color.a = 1;
            behind = step(gloss, 0.02);         // without gloss: a lamp of its own behind it
            gloss = max(1, gloss);
        }
    #elif defined(PAINTED)
        // Letters as distances to their edge (0.5). The tint's alpha is where to cut: lower is fatter.
        Kind kind = { _Scale, _Smooth, _Depth, _Grime, 0, 0, _World };
        alpha = Covered(i.uv, gloss);
        gloss = 1;
        #if defined(SLICED)
            color = _Stuffs.Sample(sampler_Stuffs, float3(place / _World * 0.5, _Slice)); relief = _Reliefs.Sample(sampler_Reliefs, float3(place / _World, _Slice)).rgb;
        #else
            color = _Color.Sample(sampler_Color, place / _World); relief = _Relief.Sample(sampler_Relief, place / _World).rgb;
        #endif
        // Old paint: thin where the wall sticks out, gone here and there
        alpha *= 0.93 - 0.35 * saturate(fine.r * wide.g * 1.6) * _Grime;
    #else
        Kind kind = { _Scale, _Smooth, _Depth, _Grime, 0, 0, 0 };
        color = _Color.Sample(sampler_Color, i.uv); relief = _Relief.Sample(sampler_Relief, i.uv).rgb;
    #endif

    float3 t = normalize(i.tangent.xyz), b = cross(flat, t) * i.tangent.w;
    if (kind.world > 0) { t = right; b = up; }
    float2 slope = (relief.xy * 2 - 1.004) * kind.depth;
    float3 n = normalize(t * slope.x + b * slope.y + flat * sqrt(max(0.05, 1 - dot(slope, slope))));

    float dirt = saturate(fine.g * 0.55 + wide.b * 0.75 - 0.35);
    // More of it low on the walls, where shoes and mops reach
    dirt = saturate(dirt + saturate(1 - i.hall.y / 0.45) * (1 - abs(flat.y)) * (0.15 + 0.9 * fine.g * wide.g)) * kind.grime;
    float3 albedo = color.rgb * kind.scale * tint;
    albedo = lerp(albedo, albedo * float3(0.74, 0.69, 0.62), dirt);
    float smooth = saturate(color.a * kind.smooth * gloss - 0.35 * dirt - 0.12 * fine.r * kind.grime);

    float3 toward;
    float3 light = Baked(i.light, i.corner, n, flat, toward);
    float open = lerp(1, relief.b, 0.9);
    float down = saturate(flat.y * 4 - 1);
    light *= open;
    [branch] if (down > 0) light *= lerp(1, Shadow(InWorld(i.hall)), 0.62 * down);

    float nv = saturate(dot(n, view)), rough = 1 - smooth, a = max(0.02, rough * rough), k1 = 1 - nv, k2 = k1 * k1, k5 = k2 * k2 * k1;
    float3 f0 = lerp(float3(0.04, 0.04, 0.04), albedo, kind.metal);
    float3 mirror = (f0 + (max(smooth.xxx, f0) - f0) * k5) * open;
    float reached = saturate(Luma(light) * lerp(1.6, 3.2, kind.metal));       // what no light gets to mirrors little
    float3 r = reflect(-view, n);
    r = normalize(r + flat * max(0, -dot(r, flat)) * 1.02);
    if (behind > 0.5) return float4(Shown(albedo * 1.25 + Mirror(i.hall + flat * 0.02, r, 0.03) * (0.03 + 0.4 * k5)), 1);     // under a pane
    float3 shine = Mirror(i.hall + flat * 0.02, r, a * 2.2);
    [branch] if (a < 0.45 && r.y > 0.01) shine += Lamps(i.hall, n, view, a) * (_LampPower * saturate((0.45 - a) * 8) * float3(1, 0.97, 0.9));       // on what is dull they don't show
    // The rest of the lamps' light, from where most of it comes
    float3 l = normalize(toward + flat * 0.05);
    float nh = saturate(dot(n, normalize(l + view))), under = nh * nh * (a * a - 1) + 1;
    shine += light * (length(toward) * min(6, a * a / (under * under)) * 0.25);

    float3 seen = albedo * light * (1 - kind.metal) * (1 - mirror) + shine * mirror * reached;
    // Bare metal in even light is not black: it mirrors the light it stands in
    seen += albedo * light * (kind.metal * 0.22);
    seen += light * tint * (kind.sheen * k2 * k1 * 1.4);
    return float4(Shown(seen), alpha);
}
