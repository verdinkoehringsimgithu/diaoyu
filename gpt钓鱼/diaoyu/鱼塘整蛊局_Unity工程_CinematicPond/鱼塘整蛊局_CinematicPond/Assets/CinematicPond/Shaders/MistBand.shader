// 漂移雾带：程序化 fbm 云絮 + 边缘羽化 + 缓慢流动（Blend One One 叠加发光，ZWrite Off，被前景遮挡）
// 用于远山/远岸之间的暮色薄雾，让背景有空气透视层次
Shader "CinematicPond/MistBand"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.7, 0.78, 1)
        _Intensity ("Intensity", Float) = 0.4
        _Scale ("Noise Scale (x,y)", Vector) = (3.2, 1.15, 0, 0)
        _Speed ("Flow Speed", Float) = 0.035
        _Soft ("Edge Softness", Range(0.05, 0.6)) = 0.3
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" "ForceNoShadowCasting" = "True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Intensity;
            float4 _Scale;
            float _Speed;
            float _Soft;
            float _Seed;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash(i);
                float b = hash(i + float2(1, 0));
                float c = hash(i + float2(0, 1));
                float d = hash(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += vnoise(p) * amp;
                    p = p * 2.03 + float2(17.3, 9.1);
                    amp *= 0.5;
                }
                return v;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y * _Speed;
                float2 p = float2(uv.x * _Scale.x + t, uv.y * _Scale.y + _Seed + t * 0.23);
                float n = fbm(p);
                float n2 = fbm(p * 2.1 - float2(t * 1.7, 0));
                n = n * 0.72 + n2 * 0.28;
                // 边缘羽化：横向两端淡出、纵向上下淡出
                float ex = smoothstep(0.0, 0.18, uv.x) * smoothstep(1.0, 0.82, uv.x);
                float ey = smoothstep(0.0, _Soft, uv.y) * smoothstep(1.0, 1.0 - _Soft, uv.y);
                float a = smoothstep(0.34, 0.86, n) * ex * ey * _Intensity;
                return fixed4(_Color.rgb * a, a);
            }
            ENDCG
        }
    }
    FallBack Off
}
