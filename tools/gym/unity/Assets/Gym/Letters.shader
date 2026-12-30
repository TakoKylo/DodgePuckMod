// Letters and stripes painted on something. With SLICED on what is in the stack of small things' pictures (paint, vinyl).
Shader "Dodgeball/Letters"
{
    Properties
    {
        _Letters ("Letters", 2D) = "black" {}
        _Color ("Colour", 2D) = "gray" {}
        _Relief ("Relief", 2D) = "bump" {}
        _Stuffs ("Stack of colours", 2DArray) = "" {}
        _Reliefs ("Stack of reliefs", 2DArray) = "" {}
        _Marks ("Marks", 2D) = "gray" {}
        _Mirror ("Mirror", Cube) = "" {}
        _Light ("Light", 2D) = "white" {}
        _Toward ("Toward", 2D) = "gray" {}
        _Scale ("Scale", Float) = 1
        _Smooth ("Smooth", Float) = 1
        _Depth ("Depth", Float) = 1
        _Grime ("Grime", Float) = 0.5
        _World ("One repeat in so many metres", Float) = 1
        _Slice ("Which of the stack", Float) = 0
        _LampPower ("Lamp power", Float) = 16
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma shader_feature_local_fragment _ SLICED
            #define PAINTED
            #define OWN float _Scale, _Smooth, _Depth, _Grime, _World, _Slice, _LampPower;
            #include "Surface.hlsl"
            ENDHLSL
        }
    }
}
