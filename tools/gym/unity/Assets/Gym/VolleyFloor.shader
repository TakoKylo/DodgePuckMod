// The hall's floor while volleyball is played: the same boards with that court on them. The mod puts it in the place of Floor.shader
// and gives it that one's pictures.
Shader "Dodgeball/VolleyFloor"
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
        _Volley ("Half its width, half its length, the net's height, 1 when its walls stand", Vector) = (9, 14, 2.2, 1)
        _Line ("Lines", Color) = (0.93, 0.92, 0.88, 1)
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
        #define OWN float4 _Volley, _Line, _ThinLine, _BlueStain, _RedStain, _Wood; float _Warmth, _LampPower, _Relief, _Polish;
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #define LAMP_ROWS 4
            #define FLOOR_MIRROR CourtMirror
            float3 CourtMirror(float3 p, float3 r, float wide);
            #include "Floor.hlsl"

            /// What the floor shows of the court's walls and its net: they stand much nearer than what the picture of the hall was taken of.
            /// Their pads are as high and have the same colours as in the builder (Hall.Volley.cs)
            float3 CourtMirror(float3 p, float3 r, float wide)
            {
                float3 seen = Mirror(p, r, wide);
                float2 safe = float2(abs(r.x) < 1e-4 ? 1e-4 : r.x, abs(r.z) < 1e-4 ? 1e-4 : r.z), half = _Volley.xy;
                bool inside = abs(p.x) < half.x && abs(p.z) < half.y;
                float2 a = (-half - p.xz) / safe, b = (half - p.xz) / safe, near = min(a, b), far = max(a, b);
                float comes = max(near.x, near.y), goes = min(far.x, far.y), way = inside ? goes : comes;
                float soft = max(0.012, wide * way), y = p.y + r.y * way;
                if (inside || comes > 0 && comes < goes)
                {
                    bool blue = p.z + r.z * way > 0;
                    float3 pad = blue ? float3(0.024, 0.052, 0.205) : float3(0.30, 0.020, 0.022), kick = float3(0.62, 0.33, 0.03), sheet = float3(0.15, 0.20, 0.27);
                    float3 wall = inside ? lerp(kick, pad, saturate((y - 0.2) / soft + 0.5)) : sheet;
                    seen = lerp(seen, wall * float3(0.62, 0.52, 0.42), saturate((1.29 - y) / soft + 0.5) * _Volley.w);
                }
                // The white tape along the net's upper edge, when the way there leads through it
                float net = -p.z / safe.y, up = p.y + r.y * net;
                if (inside && net > 0 && net < goes)
                    seen = lerp(seen, float3(0.62, 0.56, 0.48), saturate((0.035 - abs(up - _Volley.z + 0.035)) / max(0.012, wide * net) + 0.5) * min(1, 0.07 / max(0.012, wide * net)) * _Volley.w);
                return seen;
            }

            float4 Frag(Between i) : SV_Target
            {
                Ground g = Boards(i);
                float2 p = g.p, pixel = g.pixel, half = _Volley.xy;
                float3 wood = g.wood;
                float side = p.y > 0 ? 1 : -1, z = abs(p.y), x = abs(p.x);

                // ---- paint ----
                // Each team's half in its colour, the third in front of the net in a deeper one
                float2 room = half - float2(x, z);                      // to the walls
                float within = saturate(room.x / pixel.x + 0.5) * saturate(room.y / pixel.y + 0.5), attack = half.y / 3;
                float front = saturate((attack - z) / pixel.y + 0.5);
                float3 stain = (side > 0 ? _BlueStain : _RedStain).rgb * lerp(1, g.grain, 0.75);
                // The grain shows through it. The wood's orange would too, but with blue over it that comes out purple
                float3 under = side > 0 ? Luma(wood) * float3(0.55, 0.98, 1.42) : wood;
                wood = lerp(wood, lerp(under, stain, lerp(0.7, 0.92, front)), within);

                float painted = 0;
                float3 paint = 0;
                // Thin lines of the other games that are played here: as far as they don't run into this court
                float hoop = 44.45 - z, radius = length(float2(p.x, hoop)), wide = max(1e-5, fwidth(radius));
                float thin = Band(radius - 6.75, 0.025, wide) * step(0, hoop) + Band(x - 6.75, 0.025, pixel.x) * step(hoop, 0);
                float key = max(Band(x - 2.45, 0.025, pixel.x) * step(39.95, z), Band(z - 39.95, 0.025, pixel.y) * step(x, 2.475));
                float ring = length(float2(p.x, z - 39.95)); key = max(key, Band(ring - 1.8, 0.025, max(1e-5, fwidth(ring))) * step(z, 39.95));
                thin = max(thin, key) * (1 - within);
                paint = lerp(paint, _ThinLine.rgb, thin); painted = max(painted, thin * 0.85);

                // Its own: along the walls, under the net, and where the third in front of it ends
                float mark = max(Band(room.x - 0.075, 0.035, pixel.x), Band(room.y - 0.075, 0.035, pixel.y));
                mark = max(mark, max(Band(p.y, 0.035, pixel.y), Band(z - attack, 0.035, pixel.y)));
                mark *= within * step(0.03, room.x) * step(0.03, room.y);
                paint = lerp(paint, _Line.rgb, mark); painted = max(painted, mark);

                // The walls and the net keep some of the light away from the floor beside them
                float2 off = max(float2(x, z) - half, 0);
                float beside = within > 0.5 ? min(room.x, room.y) : max(0, length(off) - 0.13);
                float lit = 1 - (0.30 * exp(-beside / 0.06) + 0.24 * exp(-beside / 0.45)) * _Volley.w;
                lit *= 1 - (0.22 * exp(-z / 0.05) + 0.08 * exp(-z / 0.4)) * step(x, half.x) * _Volley.w;
                return Finished(i, g, wood, paint, painted, lit);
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
