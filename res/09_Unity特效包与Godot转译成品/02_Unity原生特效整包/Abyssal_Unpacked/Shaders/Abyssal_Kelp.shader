// ============================================================================
//  ABYSSAL / Kelp  (Unity 6 URP, alpha-clipped, double-sided, lit)
//  Vertex sway driven by UV.y (0 = root, 1 = tip), procedural blade outline
//  (no texture needed), back-light translucency, caustics, shadows.
//  Works on any strip/quad mesh; AbyssalKelpMesh.cs generates one for you.
// ============================================================================
Shader "Abyssal/Kelp"
{
    Properties
    {
        [Header(Color)]
        [MainColor] _BaseColor ("Root Color", Color) = (0.07, 0.09, 0.03, 1)
        _TipColor ("Tip Color", Color) = (0.34, 0.30, 0.08, 1)
        _Translucency ("Back-light Translucency", Range(0, 3)) = 1.2
        _Wrap ("Light Wrap", Range(0, 1)) = 0.5

        [Header(Blade Shape)]
        [Toggle(_ABYSSAL_PROCEDURAL_BLADE)] _ProceduralBlade ("Procedural Blade Outline", Float) = 1
        [MainTexture] _BaseMap ("Albedo + Alpha (if outline off)", 2D) = "white" {}
        _BladeWidth ("Blade Width", Range(0.05, 1)) = 0.8
        _EdgeWaviness ("Edge Waviness", Range(0, 0.5)) = 0.15
        _EdgeFrequency ("Edge Frequency", Float) = 14
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5

        [Header(Sway)]
        _SwayAmplitude ("Sway Amplitude (m)", Float) = 0.55
        _SwaySpeed ("Sway Speed", Float) = 0.7
        _SwayFrequency ("Sway Frequency (along height)", Float) = 0.35
        _SwayDirection ("Current Direction (XZ)", Vector) = (1, 0, 0.3, 0)

        [Header(Caustics)]
        [HDR] _CausticsTint ("Caustics Tint", Color) = (0.85, 1.0, 0.9, 1)
        _CausticsStrength ("Caustics Strength", Range(0, 4)) = 0.8
        _CausticsScale ("Caustics Scale", Float) = 0.55
        _CausticsSpeed ("Caustics Speed", Float) = 1.1
        _CausticsChroma ("Chromatic Dispersion", Range(0, 0.25)) = 0.04
        _WaterSurfaceY ("Water Surface Height (world Y)", Float) = 0
        _CausticsDepthFalloff ("Caustics Depth Falloff (per m)", Range(0, 0.5)) = 0.07
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        LOD 300
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4  _BaseColor;
            half4  _TipColor;
            float  _Translucency;
            float  _Wrap;
            float  _BladeWidth;
            float  _EdgeWaviness;
            float  _EdgeFrequency;
            float  _Cutoff;
            float  _SwayAmplitude;
            float  _SwaySpeed;
            float  _SwayFrequency;
            float4 _SwayDirection;
            half4  _CausticsTint;
            float  _CausticsStrength;
            float  _CausticsScale;
            float  _CausticsSpeed;
            float  _CausticsChroma;
            float  _WaterSurfaceY;
            float  _CausticsDepthFalloff;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        // Sway: quadratic weight from root to tip, two out-of-phase sines so
        // neighbouring plants (different world positions) never move in sync.
        float3 Kelp_Sway(float3 positionWS, float height01)
        {
            float w = height01 * height01;
            float3 dir = float3(_SwayDirection.x, 0.0, _SwayDirection.z);
            dir = normalize(dir + float3(1e-4, 0.0, 0.0));
            float3 side = float3(-dir.z, 0.0, dir.x);
            float ph = dot(positionWS.xz, float2(0.31, 0.17));
            float h = positionWS.y * _SwayFrequency;
            float a = sin(_Time.y * _SwaySpeed + h + ph);
            float b = cos(_Time.y * _SwaySpeed * 0.79 + h * 0.86 + ph * 1.7);
            return (dir * a + side * b * 0.6) * _SwayAmplitude * w;
        }

        // Procedural blade alpha from UVs (u across, v along).
        float Kelp_Alpha(float2 uv)
        {
            float k = uv.y;
            float width = _BladeWidth * (0.4 + 0.6 * sin(3.14159 * min(k * 1.3, 1.0)));
            width += _EdgeWaviness * sin(k * _EdgeFrequency) * k;
            float across = abs(uv.x - 0.5) * 2.0;
            return saturate((width - across) * 8.0 + 0.5);
        }

        float Kelp_ClipAlpha(float2 uv, float2 uvTex)
        {
        #if defined(_ABYSSAL_PROCEDURAL_BLADE)
            return Kelp_Alpha(uv);
        #else
            return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvTex).a;
        #endif
        }
        ENDHLSL

        // ------------------------------------------------------------------
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _ABYSSAL_PROCEDURAL_BLADE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "AbyssalCommon.hlsl"
            #include "AbyssalLighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                float2 uvTex      : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                posWS += Kelp_Sway(posWS, input.uv.y);
                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;
                o.uvTex = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                clip(Kelp_ClipAlpha(i.uv, i.uvTex) - _Cutoff);

                float3 n = normalize(i.normalWS) * (isFrontFace ? 1.0 : -1.0);
                half3 albedo = lerp(_BaseColor.rgb, _TipColor.rgb, i.uv.y);
            #if !defined(_ABYSSAL_PROCEDURAL_BLADE)
                albedo *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvTex).rgb;
            #endif
                // subtle midrib
                albedo *= 0.8 + 0.2 * smoothstep(0.0, 0.08, abs(i.uv.x - 0.5));

                AbyssalSurface s;
                s.albedo = albedo;
                s.normalWS = n;
                s.positionWS = i.positionWS;
                s.normalizedScreenUV = GetNormalizedScreenSpaceUV(i.positionCS);
                s.wrap = _Wrap;
                s.translucency = _Translucency;
                s.viewDirWS = GetWorldSpaceNormalizeViewDir(i.positionWS);

                AbyssalCausticParams c;
                c.scale = _CausticsScale;
                c.speed = _CausticsSpeed;
                c.strength = _CausticsStrength;
                c.chroma = _CausticsChroma;
                c.surfaceY = _WaterSurfaceY;
                c.depthFalloff = _CausticsDepthFalloff;
                c.tint = _CausticsTint.rgb;

                half3 col = Abyssal_Shade(s, c);
                col = MixFog(col, i.fogFactor);
                return half4(col, 1);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma shader_feature_local _ABYSSAL_PROCEDURAL_BLADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "AbyssalCommon.hlsl"
            #include "AbyssalLighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings   { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 uvTex : TEXCOORD1; };

            Varyings vertShadow(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                posWS += Kelp_Sway(posWS, input.uv.y);
                float3 nWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionCS = Abyssal_ShadowPositionCS(posWS, nWS);
                o.uv = input.uv;
                o.uvTex = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }
            half4 fragShadow(Varyings i) : SV_Target
            {
                clip(Kelp_ClipAlpha(i.uv, i.uvTex) - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma shader_feature_local _ABYSSAL_PROCEDURAL_BLADE
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings   { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 uvTex : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vertDepth(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                posWS += Kelp_Sway(posWS, input.uv.y);
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = input.uv;
                o.uvTex = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }
            half fragDepth(Varyings i) : SV_Target
            {
                clip(Kelp_ClipAlpha(i.uv, i.uvTex) - _Cutoff);
                return i.positionCS.z;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDN
            #pragma fragment fragDN
            #pragma shader_feature_local _ABYSSAL_PROCEDURAL_BLADE
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings   { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; float2 uvTex : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vertDN(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                posWS += Kelp_Sway(posWS, input.uv.y);
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;
                o.uvTex = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }
            half4 fragDN(Varyings i, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                clip(Kelp_ClipAlpha(i.uv, i.uvTex) - _Cutoff);
                float3 n = NormalizeNormalPerPixel(i.normalWS) * (isFrontFace ? 1.0 : -1.0);
                return half4(n, 0.0);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
