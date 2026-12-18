// Translated from Godot4_Earth_Water_Wind_Spells/fx/shared/water_band.gdshader
// Designed for an uncapped unit cylinder mesh (radius = 1, y in [-0.5, 0.5]).
// Supports 3 shapes via parameters:
//   1) Water Crown (splash burst flinging droplets: _Flare > 0, _Fingers > 0)
//   2) Expanding Tidal Wave (_RadiusFrom -> _RadiusTo, _Waves > 0)
//   3) Swirling Water Ribbon (_Arc < 1, _Spin != 0)
Shader "QingLan/GD_WaterBand"
{
    Properties
    {
        [HDR] _Core ("Foam Crest", Color) = (0.98, 1.0, 1.0, 1.0)
        [HDR] _Body ("Water Body", Color) = (0.42, 0.86, 0.86, 1.0)
        _Rim ("Outline & Inside", Color) = (0.10, 0.52, 0.56, 1.0)
        [HDR] _Shallow ("Shallow Streaks", Color) = (0.72, 0.96, 0.95, 1.0)
        _RadiusFrom ("Radius From (m)", Float) = 0.25
        _RadiusTo ("Radius To (m)", Float) = 0.65
        _Ease ("Expand Ease", Float) = 2.0
        _Height ("Max Height (m)", Float) = 0.9
        _Rise ("Rise Fraction", Range(0.0, 1.0)) = 0.18
        _SinkFrom ("Sink From", Range(0.0, 1.0)) = 0.45
        _Flare ("Top Flare", Float) = 0.55
        _Arc ("Ribbon Arc", Range(0.05, 1.0)) = 1.0
        _Spin ("Spin (turns/sec)", Float) = 0.0
        _Fingers ("Crown Fingers", Float) = 9.0
        _Waves ("Top Waves", Float) = 5.0
        _Crest ("Foam Crest Ratio", Range(0.0, 1.0)) = 0.24
        _Lift ("Ribbon Bob Lift", Float) = 0.0
        _Opacity ("Opacity", Range(0.0, 1.0)) = 0.56
        _FadeIn ("Fade In", Range(0.0, 0.5)) = 0.0
        _FadeFrom ("Fade Out From", Range(0.0, 1.0)) = 0.72
        _ManualAge ("Manual Age (0..1)", Range(0.0, 1.0)) = 0.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        Lighting Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "GodotVfxCommon.cginc"

            half4 _Core, _Body, _Rim, _Shallow;
            float _RadiusFrom, _RadiusTo, _Ease, _Height, _Rise, _SinkFrom, _Flare;
            float _Arc, _Spin, _Fingers, _Waves, _Crest, _Lift, _Opacity, _FadeIn, _FadeFrom, _ManualAge;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float4 uvAgeSeed : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float4 params : TEXCOORD0; // x = u, y = v, z = tall, w = around
                float2 tAndFront : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                float3 worldNormal : TEXCOORD3;
            };

            v2f vert(appdata a)
            {
                v2f o;
                float t = (_ManualAge > 0.0001) ? saturate(_ManualAge) : saturate(a.uvAgeSeed.z);
                float radius = lerp(_RadiusFrom, _RadiusTo, 1.0 - pow(max(1.0 - t, 0.0), _Ease));
                float up = (_Rise > 0.0 ? (1.0 - pow(max(1.0 - saturate(t / _Rise), 0.0), 2.0)) : 1.0)
                         * (1.0 - smoothstep(_SinkFrom, 1.0, t));
                float u = a.uvAgeSeed.x;
                float v = saturate(a.vertex.y + 0.5);
                float tall = _Height * max(up, 0.001);
                float rr = radius * (1.0 + _Flare * v);
                float around = GD_TAU * rr;
                float bob = _Lift * sin((u - _Time.y * _Spin) * GD_TAU * 2.0);

                float3 displaced = float3(a.vertex.x * rr, v * tall + bob, a.vertex.z * rr);
                o.pos = UnityObjectToClipPos(float4(displaced, 1.0));
                o.color = a.color;
                o.params = float4(u, v, tall, around);
                o.tAndFront = float2(t, 1.0);
                o.worldPos = mul(unity_ObjectToWorld, float4(displaced, 1.0)).xyz;
                o.worldNormal = UnityObjectToWorldNormal(a.normal);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float u = i.params.x;
                float v = i.params.y;
                float tall = i.params.z;
                float around = i.params.w;
                float t = i.tAndFront.x;

                float y = v * tall;
                bool isRibbon = _Arc < 0.999;
                float k = frac(u - _Time.y * _Spin) / max(_Arc, 0.001);
                float taper = isRibbon ? (smoothstep(0.0, 0.25, k) * (1.0 - smoothstep(0.7, 1.0, k)) * step(k, 1.0)) : 1.0;
                float bump = 0.5 + 0.5 * sin(u * GD_TAU * _Waves + _Time.y * 3.0);
                float top = tall * (_Fingers > 0.0 ? 0.62 : 1.0) * lerp(0.86, 1.0, bump);

                float fCnt = max(_Fingers, 1.0);
                float fu = frac(u * fCnt);
                float h = fx_hash(float2(floor(u * fCnt), 3.0));
                float side = (fu - 0.5) * around / fCnt;
                float reach = tall * 0.3 * lerp(0.45, 1.0, h) * step(0.5, _Fingers);
                float edge = top + reach * pow(max(1.0 - abs(side) / 0.09, 0.0), 1.5);
                float dropDenom = 0.05 * step(0.35, h) * step(0.5, _Fingers) + 0.0001;
                float drop = length(float2(side, y - (top + reach + 0.05 + 0.1 * t))) / dropDenom;

                float lo = isRibbon ? (tall * 0.5 * (1.0 - taper)) : 0.0;
                float hi = isRibbon ? (tall * 0.5 * (1.0 + taper)) : edge;
                float d = (hi - y) / max(hi - lo, 0.0001);
                float aa = clamp(fwidth(d) * 1.5, 0.002, 0.3);
                float shape = smoothstep(0.0, aa, d) * smoothstep(0.0, aa, 1.0 - d) * step(0.0001, taper);

                float ang = (u - _Time.y * _Spin) * GD_TAU;
                float streak = step(0.72, fx_noise(float2(cos(ang), sin(ang)) * around * 0.35 + float2(0.0, y * 9.0 / max(tall, 0.05) - _Time.y * 2.0)));

                float3 col = lerp(lerp(_Body.rgb, _Rim.rgb, 0.3), _Body.rgb, smoothstep(0.85, 0.6, d));
                col = lerp(col, _Shallow.rgb, max(streak * 0.6, smoothstep(0.45, 0.3, d)));
                col = lerp(col, _Core.rgb, step(d, _Crest) * step(0.0001, _Crest));

                float lineMask = isRibbon ? max(smoothstep(0.1, 0.0, d), smoothstep(0.9, 1.0, d)) : smoothstep(0.035, 0.0, d);
                col = lerp(col, _Rim.rgb, lineMask);

                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                if (dot(normalize(i.worldNormal), viewDir) < 0.0)
                {
                    col = lerp(col, _Rim.rgb, 0.45);
                }

                float drops = (1.0 - step(1.0, drop)) * (1.0 - shape);
                col = lerp(col, lerp(_Core.rgb, _Rim.rgb, smoothstep(0.6, 0.8, drop)), drops);

                float window = (_FadeIn > 0.0 ? smoothstep(0.0, _FadeIn, t) : 1.0) * (1.0 - smoothstep(_FadeFrom, 1.0, t));
                float alpha = max(shape, drops) * _Opacity * window;
                return half4(col, saturate(alpha));
            }
            ENDCG
        }
    }
}
