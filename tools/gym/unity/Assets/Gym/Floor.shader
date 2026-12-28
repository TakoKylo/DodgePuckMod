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
        _LampPower ("Lamp power", Float) = 18
        _Relief ("Relief", Float) = 1
        _Polish ("Polish", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #define LAMP_ROWS 4
            #include "Gym.hlsl"

            Texture2D _Boards; SamplerState sampler_Boards;
            Texture2D _BoardsRelief; SamplerState sampler_BoardsRelief;
            Texture2D _Court; SamplerState sampler_Court;
            Texture2D _Marks; SamplerState sampler_Marks;
            float _BackLine, _DottedLine, _Warmth, _Relief, _Polish;
            float4 _BlueLine, _RedLine, _MiddleLine, _ThinLine, _BlueStain, _RedStain, _Wood;

            // ---- boards: the same sums as Textures.Pick ----
            #define BOARD 0.082
            #define ROWS 32
            #define REPEAT 5.248
            #define STRETCH 3.4
            #define HALF_WIDTH 22.5
            #define HALF_LENGTH 45.75

            uint Mix(uint h) { h *= 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return h; }

            void Board(float2 p, out float2 uv, out float toEnd, out float turned)
            {
                float across = p.x / BOARD;
                int board = (int)floor(across);
                uint strip = Mix((uint)(board + 4096));
                float cell = p.y / STRETCH + (strip & 1023) / 1024.0 + 64;
                int part = (int)floor(cell);
                uint h = Mix(strip ^ (uint)part * 40503u);
                turned = ((h >> 20) & 1) == 1 ? -1 : 1;
                float f = cell - part;
                toEnd = min(f, 1 - f) * STRETCH;
                // The picture's rows count from the top
                uv = float2(p.y / REPEAT * turned + ((h >> 8) & 1023) / 1024.0, 1 - ((h % ROWS) + frac(across)) / ROWS);
            }

            // ---- lines ----

            /// How much of a pixel lies within "half" of zero
            float Band(float d, float half, float pixel) { return saturate((min(d + pixel * 0.5, half) - max(d - pixel * 0.5, -half)) / pixel); }

            float Trapezoid(float2 p, float2 pixel)
            {
                // The crease in front of a goal: 8 m wide at 35.6, 4 m at 39.9
                float z = abs(p.y), half = lerp(4, 2, saturate((z - 35.6) / 4.3));
                return saturate((half - abs(p.x)) / pixel.x + 0.5) * saturate((z - 35.6) / pixel.y + 0.5) * saturate((39.9 - z) / pixel.y + 0.5);
            }

            float4 Frag(Between i) : SV_Target
            {
                float2 p = i.world.xz, dx = ddx(p), dy = ddy(p);
                float2 pixel = max(1e-5, abs(dx) + abs(dy));       // across the boards, along them
                float3 view = _WorldSpaceCameraPos - i.world;
                float distance = length(view);
                view /= distance;

                // Close by: single boards. Far off, where a pixel covers several: the picture of the whole court.
                float2 uv; float toEnd, turned;
                Board(p, uv, toEnd, turned);
                float2 scale = float2(turned / REPEAT, -1.0 / (BOARD * ROWS));
                float2 gx = float2(dx.y, dx.x) * scale, gy = float2(dy.y, dy.x) * scale;
                float single = saturate(1.7 - max(length(float2(dx.x, dy.x)) / BOARD * 2.4, length(float2(dx.y, dy.y)) / STRETCH * 1.2));
                float2 whole = float2(p.y / (2 * HALF_LENGTH) + 0.5, 0.5 - p.x / (2 * HALF_WIDTH)), wx = float2(dx.y, -dx.x) / (2 * float2(HALF_LENGTH, HALF_WIDTH)), wy = float2(dy.y, -dy.x) / (2 * float2(HALF_LENGTH, HALF_WIDTH));
                float4 near = float4(_Wood.rgb, 0.82), far = float4(_Wood.rgb, 0);
                float3 relief = float3(0.502, 0.502, 1);
                [branch] if (single > 0)
                {
                    near = _Boards.SampleGrad(sampler_Boards, uv, gx, gy);
                    relief = _BoardsRelief.SampleGrad(sampler_BoardsRelief, uv, gx, gy).rgb;
                }
                [branch] if (single < 1) far = _Court.SampleGrad(sampler_Court, whole, wx, wy);
                else far.a = _Court.SampleLevel(sampler_TrilinearClamp, whole, 1).a;
                float joint = exp(-toEnd / 0.0012) * 0.55 * saturate(1 - length(float2(dx.y, dy.y)) / 0.02);
                float open = lerp(1, relief.b * (1 - joint), single);
                float3 wood = lerp(far.rgb, near.rgb * (0.35 + 0.65 * relief.b * (1 - joint)), single);
                float worn = far.a;

                float3 average = _Wood.rgb;
                float grain = Luma(wood) / Luma(average);
                wood = lerp(Luma(wood).xxx * (average / Luma(average) * 0.35 + 0.65), wood, _Warmth);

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

                float3 fine = _Marks.Sample(sampler_Marks, p / 3.1).rgb, wideMarks = _Marks.Sample(sampler_Marks, p.yx / 11.3 + 0.21).rgb;
                float use = saturate(worn * 1.4 + wideMarks.b * 0.25 - 0.1);
                // Paint wears off along the grain where people walk
                painted *= 1 - 0.5 * saturate(fine.r * 1.3 - 0.35) * use;
                float3 albedo = lerp(wood, paint * lerp(1, saturate(grain), 0.28) * lerp(1, open, 0.6), painted * 0.96);
                // Rubber from shoes, and dust
                float scuff = saturate(fine.r * wideMarks.r * 2.4 - 0.25) * use;
                albedo *= 1 - 0.32 * scuff;
                albedo = lerp(albedo, albedo * float3(0.8, 0.78, 0.76), worn * 0.45);

                // ---- light ----
                // The relief is stored four times as steep as it is.
                float2 slope = (relief.xy * 2 - 1.004) * 0.25 * _Relief * single * lerp(1, 0.45, painted);
                float3 n = normalize(float3(slope.y, 1, slope.x * turned));
                // Slow waves in the lacquer and the floor under it
                float2 wave = float2(sin(p.x * 1.9 + sin(p.y * 0.7) * 1.3) + sin(p.y * 1.13 + p.x * 0.31), sin(p.y * 1.3 + sin(p.x * 0.9) * 1.1) + sin(p.x * 0.83 - p.y * 0.21)) * 0.0011;
                n = normalize(n + float3(wave.x, 0, wave.y));
                float3 toward;
                float3 light = Baked(i.light, 1, n, float3(0, 1, 0), toward);
                float shadow = Shadow(i.world);
                light *= lerp(1, shadow, 0.62) * lerp(1, open, 0.35);

                float smooth = lerp(0.82, near.a, single) + 0.05 * painted - 0.2 * use - 0.16 * scuff - 0.07 * (fine.g - 0.4);
                float rough = clamp((1 - smooth) * _Polish, 0.12, 0.7), a = rough * rough + 0.012 * (1 - single);
                float nv = saturate(dot(n, view));
                float mirror = Fresnel(nv, 1 - rough * 0.7);

                // A streak: far more up and down than sideways, as seen along a floor
                float3 along = normalize(float3(-view.x, 0, -view.z) + 1e-5);
                float3 seen = 0;
                float spread = a * 1.5;
                [unroll] for (int k = -1; k <= 1; k += 2)
                {
                    float3 m = normalize(n + along * k * spread * 0.62);
                    float3 r = reflect(-view, m);
                    r.y = max(r.y, 0.004);
                    seen += 0.5 * Mirror(i.world, r, max(0.012, a * 2.2 * lerp(1, nv, 0.7) + 0.6 * spread));
                }
                float3 shine = seen + Lamps(i.world, n, view, a) * float3(1, 0.97, 0.9);
                // Where someone stands, their dark shape hides some of what is mirrored
                shine *= lerp(1, shadow, 0.45) * lerp(1, open, 0.7);

                return float4(Shown(albedo * light * (1 - mirror) + shine * mirror), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment FragDepth
            #include "Gym.hlsl"
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment FragNormal
            #include "Gym.hlsl"
            ENDHLSL
        }
    }
}
