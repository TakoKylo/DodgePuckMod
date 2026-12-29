Shader "Dodgeball/BallSpot"
{
    // The dark spot under a ball. Drawn with a flat disc, on the floor below its transform.
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-200" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend DstColor Zero
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertSpot
            #pragma fragment FragSpot
            #include "Ball.hlsl"
            ENDHLSL
        }
    }
}
