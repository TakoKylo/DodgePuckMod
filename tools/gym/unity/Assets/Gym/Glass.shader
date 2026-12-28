Shader "Dodgeball/Glass"
{
    Properties
    {
        _Mirror ("Mirror", Cube) = "" {}
        _Marks ("Marks", 2D) = "gray" {}
        _LampPower ("Lamp power", Float) = 18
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
            float4 Frag(Between i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                n = dot(n, view) < 0 ? -n : n;
                // Old panes are not quite flat, and each sits a little differently
                float2 pane = floor(float2(i.world.z / 1.37, (i.world.y - 6.2) / 0.93));
                float2 turn = frac(sin(pane.x * float2(12.99, 78.23) + pane.y * float2(39.34, 11.13)) * 43758.5) - 0.5;
                n = normalize(n + float3(0, turn.y * 0.02, turn.x * 0.02) + float3(0, sin(i.world.z * 5) * 0.002, sin(i.world.y * 7) * 0.002));
                float nv = dot(n, view), k = 1 - nv, k2 = k * k, mirror = 0.06 + 0.94 * k2 * k2 * k;
                float3 shine = Mirror(i.world, reflect(-view, n), 0.006) + Lamps(i.world, n, view, 0.012) * float3(1, 0.97, 0.9);
                float dust = _Marks.Sample(sampler_Marks, i.world.zy / 2.3).g;
                float3 color = Shown(shine * mirror) + i.tint.rgb * 0.02 + dust * 0.012;
                return float4(color, saturate(mirror + 0.1 + dust * 0.05));
            }
            ENDHLSL
        }
    }
}
