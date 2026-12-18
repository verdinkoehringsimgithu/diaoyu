// Unholy Light: a shell of light (a ward, a bubble, a dome) on a mesh particle: bright where it turns away, a faint
// pattern of cells, ripples where it was struck. Its life comes from the Particle System:
//   colour and alpha: Color over Lifetime       Custom Data 1 x: Flash (0..1, a burst of light), y: Dissolve (0..1)
//   time (its drift): the particle's age         the mesh's UV/UV2: where each vertex sits on the shell (its pattern)
// Ripples: _Hits (xyz direction from the middle, w the moment, on _HitNow) are set by the effect (UnholyShield.Hit()).
// The renderer sends: Position, Normal, Color, UV, UV2, Custom1.xy, AgePercent, InvStartLifetime (the prefabs do).
// Dark: the same shape in the Shade, blended over the light. Plain HLSL: Built-in renderer and URP alike.
Shader "Unholy Light/Shell Dark"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1, 0.7, 0.26, 1)
        [HDR] _Core ("Core", Color) = (1, 0.93, 0.7, 1)
        _Intensity ("Intensity", Float) = 1.4
        _Shade ("Shade", Color) = (0.05, 0, 0.02, 1)
        _Density ("Density", Float) = 2
        _Cells ("Cells", Float) = 3
        _Pattern ("Pattern", Float) = 0.5
        _TimeOffset ("Time Offset (s)", Float) = 0
        _Noise ("Noise", 2D) = "gray" {}
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Tint, _Core;
            float4 _Shade; float _Density;
            float _Intensity, _Cells, _Pattern, _TimeOffset, _Fade, _HitNow, _FlashAdd, _DissolveAdd;
            float4 _Hits[4];
            sampler2D _Noise;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 lp : TEXCOORD0; float4 life : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 lp : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; float4 color : COLOR; float4 life : TEXCOORD3; };
            v2f vert (appdata i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                // (the vertex's place on the shell, kept in the mesh; the pattern's x axis is Unity's -x)
                o.lp = float3(i.lp.x, i.lp.y, i.lp.z) * float3(-1, 1, 1);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = normalize(_WorldSpaceCameraPos - mul(unity_ObjectToWorld, i.vertex).xyz);
                o.color = i.color;
                o.life = i.life;
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float flash = i.life.x + _FlashAdd, dissolve = max(i.life.y, _DissolveAdd);
                float now = i.life.z / max(i.life.w, 1e-4) + _TimeOffset;
                float facing = abs(dot(normalize(i.n), normalize(i.v)));
                float fres = pow(1.0 - facing, 2.5);
                float3 lp = normalize(i.lp);
                float3 w = abs(lp); w /= (w.x + w.y + w.z);
                float c = tex2D(_Noise, lp.yz * _Cells * 0.5 + 0.1).r * w.x + tex2D(_Noise, lp.xz * _Cells * 0.5 + 0.3).r * w.y + tex2D(_Noise, lp.xy * _Cells * 0.5 + 0.7).r * w.z;
                float edge = 1.0 - smoothstep(0.02, 0.07, c);
                float drift = tex2D(_Noise, lp.xz * 0.8 + float2(now * 0.05, now * 0.03)).g;
                float ripple = 0.0;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    if (_Hits[k].w >= 0.0 && dot(_Hits[k].xyz, _Hits[k].xyz) > 0.0)
                    {
                        float age = _HitNow - _Hits[k].w;
                        if (age >= 0.0 && age < 1.2)
                        {
                            float d = acos(clamp(dot(lp, normalize(_Hits[k].xyz * float3(-1, 1, 1))), -1.0, 1.0));
                            float front = age * 2.6;
                            ripple += exp(-pow((d - front) / 0.12, 2.0)) * (1.0 - age / 1.2) + exp(-d * d * 30.0) * exp(-age * 6.0) * 2.0;
                        }
                    }
                }
                float rag = smoothstep(dissolve, dissolve + 0.15, drift * 0.6 + c * 0.6);
                float a = (fres * 0.9 + 0.06 + edge * _Pattern * (0.15 + 0.6 * fres) * (0.6 + 0.4 * drift) + ripple * (0.5 + edge) + flash * 0.6) * rag;
                float hot = fres * fres + ripple * 0.5 + flash;
                return float4(_Shade.rgb, saturate(_Density * (saturate(a) * i.color.a * _Fade) * saturate(_Intensity)));
            }
            ENDHLSL
        }
    }
}
