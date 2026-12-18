// Translated from REEBOO_Stylized_VFX_Pack2 vfx_bolt.gdshader + Binbun ElectricFX zap.gdshader
// Renders an axial-billboarded 5-octave FBM forked lightning bolt on a standard Unity Quad.
// Place the Quad at midpoint(A, B), orient transform.up = normalize(B - A), scale = (width, distance(A, B), 1).
Shader "QingLan/GD_LightningBolt"
{
    Properties
    {
        [HDR] _Color ("Glow Color", Color) = (0.32, 0.88, 1.0, 1.0)
        [HDR] _CoreColor ("Core Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _Emission ("Emission Energy", Range(0.5, 15.0)) = 4.5
        _NoiseTex ("Noise Texture (Optional)", 2D) = "gray" {}
        _UseTexNoise ("Use Noise Texture", Float) = 0.0
        _Jaggedness ("Jaggedness", Range(0.02, 0.8)) = 0.28
        _CoreWidth ("Core Width", Range(0.005, 0.15)) = 0.028
        _GlowWidth ("Glow Width", Range(0.01, 0.4)) = 0.095
        _FlickerRate ("Flicker Rate (Hz)", Float) = 18.0
        _BranchAmount ("Secondary Fork Amount", Range(0.0, 1.0)) = 0.75
        _Seed ("Bolt Seed", Float) = 0.0
        _EndFade ("End Fade", Range(0.0, 0.5)) = 0.05
        _Settle ("Contact Flash Settle", Range(0.0, 1.0)) = 0.3
        _Age ("Bolt Age (0..1)", Range(0.0, 1.0)) = 0.15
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
            half4 _Color, _CoreColor;
            float _Emission, _UseTexNoise, _Jaggedness, _CoreWidth, _GlowWidth;
            float _FlickerRate, _BranchAmount, _Seed, _EndFade, _Settle, _Age;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                // Axial billboard around the Quad's world Y axis so it always faces the active camera
                float3 centerWorld = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                float3 colX = unity_ObjectToWorld._m00_m10_m20;
                float3 colY = unity_ObjectToWorld._m01_m11_m21;
                float widthScale = length(colX);
                float lenScale = length(colY);
                float3 axis = (lenScale > 1e-5) ? (colY / lenScale) : float3(0, 1, 0);

                float3 toCam = normalize(_WorldSpaceCameraPos - centerWorld);
                float3 side = cross(axis, toCam);
                float sideLen = length(side);
                side = (sideLen > 1e-4) ? (side / sideLen) : normalize(UNITY_MATRIX_IT_MV[0].xyz);

                float3 worldPos = centerWorld + side * (v.vertex.x * widthScale) + axis * (v.vertex.y * lenScale);
                o.pos = mul(UNITY_MATRIX_VP, float4(worldPos, 1.0));
                o.color = v.color;
                // Map top (A) -> y=0, bottom (B) -> y=1
                o.uv = float2(v.uv.x, 1.0 - v.uv.y);
                return o;
            }

            float sample_bolt_noise(float2 p)
            {
                float tVal = tex2Dlod(_NoiseTex, float4(p, 0.0, 0.0)).r;
                float pVal = fx_noise(p * 6.0);
                return lerp(pVal, tVal, step(0.5, _UseTexNoise));
            }

            float bolt_path(float y, float sd)
            {
                float o = 0.0;
                float amp = 1.0;
                float freq = 1.35;
                [unroll]
                for (int k = 0; k < 5; k++)
                {
                    o += (sample_bolt_noise(float2(y * freq, sd * 0.173 + (float)k * 0.31)) - 0.5) * amp;
                    freq *= 2.2;
                    amp *= 0.5;
                }
                // Pin both endpoints (y=0 source & y=1 target) cleanly so bolts connect accurately!
                float pinEnds = sin(saturate(y) * GD_PI);
                return o * pow(max(pinEnds, 0.0), 0.55);
            }

            half4 frag(v2f i) : SV_Target
            {
                float s = floor(_Time.y * _FlickerRate) + _Seed * 13.37;
                float y = i.uv.y;
                float x = i.uv.x - 0.5;
                float off = bolt_path(y, s) * _Jaggedness;
                float d = abs(x - off);

                float k = (_Settle > 0.0) ? smoothstep(_Settle * 0.35, _Settle, _Age) : 0.0;
                float cw = _CoreWidth * lerp(1.0, 0.6, k);
                float gw = _GlowWidth * lerp(1.0, 0.4, k);
                float core = 1.0 - smoothstep(cw * 0.5, cw, d);
                float glow = exp(-d / max(gw, 0.001)) * 0.58;

                // Secondary fork leaving mid-way and dying before target
                float ft = saturate((y - 0.25) / 0.45);
                float sideSign = (frac(s * 0.618) > 0.5) ? 1.0 : -1.0;
                float bOff = off + (bolt_path(y, s + 17.0) * 0.5 + sideSign * 0.22) * ft * _Jaggedness * 1.9;
                float bd = abs(x - bOff);
                float fork = (1.0 - smoothstep(_CoreWidth * 0.3, _CoreWidth * 0.75, bd)) + exp(-bd / max(_GlowWidth * 0.6, 0.001)) * 0.32;
                fork *= step(0.25, y) * (1.0 - smoothstep(0.58, 0.78, y)) * _BranchAmount;

                float topFade = smoothstep(0.0, 0.08, y);
                float endFade = (_EndFade > 0.0) ? (1.0 - smoothstep(1.0 - _EndFade, 1.0, y)) : 1.0;
                float life = 1.0 - smoothstep(0.55, 1.0, _Age);
                float strobe = lerp(0.45, 1.0, step(0.25, frac(sin(s * 91.7) * 4375.5)));
                float sideFade = 1.0 - smoothstep(0.34, 0.5, abs(x));

                float m = (core + glow + fork) * topFade * sideFade * endFade * life * strobe;
                float3 col = lerp(_Color.rgb, _CoreColor.rgb, saturate(core + fork * 0.55)) * _Emission * lerp(1.0, 0.65, k);
                float alpha = saturate(m * _Color.a);
                return half4(col, alpha);
            }
            ENDCG
        }
    }
}
