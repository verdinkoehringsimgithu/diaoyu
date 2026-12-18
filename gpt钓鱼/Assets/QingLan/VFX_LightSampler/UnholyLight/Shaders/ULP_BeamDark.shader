// Unholy Light: light that stands (a column, a thread, a beam) on a mesh particle: an open cylinder whose u goes
// round it and v runs from its top (0) to its foot (1). Its life comes from the Particle System:
//   colour and alpha: Color over Lifetime        Custom Data 1 x: Grow (reaches down from the top, 0..1)
//   time (the streaks' scroll): the particle's age     Custom Data 1 y: Dissolve (burns away in rags, 0..1)
// The renderer must send these vertex streams, in this order: Position, Normal, Color, UV, Custom1.xy, AgePercent,
// InvStartLifetime (the prefabs do); a beam that moves (Move on) adds Custom2.xyz: metres from where it was born. Dark: the same shape in the Shade, blended over the light. Plain HLSL: Built-in renderer and URP alike.
Shader "Unholy Light/Beam Dark"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1, 0.7, 0.26, 1)
        [HDR] _Core ("Core", Color) = (1, 0.93, 0.7, 1)
        _Intensity ("Intensity", Float) = 1.6
        _Shade ("Shade", Color) = (0.05, 0, 0.02, 1)
        _Density ("Density", Float) = 2
        _Scroll ("Scroll (streaks run up, less than 0: down)", Float) = 1.2
        _Streaks ("Streaks (round the beam)", Float) = 5
        _Twist ("Twist", Float) = 0
        _FadeTop ("Fade Top", Float) = 0.35
        _FadeFoot ("Fade Foot", Float) = 0.06
        _Body ("Body (the face towards you)", Float) = 0.35
        _Rim ("Rim (its edges)", Float) = 0
        _FadeSides ("Fade Sides (an arc wall's ends)", Float) = 0
        _TimeOffset ("Time Offset (s)", Float) = 0
        _Noise ("Noise", 2D) = "gray" {}
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
        [Toggle] _AlphaData ("Alpha from Custom Data 2 x (a part that flickers faster than Color over Lifetime can say)", Float) = 0
        [Toggle] _Move ("Moves by Custom Data 2 (xyz: metres from where it was born, in world space; then not Alpha from Custom Data)", Float) = 0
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
            #include "Include/ULPTurn.hlsl"
            float4 _Tint, _Core;
            float4 _Shade; float _Density;
            float _Intensity, _Scroll, _Streaks, _Twist, _FadeTop, _FadeFoot, _Body, _Rim, _FadeSides, _TimeOffset, _Fade, _AlphaData, _Move;
            sampler2D _Noise;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 life : TEXCOORD1; float moveZ : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; float4 color : COLOR; float now : TEXCOORD3; float more : TEXCOORD4; };
            v2f vert (appdata i)
            {
                v2f o;
                float4 p = i.vertex;
                if (_Move > 0.5) p.xyz += FxToWorld(float3(i.life.z, i.life.w, i.moveZ));
                i.vertex = p;
                o.pos = UnityObjectToClipPos(p);
                o.uv = i.uv;
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = normalize(_WorldSpaceCameraPos - mul(unity_ObjectToWorld, i.vertex).xyz);
                o.color = i.color;
                o.now = i.life.x / max(i.life.y, 1e-4) + _TimeOffset;
                o.more = _AlphaData > 0.5 && _Move < 0.5 ? max(i.life.z, 0.0) : 1.0;
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float grow = i.uv.z, dissolve = i.uv.w, now = i.now;
                float facing = abs(dot(normalize(i.n), normalize(i.v)));
                float v = i.uv.y;
                float n = tex2D(_Noise, float2(i.uv.x * _Streaks + v * _Twist, v * 0.5 + now * _Scroll * 0.5)).g;
                float n2 = tex2D(_Noise, float2(i.uv.x * _Streaks * 2.3 - v * _Twist, v * 1.1 + now * _Scroll * 0.9)).a;
                float streak = smoothstep(0.42, 0.78, n * 0.55 + n2 * 0.6);
                float ends = smoothstep(0.0, _FadeTop, v) * (1.0 - smoothstep(1.0 - _FadeFoot, 1.0, v));
                float reach = 1.0 - smoothstep(grow - 0.08, grow, v);
                float rag = smoothstep(dissolve, dissolve + 0.18, n * 0.7 + n2 * 0.4);
                float sides = _FadeSides > 0.0 ? smoothstep(0.0, _FadeSides, i.uv.x) * smoothstep(0.0, _FadeSides, 1.0 - i.uv.x) : 1.0;
                float a = (_Body * pow(facing, 1.5) + streak * 0.85 + _Rim * pow(1.0 - facing, 3.0)) * ends * reach * rag * sides;
                float hot = pow(facing, 4.0) * 0.8 + streak * 0.35;
                return float4(_Shade.rgb, saturate(_Density * (saturate(a) * i.color.a * i.more * _Fade) * saturate(_Intensity)));
            }
            ENDHLSL
        }
    }
}
