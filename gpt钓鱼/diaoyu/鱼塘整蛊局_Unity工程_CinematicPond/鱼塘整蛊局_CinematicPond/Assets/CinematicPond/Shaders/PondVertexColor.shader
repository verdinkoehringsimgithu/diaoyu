// 芦苇丛烘焙网格专用：顶点色 + 半兰伯特 + 环境项（Built-in RP ForwardBase）
Shader "CinematicPond/PondVertexColor"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Ambient ("Ambient Boost", Range(0, 1)) = 0.38
        _Wrap ("Diffuse Wrap", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _Color;
            float _Ambient;
            float _Wrap;

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float3 wnormal : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };

            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wnormal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color * _Color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.wnormal);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                // 半兰伯特 + 透光包裹：芦苇叶在逆光下也有层次
                float ndl = saturate((dot(n, l) + _Wrap) / (1.0 + _Wrap));
                fixed3 light = _LightColor0.rgb * ndl * 0.78 + fixed3(0.20, 0.26, 0.42) * _Ambient;
                fixed3 col = i.color.rgb * light;
                fixed4 o = fixed4(col, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, o);
                return o;
            }
            ENDCG
        }
    }
    FallBack Off
}
