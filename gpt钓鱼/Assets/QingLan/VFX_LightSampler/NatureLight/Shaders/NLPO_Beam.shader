// A mesh particle: what this part does over the effect (_Alpha, _Dissolve, _Grow, _FromFoot, _Scroll, _Streaks, _Twist, _FadeTop, _FadeFoot, _Body, _Rim, _FadeSides, _Now) is read at the particle's age from its timeline
// texture, 7 rows a part (Include/NLPLanes.hlsl).
// Light that stands: a beam, a pillar, a wall of light (Nature's Light). On an open cylinder or a wall whose
// u goes round or along it and v runs from its top (0) to its foot (1). Same maths as the the source fx_beam.
Shader "Nature's Light/Beam Timeline"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.42, 0.95, 0.3, 1)
        _Core ("Core", Color) = (1, 0.97, 0.84, 1)
        _Intensity ("Intensity", Float) = 1.6
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _Grow ("Grow (from the top)", Range(0, 1)) = 1
        _FromFoot ("From Foot (grows up out of the ground)", Float) = 0
        _Scroll ("Scroll", Float) = 1.2
        _Streaks ("Streaks", Float) = 5
        _Twist ("Twist", Float) = 0
        _FadeTop ("Fade Top", Float) = 0.35
        _FadeFoot ("Fade Foot", Float) = 0.06
        _Body ("Body", Float) = 0.35
        _Rim ("Rim", Float) = 0
        _FadeSides ("Fade Sides", Float) = 0
        _Now ("Time (set by the effect)", Float) = 0
        _Noise ("Noise", 2D) = "gray" {}
            _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
        [NoScaleOffset] _Lanes ("Timeline (written by the forge)", 2D) = "black" {}
        _LaneSpan ("Timeline: first moment, step, samples, rows", Vector) = (0, 0.008333, 2, 4)
        _FxOffset ("The effect's origin from the particle", Vector) = (0, 0, 0, 0)
        _Loop ("Loop: from, every (s)", Vector) = (0, 0, 0, 0)
        _TimeOffset ("Born at (s)", Float) = 0
        _StrikeBuilt ("Strike as built (s)", Float) = 0
        _StrikeNow ("Strike now (set by the effect)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma target 3.5
            #pragma fragment frag
            #include "UnityCG.cginc"
            // ---- (generated) the part's timeline: 7 rows a part
            #include "Include/NLPLanes.hlsl"
            float _Fade;
            static float alp_now, alp_base, alp_shown;
            static float4x4 alp_M, alp_IM;
            static float alp_floor;
            static float4 alp_G0, alp_G1, alp_G2, alp_G3;
            #define _Alpha (alp_G0.x)
            #define _Dissolve (alp_G0.y)
            #define _Grow (alp_G0.z)
            #define _FromFoot (alp_G0.w)
            #define _Scroll (alp_G1.x)
            #define _Streaks (alp_G1.y)
            #define _Twist (alp_G1.z)
            #define _FadeTop (alp_G1.w)
            #define _FadeFoot (alp_G2.x)
            #define _Body (alp_G2.y)
            #define _Rim (alp_G2.z)
            #define _FadeSides (alp_G2.w)
            #define _Now (alp_G3.x)
            float NLPArrF (float row, float k) { float4 g = NLPLane(alp_base + row + floor(k / 4.0), alp_now); float c = k - 4.0 * floor(k / 4.0); return c < 0.5 ? g.x : c < 1.5 ? g.y : c < 2.5 ? g.z : g.w; }
            float4 NLPArrV (float row, float k) { return NLPLane(alp_base + row + floor(k + 0.5), alp_now); }
            // What the part is doing at the moment now: its matrix (its place, turn and size, turned as the effect stands,
            // from the particle's centre) and what the effect's script had set.
            void NLPRead (float now, float3 centre, float which)
            {
                alp_now = now;
                alp_base = which * 7.0;
                float4 place = NLPLane(alp_base, now), turn = NLPLane(alp_base + 1.0, now), size = NLPLane(alp_base + 2.0, now);
                alp_shown = place.w;
                float3 x = FxToWorld(QuatTurn(turn, float3(size.x, 0, 0))), y = FxToWorld(QuatTurn(turn, float3(0, size.y, 0))), z = FxToWorld(QuatTurn(turn, float3(0, 0, size.z)));
                float3 at = centre + FxToWorld(place.xyz + _FxOffset.xyz);
                alp_M = float4x4(x.x, y.x, z.x, at.x, x.y, y.y, z.y, at.y, x.z, y.z, z.z, at.z, 0, 0, 0, 1);
                float3 ix = x / max(dot(x, x), 1e-12), iy = y / max(dot(y, y), 1e-12), iz = z / max(dot(z, z), 1e-12);
                alp_IM = float4x4(ix.x, ix.y, ix.z, -dot(ix, at), iy.x, iy.y, iy.z, -dot(iy, at), iz.x, iz.y, iz.z, -dot(iz, at), 0, 0, 0, 1);
                alp_floor = (centre + FxToWorld(_FxOffset.xyz)).y + 0.005;
                alp_G0 = NLPLane(alp_base + 3.0, now);
                alp_G1 = NLPLane(alp_base + 4.0, now);
                alp_G2 = NLPLane(alp_base + 5.0, now);
                alp_G3 = NLPLane(alp_base + 6.0, now);
                _Alpha *= _Fade;
            }
            #undef unity_ObjectToWorld
            #undef unity_WorldToObject
            #define unity_ObjectToWorld alp_M
            #define unity_WorldToObject alp_IM
            #define UnityObjectToClipPos(p) mul(UNITY_MATRIX_VP, mul(alp_M, float4((p).xyz, 1.0)))
            #define UnityObjectToViewPos(p) mul(UNITY_MATRIX_V, mul(alp_M, float4((p).xyz, 1.0))).xyz
            #define UnityObjectToWorldNormal(n) normalize(mul((n), (float3x3)alp_IM))
            #define UnityObjectToWorldDir(d) normalize(mul((float3x3)alp_M, (d)))
            // ---- (the reference shader's own code from here)
            float4 _Tint, _Core;
            float _Intensity;
            sampler2D _Noise;
            struct alp_in { float4 vertex; float3 normal; float2 uv; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; float4 alpA : TEXCOORD3; float alpB : TEXCOORD4; };
            v2f alp_vert (alp_in i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.uv = i.uv;
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = normalize(_WorldSpaceCameraPos - mul(unity_ObjectToWorld, i.vertex).xyz);
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                NLPRead(i.alpA.w, i.alpA.xyz, i.alpB);
                float facing = abs(dot(normalize(i.n), normalize(i.v)));
                float2 uv = i.uv;
                float v = uv.y;
                float n = tex2D(_Noise, float2(uv.x * _Streaks + v * _Twist, v * 0.5 + _Now * _Scroll * 0.5)).g;
                float n2 = tex2D(_Noise, float2(uv.x * _Streaks * 2.3 - v * _Twist, v * 1.1 + _Now * _Scroll * 0.9)).a;
                float streak = smoothstep(0.42, 0.78, n * 0.55 + n2 * 0.6);
                float ends = smoothstep(0.0, _FadeTop, v) * (1.0 - smoothstep(1.0 - _FadeFoot, 1.0, v));
                float reach = _FromFoot > 0.5 ? smoothstep(1.0 - _Grow, 1.0 - _Grow + 0.08, v) : 1.0 - smoothstep(_Grow - 0.08, _Grow, v);
                float rag = smoothstep(_Dissolve, _Dissolve + 0.18, n * 0.7 + n2 * 0.4);
                float sides = _FadeSides > 0.0 ? smoothstep(0.0, _FadeSides, uv.x) * smoothstep(0.0, _FadeSides, 1.0 - uv.x) : 1.0;
                float a = (_Body * pow(facing, 1.5) + streak * 0.85 + _Rim * pow(1.0 - facing, 3.0)) * ends * reach * rag * sides;
                float hot = pow(facing, 4.0) * 0.8 + streak * 0.35;
                return float4(lerp(_Tint.rgb, _Core.rgb, saturate(hot)) * _Intensity, saturate(a) * _Alpha);
            }

            // ---- (generated) what the particle's streams come to: the mesh's own vertex again, for the function above
            struct alp_app { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 alpT0 : TEXCOORD0; float4 alpT1 : TEXCOORD1; float4 alpT2 : TEXCOORD2; float alpT3 : TEXCOORD3; };
            v2f vert (alp_app a)
            {
                float now = NLPNow(a.alpT2.w, a.alpT3);
                NLPRead(now, a.alpT2.xyz, a.alpT1.z);
                // (the particle's mesh arrives turned as the effect stands: back into the part's own space)
                float3 own = FxFromWorld(a.vertex.xyz - a.alpT2.xyz);
                alp_in i;
                i.vertex = float4(own, 1.0);
                i.normal = FxFromWorld(a.normal);
                i.uv = a.alpT0.xy;
                v2f o = alp_vert(i);
                o.alpA = float4(a.alpT2.xyz, now);
                o.alpB = a.alpT1.z;
                if (alp_shown < 0.5) o.pos = NLP_NOWHERE;
                return o;
            }
            ENDHLSL
        }
    }
}
