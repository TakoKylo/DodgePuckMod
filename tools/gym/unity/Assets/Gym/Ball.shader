Shader "Dodgeball/Ball"
{
    Properties
    {
        _Skin ("Skin", Cube) = "" {}
        _Relief ("Relief", Cube) = "" {}
        _Ink ("Ink", 2D) = "black" {}
        _Word ("Word on it", Float) = 0
        _Age ("Age", Range(0, 1)) = 0.5
        _BackLine ("Back line", Float) = 29
        _LampPower ("Lamp power", Float) = 16
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            // Marks where a ball is seen. The mod has the game's silhouette of hidden pucks leave these spots out,
            // or a ball would show as a white patch on the ball in front of it.
            Stencil { Ref 128 WriteMask 128 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertBall
            #pragma fragment FragBall
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Ball.hlsl"
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertShadow
            #pragma fragment FragNothing
            #include "Ball.hlsl"
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertPlain
            #pragma fragment FragNothing
            #include "Ball.hlsl"
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertPlain
            #pragma fragment FragFacing
            #include "Ball.hlsl"
            ENDHLSL
        }
    }
}
