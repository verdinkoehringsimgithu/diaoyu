Shader "OlafDev/CozyFlipbookBillboard_URP"
{
    Properties
    {
        _MainTex ("4x4 Cozy Flipbook (Flipbooks_4x4/)", 2D) = "white" {}
        [HDR] _TintColor ("Tint Color", Color) = (1, 1, 1, 1)
        _EmissionBoost ("Glow Boost", Range(0.5, 3.0)) = 1.2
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
            // Enable ParticleSystem -> Texture Sheet Animation (Grid 4x4) in Unity!
            struct Attributes { float4 posOS : POSITION; float2 uv : TEXCOORD0; half4 col : COLOR; };
            struct Varyings { float4 posHCS : SV_POSITION; float2 uv : TEXCOORD0; half4 col : COLOR; };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _TintColor; float _EmissionBoost;
            Varyings vert(Attributes IN) {
                Varyings OUT;
                OUT.posHCS = TransformObjectToHClip(IN.posOS.xyz);
                OUT.uv = IN.uv; OUT.col = IN.col;
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                return half4(tex.rgb * IN.col.rgb * _TintColor.rgb * _EmissionBoost, tex.a * IN.col.a * _TintColor.a);
            }
            ENDHLSL
        }
    }
}
