// All that is solid outside. Its light is in the corners, its reflections are of the evening sky. What grows (LEAF) is cut out
// of its picture. STACK: small things of several kinds in one go, as in the hall (Surface.hlsl).
Shader "Dodgeball/Outside"
{
    Properties
    {
        _Color ("Colour", 2D) = "gray" {}
        _Relief ("Relief", 2D) = "bump" {}
        _Stuffs ("Stack of colours", 2DArray) = "" {}
        _Reliefs ("Stack of reliefs", 2DArray) = "" {}
        _Marks ("Marks", 2D) = "gray" {}
        _Scale ("Scale", Float) = 1
        _Smooth ("Smooth", Float) = 1
        _Depth ("Depth", Float) = 1
        _Sides ("Sides", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Sides]
        HLSLINCLUDE
        #pragma target 4.5
        #define OWN float _Scale, _Smooth, _Depth;
        #include "Gym.hlsl"
        #include "Evening.hlsl"
        #if defined(STACK)
            Texture2DArray _Stuffs; SamplerState sampler_Stuffs;
            Texture2DArray _Reliefs; SamplerState sampler_Reliefs;
        #else
            Texture2D _Color; SamplerState sampler_Color;
            Texture2D _Relief; SamplerState sampler_Relief;
        #endif
        Texture2D _Marks; SamplerState sampler_Marks;

        #if defined(LEAF)
            // Which of a pixel's samples it covers. Where there is one to a pixel only the first counts: a plain cut.
            uint Cover(float alpha)
            {
                float a = saturate((alpha - 0.5) / max(1e-3, fwidth(alpha)) + 0.5);
                return (a > 0.5 ? 1 : 0) | (a > 0.25 ? 2 : 0) | (a > 0.75 ? 4 : 0) | (a > 0.125 ? 8 : 0) | (a > 0.375 ? 16 : 0) | (a > 0.625 ? 32 : 0) | (a > 0.875 ? 64 : 0) | (a > 0.94 ? 128 : 0);
            }
        #endif
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _ LEAF STACK

            // The lamps over the car park: Outside.Street in the builder
            float3 Masts(float3 p, float3 n, float3 view, float a)
            {
                float3 sum = 0;
                [loop] for (int k = 0; k < 8; k++)
                {
                    float3 to = float3(50.5 + (k & 1 ? 2.25 : -2.25), 8.3, (k >> 1) == 0 ? -44 : (k >> 1) == 1 ? -15 : (k >> 1) == 2 ? 15 : 44) - p;
                    float far2 = dot(to, to); float3 l = to / sqrt(far2);
                    float nh = saturate(dot(n, normalize(l + view))), under = nh * nh * (a * a - 1) + 1;
                    sum += min(9, a * a / (under * under)) * saturate(dot(n, l) * 4) * smoothstep(0.10, 0.5, l.y) / far2;
                }
                return float3(1, 0.56, 0.18) * 1.6 * 26 * sum;
            }

            #if defined(LEAF)
            float4 Frag(Between i, out uint covers : SV_Coverage) : SV_Target
            #else
            float4 Frag(Between i) : SV_Target
            #endif
            {
                float3 away = i.hall - Eye(); float far = length(away); float3 view = -away / max(1e-3, far), flat = normalize(i.normal);
                #if defined(STACK)
                    int k0 = (int)round(i.stuff);
                    float4 color = _Stuffs.Sample(sampler_Stuffs, float3(i.uv * (k0 == 4 ? 1 : 0.5), k0));
                    float3 relief = _Reliefs.Sample(sampler_Reliefs, float3(i.uv, k0)).rgb;
                    float depth = k0 == 1 ? 0.6 : k0 == 4 ? 0.8 : 1;
                #else
                    float4 color = _Color.Sample(sampler_Color, i.uv);
                    float3 relief = _Relief.Sample(sampler_Relief, i.uv).rgb;
                    float depth = _Depth;
                #endif
                float3 albedo = color.rgb * _Scale * i.tint.rgb, seen;
                #if defined(LEAF)
                    covers = Cover(color.a);
                    if (covers == 0) discard;
                    seen = albedo * i.corner;
                #else
                    float2 slope = (relief.xy * 2 - 1.004) * depth * saturate(1.3 - far / 160);
                    float3 t = normalize(i.tangent.xyz), b = cross(flat, t) * i.tangent.w, n = normalize(t * slope.x + b * slope.y + flat * sqrt(max(0.05, 1 - dot(slope, slope))));
                    float open = lerp(1, relief.b, 0.85), smooth = saturate(color.a * _Smooth * i.tint.a);
                    float3 light = i.corner * open * (max(0.2, dot(n, LastSun) + 0.75) / max(0.2, dot(flat, LastSun) + 0.75));
                    float2 place = abs(flat.y) > 0.5 ? i.hall.xz : float2(i.hall.x + i.hall.z, i.hall.y);
                    albedo *= 0.90 + 0.20 * _Marks.Sample(sampler_Marks, place / 13.7).b;
                    float nv = saturate(dot(n, view)), k = 1 - nv, k2 = k * k, rough = 1 - smooth, a = max(0.03, rough * rough), mirror = (0.04 + (max(smooth, 0.04) - 0.04) * k2 * k2 * k) * open;
                    float3 r = reflect(-view, n), around = r.y > 0 ? Air(r) : float3(0.055, 0.066, 0.092);
                    around = lerp(around, float3(0.07, 0.085, 0.125), rough * rough * 0.8);
                    [branch] if (smooth > 0.35) around += Masts(i.hall, n, view, a) * saturate(smooth * 4 - 1.4) * saturate(Luma(i.corner) * 6);
                    seen = albedo * light * (1 - mirror) + around * mirror;
                #endif
                return float4(Shown(Hazy(seen, -view, far)), 1);
            }
            ENDHLSL
        }
        // Without the passes for depth only: nothing the game does with those (shadows in corners, players behind something) reaches out here
    }
}
