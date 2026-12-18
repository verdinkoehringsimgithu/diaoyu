// Unholy Light: a chain of sprites (Soul Chain's links, the head that lashes out, the beats of light drawn back along
// it), one particle on a mesh of quads, bent by its Custom Data: how far out it has reached, its sag, its whip, the beat
// on it, and how long since it burst (Include/ULPChain.hlsl says how). Additive; values over 1 feed bloom.
// Plain HLSL with no lighting pass: it draws in the Built-in renderer and in URP alike.
Shader "Unholy Light/Chain"
{
    Properties
    {
        [Enum(Soft,0,Star,1,Ring,2,Spark,3,Feather,4,Streak,5,Cross,6)] _Kind ("Kind", Float) = 2
        [HDR] _Tint ("Tint", Color) = (0.85, 0.08, 0.14, 1)
        [HDR] _Core ("Core (where it runs hot)", Color) = (1, 0.45, 0.42, 1)
        _Intensity ("Intensity", Float) = 2
        _Rays ("Rays (star)", Float) = 4
        _RaySharp ("Ray Sharpness (star)", Float) = 26
        _Spin ("Spin (star, rad/s)", Float) = 0
        [Enum(Links,0,Thread,1,Head,2,Beat,3)] _Mode ("Mode", Float) = 0
        _TimeOffset ("Time Offset (s)", Float) = 0
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Include/ULPChain.hlsl"
            float4 frag (v2f i) : SV_Target
            {
                float2 shape = ChainShape(i);
                float3 col = lerp(_Tint.rgb, _Core.rgb, saturate(shape.y));
                return float4(col * i.color.rgb * _Intensity * i.k.y, saturate(shape.x) * i.color.a * i.k.x * _Fade);
            }
            ENDHLSL
        }
    }
}
