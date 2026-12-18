// A mesh particle: what this part does over the effect (_Alpha, _Height, _Lick, _Speed, _Seed, _Foot, _Heat, _Now) is read at the particle's age from its timeline
// texture, 5 rows a part (Include/NLPLanes.hlsl).
// A tongue of living fire (Druid's Fire), drawn in code on an upright quad that turns to face the camera about the
// world's up: the fx_druidfire.gdshader, line for line. the drawing's UV.y runs from its tip (0) to its foot (1). A rounded
// foot narrows to a point; scrolling noise makes it lick up, sway and tear off in licks at its tip. Coloured from its
// edge (the tint) through the accent (_Second) to a hot core.
//   _Height  0..1.4: how tall it burns (1 its full quad); lower, it dies down toward its foot
//   _Lick    how far its tip sways;  _Speed  how fast it runs up;  _Seed  where in the noise it is
// Additive (the blend_add, unshaded): values over 1 feed bloom.
Shader "Nature's Light/Druid Fire"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.42, 0.95, 0.3, 1)
        _Core ("Core", Color) = (1, 0.97, 0.84, 1)
        _Second ("Accent", Color) = (1, 0.8, 0.3, 1)
        _Intensity ("Intensity", Float) = 1.6
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Height ("Height (how tall it burns, 1 its full quad)", Float) = 1
        _PushDown ("Dying down (the shipped component's, after End)", Float) = 0
        _Lick ("Lick (how far its tip sways)", Float) = 0.25
        _Speed ("Speed (how fast it runs up)", Float) = 1
        _Seed ("Seed (where in the noise it is)", Float) = 0
        _Foot ("Foot (where its rounded foot is widest, of its height)", Float) = 0.2
        _Heat ("Heat (how much of it runs to the hot core)", Float) = 1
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
            #define _Height (alp_G0.y)
            #define _Lick (alp_G0.z)
            #define _Speed (alp_G0.w)
            #define _Seed (alp_G1.x)
            #define _Foot (alp_G1.y)
            #define _Heat (alp_G1.z)
            #define _Now (alp_G1.w)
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

            float4 _Tint, _Core, _Second;
            float _Intensity, _PushDown;
            sampler2D _Noise;

            struct alp_in { float4 vertex; float2 uv; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 alpA : TEXCOORD1; float alpB : TEXCOORD2; };

            v2f alp_vert (alp_in v)
            {
                v2f o;
                // (the vertex(): the quad stands up along the world's up and turns its face to the camera about it,
                // as big as its node's scale says; here the kit's metre quad, its part scaled to the quad's size)
                float3 centre = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                float sx = length(unity_ObjectToWorld._m00_m10_m20);
                float sy = length(unity_ObjectToWorld._m01_m11_m21);
                float3 up = float3(0, 1, 0);
                // (the right is cross(up, the camera's back). In Unity's axes (the x mirrored) a cross product turns
                // round, so it is cross(back, up) here, and the quad's u runs left to right on screen as the does.
                // NatureGlow's _Upright takes cross(up, back), which runs right to left: no matter for its round sprites,
                // but a flame mirrored is not the same flame)
                float3 right = normalize(cross(UNITY_MATRIX_I_V._m02_m12_m22, up));
                float3 w = centre + right * v.vertex.x * sx + up * v.vertex.y * sy;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                // (the drawing's UV.y runs from the tip (0) down to the foot (1); the kit's quad (NatureKit.Quad()) has v 1 at its
                // top and u 0 at its left, as the source's: the drawing's UV is (u, 1 - v))
                o.uv = float2(v.uv.x, 1.0 - v.uv.y);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                NLPRead(i.alpA.w, i.alpA.xyz, i.alpB);
                float tm = _Now * _Speed + _Seed * 13.7;
                float2 q = float2(i.uv.x * 2.0 - 1.0, 1.0 - i.uv.y);          // x -1..1, y 0 foot .. 1 tip
                float h = max(_Height * (1.0 - _PushDown), 0.02);
                float y = q.y / h;
                // the whole tongue sways, more toward its tip
                float sway = (tex2D(_Noise, float2(_Seed * 0.37, tm * 0.05)).r - 0.5) * 2.0 * _Lick * y * y;
                float n1 = tex2D(_Noise, float2(q.x * 0.16 + _Seed, q.y * 0.26 - tm * 0.28)).g;
                float n2 = tex2D(_Noise, float2(q.x * 0.34 - _Seed * 0.7 + 0.5, q.y * 0.5 - tm * 0.6)).g;
                float n3 = tex2D(_Noise, float2(q.x * 0.3 + _Seed * 0.3, q.y * 0.42 - tm * 0.75)).a;
                float x = q.x - sway - (n1 - 0.5) * 0.7 * y;
                // a rounded foot that narrows to a point
                float wf = sqrt(saturate(y / _Foot));
                float wt = pow(saturate(1.0 - (y - _Foot) / (1.0 - _Foot)), 0.8);
                float wd = 0.48 * (y < _Foot ? wf : wt);
                float g = saturate(1.0 - abs(x) / max(wd, 0.001));
                // licks: the noise lifts tongues out of the body and tears them off up by its tip
                // (licks tear off near the body only: never a blob floating loose far from it)
                float close = 1.0 - smoothstep(wd * 1.1, wd * 1.7 + 0.05, abs(x));
                float v = pow(g, 0.75) * (1.05 - 0.4 * saturate(y)) + ((n2 - 0.5) * (0.6 + 1.3 * clamp(y, 0.0, 1.2)) + (n3 - 0.5) * 0.3 * y) * close - 0.25 * (1.0 - close);
                v -= smoothstep(0.8, 1.2, y) * 0.6;
                v *= step(0.0, q.y);
                // (never cut by the quad's own edges)
                float edges = (1.0 - smoothstep(0.8, 0.97, q.y)) * (1.0 - smoothstep(0.78, 0.97, abs(q.x)));
                // (a rounded foot: never a flat cut, also while it dies down)
                float roundFoot = smoothstep(0.0, 0.1, q.y - 0.5 * q.x * q.x);
                float a = smoothstep(0.2, 0.32, v) * edges * roundFoot;
                float mid = smoothstep(0.42, 0.78, v);
                float hot = smoothstep(0.92, 1.15, v) * _Heat * (1.0 - 0.7 * saturate(y));
                float3 c = lerp(_Tint.rgb, _Second.rgb, mid * 0.85);
                c = lerp(c, _Core.rgb, saturate(hot));
                return float4(c * _Intensity, saturate(a * (0.62 + 0.38 * mid)) * _Alpha * saturate(1.5 * (1.0 - _PushDown)));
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
