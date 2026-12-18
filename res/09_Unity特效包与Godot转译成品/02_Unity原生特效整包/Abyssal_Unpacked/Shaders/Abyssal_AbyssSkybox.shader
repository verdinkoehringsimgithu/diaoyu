// ============================================================================
//  ABYSSAL / Abyss Skybox  (Unity 6 URP, skybox material)
//  Underwater "sky": depth gradient, sun glow from the main light direction
//  and a rippling Snell's-window caustic pattern when looking up.
//  Assign via Window > Rendering > Lighting > Environment > Skybox Material.
// ============================================================================
Shader "Abyssal/Abyss Skybox"
{
    Properties
    {
        _SurfaceColor ("Surface Color (up)", Color) = (0.02, 0.14, 0.25, 1)
        _DeepColor ("Deep Color (horizon/down)", Color) = (0.002, 0.012, 0.035, 1)
        [HDR] _SunColor ("Sun Color", Color) = (0.55, 0.85, 0.95, 1)
        _SunGlow ("Sun Glow", Range(0, 4)) = 0.7
        _SunGlowPower ("Sun Glow Tightness", Range(1, 64)) = 9
        _WindowStrength ("Snell's Window Ripples", Range(0, 2)) = 0.35
        _WindowScale ("Ripple Scale", Float) = 2.2
        _WindowSpeed ("Ripple Speed", Float) = 0.8
        [Toggle] _UseMainLight ("Use Main Light Direction", Float) = 1
        _SunDirection ("Sun Direction (if not main light)", Vector) = (0.15, 1, 0.55, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Skybox"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "AbyssalCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4  _SurfaceColor;
                half4  _DeepColor;
                half4  _SunColor;
                float  _SunGlow;
                float  _SunGlowPower;
                float  _WindowStrength;
                float  _WindowScale;
                float  _WindowSpeed;
                float  _UseMainLight;
                float4 _SunDirection;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings   { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dir = input.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 rd = normalize(i.dir);
                float3 sunDir = _UseMainLight > 0.5 ? _MainLightPosition.xyz : normalize(_SunDirection.xyz);
                float h = rd.y;
                float3 col = lerp(_DeepColor.rgb * 0.6, _DeepColor.rgb, smoothstep(-1.0, 0.0, h));
                col = lerp(col, _SurfaceColor.rgb, smoothstep(0.0, 0.9, h));
                if (h > 0.0)
                {
                    float2 suv = rd.xz / (h + 0.15);
                    float c = Abyssal_Caustic(suv * _WindowScale, _Time.y * _WindowSpeed);
                    col += _SunColor.rgb * c * smoothstep(0.35, 0.95, h) * _WindowStrength;
                }
                col += _SunColor.rgb * pow(saturate(dot(rd, sunDir)), _SunGlowPower) * _SunGlow;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
