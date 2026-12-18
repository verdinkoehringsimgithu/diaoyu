Shader "OlafDev/CozyScrollingVFX_URP"
{
    Properties
    {
        _NoiseMap ("Seamless Noise / Mask (ns_01..10)", 2D) = "white" {}
        [HDR] _ColorBottom ("Warm Bottom Tint", Color) = (1.0, 0.85, 0.65, 0.85)
        [HDR] _ColorTop    ("Soft Top Tint", Color)    = (1.0, 0.96, 0.88, 0.0)
        [HDR] _RimColor    ("Fresnel Rim Glow", Color) = (1.0, 0.98, 0.90, 1.0)
        _ScrollSpeed ("Scroll Speed (XY)", Vector) = (0.05, 0.45, 0, 0)
        _Erosion ("Alpha Erosion", Range(0, 0.85)) = 0.22
        _RimPower ("Fresnel Power", Range(0.5, 6)) = 2.2
        _SwayAmount ("Gentle Breeze Sway", Range(0, 0.25)) = 0.045
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 posOS : POSITION; float3 normOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 posHCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normWS : TEXCOORD1; float3 viewWS : TEXCOORD2; };

            TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
            float4 _ColorBottom, _ColorTop, _RimColor, _ScrollSpeed;
            float _Erosion, _RimPower, _SwayAmount;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 p = IN.posOS.xyz;
                float ph = _Time.y * 2.0 + p.y * 4.5;
                p.x += sin(ph) * _SwayAmount * max(p.y, 0.0);
                p.z += cos(ph * 0.85) * _SwayAmount * 0.65 * max(p.y, 0.0);
                float3 posWS = TransformObjectToWorld(p);
                OUT.posHCS = TransformWorldToHClip(posWS);
                OUT.normWS = TransformObjectToWorldNormal(IN.normOS);
                OUT.viewWS = GetWorldSpaceViewDir(posWS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv - _Time.y * _ScrollSpeed.xy;
                half n = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, uv).r;
                half erode = smoothstep(_Erosion, _Erosion + 0.42, n + 0.16);
                half vFade = smoothstep(0.0, 0.15, IN.uv.y) * smoothstep(1.0, 0.72, IN.uv.y);
                half fres = pow(1.0 - abs(dot(normalize(IN.normWS), normalize(IN.viewWS))), _RimPower);
                half4 grad = lerp(_ColorBottom, _ColorTop, saturate(IN.uv.y));
                half3 col = grad.rgb + _RimColor.rgb * fres * 0.85;
                half alpha = saturate((erode * 0.78 + fres * 0.35) * vFade * _ColorBottom.a);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
