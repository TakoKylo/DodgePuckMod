// Snow in the air, in front of the windows: every flake falls down its own column of air, again and again.
Shader "Dodgeball/Flakes"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-60" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertFlake
            #pragma fragment Frag
            #include "Gym.hlsl"
            float4 _ScreenParams;
            float4x4 unity_CameraProjection;
            struct Out { float4 clip : SV_POSITION; float2 at : TEXCOORD0; float4 color : TEXCOORD1; };
            Out VertFlake(Corner v)
            {
                Out o;
                const float high = 15.5;
                float size = v.corner.x, speed = v.corner.y, phase = v.corner.z * 6.28;
                float3 p = InHall(mul(unity_ObjectToWorld, float4(v.position, 1)).xyz);
                float down = frac(p.y / high + _Time.y * speed / high);
                p.y = high * (1 - down) - 0.2;
                // The wind takes them along the hall, and they sway on their way
                p.z += down * high * (0.62 + 0.25 * sin(phase * 3)) - 5;
                p.x += 0.20 * sin(_Time.y * (0.7 + 0.5 * v.corner.z) + phase);
                p.z += 0.26 * sin(_Time.y * (0.9 - 0.4 * v.corner.z) + phase * 2);
                // The equipment room sticks out of the hall: Outside.AX and so on in the builder
                bool under = p.x > 33 && p.x < 38.45 && p.z > -43.45 && p.z < -34.35 && p.y < 3.95;
                p = InWorld(p);
                float3 to = _WorldSpaceCameraPos - p; float away = length(to);
                float3 d = to / max(1e-3, away), right = normalize(cross(float3(0, 1, 0), d) + float3(1e-5, 0, 0)), up = cross(d, right);
                // Never smaller than a pixel, but thinner then: so they don't sparkle
                float pixel = away * 2 / max(1, _ScreenParams.y * abs(unity_CameraProjection._m11)), wide = max(size, pixel * 0.80), there = size / wide;
                there = there * there * smoothstep(0.25, 1.2, away) * saturate((1 - down) * 20) * saturate(down * 20);
                o.at = v.uv;
                o.color = float4(Shown(v.tint.rgb * v.tint.rgb), 0.9 * there);
                o.clip = there < 0.004 || under ? float4(2, 2, 2, 1) : mul(unity_MatrixVP, float4(p + (right * v.uv.x + up * v.uv.y) * wide, 1));
                return o;
            }
            float4 Frag(Out i) : SV_Target
            {
                float r = saturate(1 - dot(i.at, i.at));
                return float4(i.color.rgb, i.color.a * saturate(r * 1.6));
            }
            ENDHLSL
        }
    }
}
