// A mesh particle: what this part does over the effect (_Alpha, _Flash, _Dissolve, _Mode, _Len, _Width, _Radius, _Progress, _Wobble, _Seed, _Now, _Size) is read at the particle's age from its timeline
// texture, 7 rows a part (Include/NLPLanes.hlsl).
// Marks of living things on the ground, drawn as light on a flat quad (the fx_wildmark, line for line; _Size metres,
// lying on the floor, turned as a floor glow is: the drawing's uv is (1 - u, v)):
//   _Mode 0  a line: a ragged seam of light along its X (_Len long, _Width wide), pointed at both ends, with fine
//            cracks branching off it; _Progress (0..1) runs it from one end to the other, a hot front at its head.
//   _Mode 1  a blotch's warning: an irregular, lobed edge (_Radius), a faint speckle inside, and a second edge that grows
//            out from the middle with _Progress (the clock).
//   _Mode 2  a stain: spatters and speckles inside an irregular edge, droplets flung past it; _Dissolve eats it.
// _Flash lights it all at once; _Alpha fades it. Nothing is a plain rectangle or a filled disc. (Every pow of the
// original is written as a square here, or taken of a number that cannot be below 0.)
Shader "Nature's Light/Wild Mark"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.42, 0.95, 0.3, 1)
        _Core ("Core", Color) = (1, 0.97, 0.84, 1)
        _Second ("Accent", Color) = (1, 0.8, 0.3, 1)
        _Intensity ("Intensity", Float) = 1.6
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Flash ("Flash", Float) = 0
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _Mode ("Mode (0 line, 1 warning, 2 stain)", Float) = 0
        _Size ("Size (m, of the quad)", Vector) = (8, 1, 0, 0)
        _Len ("Length (line)", Float) = 6
        _Width ("Width (line)", Float) = 0.25
        _Radius ("Radius (blotch)", Float) = 1.5
        _Progress ("Progress", Float) = 1
        _Wobble ("Wobble", Float) = 0.25
        _Seed ("Seed", Float) = 0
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
            // ---- (generated) the part's timeline: 7 rows a part
            #include "Include/NLPLanes.hlsl"
            float _Fade;
            static float alp_now, alp_base, alp_shown;
            static float4x4 alp_M, alp_IM;
            static float alp_floor;
            static float4 alp_G0, alp_G1, alp_G2;
            #define _Alpha (alp_G0.x)
            #define _Flash (alp_G0.y)
            #define _Dissolve (alp_G0.z)
            #define _Mode (alp_G0.w)
            #define _Len (alp_G1.x)
            #define _Width (alp_G1.y)
            #define _Radius (alp_G1.z)
            #define _Progress (alp_G1.w)
            #define _Wobble (alp_G2.x)
            #define _Seed (alp_G2.y)
            #define _Now (alp_G2.z)
            static float4 alp_V_Size;
            #define _Size alp_V_Size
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
                alp_V_Size = NLPLane(alp_base + 6.0, now);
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
            struct alp_in { float4 vertex; float2 uv; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 alpA : TEXCOORD1; float alpB : TEXCOORD2; };
            v2f alp_vert (alp_in i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.uv = i.uv;
                return o;
            }
            float WildNz(float2 p, int ch)
            {
                float4 t = tex2D(_Noise, p);
                return ch == 0 ? t.r : (ch == 1 ? t.g : (ch == 2 ? t.b : t.a));
            }
            // the irregular edge's radius at angle a (sampled round a circle in the noise: no seam)
            float WildEdgeR(float a)
            {
                float2 c = float2(cos(a), sin(a));
                float n = WildNz(c * 0.13 + float2(_Seed * 0.31, _Seed * 0.17), 0) * 0.7 + WildNz(c * 0.37 + float2(_Seed * 0.11, 0.5), 1) * 0.3;
                return _Radius * (1.0 + _Wobble * (n - 0.5) * 2.0);
            }
            float4 frag (v2f i) : SV_Target
            {
                NLPRead(i.alpA.w, i.alpA.xyz, i.alpB);
                // (the drawing's uv on a quad lying on the floor)
                float2 uv = float2(1.0 - i.uv.x, i.uv.y);
                float2 p = (uv - 0.5) * _Size.xy;
                int mode = (int)(_Mode + 0.5);
                float a = 0.0;
                float hot = 0.0;
                float gold = 0.0;
                if (mode == 0)
                {
                    float x = p.x;
                    float along = clamp(x / _Len + 0.5, 0.0, 1.0);
                    float yc = (WildNz(float2(x * 0.045 + _Seed, _Seed * 0.7), 0) - 0.5) * 2.0 * _Wobble;
                    float ex = abs(x) / (_Len * 0.5);
                    float ends = pow(max(1.0 - ex * ex, 0.0), 0.6);
                    float hw = _Width * 0.5 * ends * (0.75 + 0.5 * WildNz(float2(x * 0.3 + _Seed, 0.3), 1));
                    float d = abs(p.y - yc);
                    float e1 = d / max(hw * 0.32, 0.002);
                    float seam = exp(-e1 * e1) * step(0.001, ends);
                    float e2 = d / max(hw * 1.4, 0.002);
                    float halo = exp(-e2 * e2) * 0.3 * ends;
                    // fine cracks off the seam
                    float cr = 1.0 - smoothstep(0.0, 0.06, WildNz(p * 0.16 + float2(_Seed, 0.0), 0));
                    float e3 = d / max(_Width * 1.6, 0.01);
                    float nearSeam = exp(-e3 * e3) * ends;
                    float cracks = cr * nearSeam * smoothstep(0.15, 0.6, WildNz(p * 0.08 + float2(0.3, _Seed), 3)) * 0.6;
                    float lit = 1.0 - smoothstep(_Progress - 0.01, _Progress, along);
                    float e4 = (along - _Progress) * _Len / 0.22;
                    float front = exp(-e4 * e4) * step(0.001, _Progress) * (1.0 - step(0.999, _Progress)) * smoothstep(0.0, 0.3, ends);
                    float e5 = d / max(_Width * 0.5, 0.01);
                    a = (seam + halo + cracks) * lit + front * exp(-e5 * e5) * 0.9;
                    hot = seam * 0.6 * lit + front;
                    gold = cracks * lit;
                }
                else
                {
                    float r = length(p);
                    float ang = atan2(p.y, p.x);
                    float R = WildEdgeR(ang);
                    float d = r - R;
                    float spk = WildNz(p * 0.22 + float2(_Seed, _Seed * 0.5), 0);
                    float clump = WildNz(p * 0.12 + float2(0.7, _Seed), 1);
                    if (mode == 1)
                    {
                        float ew = 0.035 * _Radius + 0.02;
                        float q1 = d / ew;
                        float edge = exp(-q1 * q1);
                        float q2 = max(-d, 0.0) / (_Radius * 0.1);
                        float glowe = exp(-q2 * q2) * step(d, 0.0) * 0.12;
                        float inside = step(d, -ew) * smoothstep(0.7, 0.78, WildNz(p * 0.6 + float2(_Seed, 0.1), 0)) * smoothstep(0.5, 0.7, clump) * 0.3;
                        float q3 = (r - R * _Progress) / (ew * 1.3);
                        float inner = exp(-q3 * q3) * step(0.02, _Progress) * step(_Progress, 0.995);
                        float fill = 0.0;
                        a = edge * (0.75 + 0.25 * _Progress) + glowe + inside + inner * 0.9 + fill;
                        hot = edge * 0.5 * _Progress + inner * 0.6;
                        gold = inside;
                    }
                    else
                    {
                        float inside = 1.0 - smoothstep(-0.25 * _Radius, 0.0, d);
                        float spot = WildNz(p * 0.55 + float2(_Seed * 0.7, 0.3), 0);
                        float blot = smoothstep(0.62, 0.72, spot) * smoothstep(0.42, 0.62, clump + 0.25 * (1.0 - r / _Radius)) * inside;
                        float drops = smoothstep(0.7, 0.78, WildNz(p * 0.6 + float2(_Seed * 0.3, 0.2), 0)) * (1.0 - smoothstep(0.0, 0.45 * _Radius, d)) * step(0.0, d) * step(0.5, clump);
                        float q4 = d / (0.03 * _Radius);
                        float rim = exp(-q4 * q4) * 0.1 * clump;
                        a = blot * 0.8 + drops * 0.8 + rim;
                        hot = drops * 0.4 + blot * 0.15;
                        gold = blot * 0.3;
                    }
                }
                float n = WildNz(p * 0.25 + float2(_Seed, 0.4), 1);
                float rag = smoothstep(_Dissolve, _Dissolve + 0.2, n * 0.8 + 0.2);
                float3 c = lerp(_Tint.rgb, _Second.rgb, saturate(gold));
                c = lerp(c, _Core.rgb, saturate(hot + _Flash));
                return float4(c * _Intensity, saturate(a * (1.0 + _Flash)) * rag * _Alpha);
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
