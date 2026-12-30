Shader "Dodgeball/Net"
{
    Properties
    {
        _Opening ("Opening, across and up (0: none)", Vector) = (0.115, 0.115, 0, 0)
        _Cord ("Cord", Float) = 0.0055
        _Knots ("Knots", Float) = 1
        _Ropes ("Ropes at these heights, and how thick", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #define OWN float4 _Opening, _Ropes; float _Cord, _Knots;
            #include "Gym.hlsl"

            /// How much of a pixel cords of this thickness cover, every "opening" metres. Many to a pixel: their share.
            float Cover(float at, float pixel, float opening)
            {
                if (opening <= 0) return 0;
                float near = abs(frac(at / opening + 0.5) - 0.5) * opening;
                float one = saturate((_Cord * 0.5 - near) / pixel + 0.5) * min(1, _Cord / pixel);
                return lerp(one, _Cord / opening, saturate(pixel / opening * 2 - 0.6));
            }

            float Rope(float d, float pixel) { return saturate((_Ropes.z * 0.5 - abs(d)) / pixel + 0.5) * min(1, _Ropes.z / pixel); }

            float4 Frag(Between i) : SV_Target
            {
                float2 pixel = max(1e-5, abs(ddx(i.uv)) + abs(ddy(i.uv)));
                float2 cords = float2(Cover(i.uv.x, pixel.x, _Opening.x), Cover(i.uv.y, pixel.y, _Opening.y));
                float cover = 1 - (1 - cords.x) * (1 - cords.y);
                if (_Knots > 0)
                {
                    float2 near = abs(frac(i.uv / _Opening.xy + 0.5) - 0.5) * _Opening.xy;
                    float wide = max(pixel.x, pixel.y);
                    cover = max(cover, saturate((_Cord * 1.15 - length(near)) / wide + 0.5) * saturate(1.5 - wide / _Cord));
                }
                if (_Ropes.z > 0) cover = max(cover, max(Rope(i.uv.y - _Ropes.x, pixel.y), Rope(i.uv.y - _Ropes.y, pixel.y)));
                return float4(Shown(i.tint.rgb * i.corner * 0.9), cover * 0.92);
            }
            ENDHLSL
        }
    }
}
