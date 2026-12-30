// Everything small that is solid, in one go: wood, steel, cloth, prints, balls, lamps. Each corner says what it is made of.
Shader "Dodgeball/Things"
{
    Properties
    {
        _Stuffs ("Paint, steel, rubber, cloth, wood, vinyl", 2DArray) = "" {}
        _Reliefs ("Their reliefs, and felt's", 2DArray) = "" {}
        _Small ("Pictures of small things", 2D) = "gray" {}
        _Print ("Posters and signs", 2D) = "gray" {}
        _Balls ("Balls", 2D) = "gray" {}
        _BallsRelief ("Balls' relief", 2D) = "bump" {}
        _Marks ("Marks", 2D) = "gray" {}
        _Mirror ("Mirror", Cube) = "" {}
        _Light ("Light", 2D) = "white" {}
        _Toward ("Toward", 2D) = "gray" {}
        _LampPower ("Lamp power", Float) = 16
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #pragma target 4.5
        #define OWN float _LampPower;
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #define STACK
            #include "Surface.hlsl"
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
