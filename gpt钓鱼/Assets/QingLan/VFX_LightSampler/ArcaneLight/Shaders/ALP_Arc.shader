// Arcane Light: fine lightning (arcs, crackles, threads of energy) on one mesh particle. The mesh holds the spines of
// every throw of the lightning that was recorded (a dozen and more a second): the vertex a point of a spine, the normal
// the way it runs there, UV (along it 0..1, its side 0 or 1), UV2 (half its width in metres, when that point is reached
// as the arc runs out), UV3 (which colour 0 tint .. 1 second, its own random number), UV4 (WHICH THROW it belongs to,
// its own alpha). Only one throw is drawn at a time: which one is read at the particle's age from the timeline texture
// (Include/ALPLanes.hlsl; rows: Grow, Tail, the flicker's clock and alpha; the throw's number; the part's place and
// size; its turn), so the lightning jumps exactly when the original's did, at any frame rate and when scrubbed.
// Additive. Plain HLSL: Built-in renderer and URP alike.
Shader "Arcane Light/Arc"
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
        _MeshMid ("The mesh's middle in the part's space (m)", Vector) = (0, 0, 0, 0)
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
            float4 _MeshMid;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 t0 : TEXCOORD0; float4 t1 : TEXCOORD1; float4 t2 : TEXCOORD2; float t3 : TEXCOORD3; };

            arcv2f vert (appdata i)
            {
                arcv2f o;
                float t = ALPNow(i.t2.w, i.t3);
                float4 look = ALPLane(0.0, t), place = ALPLane(2.0, t), turn = ALPLane(3.0, t);
                float thrown = ALPLaneStep(1.0, t).x;
                // (the particle's mesh arrives turned as the effect stands: back into the part's own space)
                float3 own = FxFromWorld(i.vertex.xyz - i.t2.xyz) + _MeshMid.xyz;
                float3 p = ALPWorld(i.t2.xyz, place.xyz + QuatTurn(turn, own * place.w));
                float3 along = FxToWorld(QuatTurn(turn, FxFromWorld(i.normal)));
                float fine;
                float4 clip = ArcRibbon(p, along, i.t0.y, i.t0.z * place.w, fine);
                bool shown = look.w > 0.0005 && abs(i.t1.z - thrown) < 0.5;
                o.pos = shown ? clip : ALP_NOWHERE;
                o.uv = float4(i.t0.x, i.t0.y, i.t0.w, fine);
                o.a = float4(i.t1.x, i.t1.y, i.t1.w, look.z);
                o.b = float4(look.x, look.y, look.w, 0.0);
                return o;
            }

            float4 frag (arcv2f i) : SV_Target { return ArcLook(i); }
            ENDHLSL
        }
    }
}
