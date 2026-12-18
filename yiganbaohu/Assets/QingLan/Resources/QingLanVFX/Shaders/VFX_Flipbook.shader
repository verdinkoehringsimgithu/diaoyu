// Dedicated Flipbook & Sprite Particle Shader using standard Unity Shuriken default vertex streams.
// Supports both Straight-Alpha (Stylized17 *_alpha.png, Cozy 4x4) and Soft-Additive sprite sheets.
Shader "QingLan/VFX_Flipbook"
{
    Properties
    {
        _MainTex ("Flipbook Sprite Sheet", 2D) = "white" {}
        [HDR] _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Gain ("Brightness Gain", Range(0.2, 4.0)) = 1.15
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dest Blend (10=Alpha, 1=Add)", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Blend SrcAlpha [_DstBlend]
        Cull Off
        Lighting Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            half4 _Tint;
            float _Gain;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 tex = tex2D(_MainTex, i.uv);
                half3 rgb = tex.rgb * _Tint.rgb * i.color.rgb * _Gain;
                half a = saturate(tex.a * _Tint.a * i.color.a);
                return half4(rgb, a);
            }
            ENDCG
        }
    }
}
