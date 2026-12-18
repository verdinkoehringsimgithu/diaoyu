// Unholy Light: dark glass on a mesh particle (the Profane Burst's orb): red light burning in its cracks and round its
// rim, all of it lit by Flash, eaten away by Dissolve as it bursts. Blended over, not added. Its life comes from the
// Particle System: alpha from Color over Lifetime; Custom Data 1 x: Flash, y: Dissolve; time: the particle's age.
// The renderer must send these vertex streams, in this order: Position, Normal, Color, UV, UV2 (the vertex's place on
// the mesh), Custom1.xy, AgePercent, InvStartLifetime (the prefab does). Plain HLSL: Built-in renderer and URP alike.
Shader "Unholy Light/Glass"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (0.85, 0.08, 0.14, 1)
        [HDR] _Core ("Core", Color) = (1, 0.45, 0.42, 1)
        _Shade ("Shade", Color) = (0.05, 0, 0.02, 1)
        _Intensity ("Intensity", Float) = 1.4
        _Glass ("Glass (how dark between the cracks)", Float) = 0.8
        _Cells ("Cells (more: smaller shards)", Float) = 1.2
        _Cracks ("Cracks (how bright they burn)", Float) = 1
        _Rim ("Rim", Float) = 0.8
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
            float4 _Tint, _Core, _Shade;
            float _Intensity, _Glass, _Cells, _Cracks, _Rim, _TimeOffset, _Fade;
            sampler2D _Noise;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 lp : TEXCOORD0; float4 life : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 lp : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; float4 color : COLOR; float4 life : TEXCOORD3; };
            v2f vert (appdata i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.lp = float3(i.lp.x, i.lp.y, i.lp.z) * float3(-1, 1, 1);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = normalize(_WorldSpaceCameraPos - mul(unity_ObjectToWorld, i.vertex).xyz);
                o.color = i.color;
                o.life = i.life;
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float flash = i.life.x, dissolve = i.life.y;
                float now = i.life.z / max(i.life.w, 1e-4) + _TimeOffset;
                // (only the near side, whichever way the sphere's triangles wind: the side facing away is not drawn)
                if (dot(normalize(i.n), normalize(i.v)) < 0.0) discard;
                float facing = abs(dot(normalize(i.n), normalize(i.v)));
                float fres = pow(1.0 - facing, 2.5);
                float3 lp = normalize(i.lp);
                float3 w = pow(abs(lp), 6.0); w /= (w.x + w.y + w.z);
                float c = tex2D(_Noise, lp.yz * _Cells * 0.5 + 0.1).r * w.x + tex2D(_Noise, lp.xz * _Cells * 0.5 + 0.3).r * w.y + tex2D(_Noise, lp.xy * _Cells * 0.5 + 0.7).r * w.z;
                float crack = 1.0 - smoothstep(0.02, 0.08, c);
                float drift = tex2D(_Noise, lp.xz * 0.8 + float2(now * 0.05, now * 0.03)).g;
                float rag = smoothstep(dissolve, dissolve + 0.15, drift * 0.6 + c * 0.6);
                float lit = saturate(crack * _Cracks * (0.6 + 0.4 * drift) + fres * _Rim + flash);
                float hot = crack * 0.25 + flash;
                float3 col = lerp(_Tint.rgb, _Core.rgb, saturate(hot)) * _Intensity;
                return float4(lerp(_Shade.rgb, col, lit), saturate(max(_Glass * (0.8 + 0.2 * fres), lit)) * i.color.a * rag * _Fade);
            }
            ENDHLSL
        }
    }
}
