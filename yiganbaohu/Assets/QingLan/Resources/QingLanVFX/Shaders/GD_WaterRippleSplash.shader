Shader "QingLan/GD_WaterRippleSplash"
{
    Properties
    {
        [Enum(Wake,0,Droplet,1)] _Mode ("Water layer", Float) = 0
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

            float _Mode;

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
                float age = saturate(v.uvAgeSeed.z);
                o.ageSeed = float2(age, v.uvAgeSeed.w);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float t = i.ageSeed.x;
                float seed = i.ageSeed.y * 19;
                float r = length(p);
                float aa = clamp(fwidth(r), .008, .25);
                if (_Mode > .5)
                {
                    // Dark lower edge and a small reflected sky highlight.
                    float mask = 1 - smoothstep(.76-aa, .83+aa, r);
                    float2 q = p + float2(.29,.34);
                    float shine = saturate(1 - dot(q,q)*5);
                    float rim = smoothstep(.42,.78,r);
                    float3 col = lerp(float3(.12,.37,.43), i.color.rgb, .52+.36*rim-.28*p.y);
                    col = lerp(col, float3(1,1,1), shine);
                    return half4(col, mask * (.64 + .26*rim) * (1-smoothstep(.82,1,t)) * i.color.a);
                }

                // A shallow trough followed by two outward travelling crests.
                float n = fx_noise(p*8 + seed + t*.6);
                float d = r + .035*(n-.5) - (.09 + .84*t*(1.55-.55*t));
                float width = .017 + aa;
                float crest = 1-smoothstep(0,width,abs(d));
                float trough = 1-smoothstep(0,width*1.5,abs(d+.036));
                float echo = 1-smoothstep(0,width,abs(d+.12+.09*t));
                float froth = (1-smoothstep(.04,.21,abs(d+.08))) *
                    smoothstep(.57,.8,fx_noise(p*33+seed)) * (1-t);
                float light = saturate((crest+.55*echo)*(.22+.78*n)+froth);
                float3 col = lerp(float3(.035,.19,.24),i.color.rgb,saturate(light*1.8));
                float opacity = (.35*trough+.78*light)*(1-smoothstep(.16,1,t));
                return half4(col, saturate(opacity)*i.color.a*(1-smoothstep(.94,1,r)));
            }
            ENDCG
        }
    }
}
