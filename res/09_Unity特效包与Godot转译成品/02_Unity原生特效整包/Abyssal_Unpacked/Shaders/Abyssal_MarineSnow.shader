// ============================================================================
//  ABYSSAL / Marine Snow  (Unity 6 URP, particle shader)
//  Soft additive specks for drifting organic particles / plankton.
//  Use with a Particle System (Renderer > Material). Per-particle twinkle is
//  driven by the particle colour alpha: set Start Color to "Random Between Two
//  Colors" with different alphas and every speck twinkles out of phase.
//  Soft-particle depth fade + camera near/far fades.
// ============================================================================
Shader "Abyssal/Marine Snow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.55, 0.75, 0.85, 1)
        _Intensity ("Intensity", Range(0, 8)) = 1
        _Softness ("Disc Softness", Range(0.5, 6)) = 1.6
        _TwinkleSpeed ("Twinkle Speed", Float) = 1.7
        _TwinkleAmount ("Twinkle Amount", Range(0, 1)) = 0.4
        _SoftDistance ("Soft Particle Distance (m)", Float) = 0.4
        _NearFadeStart ("Near Fade Start (m)", Float) = 0.3
        _NearFadeEnd ("Near Fade End (m)", Float) = 1.2
        _FarFadeStart ("Far Fade Start (m)", Float) = 18
        _FarFadeEnd ("Far Fade End (m)", Float) = 30
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "AbyssalCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4  _Color;
            float  _Intensity;
            float  _Softness;
            float  _TwinkleSpeed;
            float  _TwinkleAmount;
            float  _SoftDistance;
            float  _NearFadeStart;
            float  _NearFadeEnd;
            float  _FarFadeStart;
            float  _FarFadeEnd;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
                float  fogFactor  : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.color = input.color;
                o.uv = input.uv;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float disc = Abyssal_SnowDisc(i.uv, _Softness);
                float tw = 1.0 - _TwinkleAmount * (0.5 + 0.5 * sin(_Time.y * _TwinkleSpeed + i.color.a * 50.0));

                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float fragEye = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
                float soft = saturate((sceneEye - fragEye) / max(_SoftDistance, 1e-3));
                float fade = smoothstep(_NearFadeStart, _NearFadeEnd, fragEye) * (1.0 - smoothstep(_FarFadeStart, _FarFadeEnd, fragEye));

                half3 col = _Color.rgb * i.color.rgb * _Intensity * disc * tw * soft * fade;
                col = MixFogColor(col, half3(0, 0, 0), i.fogFactor);
                return half4(col, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
