// Ember Light: a magic circle, drawn in code on one quad (a mesh particle): two outer rings, a band of runes from the
// rune sheet, a ring of fine ticks, a star of straight lines with a node at each point, and an inner ring; the rune band
// turns one way and the star the other. Where it lies, how big it is and what it is doing at each moment is read from
// its timeline texture (Include/ELPLanes.hlsl; rows: its place and alpha, its turn (a quaternion), its size with Write
// and Dissolve, then Flash, Turn and Weight). Which runes stand round it: Runes 1-4 .. 21-24, the first Runes Given of
// them, over and over (0 given: by chance, Rune Seed); as vectors because a material saves those, and not an array. Additive. Plain HLSL: Built-in renderer and URP alike.
Shader "Ember Light/Sigil"
{
    Properties
    {
        [NoScaleOffset] _Runes ("Rune sheet (16 runes, 4 x 4, a distance field)", 2D) = "black" {}
        [HDR] _Tint ("Tint", Color) = (1, 0.45, 0.1, 1)
        [HDR] _Core ("Core (where it runs hot)", Color) = (1, 0.93, 0.7, 1)
        _Intensity ("Intensity", Float) = 2.2
        _Points ("Star points (3..9)", Float) = 6
        _Skip ("Skip (each point joined to the one this many on)", Float) = 2
        _RuneCount ("Runes round the band", Float) = 12
        _RuneSeed ("Rune seed (other runes by chance)", Float) = 0
        _GlyphCount ("Runes given (0: by chance)", Float) = 0
        _Glyphs0 ("Runes 1-4 (0..15 each)", Vector) = (0, 0, 0, 0)
        _Glyphs1 ("Runes 5-8", Vector) = (0, 0, 0, 0)
        _Glyphs2 ("Runes 9-12", Vector) = (0, 0, 0, 0)
        _Glyphs3 ("Runes 13-16", Vector) = (0, 0, 0, 0)
        _Glyphs4 ("Runes 17-20", Vector) = (0, 0, 0, 0)
        _Glyphs5 ("Runes 21-24", Vector) = (0, 0, 0, 0)
        _Glow ("Glow round the lines", Float) = 0.4
        _Star ("Star (0: none)", Float) = 1
        _Inner ("Inner (0: one fine line and the runes only)", Float) = 1
        [Toggle] _Flat ("Lies flat (as the effect lays it on the floor)", Float) = 1
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
        _Noise ("Noise", 2D) = "gray" {}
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
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Include/ELPLanes.hlsl"
            float4 _Tint, _Core;
            float _Intensity, _Points, _Skip, _RuneCount, _RuneSeed, _GlyphCount, _Glow, _Star, _Inner, _Flat, _Fade;
            float4 _Glyphs0, _Glyphs1, _Glyphs2, _Glyphs3, _Glyphs4, _Glyphs5;
            sampler2D _Runes, _Noise;

            static const float RUNE_REACH = 0.16;      // the sheet's MAXD
            static const float BAND_IN = 0.70;
            static const float BAND_OUT = 0.90;
            static const float TAU = 6.28318530718;
            // (GLSL's mod: the remainder that is never below 0)
            #define MOD(a, b) ((a) - (b) * floor((a) / (b)))
            // each part: d how far from its line, hw half that line's width; the nearest (by its own width) is drawn
            #define DRAW(d, hw) ln = max(ln, 1.0 - smoothstep((hw) - aa, (hw) + aa, (d))); haze = max(haze, exp(-max((d) - (hw), 0.0) / reach));

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 t0 : TEXCOORD0; float4 t1 : TEXCOORD1; float4 t2 : TEXCOORD2; float t3 : TEXCOORD3; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 a : TEXCOORD1; float2 b : TEXCOORD2; };

            v2f vert (appdata i)
            {
                v2f o;
                float t = ELPNow(i.t2.w, i.t3);
                float4 place = ELPLane(0.0, t), turn = ELPLane(1.0, t), size = ELPLane(2.0, t), more = ELPLane(3.0, t);
                float2 corner = i.t0.xy - 0.5;
                float3 fx = place.xyz + QuatTurn(turn, float3(corner * size.xy, 0.0));
                o.pos = place.w > 0.0005 ? mul(UNITY_MATRIX_VP, float4(ELPWorld(i.t2.xyz, fx), 1.0)) : ELP_NOWHERE;
                // (the drawing.s UV on the quad: lying on the floor it is the drawing.s turned into Unity's axes, its u running with
                // -x; standing, turned as the original is, its v runs down as well)
                o.uv = _Flat > 0.5 ? float2(1.0 - i.t0.x, i.t0.y) : float2(1.0 - i.t0.x, 1.0 - i.t0.y);
                o.a = float4(size.z, size.w, more.x, more.y);       // write, dissolve, flash, turn
                o.b = float2(more.z, place.w);                      // weight, alpha
                return o;
            }

            // The k-th rune given (0..23).
            float Glyph (float k)
            {
                float q = floor(k / 4.0);
                float4 v = q < 0.5 ? _Glyphs0 : q < 1.5 ? _Glyphs1 : q < 2.5 ? _Glyphs2 : q < 3.5 ? _Glyphs3 : q < 4.5 ? _Glyphs4 : _Glyphs5;
                float c = k - q * 4.0;
                return c < 0.5 ? v.x : c < 1.5 ? v.y : c < 2.5 ? v.z : v.w;
            }

            float seg (float2 p, float2 a, float2 b)
            {
                float2 pa = p - a;
                float2 ba = b - a;
                return length(pa - ba * saturate(dot(pa, ba) / dot(ba, ba)));
            }

            float4 frag (v2f i) : SV_Target
            {
                float _Write = i.a.x, _Dissolve = i.a.y, _Flash = i.a.z, _Turn = i.a.w, w = i.b.x;
                float2 uv = i.uv;
                float2 p = uv * 2.0 - 1.0;
                float r = length(p);
                float ang = atan2(p.x, p.y);
                float aa = max(fwidth(p.x), fwidth(p.y)) * 0.75 + 0.0006;
                float ln = 0.0;
                float haze = 0.0;
                float reach = 0.03 * clamp(w, 0.25, 1.5);   // how far the glow spreads
                // the rings
                DRAW(abs(r - 0.915), 0.004 * w)
                float outer_line = ln;
                float outer_haze = haze;
                DRAW(abs(r - 0.965), 0.011 * w)
                DRAW(abs(r - 0.685), 0.006 * w)
                DRAW(abs(r - 0.30), 0.004 * w)
                // fine ticks inside the band
                float ta = (frac(ang / TAU * 72.0) - 0.5) * TAU / 72.0 * r;
                float tick = max(abs(ta), max(0.632 - r, r - 0.672));
                DRAW(tick, 0.003 * w)
                float rings_line = lerp(outer_line, ln, _Inner);
                float rings_haze = lerp(outer_haze, haze, _Inner);
                // the band of runes, turning (worked out everywhere and kept only inside the band and a rune's cell: no
                // texture read inside a branch)
                float n = _RuneCount;
                // (round the band clockwise, so that runes standing with their heads outward read the right way round)
                float cu = (atan2(-p.x, p.y) + _Turn) / TAU * n;
                float ci = floor(cu);
                float fu = frac(cu);
                float high = BAND_OUT - BAND_IN;
                float wide = 0.8 * TAU / n;                 // (the band's middle is 0.8 out)
                float2 g = float2((fu - 0.5) * wide / high + 0.5, 1.0 - (r - BAND_IN) / high);
                float inBand = (r > BAND_IN - 0.02 && r < BAND_OUT + 0.02 && g.x > 0.0 && g.x < 1.0 && g.y > 0.0 && g.y < 1.0) ? 1.0 : 0.0;
                float pick = floor(frac(sin((MOD(ci, n) + _RuneSeed) * 12.9898) * 43758.5453) * 16.0);
                if (_GlyphCount > 0.5) pick = Glyph(floor(MOD(MOD(ci, n), _GlyphCount) + 0.5));
                float2 cell = float2(MOD(pick, 4.0), floor(pick / 4.0));
                float2 suv = (cell + clamp(g, 0.004, 0.996)) * 0.25;
                // (the sheet's first row is its top one: Unity's v runs up a texture)
                float rd = (1.0 - tex2D(_Runes, float2(suv.x, 1.0 - suv.y)).r) * RUNE_REACH * high;
                float rhw = 0.007 * w;
                float runes_line = (1.0 - smoothstep(rhw - aa, rhw + aa, rd)) * inBand;
                float runes_haze = exp(-max(rd - rhw, 0.0) / (reach * 0.7)) * (1.0 - smoothstep(RUNE_REACH * high * 0.7, RUNE_REACH * high, rd)) * inBand;
                // the star, turning the other way, with a node at each point
                float star_line = 0.0;
                float star_haze = 0.0;
                if (_Star > 0.0 && r < 0.72)
                {
                    float rot = -_Turn * 0.5;
                    float d = 9.0;
                    float node = 9.0;
                    int starPoints = (int)(_Points + 0.5);
                    for (int k = 0; k < 9; k++)
                    {
                        if (k >= starPoints) break;
                        float a0 = TAU * float(k) / float(starPoints) + rot;
                        float a1 = TAU * (float(k) + _Skip) / float(starPoints) + rot;
                        float2 v0 = float2(sin(a0), cos(a0)) * 0.685;
                        d = min(d, seg(p, v0, float2(sin(a1), cos(a1)) * 0.685));
                        node = min(node, length(p - v0));
                    }
                    star_line = (1.0 - smoothstep(0.004 * w - aa, 0.004 * w + aa, d));
                    star_haze = exp(-max(d - 0.004 * w, 0.0) / reach);
                    // (a small ring round each point, and a dot in it)
                    float nd = min(abs(node - 0.05), node - 0.012);
                    star_line = max(star_line, 1.0 - smoothstep(0.004 * w - aa, 0.004 * w + aa, max(nd, 0.0)));
                    star_haze = max(star_haze, exp(-max(nd, 0.0) / reach));
                    star_line *= _Star;
                    star_haze *= _Star;
                }
                // written round: the rings and runes one way, the star the other, a bright pen ahead of each
                float wa = frac(ang / TAU + 0.5);
                float pen = _Write * 1.08;
                float out_w = 1.0 - smoothstep(pen - 0.03, pen, wa);
                float in_w = 1.0 - smoothstep(pen - 0.03, pen, 1.0 - wa);
                float head = _Write < 0.999 ? (exp(-abs(pen - 0.03 - wa) * 30.0) + exp(-abs(pen - 0.03 - (1.0 - wa)) * 30.0) * step(r, 0.7)) : 0.0;
                float l = max(rings_line, runes_line) * out_w + star_line * in_w;
                float h = max(rings_haze, runes_haze) * out_w + star_haze * in_w;
                float n1 = tex2D(_Noise, uv * 1.7).g * 0.7 + tex2D(_Noise, uv * 4.1 + 0.3).a * 0.4;
                float rag = smoothstep(_Dissolve * 1.3 - 0.2, _Dissolve * 1.3 - 0.05, n1);
                float a = (l + h * _Glow * (1.0 + _Flash) + l * head * 2.0) * rag * (1.0 - smoothstep(0.98, 1.0, r));
                float hot = saturate(l * (0.35 + _Flash) + head * l);
                float3 col = lerp(_Tint.rgb, _Core.rgb, hot) * _Intensity * (1.0 + _Flash * 0.8 + head * l);
                return float4(col, saturate(a) * i.b.y * _Fade);
            }
            ENDHLSL
        }
    }
}
