// Translated from REEBOO vfx_particle.gdshaderinc + Binbun StylizedHitFX four_point_star.gdshader
// Universal stylized particle & flipbook shader for Unity Built-in Shuriken ParticleSystem:
//   Shape 0 = Texture / Sprite Sheet Flipbook (_MainTex)
//   Shape 1 = Soft Dot
//   Shape 2 = Four-Point Star (Binbun four_point_star.gdshader)
//   Shape 3 = Cross Ray Flare (REEBOO Flare)
//   Shape 4 = Tapered Streak (REEBOO Streak)
//   Shape 5 = Shockwave Ring (REEBOO Ring)
//   Shape 6 = Noisy Smoke/Fire Puff (REEBOO Puff + Erosion + Top-down Puff Shading)
//   Shape 7 = Soft Twinkle
Shader "QingLan/GD_StylizedParticle"
{
    Properties
    {
        _MainTex ("Sprite / Flipbook Texture", 2D) = "white" {}
        _NoiseTex ("Noise Texture", 2D) = "gray" {}
        [Enum(TextureFlipbook,0,SoftDot,1,FourPointStar,2,CrossFlare,3,Streak,4,Ring,5,NoisyPuff,6,Twinkle,7)] _Shape ("Shape", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dest Blend (1=Add, 10=Alpha)", Float) = 1
        [HDR] _Tint ("Tint Color", Color) = (1, 1, 1, 1)
        [HDR] _SecondaryTint ("Secondary / Edge Color", Color) = (1, 0.75, 0.35, 1)
        _Emission ("Emission Energy", Range(0.2, 12.0)) = 1.8
        _Softness ("Softness", Range(0.02, 1.0)) = 0.6
        _RingWidth ("Ring Width", Range(0.02, 0.8)) = 0.16
        _StreakTaper ("Streak Taper", Range(0.2, 4.0)) = 0.8
        _StarPower ("Star Sharpness", Range(0.2, 2.0)) = 0.65
        _Erosion ("Lifetime Erosion", Range(0.0, 1.0)) = 0.0
        _PuffShading ("Top-Down Puff Shading", Range(0.0, 1.0)) = 0.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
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
            #include "GodotVfxCommon.cginc"

            sampler2D _MainTex, _NoiseTex;
            float4 _MainTex_ST;
            half4 _Tint, _SecondaryTint;
            float _Shape, _Emission, _Softness, _RingWidth, _StreakTaper, _StarPower, _Erosion, _PuffShading;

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
                o.uv = TRANSFORM_TEX(v.uvAgeSeed.xy, _MainTex);
                o.ageSeed = float2(saturate(v.uvAgeSeed.z), v.uvAgeSeed.w);
                return o;
            }

            float compute_shape_mask(float2 uv, float n, float decay, out float coreMix)
            {
                float2 p = uv * 2.0 - 1.0;
                float r = length(p);
                coreMix = saturate(1.0 - r);

                if (_Shape < 1.5) // 1: SoftDot
                {
                    return smoothstep(0.0, max(_Softness, 0.02), saturate(1.0 - r));
                }
                else if (_Shape < 2.5) // 2: Binbun FourPointStar
                {
                    float2 a = abs(p);
                    float pw = max(0.25, _StarPower * lerp(0.65, 1.15, decay));
                    float val = pow(max(a.x, 1e-4), pw) + pow(max(a.y, 1e-4), pw);
                    float star = smoothstep(1.0, 0.72, val);
                    coreMix = smoothstep(0.7, 0.0, val);
                    return saturate(star);
                }
                else if (_Shape < 3.5) // 3: CrossFlare
                {
                    float core = exp(-r * r * 9.0);
                    float rays = max(exp(-abs(p.x) * 26.0) * saturate(1.0 - abs(p.y)),
                                     exp(-abs(p.y) * 26.0) * saturate(1.0 - abs(p.x)));
                    coreMix = core;
                    return saturate(core + rays * 0.9);
                }
                else if (_Shape < 4.5) // 4: Streak
                {
                    float across = saturate(1.0 - abs(p.x));
                    float along = saturate(1.0 - abs(p.y));
                    return pow(across, 2.5) * pow(along, _StreakTaper);
                }
                else if (_Shape < 5.5) // 5: Ring
                {
                    float d = abs(r - (1.0 - _RingWidth));
                    coreMix = 1.0 - saturate(d / max(_RingWidth, 0.01));
                    return (1.0 - smoothstep(0.0, _RingWidth, d)) * step(r, 1.0);
                }
                else if (_Shape < 6.5) // 6: NoisyPuff
                {
                    float edge = r + (n - 0.5) * 0.45;
                    return 1.0 - smoothstep(1.0 - _Softness, 1.0, edge + 0.14);
                }
                else // 7: Twinkle
                {
                    float2 a = abs(p);
                    float arms = sqrt(max(a.x, 0.0)) + sqrt(max(a.y, 0.0));
                    float body = 1.0 - smoothstep(0.35, 1.0, arms);
                    coreMix = exp(-r * r * 12.0);
                    return saturate(body + coreMix * 0.65);
                }
            }

            half4 frag(v2f i) : SV_Target
            {
                float age = i.ageSeed.x;
                float seed = i.ageSeed.y;

                if (_Shape < 0.5)
                {
                    half4 tex = tex2D(_MainTex, i.uv);
                    float3 rgb = tex.rgb * _Tint.rgb * i.color.rgb * _Emission;
                    float a = saturate(tex.a * _Tint.a * i.color.a);
                    return half4(rgb, a);
                }

                float n = fx_fbm(i.uv * 3.2 + float2(seed * 7.31, seed * 3.17 - _Time.y * 0.4));
                float coreMix;
                float m = compute_shape_mask(i.uv, n, i.color.a, coreMix);
                float3 col = lerp(_SecondaryTint.rgb, _Tint.rgb, coreMix) * i.color.rgb;

                if (_Erosion > 0.001)
                {
                    float threshold = age * _Erosion * 1.02;
                    float val = m * (0.35 + 0.65 * n);
                    float cut = smoothstep(threshold, threshold + 0.08, val);
                    m = cut * lerp(1.0, m, 0.35);
                }

                if (_PuffShading > 0.001)
                {
                    float light = lerp(0.62, 1.22, i.uv.y) * (0.85 + 0.3 * n);
                    col *= lerp(1.0, light, _PuffShading);
                }

                return half4(col * _Emission, saturate(m * _Tint.a * i.color.a));
            }
            ENDCG
        }
    }
}
