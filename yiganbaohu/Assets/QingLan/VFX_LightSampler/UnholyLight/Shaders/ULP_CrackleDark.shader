// Unholy Light: one piece of a crackling beam (Ray of Ruin) on a mesh particle: the beam's shader, its piece laid
// anew many times a second along a jagged path. _Shapes holds, for each of its places (_ShapeRate a second), where the
// piece starts, its axis (as long as the piece) and its two sides, in the effect's space; the particle's age picks the
// place. It flickers as it jumps (bright on a new path, settling before the next) and comes up over _Rise s.
// The renderer must send these vertex streams, in this order: Position, Normal, Color, UV, Custom1.xy, AgePercent,
// InvStartLifetime, Center (the prefab does). Dark: the same shape in the Shade, blended over the light. Plain HLSL: Built-in renderer and URP alike.
Shader "Unholy Light/Crackle Dark"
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
        [NoScaleOffset] _Shapes ("Shapes (places of the piece)", 2D) = "black" {}
        _ShapeCount ("Shape Count", Float) = 1
        _ShapeRate ("Shapes a second", Float) = 15
        _Rise ("Rise (s)", Float) = 0.12
        _MeshScale ("Mesh Scale (the particle's size, which only gives its bounds)", Float) = 1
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
            float _Intensity, _Scroll, _Streaks, _Twist, _FadeTop, _FadeFoot, _Body, _Rim, _FadeSides, _TimeOffset, _Fade, _ShapeCount, _ShapeRate, _Rise, _MeshScale;
                        sampler2D _Noise, _Shapes;
            float3 FxToLocal(float3 v)
            {
                float4 q = dot(_FxQuat, _FxQuat) > 1e-6 ? _FxQuat : float4(0, 0, 0, 1);
                q.xyz = -q.xyz;
                return v + 2.0 * cross(q.xyz, cross(q.xyz, v) + q.w * v);
            }
            float3 Shape(float s, float k) { return tex2Dlod(_Shapes, float4((s * 4.0 + k + 0.5) / (_ShapeCount * 4.0), 0.5, 0, 0)).xyz; }
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 life : TEXCOORD1; float centreZ : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; float4 color : COLOR; float now : TEXCOORD3; float more : TEXCOORD4; };
            v2f vert (appdata i)
            {
                v2f o;
                float now = i.life.x / max(i.life.y, 1e-4) + _TimeOffset;
                float s = clamp(floor(now * _ShapeRate), 0.0, _ShapeCount - 1.0);
                float3 centre = float3(i.life.z, i.life.w, i.centreZ);
                // (the mesh's own place: a cylinder a metre long about its middle; laid from its start along its axis)
                float3 m = FxToLocal(i.vertex.xyz - centre) / max(_MeshScale, 1e-4);
                float3 nm = FxToLocal(i.normal);
                float3 a = Shape(s, 0), ax = Shape(s, 1), sx = Shape(s, 2), sz = Shape(s, 3);
                float3 w = a + sx * m.x + ax * (m.y + 0.5) + sz * m.z;
                float3 wn = sx * nm.x + normalize(ax) * nm.y + sz * nm.z;
                float3 wp = centre + FxToWorld(w);
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1.0));
                o.uv = i.uv;
                o.n = FxToWorld(wn);
                o.v = normalize(_WorldSpaceCameraPos - wp);
                o.color = i.color;
                o.now = now;
                o.more = saturate(now / max(_Rise, 1e-4)) * (0.8 + 0.2 * (1.0 - frac(now * _ShapeRate)));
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
