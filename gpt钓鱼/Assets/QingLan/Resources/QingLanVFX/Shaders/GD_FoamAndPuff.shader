// Translated from Godot4_Earth_Water_Wind_Spells:
//   - fx/shared/water_foam.gdshader (Mode 0: 7-bubble popping water foam cluster)
//   - fx/shared/puff.gdshader + Binbun explosion_smoke.gdshader (Mode 1: 3-tone eroding cartoon smoke/poof)
Shader "QingLan/GD_FoamAndPuff"
{
    Properties
    {
        [Enum(WaterFoamBubbles,0,StylizedSmokePuff,1)] _Mode ("Mode", Float) = 0
        [HDR] _Core ("Core / Light Tone", Color) = (0.98, 1.0, 1.0, 1.0)
        [HDR] _Body ("Body / Mid Shaded", Color) = (0.62, 0.90, 0.90, 1.0)
        _Rim ("Rim / Dark Tone", Color) = (0.14, 0.55, 0.60, 1.0)
        _PopFrom ("Bubble Pop Start", Range(0.05, 0.95)) = 0.35
        _Opacity ("Opacity", Range(0.0, 1.0)) = 0.62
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

            float _Mode, _PopFrom, _Opacity, _ManualAge;
            half4 _Core, _Body, _Rim;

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
                o.uv = v.uvAgeSeed.xy;
                float age = gd_resolve_age(v.uvAgeSeed.z, _ManualAge);
                o.ageSeed = float2(age, v.uvAgeSeed.w * 13.0);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float age = i.ageSeed.x;
                float seed = i.ageSeed.y;
                float2 p = float2(i.uv.x * 2.0 - 1.0, i.uv.y * 2.0 - 1.0);

                if (_Mode < 0.5)
                {
                    // --- water_foam.gdshader (7 popping bubbles) ---
                    float best = 9.0;
                    float2 at = float2(0.0, 0.0);
                    float bSize = 1.0;

                    [unroll]
                    for (int k = 0; k < 7; k++)
                    {
                        float fi = (float)k;
                        float2 c = (float2(fx_hash(float2(fi, seed)), fx_hash(float2(fi + 11.0, seed))) - 0.5) * (k == 0 ? 0.2 : 1.05);
                        float rad = lerp(0.16, 0.36, fx_hash(float2(fi + 23.0, seed))) * (k == 0 ? 1.3 : 1.0);
                        float popAge = (k == 0) ? 0.92 : lerp(_PopFrom, 0.95, fx_hash(float2(fi + 37.0, seed)));
                        float gone = step(popAge, age);
                        float d = length(p - c) / rad;
                        if (gone < 0.5 && d < best)
                        {
                            best = d;
                            at = c;
                            bSize = rad;
                        }
                    }

                    float aa = clamp(fwidth(best) * 1.5, 0.002, 0.4);
                    float2 h = (p - at) / max(bSize, 0.001);
                    float3 col = lerp(_Core.rgb, _Body.rgb, step(0.3, dot(h, float2(0.6, -0.6))));
                    col = lerp(col, float3(1.0, 1.0, 1.0), 1.0 - step(0.22, length(h - float2(-0.35, 0.35))));
                    col = lerp(col, _Rim.rgb, smoothstep(0.82 - aa, 0.82, best));
                    float alpha = (1.0 - smoothstep(1.0 - aa, 1.0, best)) * _Opacity * (1.0 - smoothstep(0.88, 1.0, age)) * i.color.a;
                    return half4(col * i.color.rgb, saturate(alpha));
                }
                else
                {
                    // --- puff.gdshader (3-tone FBM cartoon smoke / poof / explosion cloud) ---
                    float n = fx_fbm(p * 1.8 + seed);
                    float body = 1.0 - length(p) + (n - 0.5) * 0.72;
                    float cut = lerp(0.12, 0.82, age * age);
                    float lit = p.y * 0.5 + (n - 0.5) * 1.2 + 0.25;
                    float3 col = lerp(_Rim.rgb, lerp(_Rim.rgb, _Core.rgb, 0.55), step(-0.1, lit));
                    col = lerp(col, _Core.rgb, step(0.35, lit));
                    // Optional fiery core tint via vertex color & _Body
                    col = lerp(col, _Body.rgb, (1.0 - smoothstep(0.0, 0.35, age)) * 0.45);
                    float alpha = smoothstep(cut, cut + 0.06, body) * _Opacity * (1.0 - smoothstep(0.75, 1.0, age)) * i.color.a;
                    return half4(col * i.color.rgb, saturate(alpha));
                }
            }
            ENDCG
        }
    }
}
