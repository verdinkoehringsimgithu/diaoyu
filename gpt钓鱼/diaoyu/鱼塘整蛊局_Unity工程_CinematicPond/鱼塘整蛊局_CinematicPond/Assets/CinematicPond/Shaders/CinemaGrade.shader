// 电影调色后期（挂在主相机上，由 CinemaPostFX.cs 驱动）
// 移植自 Web 版 gradePass：色差 / 曝光 / 青橙分离 / 饱和 / 对比 / 暗角 / 胶片颗粒
Shader "Hidden/CinematicPond/CinemaGrade"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Exposure ("Exposure", Float) = 0.98
        _Contrast ("Contrast", Float) = 1.07
        _Saturation ("Saturation", Float) = 1.03
        _Vignette ("Vignette", Float) = 0.48
        _Grain ("Film Grain", Float) = 0.02
        _CA ("Chromatic Aberration", Float) = 0.004
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Exposure, _Contrast, _Saturation, _Vignette, _Grain, _CA;

            float hash21(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            // ACES filmic 近似（与 three.js ACESFilmicToneMapping 同族），输入线性 HDR
            float3 ACESFilm(float3 x)
            {
                x *= 0.6;
                return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 d = i.uv - 0.5;
                float r2 = dot(d, d);
                fixed3 col;
                col.r = tex2D(_MainTex, 0.5 + d * (1.0 + _CA * r2 * 4.0)).r;
                col.g = tex2D(_MainTex, i.uv).g;
                col.b = tex2D(_MainTex, 0.5 + d * (1.0 - _CA * r2 * 4.0)).b;

                col *= _Exposure;
                float l = dot(col, float3(0.2126, 0.7152, 0.0722));
                col += float3(-0.012, 0.012, 0.036) * (1.0 - smoothstep(0.0, 0.5, l));
                col += float3(0.06, 0.022, -0.026) * smoothstep(0.3, 1.1, l);
                col = lerp(fixed3(l, l, l), col, _Saturation);
                col = (col - 0.18) * _Contrast + 0.18;

                float v = smoothstep(1.02, 0.28, length(d * float2(1.0, 1.08)));
                col *= lerp(1.0, v, _Vignette);

                // 电影级色调映射（线性 HDR → 显示）
                col = ACESFilm(max(col, 0.0));

                float g = hash21(i.uv * float2(1920.0, 1080.0) + frac(_Time.y) * float2(113.1, 271.7));
                col += (g - 0.5) * _Grain * (0.55 + 0.45 * (1.0 - smoothstep(0.0, 0.45, l)));

                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }
    }
    FallBack Off
}
