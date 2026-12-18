// Nature's Light: what happens to the ground (Hazard Ground in the nature hand): a blast's flash and scar, a ring
// running out, hallowed ground, an aura. One flat mesh particle (the floor quad, sized as the ground's own formula);
// the ground ages with the particle (its age and lifetime come in as vertex streams: Position, UV, AgePercent,
// InvStartLifetime), and fades by itself in its last half second. The rest is the material: Shape (radius, kind, arc or
// variant, seed), Style, and the four colours. Premultiplied: light is added, what lies on the floor covers.
// Its tuned twin: the same shader with the ground circle settings (rim, edge fade, opacity). The effect's component
// draws the ground with it while those settings are not as shipped (rim 1, edge fade 0, opacity 1).
Shader "Nature's Light/Tuned/Ground"
{
    Properties
    {
        shape ("Shape (radius, kind, arc/variant, seed)", Vector) = (2, 0, 360, 1)
        style ("Style (element/pulse, weight, run, extra)", Vector) = (12, 1, 0.32, 1.6)
        [HDR] c_core ("Core (a: glow)", Color) = (1, 0.97, 0.84, 1)
        [HDR] c_body ("Body (a: own ground)", Color) = (1, 0.7, 0.26, 0)
        [HDR] c_accent ("Accent", Color) = (1, 0.8, 0.3, 1)
        c_dark ("Dark (a: how much it darkens)", Color) = (0.32, 0.17, 0.04, 0.2)
        _TimeOffset ("Time Offset (s)", Float) = 0
        _Pad ("Pad (s: the particle is born this much before the ground is laid)", Float) = 0
        _Lead ("Lead (s: the ground is laid a frame ahead of the effect's clock: one 30 fps frame)", Float) = 0.0333
        detail ("Detail (0 low, 1, 2 high)", Float) = 2
        pale ("Pale ground (0 dark .. 1 snow)", Float) = 0
        noise ("Noise", 2D) = "gray" {}
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
        circle_rim ("Circle Rim (0 none .. 1 as built)", Range(0, 1)) = 0
        circle_edge_fade ("Circle Edge Fade (the fill only)", Range(0, 1)) = 1
        circle_opacity ("Circle Opacity", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+1" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float detail, pale, _TimeOffset, _Fade, _Pad, _Lead;
            static float marks = 1.0;
            sampler2D noise;
            static float now;
            static float2 clock;
            float4 shape, style, c_core, c_body, c_accent, c_dark;
            #define NL_TIME now
            #define HG_TUNED
            float circle_rim, circle_edge_fade, circle_opacity;
            static float3 circle;
            #include "Include/NLPGroundTuned.hlsl"
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; };
            v2f vert (appdata i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.uv; return o; }
            float4 frag (v2f i) : SV_Target
            {
                float life = 1.0 / max(i.uv.w, 1e-4);
                float age = i.uv.z * life;
                now = age + _TimeOffset;
                clock = float2(_TimeOffset + _Pad - _Lead, life - _Pad);
                float3 c; float a;
                circle = float3(circle_opacity, circle_edge_fade, circle_rim);
                HGGroundFrag(i.uv.xy, c, a);
                return float4(c, saturate(a)) * _Fade;
            }
            ENDHLSL
        }
    }
}
