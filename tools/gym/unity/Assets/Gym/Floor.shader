Shader "Dodgeball/Floor"
{
    Properties
    {
        _Boards ("Boards", 2D) = "white" {}
        _BoardsRelief ("Boards' relief", 2D) = "bump" {}
        _Court ("Court from afar", 2D) = "white" {}
        _Marks ("Marks", 2D) = "gray" {}
        _Mirror ("Mirror", Cube) = "" {}
        _Light ("Light", 2D) = "white" {}
        _Toward ("Toward", 2D) = "gray" {}
        _BackLine ("Back line", Float) = 29
        _DottedLine ("Dotted line", Float) = 14.5
        _BlueLine ("Blue line", Color) = (0.08, 0.23, 0.59, 1)
        _RedLine ("Red line", Color) = (0.69, 0.055, 0.14, 1)
        _MiddleLine ("Middle line", Color) = (0.43, 0.055, 0.63, 1)
        _ThinLine ("Thin line", Color) = (0.86, 0.85, 0.8, 1)
        _BlueStain ("Blue stain", Color) = (0, 0.3, 0.62, 1)
        _RedStain ("Red stain", Color) = (0.54, 0.15, 0.15, 1)
        _Wood ("Wood's average", Color) = (0.72, 0.5, 0.31, 1)
        _Warmth ("Warmth", Range(0, 1.5)) = 1
        _LampPower ("Lamp power", Float) = 16
        _Relief ("Relief", Float) = 1
        _Polish ("Polish", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #pragma target 4.5
        #define OWN float4 _BlueLine, _RedLine, _MiddleLine, _ThinLine, _BlueStain, _RedStain, _Wood; float _BackLine, _DottedLine, _Warmth, _LampPower, _Relief, _Polish;
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #define LAMP_ROWS 4
            #include "Floor.hlsl"

            // ---- lines ----

            float Trapezoid(float2 p, float2 pixel)
            {
                // The crease in front of a goal: 8 m wide at 35.6, 4 m at 39.9
                float z = abs(p.y), half = lerp(4, 2, saturate((z - 35.6) / 4.3));
                return saturate((half - abs(p.x)) / pixel.x + 0.5) * saturate((z - 35.6) / pixel.y + 0.5) * saturate((39.9 - z) / pixel.y + 0.5);
            }

            float4 Frag(Between i) : SV_Target
            {
                Ground g = Boards(i);
                float2 p = g.p, pixel = g.pixel;
                float3 wood = g.wood;
                float grain = g.grain;

                // ---- paint ----
                float side = p.y > 0 ? 1 : -1, z = abs(p.y);
                float beyond = saturate((z - _BackLine) / pixel.y + 0.5);
                float3 stain = (side > 0 ? _BlueStain : _RedStain).rgb * lerp(1, grain, 0.75);
                wood = lerp(wood, stain, beyond * 0.9);
                wood = lerp(wood, (side > 0 ? _BlueStain : _RedStain).rgb * 0.62 * lerp(1, grain, 0.5), Trapezoid(p, pixel) * beyond * 0.92);

                float painted = 0;
                float3 paint = 0;
                // Thin lines of the other games that are played here, under those of this one
                float hoop = 44.45 - z, radius = length(float2(p.x, hoop)), wide = max(1e-5, fwidth(radius));
                float thin = Band(radius - 6.75, 0.025, wide) * step(0, hoop) + Band(abs(p.x) - 6.75, 0.025, pixel.x) * step(hoop, 0);
                float key = max(Band(abs(p.x) - 2.45, 0.025, pixel.x) * step(39.95, z), Band(z - 39.95, 0.025, pixel.y) * step(abs(p.x), 2.475));
                float ring = length(float2(p.x, z - 39.95)); key = max(key, Band(ring - 1.8, 0.025, max(1e-5, fwidth(ring))) * step(z, 39.95));
                thin = max(thin, key) * step(_BackLine + 0.17, z);
                paint = lerp(paint, _ThinLine.rgb, thin); painted = max(painted, thin * 0.85);

                float3 team = (side > 0 ? _BlueLine : _RedLine).rgb;
                float mark = Band(z - _BackLine, 0.17, pixel.y);
                float dash = abs(frac(p.x / (2 * HALF_WIDTH / 11) + 0.5) - 0.5) * (2 * HALF_WIDTH / 11);
                // 11 dashes from wall to wall, the middle one on the middle
                mark = max(mark, Band(z - _DottedLine, 0.17, pixel.y) * saturate((2 * HALF_WIDTH / 11 * 0.37 - dash) / pixel.x + 0.5));
                paint = lerp(paint, team, mark); painted = max(painted, mark);
                float from = length(p), middle = max(Band(from - 6.55, 0.1, max(1e-5, fwidth(from))), Band(p.y, 0.17, pixel.y));
                paint = lerp(paint, _MiddleLine.rgb, middle); painted = max(painted, middle);

                return Finished(i, g, wood, paint, painted, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth
            #include "Gym.hlsl"
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragNormal
            #include "Gym.hlsl"
            ENDHLSL
        }
    }
}
