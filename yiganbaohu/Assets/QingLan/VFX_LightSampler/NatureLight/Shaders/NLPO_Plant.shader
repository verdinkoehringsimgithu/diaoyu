// A mesh particle: what this part does over the effect (_Alpha, _Dissolve, _Flash, _Rise, _Open, _IRise, _IOpen, _IShade, _ISeed, _Now) is read at the particle's age from its timeline
// texture, 6 rows a part (Include/NLPLanes.hlsl).
// Something of light that grew: a thorn, a slab of bark, a mushroom, a flower. Drawn
// as light (a hot core where it faces you, a bright edge where it turns away), so it belongs with the rest of the pack.
//   - Nothing of it shows below _FloorY (world): it comes up through the ground and goes back the same way. _Rise slides
//     it along its own up axis by _Depth (0 wholly under .. 1 out).
//   - UV.y runs from its foot (0) to its tip (1).
//   - the vertex colour paints its parts, here in UV2 (r, g) and UV3 (b, a): r a petal (or a cap), g how much a petal
//     folds shut when _Open is 0, b how much it sways, a 0 its heart (the core colour).
//   - One of many (the MultiMesh, _PerInstance 1): rise, open, a shade and a seed are the instance's own (_IRise,
//     _IOpen, _IShade, _ISeed).
// The mesh is laid out in its own axes turned into Unity's (its x is Unity's -x): turned back here for the maths.
Shader "Nature's Light/Plant"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.42, 0.95, 0.3, 1)
        _Core ("Core", Color) = (1, 0.97, 0.84, 1)
        _Second ("Accent", Color) = (1, 0.8, 0.3, 1)
        _Intensity ("Intensity", Float) = 1.6
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _Flash ("Flash", Float) = 0
        _PetalHue ("Petal Hue (tint 0 .. accent 1)", Float) = 0.5
        _Stem ("Stem (how bright what is not a petal is)", Float) = 0.45
        _Ridges ("Ridges (grain up its face)", Float) = 0
        _FloorY ("Floor Height (world)", Float) = -10000
        _Rise ("Rise", Float) = 1
        _Depth ("Depth", Float) = 1.3
        _Open ("Open", Float) = 1
        _Unfurl ("Unfurl", Float) = 1
        _PerInstance ("One of many", Float) = 0
        _IRise ("Instance Rise", Float) = 1
        _IOpen ("Instance Open", Float) = 1
        _IShade ("Instance Shade", Float) = 0
        _ISeed ("Instance Seed", Float) = 0
        _Sway ("Sway (m at its tip)", Float) = 0
        _FoldIn ("Fold In", Float) = 0.2
        _FoldUp ("Fold Up", Float) = 0.9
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
            // ---- (generated) the part's timeline: 6 rows a part
            #include "Include/NLPLanes.hlsl"
            float _Fade;
            static float alp_now, alp_base, alp_shown;
            static float4x4 alp_M, alp_IM;
            static float alp_floor;
            static float4 alp_G0, alp_G1, alp_G2;
            #define _Alpha (alp_G0.x)
            #define _Dissolve (alp_G0.y)
            #define _Flash (alp_G0.z)
            #define _Rise (alp_G0.w)
            #define _Open (alp_G1.x)
            #define _IRise (alp_G1.y)
            #define _IOpen (alp_G1.z)
            #define _IShade (alp_G1.w)
            #define _ISeed (alp_G2.x)
            #define _Now (alp_G2.y)
            #define _FloorY alp_floor
            float NLPArrF (float row, float k) { float4 g = NLPLane(alp_base + row + floor(k / 4.0), alp_now); float c = k - 4.0 * floor(k / 4.0); return c < 0.5 ? g.x : c < 1.5 ? g.y : c < 2.5 ? g.z : g.w; }
            float4 NLPArrV (float row, float k) { return NLPLane(alp_base + row + floor(k + 0.5), alp_now); }
            // What the part is doing at the moment now: its matrix (its place, turn and size, turned as the effect stands,
            // from the particle's centre) and what the effect's script had set.
            void NLPRead (float now, float3 centre, float which)
            {
                alp_now = now;
                alp_base = which * 6.0;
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
            float _Intensity, _PetalHue, _Stem, _Ridges, _Depth, _Unfurl;
            float _PerInstance, _Sway, _FoldIn, _FoldUp;
            sampler2D _Noise;
            struct alp_in { float4 vertex; float3 normal; float2 uv; float2 uv2; float2 uv3; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 vc : TEXCOORD1; float3 n : TEXCOORD2; float3 v : TEXCOORD3; float2 ws : TEXCOORD4; float4 alpA : TEXCOORD5; float alpB : TEXCOORD6; };
            v2f alp_vert (alp_in i)
            {
                v2f o;
                float rs = _Rise, op = _Open, sd = 0.0, shade = 0.0;
                if (_PerInstance > 0.5) { rs = _IRise; op = _IOpen; shade = _IShade; sd = _ISeed; }
                float4 col = float4(i.uv2.x, i.uv2.y, i.uv3.x, i.uv3.y);
                float3 p = i.vertex.xyz * float3(-1, 1, 1);
                // a petal folded shut: drawn in to the stem and stood up
                float f = col.g * (1.0 - op);
                float rad = length(p.xz);
                p = lerp(p, float3(p.x * _FoldIn, p.y + rad * _FoldUp, p.z * _FoldIn), f);
                p *= smoothstep(sd * 0.6, sd * 0.6 + 0.4, _Unfurl);
                p.y -= (1.0 - rs) * _Depth;
                // (where it stands, in its own axes)
                float3 origin = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz * float3(-1, 1, 1);
                float w = col.b * _Sway;
                p.x += w * sin(_Now * 1.7 + sd * 6.283 + origin.x * 0.9 + origin.z * 1.3);
                p.z += w * 0.6 * sin(_Now * 1.3 + sd * 4.1 + origin.z * 0.7);
                float3 P = p * float3(-1, 1, 1);
                o.pos = UnityObjectToClipPos(float4(P, 1.0));
                float3 wp = mul(unity_ObjectToWorld, float4(P, 1.0)).xyz;
                o.ws = float2(wp.y, shade);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = normalize(_WorldSpaceCameraPos - wp);
                o.uv = i.uv;
                o.vc = col;
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                NLPRead(i.alpA.w, i.alpA.xyz, i.alpB);
                if (i.ws.x < _FloorY) discard;
                float shade = i.ws.y;
                float t = saturate(i.uv.y);
                float facing = abs(dot(normalize(i.n), normalize(i.v)));
                float n = tex2D(_Noise, float2(i.uv.x * 2.0 + shade, i.uv.y * 0.6 - _Now * 0.25)).g;
                float rag = smoothstep(_Dissolve, _Dissolve + 0.18, n * 0.8 + 0.2);
                float grain = _Ridges * smoothstep(0.55, 0.9, tex2D(_Noise, float2(i.uv.x * 3.0 + shade, i.uv.y * 0.15)).r);
                float edge = (1.0 - facing) * (1.0 - facing);
                float petal = i.vc.r;
                float heart = 1.0 - i.vc.a;
                float a = lerp(_Stem * (0.4 + 0.6 * edge) + grain * 0.7, 0.35 + 0.65 * edge + 0.35 * t, petal);
                a = max(a, heart * 0.9) + _Flash;
                float f2 = facing * facing;
                float hot = lerp(grain * 0.6 + f2 * f2 * facing * 0.2, (1.0 - t) * 0.5, petal) + heart + _Flash;
                float3 c = lerp(_Tint.rgb, _Second.rgb, petal * _PetalHue);
                c = lerp(c, _Core.rgb, saturate(hot));
                float burn = smoothstep(_Dissolve - 0.05, _Dissolve, n * 0.8 + 0.2) * (1.0 - rag) * step(0.001, _Dissolve);
                return float4(lerp(c, _Core.rgb, burn) * _Intensity, saturate(a * rag + burn) * _Alpha);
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
                i.uv2 = a.alpT0.zw;
                i.uv3 = a.alpT1.xy;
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
