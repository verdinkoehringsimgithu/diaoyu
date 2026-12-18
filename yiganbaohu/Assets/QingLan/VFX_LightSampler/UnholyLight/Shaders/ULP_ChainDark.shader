// Unholy Light: a chain of sprites drawn dark (Soul Chain's black thread through its links): the same as Chain, in the
// effect's Shade, blended over the light behind it (not added). Plain HLSL: Built-in renderer and URP alike.
Shader "Unholy Light/Chain Dark"
{
    Properties
    {
        [Enum(Soft,0,Star,1,Ring,2,Spark,3,Feather,4,Streak,5,Cross,6)] _Kind ("Kind", Float) = 0
        [HDR] _Tint ("Tint", Color) = (0.85, 0.08, 0.14, 1)
        [HDR] _Core ("Core (where it runs hot)", Color) = (1, 0.45, 0.42, 1)
        _Intensity ("Intensity", Float) = 1
        _Shade ("Shade", Color) = (0.05, 0, 0.02, 1)
        _Density ("Density", Float) = 2
        _Rays ("Rays (star)", Float) = 4
        _RaySharp ("Ray Sharpness (star)", Float) = 26
        _Spin ("Spin (star, rad/s)", Float) = 0
        [Enum(Links,0,Thread,1,Head,2,Beat,3)] _Mode ("Mode", Float) = 1
        _TimeOffset ("Time Offset (s)", Float) = 0
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Include/ULPChain.hlsl"
            float4 _Shade; float _Density;
            float4 frag (v2f i) : SV_Target
            {
                float2 shape = ChainShape(i);
                return float4(_Shade.rgb, saturate(_Density * saturate(shape.x) * i.color.a * i.k.x * _Fade * saturate(_Intensity)));
            }
            ENDHLSL
        }
    }
}
