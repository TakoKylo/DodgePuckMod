// The evening sky behind the windows: always as far away as anything can be, and drawn after all that is solid, because the
// game draws its own sky (a bright day, most of the year) only then.
Shader "Dodgeball/Sky"
{
    Properties { _Marks ("Marks", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-100" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One Zero
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertSky
            #pragma fragment Frag
            #include "Gym.hlsl"
            #include "Evening.hlsl"
            Texture2D _Marks; SamplerState sampler_Marks;
            struct Out { float4 clip : SV_POSITION; float3 way : TEXCOORD0; };
            Out VertSky(Corner v)
            {
                Out o;
                o.way = v.position;
                o.clip = mul(unity_MatrixVP, float4(_WorldSpaceCameraPos + v.position * 400, 1));
                #if defined(UNITY_REVERSED_Z)
                    o.clip.z = 0;
                #else
                    o.clip.z = 0;
                #endif
                return o;
            }

            float3 Random(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            /// One star at most in each field of a net over the six sides of a cube. "pixel": its size in radians
            float3 Stars(float3 d, float pixel)
            {
                float3 a = abs(d); float2 at; float side;
                if (a.y >= a.x && a.y >= a.z) { at = d.xz / a.y; side = d.y > 0 ? 1 : 2; }
                else if (a.x >= a.z) { at = d.zy / a.x; side = d.x > 0 ? 3 : 4; }
                else { at = d.xy / a.z; side = d.z > 0 ? 5 : 6; }
                const float fields = 34;
                at = at * fields + 200; float2 field = floor(at);
                float3 r = Random(float3(field, side * 17)), q = Random(float3(field.yx + 91, side * 5));
                float away = length(at - field - 0.22 - 0.56 * r.xy) / fields, size = max(0.0010, pixel * 0.85), weight = 0.0013 / size;
                float bright = (0.07 + 1.5 * pow(r.z, 8)) * step(0.42, q.y);
                bright *= 0.85 + 0.15 * sin(_Time.y * (1.5 + 3 * q.x) + q.y * 6.28);
                away /= size;
                return lerp(float3(1.0, 0.84, 0.70), float3(0.74, 0.86, 1.0), q.z) * (bright * weight * weight * exp(-away * away * 1.4));
            }

            float4 Frag(Out i) : SV_Target
            {
                float3 d = normalize(i.way), color = Air(d);
                float pixel = max(length(ddx(d)), length(ddy(d))), west = West(d), up = max(0, d.y);
                color += Stars(d, pixel) * (smoothstep(0.05, 0.30, d.y) * saturate(1 - 2.2 * Luma(color)));
                // The moon has just come up over the hills. A little larger than it is
                const float radius = 0.0150;
                float3 across = normalize(cross(float3(0, 1, 0), Moon)), over = cross(Moon, across);
                float2 on = float2(dot(d, across), dot(d, over)) / radius; float off = length(on);
                if (dot(d, Moon) > 0)
                {
                    float disc = saturate((1 - off) * radius / max(1e-5, pixel) + 0.5);
                    float grey = _Marks.SampleLevel(sampler_Marks, on * 0.085 + float2(0.31, 0.64), 2).b * 0.75 + _Marks.SampleLevel(sampler_Marks, on * 0.21 + float2(0.11, 0.27), 1).b * 0.25;
                    float3 face = float3(1.0, 0.93, 0.80) * (1.02 - 0.42 * smoothstep(0.38, 0.72, grey)) * (0.80 + 0.20 * sqrt(saturate(1 - off * off)));
                    color = lerp(color, face, disc);
                    float glow = (off - 1) * radius;
                    color += (1 - disc) * (float3(0.42, 0.40, 0.42) * exp(-max(0, glow) / 0.016) * 0.30 + float3(0.20, 0.24, 0.34) * exp(-max(0, glow) / 0.075) * 0.26);
                }
                // Thin clouds, drawn out by the wind, red from below where the sun went
                float2 plane = d.xz / (up + 0.17), wind = float2(_Time.y * 0.00035, _Time.y * 0.00012);
                float2 p1 = float2(dot(plane, float2(0.93, -0.36)), dot(plane, float2(0.36, 0.93)) * 2.6) * 0.055 + wind, p2 = plane.yx * float2(0.13, 0.21) + wind * 2;
                float cloud = _Marks.Sample(sampler_Marks, p1).b * 0.68 + _Marks.Sample(sampler_Marks, p2).b * 0.32;
                float cover = smoothstep(0.44, 0.74, cloud) * smoothstep(0.015, 0.10, up) * 0.55;
                float3 lit = lerp(float3(0.045, 0.058, 0.105), float3(0.78, 0.35, 0.26), west * west * west * exp(-up * 3.2));
                color = lerp(color, lit, cover);
                // Eight bits show rings in so even a dark: a little noise hides them
                color += (frac(52.9829189 * frac(dot(i.clip.xy, float2(0.06711056, 0.00583715)))) - 0.5) / 255;
                return float4(Shown(color), 1);
            }
            ENDHLSL
        }
    }
}
