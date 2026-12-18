// 鱼塘整蛊局 · 暮色山塘 — 鱼塘水面着色器（Unity Built-in RP）
// 与 Web 版 three.js PondWaterShader 同款算法：多组水法线扰动 + 菲涅尔 + 平面反射 + 深浅水色 + 焦散 + 太阳高光 + 岸沿泡沫
// 反射贴图由 PondWater.cs 每帧渲染（镜像相机）后写入 _ReflectionTex
Shader "CinematicPond/PondWater"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.012, 0.067, 0.106, 1)
        _ShallowColor ("Shallow Color", Color) = (0.047, 0.208, 0.251, 1)
        _ReflTint ("Reflection Tint", Color) = (0.77, 0.84, 0.95, 1)
        _NormalA ("Water Normal A (RG)", 2D) = "bump" {}
        _NormalB ("Water Normal B (RG)", 2D) = "bump" {}
        _Caustics ("Caustics", 2D) = "black" {}
        _Opacity ("Opacity", Range(0, 1)) = 0.8
        _Distort ("Distortion", Range(0, 1)) = 0.4
        _PondRadius ("Pond Radius (world)", Float) = 9.44
        _FoamEdge ("Foam Edge (inner, outer, strength)", Vector) = (8.95, 9.42, 0.42, 0)
        _SunColor ("Sun Color", Color) = (1.0, 0.77, 0.56, 1)
        _SunDir ("Sun Direction (to sun)", Vector) = (0.52, 0.31, -0.79, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "ForceNoShadowCasting" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            sampler2D _ReflectionTex;
            sampler2D _NormalA;
            sampler2D _NormalB;
            sampler2D _Caustics;
            float4x4 _ReflectionMatrix;

            fixed4 _DeepColor;
            fixed4 _ShallowColor;
            fixed4 _ReflTint;
            fixed4 _SunColor;
            float4 _SunDir;
            float4 _FoamEdge;
            float _Opacity;
            float _Distort;
            float _PondRadius;
            float _PondTime;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 refl : TEXCOORD0;
                float3 wpos : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                float4 wp = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0));
                o.wpos = wp.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp.xyz, 1.0));
                o.refl = mul(_ReflectionMatrix, float4(wp.xyz, 1.0));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.wpos.xz;
                float r = length(p);
                clip(_PondRadius - r);

                float t = _PondTime;
                float3 n1 = tex2D(_NormalA, p * 0.07 + float2(t * 0.016, t * 0.011)).xyz * 2.0 - 1.0;
                float3 n2 = tex2D(_NormalB, p * 0.115 + float2(-t * 0.012, t * 0.019)).xyz * 2.0 - 1.0;
                float3 n3 = tex2D(_NormalA, p * 0.26 + float2(t * 0.026, -t * 0.021)).xyz * 2.0 - 1.0;
                float2 nxz = (n1.xy * 0.6 + n2.xy * 0.45 + n3.xy * 0.28) * _Distort;
                float3 nrm = normalize(float3(nxz.x, 1.0, nxz.y));

                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                float ndv = max(dot(nrm, V), 0.0);
                float fres = 0.07 + 0.93 * pow(1.0 - ndv, 3.4);

                float2 ruv = i.refl.xy / max(i.refl.w, 0.0001) + nrm.xz * (0.012 + 0.022 * (1.0 - ndv));
                fixed3 refl = tex2D(_ReflectionTex, saturate(ruv)).rgb * _ReflTint.rgb;

                float shal = smoothstep(9.2, 5.4, r);
                fixed3 body = lerp(_DeepColor.rgb, _ShallowColor.rgb, shal * 0.8 + nrm.x * 0.06);
                float ca = tex2D(_Caustics, p * 0.13 + nrm.xz * 0.16 + float2(t * 0.022, t * 0.015)).r;
                float ca2 = tex2D(_Caustics, p * 0.075 - nrm.xz * 0.1 - float2(t * 0.011, t * 0.019)).r;
                body += _ShallowColor.rgb * (ca * 0.15 + ca2 * 0.08) * (0.25 + 0.75 * shal);

                fixed3 col = lerp(body, refl, saturate(fres + 0.1));

                float3 L = normalize(_SunDir.xyz);
                float3 H = normalize(L + V);
                float spec = pow(max(dot(nrm, H), 0.0), 260.0);
                float glit = pow(max(dot(nrm, H), 0.0), 34.0);
                col += _SunColor.rgb * (spec * 2.2 + glit * 0.12);

                float rim = 1.0 - smoothstep(_PondRadius - 0.14, _PondRadius, r);
                float edge = smoothstep(_FoamEdge.x, _FoamEdge.y, r);
                float fn = tex2D(_NormalA, p * 0.6 + float2(t * 0.05, t * 0.03)).x * 0.5
                         + tex2D(_NormalB, p * 0.9 - float2(t * 0.04, 0.0)).y * 0.5;
                float foam = edge * smoothstep(0.42, 0.66, fn + edge * 0.12) * _FoamEdge.z * rim;
                col = lerp(col, float3(0.52, 0.62, 0.66), foam);

                float alpha = saturate((_Opacity + fres * 0.26) * rim);
                alpha = max(alpha, foam * 0.85);

                fixed4 o = fixed4(col, alpha);
                UNITY_APPLY_FOG(i.fogCoord, o);
                return o;
            }
            ENDCG
        }
    }
    FallBack Off
}
