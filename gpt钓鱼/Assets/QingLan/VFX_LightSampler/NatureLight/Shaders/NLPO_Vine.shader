// A mesh particle: what this part does over the effect (_Alpha, _Dissolve, _Flash, _Charge, _Grow, _Lean, _Curl, _Ripple, _Meander, _Seed, _Coil, _CoilR, _Flare, _Now) is read at the particle's age from its timeline
// texture, 7 rows a part (Include/NLPLanes.hlsl).
// A vine, root or bramble of living light. The mesh is only a stack of unit rings with
// thorns and leaves hung on it (UV.y: where along it, root 0 to tip 1; UV3: x thorn, y leaf; UV2.y: along the thorn or
// leaf); its whole body is posed here, in its own axes (the mesh's x is Unity's -x, turned back at the end), so it can
// creep, rear, arch, whip and wind round something without bones. The spine is walked from the root in its bending
// plane (Y up, Z forward): _Lean, _Curl, _Ripple, _Meander, _Coil, _Grow with _Feed. Nothing of it shows below
// _FloorY (world). Drawn as light: a hot core along its middle, a bright edge where it turns away, veins of light
// running up it (_Charge), eaten away from _Dissolve.
Shader "Nature's Light/Vine"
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
        _Charge ("Charge (veins of light)", Float) = 0.4
        _FloorY ("Floor Height (world)", Float) = -10000
        _Length ("Length", Float) = 6
        _Radius ("Radius", Float) = 0.3
        _Grow ("Grow", Range(0, 1)) = 1
        _Feed ("Feed (1: out of the ground along its path)", Float) = 1
        _Lean ("Lean", Float) = 0
        _Curl ("Curl", Float) = 0.6
        _Ripple ("Ripple", Float) = 0
        _RippleFreq ("Ripple Frequency", Float) = 7
        _RippleSpeed ("Ripple Speed", Float) = 0
        _Meander ("Meander (m)", Float) = 0
        _MeanderFreq ("Meander Frequency", Float) = 7
        _Sway ("Sway (m at the tip)", Float) = 0
        _Seed ("Seed", Float) = 0
        _Coil ("Coil", Range(0, 1)) = 0
        _CoilR ("Coil Radius", Float) = 0.7
        _CoilTurns ("Coil Turns", Float) = 2.5
        _CoilRise ("Coil Rise", Float) = 0.3
        _Taper ("Taper", Float) = 0.8
        _TipR ("Tip Radius (of the root's)", Float) = 0.06
        _Flare ("Flare (thicker at the root)", Float) = 0.5
        _ThornSize ("Thorn Size", Float) = 1
        _LeafSize ("Leaf Size", Float) = 1
        _Bury ("Bury (from here on pressed under the floor)", Float) = 2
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
            #define _Flash (alp_G0.z)
            #define _Charge (alp_G0.w)
            #define _Grow (alp_G1.x)
            #define _Lean (alp_G1.y)
            #define _Curl (alp_G1.z)
            #define _Ripple (alp_G1.w)
            #define _Meander (alp_G2.x)
            #define _Seed (alp_G2.y)
            #define _Coil (alp_G2.z)
            #define _CoilR (alp_G2.w)
            #define _Flare (alp_G3.x)
            #define _Now (alp_G3.y)
            #define _FloorY alp_floor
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
            float4 _Tint, _Core, _Second;
            float _Intensity, _Length, _Radius, _Feed;
            float _RippleFreq, _RippleSpeed, _MeanderFreq, _Sway, _CoilTurns, _CoilRise;
            float _Taper, _TipR, _ThornSize, _LeafSize, _Bury;
            sampler2D _Noise;
            struct alp_in { float4 vertex; float3 normal; float2 uv; float2 uv2; float2 uv3; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 part : TEXCOORD1; float3 n : TEXCOORD2; float3 v : TEXCOORD3; float wy : TEXCOORD4; float4 alpA : TEXCOORD5; float alpB : TEXCOORD6; };
            v2f alp_vert (alp_in i)
            {
                v2f o;
                float v = i.uv.y;
                float m = lerp(v * _Grow, v - (1.0 - _Grow), _Feed);
                float sEnd = max(m, 0.0);
                float ds = sEnd * _Length / 16.0;
                float2 p = float2(0.0, 0.0);
                float th = _Lean;
                for (int k = 0; k < 16; k++)
                {
                    float s = (k + 0.5) / 16.0 * sEnd;
                    th = _Lean + _Curl * s + _Ripple * s * sin(s * _RippleFreq - _Now * _RippleSpeed + _Seed);
                    p += float2(cos(th), sin(th)) * ds;
                }
                th = _Lean + _Curl * sEnd + _Ripple * sEnd * sin(sEnd * _RippleFreq - _Now * _RippleSpeed + _Seed);
                float mx = _Meander * sEnd * sin(sEnd * _MeanderFreq + _Seed * 2.3) + _Sway * sEnd * sEnd * sin(sEnd * 5.0 + _Now * 2.1 + _Seed * 1.7);
                float3 centre = float3(mx, p.x, p.y);
                float3 side = float3(1.0, 0.0, 0.0);
                float3 tang = float3(0.0, cos(th), sin(th));
                float3 nrm = float3(0.0, -sin(th), cos(th));
                if (_Coil > 0.0)
                {
                    float a = sEnd * _CoilTurns * 6.283 + _Seed;
                    float3 radial = float3(cos(a), 0.0, sin(a));
                    float h = sEnd * _Length * _CoilRise;
                    // (held a little off whatever it wraps, closing as _Coil comes to 1)
                    float3 hc = radial * lerp(_CoilR * 2.2, _CoilR, _Coil) + float3(0.0, h, 0.0);
                    centre = lerp(centre, hc, _Coil);
                    side = normalize(lerp(side, float3(0.0, 1.0, 0.0), _Coil));
                    nrm = normalize(lerp(nrm, radial, _Coil));
                    tang = normalize(lerp(tang, float3(-sin(a), 0.2, cos(a)), _Coil));
                }
                // (what has not come out yet hangs straight down under its root, where the floor hides it)
                centre.y += min(m, 0.0) * _Length;
                centre.y -= smoothstep(_Bury - 0.1, _Bury + 0.04, sEnd) * _Radius * 4.5;
                float r = _Radius * (pow(max(1.0 - v, 0.0), _Taper) * (1.0 - _TipR) + _TipR) * (1.0 + _Flare * exp(-v * 16.0));
                // (the mesh in its own axes)
                float3 q = i.vertex.xyz * float3(-1, 1, 1);
                float3 nin = i.normal * float3(-1, 1, 1);
                float thorn = i.uv3.x, leaf = i.uv3.y;
                if (thorn + leaf > 0.5)
                {
                    float sz = thorn * _ThornSize + leaf * _LeafSize;
                    float d = max(length(q.xz), 0.001);
                    q.xz = q.xz / d * (1.0 + (d - 1.0) * sz);
                    q.y *= sz;
                    r = lerp(r, max(r, _Radius * 0.45), leaf);
                }
                float3 off = side * q.x + tang * q.y + nrm * q.z;
                float3 P = (centre + off * r) * float3(-1, 1, 1);
                float3 N = normalize(side * nin.x + tang * nin.y + nrm * nin.z) * float3(-1, 1, 1);
                o.pos = UnityObjectToClipPos(float4(P, 1.0));
                float3 w = mul(unity_ObjectToWorld, float4(P, 1.0)).xyz;
                o.wy = w.y;
                o.n = UnityObjectToWorldNormal(N);
                o.v = normalize(_WorldSpaceCameraPos - w);
                o.uv = i.uv;
                o.part = float3(thorn, leaf, i.uv2.y);
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                NLPRead(i.alpA.w, i.alpA.xyz, i.alpB);
                // (not grown is not there: no dot left on the ground before it comes or after it has gone)
                if (i.wy < _FloorY || _Grow <= 0.002) discard;
                float v = i.uv.y;
                float facing = abs(dot(normalize(i.n), normalize(i.v)));
                float n = tex2D(_Noise, float2(i.uv.x * 1.5 + _Seed, v * _Length * 0.3 - _Now * 0.3)).g;
                float rag = smoothstep(_Dissolve, _Dissolve + 0.18, n * 0.8 + 0.2);
                float vein = 1.0 - smoothstep(0.0, 0.1, abs(tex2D(_Noise, float2(i.uv.x * 0.5 + _Seed, v * _Length * 0.2 - _Now * 0.6)).r - 0.5));
                float body = 1.0 - i.part.x - i.part.y;
                float a = (0.3 + 0.7 * (1.0 - facing) * (1.0 - facing) + vein * _Charge * body + _Flash) * rag;
                float hot = facing * facing * facing * facing * 0.45 + vein * _Charge * 0.8 * body + _Flash;
                float3 c = lerp(_Tint.rgb, _Core.rgb, saturate(hot));
                // thorns cool to the accent at their tips; leaves are a little brighter toward their tips
                c = lerp(c, lerp(_Tint.rgb, _Second.rgb, smoothstep(0.2, 1.0, i.part.z)), i.part.x);
                c = lerp(c, lerp(_Tint.rgb, _Core.rgb, 0.25 * i.part.z), i.part.y);
                a = lerp(a, a * 0.8 + 0.25 * i.part.z, i.part.x);
                float burn = smoothstep(_Dissolve - 0.05, _Dissolve, n * 0.8 + 0.2) * (1.0 - rag) * step(0.001, _Dissolve);
                return float4(lerp(c, _Core.rgb, burn) * _Intensity, saturate(a + burn) * _Alpha);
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
