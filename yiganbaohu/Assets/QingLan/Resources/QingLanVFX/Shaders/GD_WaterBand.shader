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
                float v = i.params.y;
                float t = i.tAndFront.x;
                // Periodic coordinates keep the seam closed as the sheet breaks up.
                float angle = i.params.x * GD_TAU;
                float2 radial = float2(cos(angle),sin(angle));
                float swell = fx_noise(radial*_Fingers*.57 + t*.55);
                float2 flow = radial*(13+v*1.7) + float2(v*2-t*3,v*4-t*2);
                float fold = fx_noise(flow);
                float bubbles = fx_noise(flow*3.7);
                float edge = .16+.55*swell+.21*fold+.08*bubbles;
                float d = edge-v;
                float aa = clamp(fwidth(d),.015,.14);
                float mask = smoothstep(-aa,aa,d) * smoothstep(0,.11,v);
                float holes = smoothstep(.18,.42,fold+.3*bubbles-.28*t-.14*v);
                float foam = 1-smoothstep(0,.085+aa,abs(d));
                float sheen = smoothstep(.5,.93,fold+.22*bubbles);
                float3 water = lerp(_Rim.rgb,_Body.rgb,fold);
                water = lerp(water,_Shallow.rgb,sheen);
                water = lerp(water,_Core.rgb,saturate(foam+.55*smoothstep(.72,.95,bubbles)));
                float opacity = (.26+.33*sheen+.68*foam)*holes*mask;
                return half4(water,opacity*_Opacity*(1-smoothstep(.44,1,t)));
            }
            ENDCG
        }
    }
}
