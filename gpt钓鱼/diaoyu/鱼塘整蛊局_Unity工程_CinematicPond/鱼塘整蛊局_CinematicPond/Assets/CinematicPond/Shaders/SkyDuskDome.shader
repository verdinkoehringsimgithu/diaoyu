// 暮色山塘 · 天空穹顶（等距柱状全景球，Cull Front 从内部观看）
// 与 Web 版 skyDome 着色器一致：_Rotation = -PI/2 时全景图 u=0.5 的晚霞光带正对 -Z
Shader "CinematicPond/SkyDuskDome"
{
    Properties
    {
        _MainTex ("Sky Equirect (2:1)", 2D) = "grey" {}
        _Rotation ("Rotation (rad)", Float) = -1.5707963
        _Intensity ("Intensity", Float) = 0.9
        _Tint ("Tint", Color) = (0.84, 0.92, 1.06, 1)
        _VShift ("V Shift (elevate sunset band)", Float) = 0.0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "IgnoreProjector" = "True" "PreviewType" = "Skybox" }
        Cull Front
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Rotation;
            float _Intensity;
            float _VShift;
            fixed4 _Tint;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = normalize(v.vertex.xyz);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float c = cos(_Rotation);
                float s = sin(_Rotation);
                float3 d = float3(i.dir.x * c + i.dir.z * s, i.dir.y, -i.dir.x * s + i.dir.z * c);
                float u = atan2(d.z, d.x) * 0.15915494 + 0.5;
                // Unity 纹理 v=0 在顶部：向上(d.y=1) → v=0
                float v = 0.5 - asin(clamp(d.y, -1.0, 1.0)) * 0.31830989 + _VShift;
                // 用显式 LOD0 采样：atan2 在分支切线处 du/dx 跳变，自动 mip 会在接缝选到最低级 mip 出现竖线
                fixed3 col = tex2Dlod(_MainTex, float4(u, v, 0.0, 0.0)).rgb * _Tint.rgb * _Intensity;
                // 地平线以下略压暗，和山体剪影衔接
                col *= lerp(float3(1.0, 1.0, 1.0), float3(0.8, 0.8, 0.88), smoothstep(0.497, 0.503, v - _VShift));
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    FallBack Off
}
