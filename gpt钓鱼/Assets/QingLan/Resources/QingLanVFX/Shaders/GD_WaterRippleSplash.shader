// Translated from Godot4_Earth_Water_Wind_Spells:
//   - fx/shared/ripple.gdshaderinc (Mode 0: RippleRing)
//   - fx/shared/water_splash.gdshader (Mode 1: WaterSplash)
// Feeds from Unity ParticleSystem Custom Vertex Streams:
//   Position, Normal, Color, UV (TEXCOORD0.xy), AgePercent (TEXCOORD0.z), StableRandom.x (TEXCOORD0.w)
Shader "QingLan/GD_WaterRippleSplash"
{
    Properties
    {
        [Enum(RippleRing,0,WaterSplash,1)] _Mode ("Effect Mode", Float) = 0
        [HDR] _Core ("Core / Foam Crest", Color) = (0.98, 1.0, 0.99, 0.68)
        [HDR] _Body ("Water Body", Color) = (0.48, 0.90, 0.88, 1.0)
        _Rim ("Rim Outline", Color) = (0.12, 0.56, 0.60, 1.0)
        _Shallow ("Shallow / Trough", Color) = (0.35, 0.86, 0.86, 0.0)
        _Thickness ("Ring Thickness", Range(0.03, 0.5)) = 0.13
        _StartRadius ("Start Radius", Range(0.01, 0.6)) = 0.14
        _Reach ("Final Reach", Range(0.3, 1.0)) = 0.95
        _Ease ("Expand Ease", Range(0.5, 5.0)) = 2.2
        _Pop ("Initial Flash Disc", Range(0.0, 1.0)) = 0.25
        _Ticks ("Radial Splash Ticks", Float) = 6.0
        _Fingers ("Splash Fingers", Float) = 8.0
        _Jag ("Finger Jaggedness", Range(0.0, 0.9)) = 0.58
        _Hole ("Splash Inner Hole", Range(0.0, 0.95)) = 0.70
        _Delay ("Delay Fraction", Range(0.0, 0.8)) = 0.0
        _ManualAge ("Manual Age (-1 = Particle Stream)", Float) = -1.0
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

            float _Mode, _Thickness, _StartRadius, _Reach, _Ease, _Pop, _Ticks;
            float _Fingers, _Jag, _Hole, _Delay, _ManualAge;
            half4 _Core, _Body, _Rim, _Shallow;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float4 uvAgeSeed : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 ageSeed : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = float2(v.uvAgeSeed.x, 1.0 - v.uvAgeSeed.y);
                float age = gd_resolve_age(v.uvAgeSeed.z, _ManualAge);
                o.ageSeed = float2(age, v.uvAgeSeed.w);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float age = i.ageSeed.x;
                float rawSeed = i.ageSeed.y;
                float live = step(_Delay, age);
                float t = saturate((age - _Delay) / max(1.0 - _Delay, 0.001));
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);

                if (_Mode < 0.5)
                {
                    // --- ripple.gdshaderinc ---
                    float seed = floor(rawSeed * 10.0);
                    float radius = lerp(_StartRadius, _Reach, 1.0 - pow(max(1.0 - t, 0.0), _Ease));
                    float w = _Thickness * (0.15 + 0.85 * pow(max(1.0 - t, 0.0), 1.5));
                    float d = (radius - r) / max(w, 0.0001);
                    float aa = clamp(fwidth(d) * 1.5, 0.002, 0.45);
                    float crest = smoothstep(0.0, aa, d) * (1.0 - smoothstep(1.0 - aa, 1.0, d));
                    float disc = smoothstep(0.0, aa, d) * _Pop * (1.0 - smoothstep(0.04, 0.14, t));

                    float3 c = lerp(_Rim.rgb, _Body.rgb, smoothstep(0.3 - aa, 0.3, d));
                    c = lerp(c, _Core.rgb, smoothstep(0.6 - aa, 0.6, d));

                    float tickCount = max(_Ticks, 1.0);
                    float n = (atan2(p.y, p.x) / GD_TAU + 0.5) * tickCount;
                    float out_d = -d - 0.35;
                    float len = lerp(0.5, 1.4, fx_hash(float2(gd_mod(floor(n), tickCount), 4.0 + seed)));
                    float tw = 0.024 * (1.0 - out_d / max(len, 0.001));
                    float lateral = abs(frac(n) - 0.5) * GD_TAU / tickCount * r;
                    float tick = (1.0 - smoothstep(tw * 0.6, max(tw, 0.001), lateral))
                               * step(0.0, out_d) * step(out_d, len) * step(0.5, _Ticks) * (1.0 - t);

                    c = lerp(c, _Body.rgb, tick * (1.0 - max(crest, disc)));
                    float top = max(max(crest, disc), tick);
                    float low = _Shallow.a * smoothstep(0.0, aa, d - 1.0) * saturate(1.0 - (d - 1.0) / 2.5) * (1.0 - top);
                    float a = top + low;
                    float3 rgb = (c * top + _Shallow.rgb * low) / max(a, 0.0001);
                    a *= live * (1.0 - smoothstep(0.52, 1.0, t)) * _Core.a * i.color.a;
                    return half4(rgb * i.color.rgb, saturate(a));
                }
                else
                {
                    // --- water_splash.gdshader ---
                    float seed = floor(rawSeed * 10.0);
                    float turn = rawSeed * GD_TAU;
                    float2 dir = p / max(r, 0.0001);
                    float burst = 1.0 - pow(max(1.0 - saturate(t * 2.2), 0.0), 3.0);
                    float count = max(3.0, _Fingers + floor(fx_hash(float2(seed, 3.0)) * 2.999) - 1.0);
                    float jg = min(_Jag * lerp(0.65, 1.4, fx_hash(float2(seed, 7.0))), 0.9);
                    float n = frac(atan2(p.y, p.x) / GD_TAU + turn / GD_TAU + 1.0) * count;
                    float sheet = lerp(0.22, 0.58, burst) * (1.0 + 0.3 * (fx_noise(dir * 2.7 + float2(seed, t * 3.0)) - 0.5));
                    float fly = smoothstep(0.2, 1.0, t);

                    float len = 0.0;
                    float drop = 9.0;
                    float farDrop = 9.0;
                    float glint = 9.0;

                    [unroll]
                    for (int k = -1; k <= 1; k++)
                    {
                        float idx = floor(n) + (float)k;
                        float id = gd_mod(idx, count);
                        float h = fx_hash(float2(id, 5.0 + seed));
                        float off = n - idx - 0.5 - (fx_hash(float2(id, 19.0 + seed)) - 0.5) * 0.6;
                        float reach = sheet * lerp(0.28, 0.5, burst) * lerp(1.0 - jg, 1.0, h);
                        len = max(len, reach * (1.0 - smoothstep(0.35, 0.85, t)) * pow(max(1.0 - abs(off) * 2.0, 0.0), 2.2));
                        float lateral = off * GD_TAU / count * r;
                        float tip = sheet + reach + 0.05 + fly * 0.22 * (0.5 + h);
                        float dRad1 = max((0.055 - 0.025 * fly) * step(0.3, h), 0.0001);
                        float dRad2 = max((0.032 - 0.015 * fly) * step(0.65, h), 0.0001);
                        drop = min(drop, length(float2(r - tip, lateral)) / dRad1);
                        farDrop = min(farDrop, length(float2(r - tip - 0.07 - fly * 0.12, lateral)) / dRad2);
                        glint = min(glint, length(float2(r - tip + 0.02, lateral - 0.015)) / 0.055);
                    }

                    float edge = sheet + len;
                    float hole_r = sheet * _Hole * smoothstep(0.06, 0.6, t);
                    float s = (r - hole_r) / max(edge - hole_r, 0.0001);
                    float aa = clamp(fwidth(s) * 1.5, 0.002, 0.3);
                    float shape = smoothstep(0.0, aa, s) * (1.0 - smoothstep(1.0 - aa, 1.0, s));
                    float drops = max(1.0 - step(1.0, drop), 1.0 - step(1.0, farDrop));

                    float3 col = lerp(_Shallow.rgb, _Body.rgb, smoothstep(0.3 - aa, 0.3, s));
                    col = lerp(col, _Core.rgb, smoothstep(0.66 - aa, 0.66, s));
                    col = lerp(col, _Core.rgb, step(0.4, s) * step(s, 0.52) * step(0.55, dot(dir, float2(-0.7, 0.7))));
                    col = lerp(col, _Rim.rgb, smoothstep(0.86 - aa, 0.86, s));
                    col = lerp(col, lerp(_Body.rgb, _Rim.rgb, smoothstep(0.55, 0.75, drop)), drops * (1.0 - shape));
                    col = lerp(col, _Core.rgb, drops * (1.0 - shape) * (1.0 - step(0.35, glint)));
                    col = lerp(_Core.rgb, col, smoothstep(0.04, 0.14, t));

                    float alpha = max(shape * lerp(0.75, 1.0, smoothstep(0.0, 0.3, s)), drops)
                                * live * (1.0 - smoothstep(0.68, 1.0, t)) * i.color.a;
                    return half4(col * i.color.rgb, saturate(alpha));
                }
            }
            ENDCG
        }
    }
}
