// A mesh particle: what this part does over the effect (_Alpha, _Dissolve, _Scroll, _Rag, _Sway, _Heart, _Grain, _Upright, _Foot, _Full, _Now) is read at the particle's age from its timeline
// texture, 7 rows a part (Include/ELPLanes.hlsl).
// A flame (Ember Light): fire as light with a torn, moving outline. Drawn on
// a strip of cards along a centreline (EmberFlame): each vertex sits ON the centreline, its normal is the way the flame
// runs there, uv.x says which edge (0 / 1), uv.y runs from the tip (0) to the foot (1), uv2.x is how wide it is, uv2.y
// its seed. The strip is turned to face the camera round its own line, so it has a body from every side. Its outline is
// not the card's: noise running up it sways it, eats into it more and more toward the tip and tears licks off. A pale
// heart low in it, the tint through its body, the second colour (_Second) at its ragged edge. _Dissolve (0 whole .. 1
// gone) burns it away from the tip down. Additive, unshaded, drawn after Hazard Ground (Transparent+6): a flame writes
// no depth, and a scorch drawn after it would paint over its foot.
Shader "Ember Light/Flame"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 0.45, 0.1, 1)
        _Core ("Core", Color) = (1, 0.93, 0.7, 1)
        _Second ("Accent", Color) = (0.92, 0.14, 0.05, 1)
        _Intensity ("Intensity", Float) = 1
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Dissolve ("Dissolve (burnt away from the tip)", Range(0, 1)) = 0
        _Scroll ("Scroll (how fast it burns upward)", Float) = 2.4
        _Rag ("Rag (how torn its outline is)", Float) = 1
        _Sway ("Sway (how far it leans toward its tip)", Float) = 1
        _Heart ("Heart (how much of a pale heart)", Float) = 1
        _Grain ("Grain (how often the noise repeats along it)", Float) = 1
        _Upright ("Upright (1: its breadth along the part's own Y)", Float) = 0
        _Foot ("Foot (the share of its length its foot rounds out over)", Float) = 0.3
        _Full ("Full (0 lean and torn, 1 a full body)", Float) = 0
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
        Tags { "Queue" = "Transparent+6" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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
            #include "Include/ELPLanes.hlsl"
            float _Fade;
            static float alp_now, alp_base, alp_shown;
            static float4x4 alp_M, alp_IM;
            static float alp_shift;
            static float4 alp_G0, alp_G1, alp_G2;
            #define _Alpha (alp_G0.x)
            #define _Dissolve (alp_G0.y)
            #define _Scroll (alp_G0.z)
            #define _Rag (alp_G0.w)
            #define _Sway (alp_G1.x)
            #define _Heart (alp_G1.y)
            #define _Grain (alp_G1.z)
            #define _Upright (alp_G1.w)
            #define _Foot (alp_G2.x)
            #define _Full (alp_G2.y)
            #define _Now (alp_G2.z + alp_shift)
            float ELPArrF (float row, float k) { float4 g = ELPLane(alp_base + row + floor(k / 4.0), alp_now); float c = k - 4.0 * floor(k / 4.0); return c < 0.5 ? g.x : c < 1.5 ? g.y : c < 2.5 ? g.z : g.w; }
            float4 ELPArrV (float row, float k) { return ELPLane(alp_base + row + floor(k + 0.5), alp_now); }
            // What the part is doing at the moment now: its matrix (its place, turn and size, turned as the effect stands,
            // from the particle's centre) and what the effect's script had set.
            void ELPRead (float now, float3 centre, float which)
            {
                alp_base = which * 7.0;
                // (a part with a loop of its own runs round on it, from the moment before the effect's loop took it round)
                float4 lp = ELPLaneAt(alp_base + 6.0, 0.0);
                if (lp.y > 0.0) { float raw = now + alp_shift; if (raw > lp.x) { now = lp.x + fmod(raw - lp.x, lp.y); alp_shift = raw - now; } }
                alp_now = now;
                float4 place = ELPLane(alp_base, now), turn = ELPLane(alp_base + 1.0, now), size = ELPLane(alp_base + 2.0, now);
                alp_shown = place.w;
                float3 x = FxToWorld(QuatTurn(turn, float3(size.x, 0, 0))), y = FxToWorld(QuatTurn(turn, float3(0, size.y, 0))), z = FxToWorld(QuatTurn(turn, float3(0, 0, size.z)));
                // (a radius other than built spreads where the part stands, not its own shape)
                float3 at = centre + FxToWorld(ELPScaled(place.xyz) + _FxOffset.xyz);
                alp_M = float4x4(x.x, y.x, z.x, at.x, x.y, y.y, z.y, at.y, x.z, y.z, z.z, at.z, 0, 0, 0, 1);
                float3 ix = x / max(dot(x, x), 1e-12), iy = y / max(dot(y, y), 1e-12), iz = z / max(dot(z, z), 1e-12);
                alp_IM = float4x4(ix.x, ix.y, ix.z, -dot(ix, at), iy.x, iy.y, iy.z, -dot(iy, at), iz.x, iz.y, iz.z, -dot(iz, at), 0, 0, 0, 1);
                alp_G0 = ELPLane(alp_base + 3.0, now);
                alp_G1 = ELPLane(alp_base + 4.0, now);
                alp_G2 = ELPLane(alp_base + 5.0, now);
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
            float4 _Tint, _Core, _Second;
            float _Intensity;
            sampler2D _Noise;
            struct alp_in { float4 vertex; float3 normal; float2 uv; float2 uv2; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; float seen : TEXCOORD2; float4 alpA : TEXCOORD3; float2 alpB : TEXCOORD4; };
            v2f alp_vert (alp_in v)
            {
                v2f o;
                float3 c = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                float3 axis = UnityObjectToWorldDir(v.normal);
                float3 toCam = normalize(_WorldSpaceCameraPos - c);
                // (the side is cross(axis, to the camera). Unity's axes are the with x mirrored, and a cross product
                // turns round in a mirror: here it is cross(to the camera, axis), so each edge lies where the does)
                float3 side = cross(toCam, axis);
                float sl = length(side);
                side = sl > 0.001 ? side / sl : float3(1, 0, 0);
                if (_Upright > 0.5)
                {
                    side = UnityObjectToWorldDir(float3(0, 1, 0));
                    sl = 1.0;
                }
                float w = v.uv2.x * length(unity_ObjectToWorld._m00_m10_m20);
                float3 p = c + side * (v.uv.x - 0.5) * w;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1.0));
                o.uv = v.uv;
                o.uv2 = v.uv2;
                // (looked at along its own line a card is nothing: it fades there instead of flashing as a sliver)
                o.seen = smoothstep(0.2, 0.6, sl);
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                alp_shift = i.alpB.y; ELPRead(i.alpA.w, i.alpA.xyz, i.alpB.x);
                float h = 1.0 - i.uv.y;                     // 0 foot .. 1 tip
                float x = (i.uv.x - 0.5) * 2.0;             // -1 .. 1 across
                float sd = i.uv2.y;
                float t = _Now * _Scroll * 0.6;
                float2 p = float2(i.uv.x * 0.5 + sd * 0.37, h * 0.5 * _Grain - t * 0.33 + sd * 1.7);
                float n1 = tex2D(_Noise, p).g;
                float n2 = tex2D(_Noise, p * float2(2.3, 2.0) + float2(sd, -t * 0.3)).a;
                float n3 = tex2D(_Noise, float2(sd * 0.71 + t * 0.03, h * 0.22 - t * 0.2)).g;
                // it leans from side to side, more toward its tip, and its fine body wavers
                x += ((n3 - 0.5) * 1.1 * h * h * _Sway + (n1 - 0.5) * 0.3 * h);
                // its own shape: a rounded foot, widest low, drawn in toward the tip
                float w = pow(smoothstep(0.0, _Foot, h), 0.7) * (1.0 - 0.92 * pow(h, 1.2)) * 0.72;
                // (a full flame always rounds out at its foot: torn loose and rising, it must not show a cut)
                float ff = lerp(_Foot, max(_Foot, 0.3), _Full);
                float wf = pow(smoothstep(0.0, ff, h), 0.85) * pow(max(1.0 - h, 0.0), 0.6) * 0.8;
                w = lerp(w, wf, _Full);
                float d = 1.0 - abs(x) / max(w, 0.02);
                // eaten by the noise, more and more toward the tip: licks tear off there
                float eat = (n1 * 0.5 + n2 * 0.45) * lerp(0.18 + 1.0 * h, 0.05 + 0.85 * h * h, _Full) * _Rag;
                float e = d - eat - _Dissolve * (1.0 + h);
                float a = smoothstep(0.0, 0.24, e) * smoothstep(0.0, ff * lerp(0.6, 0.9, _Full), h);
                float heat = saturate(e * lerp(1.55, 1.8, _Full)) * (1.0 - lerp(0.6, 0.42, _Full) * h);
                float3 col = lerp(_Second.rgb, _Tint.rgb, smoothstep(0.02, 0.3, heat));
                col = lerp(col, _Core.rgb, smoothstep(0.42, 0.9, heat) * _Heart);
                return float4(col * _Intensity, saturate(a) * _Alpha * i.seen);
            }

            // ---- (generated) what the particle's streams come to: the mesh's own vertex again, for the function above
            struct alp_app { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 alpT0 : TEXCOORD0; float4 alpT1 : TEXCOORD1; float4 alpT2 : TEXCOORD2; float alpT3 : TEXCOORD3; };
            v2f vert (alp_app a)
            {
                float now = ELPNow(a.alpT2.w, a.alpT3);
                float alp_sh = ELPNowRaw(a.alpT2.w, a.alpT3) - now;
                alp_shift = alp_sh;
                ELPRead(now, a.alpT2.xyz, a.alpT1.z);
                // (the particle's mesh arrives turned as the effect stands: back into the part's own space)
                float3 own = FxFromWorld(a.vertex.xyz - a.alpT2.xyz);
                alp_in i;
                i.vertex = float4(own, 1.0);
                i.normal = FxFromWorld(a.normal);
                i.uv = a.alpT0.xy;
                i.uv2 = a.alpT0.zw;
                v2f o = alp_vert(i);
                o.alpA = float4(a.alpT2.xyz, now);
                o.alpB = float2(a.alpT1.z, alp_sh);
                if (alp_shown < 0.5) o.pos = ELP_NOWHERE;
                return o;
            }
            ENDHLSL
        }
    }
}
