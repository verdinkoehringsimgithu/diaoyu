// ============================================================================
//  ABYSSAL / Seabed Caustics  (Unity 6 URP, opaque lit)
//  Sand / rock surface with animated chromatic caustics projected along the
//  main light, procedural sand ripples, depth fade below the water surface.
//  Main light shadows mask the caustics. Supports additional lights (Forward
//  and Forward+), SH ambient, fog, SRP Batcher.
// ============================================================================
Shader "Abyssal/Seabed Caustics"
{
    Properties
    {
        [Header(Surface)]
        [MainTexture] _BaseMap ("Albedo (optional)", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _SandColorA ("Sand Color A", Color) = (0.36, 0.34, 0.27, 1)
        _SandColorB ("Sand Color B", Color) = (0.56, 0.51, 0.40, 1)
        _SandNoiseScale ("Sand Noise Scale", Float) = 0.8
        _RippleStrength ("Ripple Normal Strength", Range(0, 1)) = 0.35
        _RippleScale ("Ripple Scale", Float) = 3.1
        _Wrap ("Light Wrap", Range(0, 1)) = 0.2

        [Header(Caustics)]
        [HDR] _CausticsTint ("Caustics Tint", Color) = (0.85, 1.0, 0.95, 1)
        _CausticsStrength ("Caustics Strength", Range(0, 4)) = 1.4
        _CausticsScale ("Caustics Scale", Float) = 0.55
        _CausticsSpeed ("Caustics Speed", Float) = 1.1
        _CausticsChroma ("Chromatic Dispersion", Range(0, 0.25)) = 0.06
        _WaterSurfaceY ("Water Surface Height (world Y)", Float) = 0
        _CausticsDepthFalloff ("Caustics Depth Falloff (per m)", Range(0, 0.5)) = 0.07
        _CausticsUpMask ("Mask on Down-Facing Surfaces", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "UniversalMaterialType" = "Lit" }
        LOD 300

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4  _BaseColor;
            half4  _SandColorA;
            half4  _SandColorB;
            float  _SandNoiseScale;
            float  _RippleStrength;
            float  _RippleScale;
            float  _Wrap;
            half4  _CausticsTint;
            float  _CausticsStrength;
            float  _CausticsScale;
            float  _CausticsSpeed;
            float  _CausticsChroma;
            float  _WaterSurfaceY;
            float  _CausticsDepthFalloff;
            float  _CausticsUpMask;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        ENDHLSL

        // ------------------------------------------------------------------
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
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
                float4 tangentOS  : TANGENT;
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs nrm = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = nrm.normalWS;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float3 n = normalize(i.normalWS);

                // Procedural sand ripples: perturb the normal with a warped sine field.
                float2 p = i.positionWS.xz;
                float warp = Abyssal_Noise(p * 0.5) * 4.0;
                float ripple = cos(p.x * _RippleScale + warp);
                float3 rippleN = float3(-ripple * _RippleStrength * 0.5, 0.0, 0.0);
                n = normalize(n + rippleN * saturate(n.y));

                half3 sand = lerp(_SandColorA.rgb, _SandColorB.rgb, Abyssal_Fbm(p * _SandNoiseScale));
                half3 albedo = sand * _BaseColor.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;

                AbyssalSurface s;
                s.albedo = albedo;
                s.normalWS = n;
                s.positionWS = i.positionWS;
                s.normalizedScreenUV = GetNormalizedScreenSpaceUV(i.positionCS);
                s.wrap = _Wrap;
                s.translucency = 0;
                s.viewDirWS = GetWorldSpaceNormalizeViewDir(i.positionWS);

                AbyssalCausticParams c;
                c.scale = _CausticsScale;
                c.speed = _CausticsSpeed;
                c.strength = _CausticsStrength * lerp(1.0, saturate(n.y * 1.5 + 0.2), _CausticsUpMask);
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
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "AbyssalCommon.hlsl"
            #include "AbyssalLighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings   { float4 positionCS : SV_POSITION; };

            Varyings vertShadow(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionCS = Abyssal_ShadowPositionCS(posWS, nWS);
                return o;
            }
            half4 fragShadow(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDepth
            #pragma fragment fragDepth
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings   { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vertDepth(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return o;
            }
            half fragDepth(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDN
            #pragma fragment fragDN
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings   { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vertDN(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }
            half4 fragDN(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0.0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
