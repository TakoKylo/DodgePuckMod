// The volleyball net: a sheet from wall to wall, its places in metres (across from the middle, up from the floor). The cords and all
// that is sewn onto it are drawn here, and it swings where a ball has hit it.
Shader "Dodgeball/VolleyNet"
{
    Properties
    {
        _Size ("Half its width, its height, where the tape in the middle is", Vector) = (8.91, 2.2, 1.2, 0)
        _Opening ("Opening", Float) = 0.1
        _Cord ("Cord", Float) = 0.0034
        _CordColor ("Cord's colour", Color) = (0.10, 0.11, 0.13, 1)
        _Tape ("Tape's colour", Color) = (0.93, 0.92, 0.88, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-15" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertNet
            #pragma fragment Frag
            #define OWN float4 _Size, _CordColor, _Tape; float _Opening, _Cord;
            #include "Gym.hlsl"

            // The last balls that hit it: where (as its places are), how far it gives way there and to which side (metres), when
            float4 _VolleyHits[4];

            float Swing(float2 at)
            {
                float sum = 0;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float4 hit = _VolleyHits[k];
                    float age = _Time.y - hit.w;
                    float2 off = at - hit.xy;
                    // Out at once, and back in swings that get smaller; further off a little later
                    float late = max(0, age - 0.035 * length(off));
                    if (age >= 0 && age < 4) sum += hit.z * exp(-dot(off, off) / 0.75) * exp(-late * 2.4) * cos(late * 10.5) * saturate(late * 16);
                }
                // It hangs on a cable, is laced to the walls and tied down to the floor
                float top = saturate((_Size.y - at.y) / 0.6), low = saturate(at.y / 0.5), edge = saturate((_Size.x - abs(at.x)) / 1.1);
                float still = 0.004 * sin(_Time.y * 0.9 + at.x * 1.7) * sin(_Time.y * 0.37 + at.x * 0.6 + at.y);
                return (sum * lerp(0.3, 1, top) * lerp(0.25, 1, low) + still * top) * edge;
            }

            Between VertNet(Corner v)
            {
                v.position.z += Swing(v.uv);
                return Vert(v);
            }

            /// How much of a pixel something covers that is so wide, by how far its middle is
            float Cover(float d, float wide, float pixel) { return saturate((wide * 0.5 - abs(d)) / pixel + 0.5) * min(1, wide / pixel); }
            float Cords(float at, float pixel)
            {
                float one = Cover((frac(at / _Opening + 0.5) - 0.5) * _Opening, _Cord, pixel);
                return lerp(one, _Cord / _Opening, saturate(pixel / _Opening * 2 - 0.6));
            }

            float4 Frag(Between i) : SV_Target
            {
                float2 p = i.uv, pixel = max(1e-5, abs(ddx(p)) + abs(ddy(p)));
                float mesh = 1 - (1 - Cords(p.x, pixel.x)) * (1 - Cords(p.y - _Size.z, pixel.y));
                float2 near = (frac((p - float2(0, _Size.z)) / _Opening + 0.5) - 0.5) * _Opening;
                float wide = max(pixel.x, pixel.y);
                mesh = max(mesh, saturate((_Cord * 1.2 - length(near)) / wide + 0.5) * saturate(1.5 - wide / _Cord));

                // Tapes: a broad one at the top, narrower ones in the middle, at the floor and at both ends
                float up = _Size.y - p.y, end = _Size.x - abs(p.x);
                float4 at = float4(up - 0.036, p.y - _Size.z, p.y - 0.067, end - 0.025), half = float4(0.036, 0.024, 0.026, 0.025), size = float4(pixel.yyy, pixel.x);
                float4 tape = saturate((half - abs(at)) / size + 0.5) * min(1, 2 * half / size);
                float cloth = max(max(tape.x, tape.y), max(tape.z, tape.w));
                // Two seams along each, and the folds where it is pulled
                float4 seam = saturate(1 - abs(half - abs(at) - 0.007) / max(0.0012, size)) * saturate(0.004 / size) * tape;
                float stitches = max(max(seam.x, seam.y), max(seam.z, seam.w)) * step(0.35, frac((p.x + p.y) / 0.009 * 0.5 * saturate(0.01 / wide)));
                float fold = 0.5 + 0.5 * sin(p.x * 31 + sin(p.x * 7.3) * 2 + p.y * 9);
                float3 color = _Tape.rgb * (1 - 0.35 * stitches) * lerp(0.90, 1, fold) * lerp(1, 0.86, tape.z);
                color = lerp(_CordColor.rgb, color, cloth);
                return float4(Shown(color * i.corner), max(mesh * 0.94, cloth));
            }
            ENDHLSL
        }
    }
}
