// ============================================================================
//  ABYSSAL / Bioluminescent  (Unity 6 URP, transparent, premultiplied-additive)
//  For jellyfish, siphonophores, glowing plankton blobs, alien flora.
//  - Fresnel rim glow with two-colour gradient (core -> rim)
//  - Travelling light bands along object height
//  - Heartbeat pulse, phase-randomised per object (no per-material setup)
//  - Optional bell "breathing" + tentacle sway vertex animation
//  Pair with a small Point Light child for light that spills onto the seabed.
// ============================================================================
Shader "Abyssal/Bioluminescent"
{
    Properties
    {
        [Header(Glow)]
        [HDR] _CoreColor ("Core Color", Color) = (0.15, 0.95, 1.0, 1)
        [HDR] _RimColor ("Rim Color", Color) = (0.85, 0.35, 1.0, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.6
        _RimIntensity ("Rim Intensity", Range(0, 10)) = 1.9
        _BaseIntensity ("Body Intensity", Range(0, 2)) = 0.12
        _Opacity ("Body Opacity", Range(0, 1)) = 0.15

        [Header(Bands)]
        _BandIntensity ("Band Intensity", Range(0, 4)) = 0.55
        _BandFrequency ("Band Frequency (per m)", Float) = 3.5
        _BandSpeed ("Band Speed", Float) = 0.9

        [Header(Pulse)]
        _PulseSpeed ("Pulse Speed", Float) = 2.2
        _GlobalIntensity ("Global Intensity", Range(0, 8)) = 1

        [Header(Vertex Animation)]
        [Toggle(_ABYSSAL_JELLY_MOTION)] _JellyMotion ("Bell + Tentacle Motion", Float) = 1
        _BreathAmount ("Bell Breathing", Range(0, 0.3)) = 0.09
        _TentacleSway ("Tentacle Sway (m per m)", Range(0, 0.5)) = 0.12
        _TentacleStartY ("Tentacle Start (object Y)", Float) = -0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        LOD 200

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "AbyssalCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4  _CoreColor;
            half4  _RimColor;
            float  _RimPower;
            float  _RimIntensity;
            float  _BaseIntensity;
            float  _Opacity;
            float  _BandIntensity;
            float  _BandFrequency;
            float  _BandSpeed;
            float  _PulseSpeed;
            float  _GlobalIntensity;
            float  _BreathAmount;
            float  _TentacleSway;
            float  _TentacleStartY;
        CBUFFER_END

        float3 Jelly_Animate(float3 positionOS, float phase)
        {
        #if defined(_ABYSSAL_JELLY_MOTION)
            float t = _Time.y;
            float s = 1.0 + _BreathAmount * sin(t * _PulseSpeed + phase * ABYSSAL_TAU);
            float bell = step(_TentacleStartY, positionOS.y);
            // Bell: widen while flattening (volume-ish preserving)
            positionOS.xz *= lerp(1.0, s, bell);
            positionOS.y = lerp(positionOS.y, _TentacleStartY + (positionOS.y - _TentacleStartY) / s, bell);
            // Tentacles: sway grows with distance below the bell
            float d = max(_TentacleStartY - positionOS.y, 0.0);
            float a = atan2(positionOS.z, positionOS.x);
            positionOS.x += sin(t * 1.3 + d * 1.7 + a * 3.0 + phase * 10.0) * _TentacleSway * d;
            positionOS.z += cos(t * 1.1 + d * 1.4 + a * 3.0 + phase * 7.0) * _TentacleSway * d;
        #endif
            return positionOS;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha   // premultiplied: emission adds, body slightly occludes
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _ABYSSAL_JELLY_MOTION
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
                float  yLocal     : TEXCOORD2;
                float  phase      : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float phase = Abyssal_ObjectPhase();
                float3 pOS = Jelly_Animate(input.positionOS.xyz, phase);
                o.positionWS = TransformObjectToWorld(pOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.yLocal = input.positionOS.y;
                o.phase = phase;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 e = Abyssal_Biolum(n, v, i.yLocal, _CoreColor.rgb, _RimColor.rgb, _Time.y, i.phase,
                                          _RimPower, _BandFrequency, _BandSpeed, _PulseSpeed,
                                          _RimIntensity, _BandIntensity, _BaseIntensity) * _GlobalIntensity;
                // fog: fade emission towards black (additive content must not pick up fog colour)
                e = MixFogColor(e, half3(0, 0, 0), i.fogFactor);
                half alpha = _Opacity * (1.0 - pow(1.0 - abs(dot(n, v)), _RimPower));
                return half4(e, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
