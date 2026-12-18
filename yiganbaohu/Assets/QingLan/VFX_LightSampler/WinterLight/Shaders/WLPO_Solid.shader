// A mesh particle: what this part does over the effect (_Alpha, _Dissolve, _Flash, _Now) is read at the particle's age from its timeline
// texture, 4 rows a part (Include/WLPLanes.hlsl).
// Things made of light that have a body (a sword, a halo): a hot core, a bright edge where it turns away,
// eaten away by _Dissolve along the noise, lit all over by _Flash.
Shader "Winter Light/Solid Timeline"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.4, 0.74, 1, 1)
        _Core ("Core", Color) = (0.93, 0.98, 1, 1)
        _Intensity ("Intensity", Float) = 1.8
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _Flash ("Flash", Float) = 0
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
            // ---- (generated) the part's timeline: 4 rows a part
            #include "Include/WLPLanes.hlsl"
            float _Fade;
            static float wlp_now, wlp_base, wlp_shown;
            static float4x4 wlp_M, wlp_IM;
            static float wlp_floor;
            static float4 wlp_G0;
            #define _Alpha (wlp_G0.x)
            #define _Dissolve (wlp_G0.y)
            #define _Flash (wlp_G0.z)
            #define _Now (wlp_G0.w)
            float WLPArrF (float row, float k) { float4 g = WLPLane(wlp_base + row + floor(k / 4.0), wlp_now); float c = k - 4.0 * floor(k / 4.0); return c < 0.5 ? g.x : c < 1.5 ? g.y : c < 2.5 ? g.z : g.w; }
            float4 WLPArrV (float row, float k) { return WLPLane(wlp_base + row + floor(k + 0.5), wlp_now); }
            // What the part is doing at the moment now: its matrix (its place, turn and size, turned as the effect stands,
            // from the particle's centre) and what the effect's script had set.
            void WLPRead (float now, float3 centre, float which)
            {
                wlp_now = now;
                wlp_base = which * 4.0;
                float4 place = WLPLane(wlp_base, now), turn = WLPLane(wlp_base + 1.0, now), size = WLPLane(wlp_base + 2.0, now);
                wlp_shown = place.w;
                float3 x = FxToWorld(FxS(QuatTurn(turn, float3(size.x, 0, 0)))), y = FxToWorld(FxS(QuatTurn(turn, float3(0, size.y, 0)))), z = FxToWorld(FxS(QuatTurn(turn, float3(0, 0, size.z))));
                float3 at = centre + FxToWorld(FxS(place.xyz + _FxOffset.xyz));
                wlp_M = float4x4(x.x, y.x, z.x, at.x, x.y, y.y, z.y, at.y, x.z, y.z, z.z, at.z, 0, 0, 0, 1);
                float3 ix = x / max(dot(x, x), 1e-12), iy = y / max(dot(y, y), 1e-12), iz = z / max(dot(z, z), 1e-12);
                wlp_IM = float4x4(ix.x, ix.y, ix.z, -dot(ix, at), iy.x, iy.y, iy.z, -dot(iy, at), iz.x, iz.y, iz.z, -dot(iz, at), 0, 0, 0, 1);
                wlp_floor = (centre + FxToWorld(FxS(_FxOffset.xyz))).y + 0.005;
                wlp_G0 = WLPLane(wlp_base + 3.0, now);
                _Alpha *= _Fade;
            }
            #undef unity_ObjectToWorld
            #undef unity_WorldToObject
            #define unity_ObjectToWorld wlp_M
            #define unity_WorldToObject wlp_IM
            #define UnityObjectToClipPos(p) mul(UNITY_MATRIX_VP, mul(wlp_M, float4((p).xyz, 1.0)))
            #define UnityObjectToViewPos(p) mul(UNITY_MATRIX_V, mul(wlp_M, float4((p).xyz, 1.0))).xyz
            #define UnityObjectToWorldNormal(n) normalize(mul((n), (float3x3)wlp_IM))
            #define UnityObjectToWorldDir(d) normalize(mul((float3x3)wlp_M, (d)))
            // ---- (the reference shader's own code from here)
            float4 _Tint, _Core;
            float _Intensity;
            sampler2D _Noise;
            struct wlp_in { float4 vertex; float3 normal; };
            struct v2f { float4 pos : SV_POSITION; float3 lp : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; float4 alpA : TEXCOORD3; float alpB : TEXCOORD4; };
            v2f wlp_vert (wlp_in i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.lp = i.vertex.xyz * float3(-1, 1, 1);  // (in its own axes: its x is Unity's -x)
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = normalize(_WorldSpaceCameraPos - mul(unity_ObjectToWorld, i.vertex).xyz);
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                WLPRead(i.alpA.w, i.alpA.xyz, i.alpB);
                float facing = abs(dot(normalize(i.n), normalize(i.v)));
                float n = tex2D(_Noise, i.lp.xy * 1.3 + float2(0.0, -_Now * 0.4)).g;
                float rag = smoothstep(_Dissolve, _Dissolve + 0.2, n * 0.8 + 0.2);
                float a = (0.35 + 0.65 * pow(1.0 - facing, 2.0) + 0.3 * pow(facing, 6.0) + _Flash) * rag;
                float hot = pow(facing, 3.0) * 0.6 + _Flash;
                float burn = smoothstep(_Dissolve - 0.05, _Dissolve, n * 0.8 + 0.2) * (1.0 - rag) * step(0.001, _Dissolve);
                return float4(lerp(_Tint.rgb, _Core.rgb, saturate(hot + burn)) * _Intensity, saturate(a + burn) * _Alpha);
            }

            // ---- (generated) what the particle's streams come to: the mesh's own vertex again, for the function above
            struct wlp_app { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 alpT0 : TEXCOORD0; float4 alpT1 : TEXCOORD1; float4 alpT2 : TEXCOORD2; float alpT3 : TEXCOORD3; };
            v2f vert (wlp_app a)
            {
                // (a lasting effect's loop: past its first round each part is read at its moment in the loop, or one loop on
                // when it was born late in the loop and is still there as the loop comes round; parts of the intro, and of the
                // margin recorded after the loop, are gone from then on: their shown flag is 1, the loop's parts' 2)
                float raw = WLPRawNow(a.alpT2.w, a.alpT3);
                if (_Loop.y > 0.0 && raw >= _Loop.x + _Loop.y)
                {
                    float tp = _Loop.x + fmod(raw - _Loop.x, _Loop.y);
                    WLPRead(tp, a.alpT2.xyz, a.alpT1.z);
                    if (wlp_shown < 1.5) { WLPRead(tp + _Loop.y, a.alpT2.xyz, a.alpT1.z); if (wlp_shown < 1.5) wlp_shown = 0.0; }
                }
                else WLPRead(raw, a.alpT2.xyz, a.alpT1.z);
                // (the particle's mesh arrives turned as the effect stands: back into the part's own space)
                float3 own = FxFromWorld(a.vertex.xyz - a.alpT2.xyz);
                wlp_in i;
                i.vertex = float4(own, 1.0);
                i.normal = FxFromWorld(a.normal);
                v2f o = wlp_vert(i);
                o.alpA = float4(a.alpT2.xyz, wlp_now);
                o.alpB = a.alpT1.z;
                if (wlp_shown < 0.5) o.pos = WLP_NOWHERE;
                return o;
            }
            ENDHLSL
        }
    }
}
