// ============================================================================
//  ABYSSAL / Light Shaft  (Unity 6 URP, additive, depth-faded volume mesh)
//  Put on a cone / cylinder / the generated AbyssalShaftMesh (object Y in
//  [-1, 1], -1 = bottom). Soft view-angle edges, animated streaks, soft
//  intersection with geometry and camera-near fade. Needs Depth Texture ON.
// ============================================================================
Shader "Abyssal/Light Shaft"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.30, 0.62, 0.72, 1)
        _Intensity ("Intensity", Range(0, 8)) = 1
        _EdgeSoftness ("Edge Softness (power)", Range(0.5, 8)) = 2.5
        _TopFade ("Top Fade", Range(0, 1)) = 0.15
        _BottomFade ("Bottom Fade", Range(0, 1)) = 0.6
        _StreakScale ("Streak Scale", Float) = 9
        _StreakSpeed ("Streak Speed", Float) = 0.25
        _StreakContrast ("Streak Contrast", Range(0, 1)) = 0.6
        _SoftDistance ("Soft Intersection Distance (m)", Float) = 1.5
        _CameraFadeStart ("Camera Fade Start (m)", Float) = 0.5
        _CameraFadeEnd ("Camera Fade End (m)", Float) = 4
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "AbyssalCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4  _Color;
            float  _Intensity;
            float  _EdgeSoftness;
            float  _TopFade;
            float  _BottomFade;
            float  _StreakScale;
            float  _StreakSpeed;
            float  _StreakContrast;
            float  _SoftDistance;
            float  _CameraFadeStart;
            float  _CameraFadeEnd;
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
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionOS = input.positionOS.xyz;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);

                // Soft silhouette: bright where we look through the middle of the volume.
                float edge = pow(saturate(abs(dot(n, v))), _EdgeSoftness);

                // Vertical fade (object Y -1 bottom .. +1 top)
                float y01 = saturate(i.positionOS.y * 0.5 + 0.5);
                float vfade = smoothstep(0.0, max(_BottomFade, 1e-3), y01) * smoothstep(1.0, 1.0 - max(_TopFade, 1e-3), y01);

                // Animated streaks around the shaft axis (seamless on a circle)
                float ang = atan2(i.positionOS.z, i.positionOS.x);
                float2 c = float2(cos(ang), sin(ang)) * _StreakScale * 0.25;
                float streak = Abyssal_Noise(c + float2(_Time.y * _StreakSpeed, i.positionOS.y * 0.3));
                streak *= Abyssal_Noise(c * 2.1 + float2(-_Time.y * _StreakSpeed * 0.7, 3.0));
                streak = lerp(1.0, saturate(streak * 3.0), _StreakContrast);

                // Soft intersection with scene depth + near-camera fade
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float fragEye = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
                float soft = saturate((sceneEye - fragEye) / max(_SoftDistance, 1e-3));
                float camFade = smoothstep(_CameraFadeStart, _CameraFadeEnd, fragEye);

                float a = edge * vfade * streak * soft * camFade;
                half3 col = _Color.rgb * _Intensity * a;
                col = MixFogColor(col, half3(0, 0, 0), i.fogFactor);
                return half4(col, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
