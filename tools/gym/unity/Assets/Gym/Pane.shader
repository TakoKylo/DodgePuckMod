// Glass: thin, a little dusty, mirroring the hall. On the windows (alpha of the tint over 1.5) with ice flowers that grow in from
// the edges: each window pane is a piece of its own, its corners in metres from its middle, half its size in the tint.
Shader "Dodgeball/Pane"
{
    Properties
    {
        _Mirror ("Mirror", Cube) = "" {}
        _Marks ("Marks", 2D) = "gray" {}
        _Frost ("Frost", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Gym.hlsl"
            Texture2D _Marks; SamplerState sampler_Marks;
            Texture2D _Frost; SamplerState sampler_Frost;
            /// Ice that has grown from an edge: how far along it, how far from it (1: as far as it reaches)
            float Grown(float along, float from) { return _Frost.Sample(sampler_Frost, float2(along, saturate(from))).r * step(from, 1); }
            float4 Frag(Between i) : SV_Target
            {
                float3 view = normalize(Eye() - i.hall), n = normalize(i.normal);
                n = dot(n, view) < 0 ? -n : n;
                float nv = dot(n, view), k = 1 - nv, k2 = k * k, mirror = 0.05 + 0.95 * k2 * k2 * k;
                float2 place = abs(n.y) > 0.5 ? i.hall.xz : float2(i.hall.x + i.hall.z, i.hall.y);
                float dust = _Marks.Sample(sampler_Marks, place / 2.3).g;
                float3 r = reflect(-view, n), color = Shown((Mirror(i.hall, r, 0.006) + LampGleams(i.hall, r) * 0.06) * mirror) + dust * 0.006;
                float alpha = saturate(mirror * 0.9 + 0.03 + dust * 0.03);
                float2 size = i.tint.rg * 2, q = i.uv; float seed = i.tint.b * 7.3, wander = 0.72 + 0.62 * _Marks.Sample(sampler_Marks, place / 4.1 + 0.2).b;
                float low = 1 - Grown(q.x / 0.70 + seed, (size.y + q.y) / (0.36 * wander)), high = 1 - Grown(q.x / 0.70 + seed * 1.7, (size.y - q.y) / (0.13 * wander));
                float left = 1 - Grown(q.y / 0.70 + seed * 2.3, (size.x + q.x) / (0.21 * wander)), right = 1 - Grown(0.5 - q.y / 0.70 + seed * 3.1, (size.x - q.x) / (0.21 * wander));
                float ice = saturate(1 - low * high * left * right) * saturate(i.tint.a * 2 - 3);
                color = lerp(color, Shown(float3(0.80, 0.89, 1.0) * (i.corner * (0.55 + 0.5 * ice) + 0.035)), ice * 0.92); alpha = lerp(alpha, 1, ice * 0.92);
                return float4(color, alpha);
            }
            ENDHLSL
        }
    }
}
