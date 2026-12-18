// A mesh particle: what this part does over the effect (_Alpha, _Dissolve, _Flash, _Rise, _Depth, _Lines, _Rows, _Fill, _Seed, _BarkHue, _RippleSpeed) is read at the particle's age from its timeline
// texture, 6 rows a part (Include/NLPLanes.hlsl).
// Bark made of light: furrows of light running up its face over a
// faint fill, a bright foot where it comes out of the ground, and ripples that run out over its surface from where it
// was struck. Additive, like the rest of the pack.
//   - Nothing of it shows below _FloorY (world); _Rise slides it along its own up axis by _Depth.
//   - UV.x runs across a plate, UV.y from its foot to its top.
//   - _Hits: xyz a point it was struck at, in Unity's WORLD space (SetVectorArray), w when (on _Now, the effect's own
//     clock, set by the effect); w < 0: none.
// The mesh is laid out in its own axes turned into Unity's (its x is Unity's -x): turned back here for the maths of its
// vertices (the inside test is the same either way round), and back again for Unity. Its triangles' winding comes
// through the mirror unchanged: the front faces are Unity's, so
// the cull_back is Cull Back. Plain HLSL with no lighting pass: Built-in pipeline and URP alike.
Shader "Nature's Light/Barkskin"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.42, 0.95, 0.3, 1)
        _Core ("Core", Color) = (1, 0.97, 0.84, 1)
        _Second ("Accent", Color) = (1, 0.8, 0.3, 1)
        _Intensity ("Intensity", Float) = 1
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _Flash ("Flash", Float) = 0
        _FloorY ("Floor Height (world)", Float) = -10000
        _Rise ("Rise", Float) = 1
        _Depth ("Depth", Float) = 1.3
        _Lines ("Lines (columns of bark across one plate)", Float) = 6
        _Rows ("Rows (lengths of bark up it)", Float) = 2.3
        _Fill ("Fill (the faint light between them)", Float) = 0.02
        _Seed ("Seed", Float) = 0
        _BarkHue ("Bark Hue (tint 0 .. warm accent 1)", Float) = 0.85
        _Now ("Time (the effect's clock, set by the effect)", Float) = 0
        _PushFlash ("Flash added by the blows (the shipped component's)", Float) = 0
        _PushDissolve ("Breaking (the shipped component's)", Float) = 0
        _RippleSpeed ("Ripple Speed (m/s)", Float) = 3.2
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
        Cull Back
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
            #define _Depth (alp_G1.x)
            #define _Lines (alp_G1.y)
            #define _Rows (alp_G1.z)
            #define _Fill (alp_G1.w)
            #define _Seed (alp_G2.x)
            #define _BarkHue (alp_G2.y)
            #define _RippleSpeed (alp_G2.z)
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
            float _Intensity;
            float _Now, _PushFlash, _PushDissolve;
            float4 _Hits[4];
            sampler2D _Noise;
            struct alp_in { float4 vertex; float3 normal; float2 uv; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wp : TEXCOORD1; float3 n : TEXCOORD2; float inner : TEXCOORD3; float4 alpA : TEXCOORD4; float alpB : TEXCOORD5; };
            v2f alp_vert (alp_in i)
            {
                v2f o;
                // (in its own axes)
                float3 p = i.vertex.xyz * float3(-1, 1, 1);
                float3 nm = i.normal * float3(-1, 1, 1);
                p.y -= (1.0 - _Rise) * _Depth;
                float3 P = p * float3(-1, 1, 1);
                o.pos = UnityObjectToClipPos(float4(P, 1.0));
                o.wp = mul(unity_ObjectToWorld, float4(P, 1.0)).xyz;
                // (the inside of the bark, seen through the gaps on the far side, is dimmer than its outside)
                o.inner = step(dot(nm.xz, p.xz), 0.0);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.uv = i.uv;
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                NLPRead(i.alpA.w, i.alpA.xyz, i.alpB);
                float flashAll = _Flash + _PushFlash, dissolveAll = max(_Dissolve, _PushDissolve);
                if (i.wp.y < _FloorY) discard;
                float2 uv = i.uv;
                // plates of bark: a net of bright furrows round long lens-shaped plates, each column offset from the next
                float warp = (tex2D(_Noise, float2(uv.x * 0.6 + _Seed * 0.37, uv.y * 0.8)).g - 0.5) * 0.8;
                float cu = uv.x * _Lines + warp;
                float j = floor(cu);
                float x = frac(cu) - 0.5;
                float h = frac(sin(j * 12.9898 + _Seed * 7.13) * 43758.5453);
                float y = frac(uv.y * _Rows + h * 3.0 + j * 0.5) - 0.5;
                float wl = 0.5 * sqrt(max(1.0 - 4.0 * y * y, 0.0));
                float lens = abs(x) / max(wl, 0.02);
                // a thin hot crack between the plates of bark, a dark furrow either side of it, and the plates themselves
                // rough with vertical grain: fibres of warm light with dark between them, never a clean sheet
                float crack = smoothstep(0.95, 0.995, lens) * (0.6 + 0.4 * tex2D(_Noise, float2(uv.x * 3.0, uv.y * 2.0 + _Seed)).b);
                float furrow = 1.0 - smoothstep(0.7, 0.92, lens);
                float g1 = tex2D(_Noise, float2(uv.x * _Lines * 2.3 + _Seed * 0.71, uv.y * 0.09)).r;
                float g2 = tex2D(_Noise, float2(uv.x * _Lines * 5.1 + _Seed * 0.19, uv.y * 0.21 + 0.4)).g;
                float fibre = smoothstep(0.48, 0.62, g1 * 0.6 + g2 * 0.5);
                float ridge = crack;
                float ridgeHot = crack * 0.35;
                float plate = furrow * (0.02 + 0.7 * fibre * (0.55 + 0.45 * (1.0 - abs(x) * 2.0)));
                // rough, broken side edges
                float side = min(uv.x, 1.0 - uv.x);
                if (side < tex2D(_Noise, float2(uv.y * 1.7 + _Seed, 0.3)).r * 0.09 - 0.01) discard;
                float3 view = normalize(_WorldSpaceCameraPos - i.wp);
                float facing = abs(dot(normalize(i.n), view));
                // (the cube written out: HLSL's pow of a number below 0 is nothing)
                float ef = 1.0 - facing;
                float edge = ef * ef * ef;
                float foot = exp(-max(i.wp.y - _FloorY, 0.0) * 4.0);
                float rip = 0.0;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float4 hp = _Hits[k];
                    float age = _Now - hp.w;
                    if (hp.w >= 0.0 && age >= 0.0 && age < 1.2)
                    {
                        float dist = distance(i.wp, hp.xyz);
                        float e = (dist - age * _RippleSpeed) / 0.2;
                        float fade = 1.0 - age / 1.2;
                        float ring = exp(-e * e) * fade * fade;
                        float spot = exp(-dist * dist * 6.0) * (1.0 - smoothstep(0.0, 0.4, age));
                        rip += ring * (0.3 + 1.2 * ridge + 0.6 * fibre) + spot * (0.3 + ridge + fibre) * 0.8;
                    }
                }
                float a = (_Fill * furrow + plate + crack * 0.9) * lerp(1.0, 0.7, uv.y) + edge * furrow * 0.25 + foot * 0.45 + rip + flashAll * 0.5;
                float hot = min(ridgeHot + foot * 0.4 + rip * 0.7 + flashAll * 0.6, 0.8);
                // it breaks plate of bark by plate of bark: each lens goes hot, then is gone
                float cell = frac(sin(j * 78.233 + floor(uv.y * _Rows + h * 3.0 + j * 0.5) * 19.17 + _Seed * 3.1) * 24634.6345) * 0.85 + 0.1;
                float on = step(0.001, dissolveAll);
                float rag = 1.0 - on * step(cell, dissolveAll);
                float burn = on * rag * (1.0 - smoothstep(0.0, 0.15, cell - dissolveAll)) * 0.9;
                // the wood: the accent deepened to amber brown; the cracks and blows run gold to warm white
                float3 wood = lerp(_Tint.rgb, _Second.rgb * float3(0.95, 0.6, 0.3), _BarkHue);
                float3 c = lerp(wood, _Second.rgb, saturate(crack * 0.8 + rip * 0.6 + edge * 0.3));
                c = lerp(c, _Core.rgb, hot);
                float3 albedo = lerp(c, lerp(_Second.rgb, _Core.rgb, 0.6), burn) * _Intensity;
                float alpha = saturate(a * rag + burn) * _Alpha * (1.0 - 0.55 * i.inner * (1.0 - saturate(rip)));
                return float4(albedo, alpha);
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
