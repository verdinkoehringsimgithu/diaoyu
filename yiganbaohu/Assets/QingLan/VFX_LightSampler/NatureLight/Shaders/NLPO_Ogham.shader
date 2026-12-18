// A mesh particle: what this part does over the effect (_Alpha, _Reveal, _Turn, _Dissolve, _Flare, _Now) is read at the particle's age from its timeline
// texture, 5 rows a part (Include/NLPLanes.hlsl).
// A ring of druid runes lying on the ground: a stem line round a circle with groups
// of one to five strokes on it (outside, inside, across, or notches), the way ogham is cut along an edge, between two
// fine rings, and a fine vine with small leaves winding outside it. Only lines: no filled disc. _Reveal (0..1) writes it
// round from its start, a hot point leading; _Turn spins it. On a quad lying on the floor (turned as a floor glow is:
// the u runs with Unity's -X).
Shader "Nature's Light/Ogham"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.42, 0.95, 0.3, 1)
        _Core ("Core", Color) = (1, 0.97, 0.84, 1)
        _Intensity ("Intensity", Float) = 2
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Reveal ("Reveal", Range(0, 1)) = 1
        _Turn ("Turn (radians)", Float) = 0
        _Groups ("Groups", Float) = 18
        _Ring ("Ring (of the quad's half)", Float) = 0.78
        _Stroke ("Stroke", Float) = 0.075
        _Width ("Width", Float) = 0.012
        _Seed ("Seed", Float) = 0
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _Flare ("Flare", Float) = 0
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
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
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
            // ---- (generated) the part's timeline: 5 rows a part
            #include "Include/NLPLanes.hlsl"
            float _Fade;
            static float alp_now, alp_base, alp_shown;
            static float4x4 alp_M, alp_IM;
            static float alp_floor;
            static float4 alp_G0, alp_G1;
            #define _Alpha (alp_G0.x)
            #define _Reveal (alp_G0.y)
            #define _Turn (alp_G0.z)
            #define _Dissolve (alp_G0.w)
            #define _Flare (alp_G1.x)
            #define _Now (alp_G1.y)
            float NLPArrF (float row, float k) { float4 g = NLPLane(alp_base + row + floor(k / 4.0), alp_now); float c = k - 4.0 * floor(k / 4.0); return c < 0.5 ? g.x : c < 1.5 ? g.y : c < 2.5 ? g.z : g.w; }
            float4 NLPArrV (float row, float k) { return NLPLane(alp_base + row + floor(k + 0.5), alp_now); }
            // What the part is doing at the moment now: its matrix (its place, turn and size, turned as the effect stands,
            // from the particle's centre) and what the effect's script had set.
            void NLPRead (float now, float3 centre, float which)
            {
                alp_now = now;
                alp_base = which * 5.0;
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
            float _Intensity, _Groups, _Ring, _Stroke, _Width, _Seed;
            sampler2D _Noise;
            struct alp_in { float4 vertex; float2 uv; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 alpA : TEXCOORD1; float alpB : TEXCOORD2; };
            v2f alp_vert (alp_in i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.uv = i.uv;
                return o;
            }
            float OghamHash(float x) { return frac(sin(x * 91.7 + _Seed * 13.1) * 43758.5); }
            float OghamLine(float d, float w) { return 1.0 - smoothstep(w * 0.5, w, abs(d)); }
            float4 frag (v2f i) : SV_Target
            {
                NLPRead(i.alpA.w, i.alpA.xyz, i.alpB);
                // (the drawing's uv on a quad lying on the floor)
                float2 uv = float2(1.0 - i.uv.x, i.uv.y) * 2.0 - 1.0;
                float r = length(uv);
                float ang = atan2(uv.y, uv.x) - _Turn;
                float u = frac(ang / 6.28318 + 0.25);
                float a = 0.0;
                // the stem and two fine rings
                a += OghamLine(r - _Ring, _Width);
                // outside: a fine vine winding along the ring with small leaves on it; inside: a plain fine line
                float vr = _Ring + _Stroke * 1.5 + _Stroke * 0.3 * sin(u * 6.28318 * floor(_Groups * 0.45) + _Seed);
                a += 0.6 * OghamLine(r - vr, _Width * 0.6);
                a += 0.45 * OghamLine(r - (_Ring - _Stroke * 1.3), _Width * 0.5);
                float lc = u * _Groups * 1.5;
                float lid = floor(lc);
                float side = (lid - 2.0 * floor(lid / 2.0)) * 2.0 - 1.0;
                float ls = (frac(lc) - 0.5) * 6.28318 / (_Groups * 1.5) * _Ring;
                float lq = r - (vr + side * _Stroke * 0.45);
                float tilt = ls - side * lq * 0.8;
                float leafD = length(float2(tilt / (_Stroke * 0.8), lq / (_Stroke * 0.28)));
                a += 0.7 * (1.0 - smoothstep(0.75, 1.0, leafD)) * step(0.35, OghamHash(lid + 3.1));
                // rune groups
                float g = u * _Groups;
                float id = floor(g);
                float f = frac(g);
                float kind = floor(OghamHash(id) * 4.0);
                float count = 1.0 + floor(OghamHash(id + 7.3) * 5.0);
                float span = 0.12 + 0.13 * count;
                float lf = (f - 0.5) / span + 0.5;
                float arc = 6.28318 / _Groups * r;
                if (lf > 0.0 && lf < 1.0)
                {
                    float k = lf * count;
                    float sd = (frac(k) - 0.5) * arc * span / count;
                    float rr = r - _Ring;
                    float on = 0.0;
                    if (kind < 1.0) on = step(0.0, rr) * step(rr, _Stroke);
                    else if (kind < 2.0) on = step(-_Stroke, rr) * step(rr, 0.0);
                    else if (kind < 3.0) { sd += rr * 0.6; on = step(-_Stroke * 0.85, rr) * step(rr, _Stroke * 0.85); }
                    else { on = 1.0 - smoothstep(_Width * 1.2, _Width * 2.4, length(float2(sd, rr))); sd = 0.0; }
                    a += on * OghamLine(sd, _Width);
                }
                // written round from its start, a hot point leading
                float w = _Reveal * 1.02;
                float shown = 1.0 - smoothstep(w - 0.015, w, u);
                float e = (u - w) / 0.012;
                float lead = exp(-e * e) * step(0.001, _Reveal) * (1.0 - step(1.0, _Reveal)) * OghamLine(r - _Ring, _Stroke * 1.4);
                float n = tex2D(_Noise, uv * 1.7 + float2(_Seed, 0.0)).g;
                float rag = smoothstep(_Dissolve, _Dissolve + 0.15, n * 0.8 + 0.2);
                a = saturate(a) * shown * rag + lead * 1.5;
                a *= 1.0 - smoothstep(0.96, 1.0, r);
                float hot = 0.25 + _Flare + lead;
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
