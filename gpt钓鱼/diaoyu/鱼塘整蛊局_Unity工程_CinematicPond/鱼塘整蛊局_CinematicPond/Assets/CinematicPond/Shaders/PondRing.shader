// 观众脚下水波光环：UV 径向软环（加法混合），替代网页端 canvas 生成的环形贴图
Shader "CinematicPond/PondRing"
{
    Properties
    {
        _Color ("Color (A = strength)", Color) = (0.74, 0.84, 0.89, 0.5)
        _Intensity ("Intensity", Float) = 1.1
        _Inner ("Inner Fill", Range(0, 1)) = 0.16
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+5" "RenderType" = "Transparent" "IgnoreProjector" = "True" "ForceNoShadowCasting" = "True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            fixed4 _Color;
            float _Intensity, _Inner;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float d = length(i.uv - 0.5) * 2.0;
                float ring = smoothstep(0.58, 0.84, d) * (1.0 - smoothstep(0.9, 1.0, d));
                float fill = smoothstep(0.15, 0.8, d) * _Inner * (1.0 - smoothstep(0.82, 0.95, d));
                float a = saturate(ring + fill) * _Color.a;
                return fixed4(_Color.rgb * _Intensity, a);
            }
            ENDCG
        }
    }
    FallBack Off
}
