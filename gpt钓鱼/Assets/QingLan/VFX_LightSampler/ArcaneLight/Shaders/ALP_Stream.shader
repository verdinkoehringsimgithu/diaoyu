// Arcane Light: streams of light, comets with long tapering tails that fly along paths (spirals, helices, arcs, braids),
// all the streams of one swarm on one mesh particle. The mesh holds a strip a stream (UV: along it 0 head .. 1 tail's
// end, its side; UV2: which stream, which colour 0 tint .. 1 second; UV3: its own random number). Each stream's path is a
// row of _Paths (places in the effect's own space, every _PathSpan.y of the path's number from _PathSpan.x); where its
// head is on the path, how far back its tail reaches, its width and alpha at each moment is read from the timeline
// texture (Include/ALPLanes.hlsl; two rows a stream: head, reach back, half width, alpha; then the path's two bounds),
// so a tail is smooth at any speed and the same at any frame rate. Drawn as the lightning's ribbons are (Include/ALPArc.hlsl).
// Additive. Plain HLSL: Built-in renderer and URP alike.
Shader "Arcane Light/Stream"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (0.62, 0.36, 1, 1)
        [HDR] _Core ("Core (the hot thread)", Color) = (0.84, 0.95, 1, 1)
        [HDR] _Second ("Second colour (set by the effect: its accent)", Color) = (0.32, 0.78, 1, 1)
        _Intensity ("Intensity", Float) = 2.4
        _MinPx ("Least width on screen (px, glow included)", Float) = 3
        _Thread ("Thread (the hot middle)", Float) = 1
        _Halo ("Halo (the glow round it)", Float) = 0.75
        _Flicker ("Flicker (0 steady .. 1 each arc by itself)", Float) = 0
        _FadeAlong ("Fade along its length (a comet tail)", Float) = 0
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
        _Noise ("Noise", 2D) = "gray" {}
        [NoScaleOffset] _Paths ("Paths (a row a stream: places, effect space)", 2D) = "black" {}
        _PathSpan ("Paths: first number, step, samples, rows", Vector) = (0, 0.01, 2, 1)
        _Points ("Points along a tail (as the mesh has)", Float) = 24
        [Toggle] _Baked ("Paths as points at every sample (a row a point, a column a sample: paths that change as they fly)", Float) = 0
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
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Include/ALPLanes.hlsl"
            #include "Include/ALPArc.hlsl"
            sampler2D _Paths;
            float4 _PathSpan;
            float _Points, _Baked;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 t0 : TEXCOORD0; float4 t1 : TEXCOORD1; float4 t2 : TEXCOORD2; float t3 : TEXCOORD3; };

            float3 PathAt(float row, float s)
            {
                float n = max(_PathSpan.z, 2.0);
                float u = clamp((s - _PathSpan.x) / max(_PathSpan.y, 1e-6), 0.0, n - 1.0);
                float i0 = floor(u);
                float v = (row + 0.5) / max(_PathSpan.w, 1.0);
                float3 a = tex2Dlod(_Paths, float4((i0 + 0.5) / n, v, 0, 0)).xyz;
                float3 b = tex2Dlod(_Paths, float4((min(i0 + 1.0, n - 1.0) + 0.5) / n, v, 0, 0)).xyz;
                return lerp(a, b, u - i0);
            }

            // (_Baked) point j of a stream's tail at the moment t, between its two samples
            float3 PointAt(float which, float j, float t)
            {
                float n = max(_PathSpan.z, 2.0);
                float u = clamp((t - _PathSpan.x) / max(_PathSpan.y, 1e-6), 0.0, n - 1.0);
                float i0 = floor(u);
                float v = (which * _Points + j + 0.5) / max(_PathSpan.w, 1.0);
                float3 a = tex2Dlod(_Paths, float4((i0 + 0.5) / n, v, 0, 0)).xyz;
                float3 b = tex2Dlod(_Paths, float4((min(i0 + 1.0, n - 1.0) + 0.5) / n, v, 0, 0)).xyz;
                return lerp(a, b, u - i0);
            }

            arcv2f vert (appdata i)
            {
                arcv2f o;
                float t = ALPNow(i.t2.w, i.t3);
                float which = i.t0.z;
                float4 lane = ALPLane(which * 2.0, t), bounds = ALPLaneStep(which * 2.0 + 1.0, t);
                float s = lane.x, back = max(lane.y, 1e-5);
                // (as ArcaneStreams.Put: followed only between its bounds; it grows out of the one and runs in to the other)
                float a = min(s, bounds.y), b = max(s - back, bounds.x);
                float full = saturate((a - b) / back);
                float f = i.t0.x, df = 1.0 / max(_Points - 1.0, 1.0);
                float3 p = ALPWorld(i.t2.xyz, PathAt(which, lerp(a, b, f)));
                float3 d = ALPWorld(i.t2.xyz, PathAt(which, lerp(a, b, min(f + df, 1.0)))) - ALPWorld(i.t2.xyz, PathAt(which, lerp(a, b, max(f - df, 0.0))));
                if (_Baked > 0.5)
                {
                    float j = floor(f * (_Points - 1.0) + 0.5);
                    p = ALPWorld(i.t2.xyz, PointAt(which, j, t));
                    d = ALPWorld(i.t2.xyz, PointAt(which, min(j + 1.0, _Points - 1.0), t)) - ALPWorld(i.t2.xyz, PointAt(which, max(j - 1.0, 0.0), t));
                }
                d = dot(d, d) > 1e-12 ? normalize(d) : float3(0, 1, 0);
                float hw = lane.z * (0.35 + 0.65 * full) * (1.0 - f);
                float fine;
                float4 clip = ArcRibbon(p, d, i.t0.y, hw, fine);
                bool shown = lane.w > 0.004 && a - b >= back * 0.02;
                o.pos = shown ? clip : ALP_NOWHERE;
                o.uv = float4(f, i.t0.y, f, fine);
                o.a = float4(i.t0.w, i.t1.x, 1.0, 0.0);
                o.b = float4(1.0, 0.0, lane.w, 0.0);
                return o;
            }

            float4 frag (arcv2f i) : SV_Target { return ArcLook(i); }
            ENDHLSL
        }
    }
}
