// Translated from GodotLootVFX (BinbunVFX):
//   - glow_tube.gdshader (Mode 0: Chest / Buff Loot God-Ray Beam with Fresnel & Scrolling Streaks)
//   - billboard_flare.gdshader (Mode 1: Polar Radial Sunburst Flare)
Shader "QingLan/GD_LootGlowTube"
{
    Properties
    {
        [Enum(GlowTubeBeam,0,RadialSunburstFlare,1)] _Mode ("Mode", Float) = 0
        [HDR] _PrimaryColor ("Primary Color", Color) = (1.0, 0.94, 0.72, 1.0)
        [HDR] _SecondaryColor ("Secondary Color", Color) = (0.95, 0.62, 0.08, 1.0)
        _Emission ("Emission", Range(0.5, 10.0)) = 2.6
        _HueVariation ("Hue Shimmer", Range(0.0, 0.3)) = 0.05
        _NoiseTex ("Noise Texture", 2D) = "gray" {}
        _UseTexNoise ("Use Noise Texture", Float) = 0.0
        _Streaks ("Streaks Count", Float) = 10.0
        _Density ("Streak Density", Range(0.1, 1.2)) = 0.68
        _Scroll ("Scroll Speed", Float) = 1.1
        _Scale ("Gradient Scale", Float) = 1.0
        _EdgeHardness ("Edge Hardness", Range(0.0, 1.0)) = 0.05
        _Fade ("Master Fade", Range(0.0, 1.0)) = 1.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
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

            sampler2D _NoiseTex;
            half4 _PrimaryColor, _SecondaryColor;
            float _Mode, _Emission, _HueVariation, _UseTexNoise, _Streaks, _Density, _Scroll, _Scale, _EdgeHardness, _Fade;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 worldNormal : TEXCOORD2;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float sample_loot_noise(float2 uv)
            {
                float tVal = tex2Dlod(_NoiseTex, float4(uv, 0.0, 0.0)).r;
                float pVal = fx_noise(uv * 5.0);
                return lerp(pVal, tVal, step(0.5, _UseTexNoise));
            }

            half4 frag(v2f i) : SV_Target
            {
                float noise = sample_loot_noise(i.uv * 2.0 + float2(0.0, -_Time.y * 0.25));

                if (_Mode < 0.5)
                {
                    // --- glow_tube.gdshader ---
                    float vFade = smoothstep(0.0, 0.14, i.uv.y) * pow(saturate(1.0 - i.uv.y), 1.35);
                    float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                    float fresnel = abs(dot(normalize(i.worldNormal), viewDir));
                    fresnel = pow(saturate(fresnel), 1.65);

                    float detail = abs(gd_mod((i.uv.x - 0.5) * _Streaks + _Time.y * _Scroll, 2.0) - 1.0);
                    detail = saturate(sqrt(max(detail, 0.0)) * 1.4 - (1.0 - _Density));

                    float glow = vFade * fresnel * (0.45 + 0.85 * detail);
                    float ledge = 0.03 * _EdgeHardness;
                    float redge = lerp(0.45, 0.05, _EdgeHardness);
                    glow = smoothstep(ledge, redge, glow);
                    glow = lerp(glow, gd_overlay(glow, noise), 0.35);

                    float3 col = lerp(_SecondaryColor.rgb, _PrimaryColor.rgb, fresnel);
                    col = gd_shift_hue(col, (noise * 2.0 - 1.0) * _HueVariation);
                    return half4(col * (_Emission * 0.75), saturate(glow * _Fade));
                }
                else
                {
                    // --- billboard_flare.gdshader ---
                    float2 centered = i.uv * 2.0 - 1.0;
                    float radius = length(centered);
                    float angle = atan2(centered.y, centered.x) / GD_TAU + 0.5;

                    float g1 = sin(angle * GD_PI * (_Streaks * 0.4) + _Time.y * _Scroll);
                    float g2 = -sin(angle * GD_PI * _Streaks - _Time.y * _Scroll);
                    float val = saturate(g1 * g2);
                    float flareMask = pow(max(sin(saturate(radius) * GD_PI), 0.0), 4.0) * saturate(1.0 - radius);
                    val = pow(max(val, 0.0001), saturate(radius) * 1.5) * flareMask;

                    float core = exp(-radius * radius * 11.0);
                    float total = saturate(val * 0.85 + core * 0.9);

                    float3 col = lerp(_SecondaryColor.rgb, _PrimaryColor.rgb, saturate(core + val * 0.5));
                    col = gd_shift_hue(col, (noise * 2.0 - 1.0) * _HueVariation);
                    return half4(col * _Emission, saturate(total * _Fade));
                }
            }
            ENDCG
        }
    }
}
