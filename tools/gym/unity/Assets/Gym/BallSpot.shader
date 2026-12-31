Shader "Dodgeball/BallSpot"
{
    // The dark spot under a ball. Drawn with a flat disc, on the floor below its transform.
    Properties
    {
        // Less than all of it where the ball gives back some of its own colour: a dodgeball a little red
        _Tone ("What it takes of the light", Vector) = (0.76, 0.95, 0.96, 0)
    }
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
