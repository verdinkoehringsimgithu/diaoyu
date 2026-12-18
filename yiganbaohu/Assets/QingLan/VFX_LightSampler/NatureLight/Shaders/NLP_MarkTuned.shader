// Nature's Light: a warned area on the ground (Hazard Ground's mark in the nature hand): its edge, the element's
// pattern inside and the burning front that fills it (its clock). One flat mesh particle; Custom Data 1 drives it:
//   x Progress (0..1: the fill; 1 = it lands)   y Flash (the moment it lands)   z Strength (1, out to 0 as it goes)
// Vertex streams, in this order: Position, UV, Custom1.xyz, AgePercent, InvStartLifetime (the prefabs send them).
// Its tuned twin: the same shader with the ground circle settings (rim, edge fade, opacity). The effect's component
// draws a warning on the ground with it while those settings are not as shipped (rim 1, edge fade 0, opacity 1).
Shader "Nature's Light/Tuned/Mark"
{
    Properties
    {
        [HDR] _Colour ("Colour", Color) = (0.42, 0.95, 0.3, 1)
        [Enum(Circle,0,Ring,1,Cone,2,Line,3,Cross,4)] shape ("Shape", Float) = 0
        radius ("Radius (m)", Float) = 1.7
        inner ("Inner radius (ring)", Float) = 1.2
        arc ("Arc (cone, degrees)", Float) = 70
        len ("Length (line, cross)", Float) = 7
        width ("Width (line, cross)", Float) = 1.6
        _Size ("Quad size (m)", Vector) = (3.8, 3.8, 0, 0)
        _Offset ("Quad offset (m)", Vector) = (0, 0, 0, 0)
        _Seed ("Seed", Vector) = (0.5, 0.5, 0, 0)
        [Enum(Hostile,0,Announce,1,Safe,2,Scar,3,Own,4)] look ("Look", Float) = 0
        element ("Pattern (6: rays)", Float) = 6
        contrast ("Ground brightness", Float) = 0
        mute ("Ground noise", Float) = 0
        hush ("Quiet", Float) = 0
        live ("Live", Float) = 0
        detail ("Detail", Float) = 2
        _TimeOffset ("Time Offset (s)", Float) = 0
        noise ("Noise", 2D) = "gray" {}
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
        circle_rim ("Circle Rim (0 none .. 1 as built)", Range(0, 1)) = 0
        circle_edge_fade ("Circle Edge Fade (the fill only)", Range(0, 1)) = 1
        circle_opacity ("Circle Opacity", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+3" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float shape, radius, inner, arc, len, width, contrast, mute, element, look, hush, live, detail, _TimeOffset, _Fade;
            static float progress, flash, strength, hl_now;
            float4 _Size, _Offset, _Seed;
            static float2 size, offset, seed;
            float4 holes[4];
            float4 _Colour;
            #define color _Colour
            sampler2D noise;
            #define NL_TIME hl_now
            #define HG_TUNED
            float circle_rim, circle_edge_fade, circle_opacity;
            #include "Include/NLPMarkTuned.hlsl"
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };
            v2f vert (appdata i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.uv; o.more = i.more; return o; }
            float4 frag (v2f i) : SV_Target
            {
                size = _Size.xy; offset = _Offset.xy; seed = _Seed.xy;
                progress = i.uv.z; flash = i.uv.w; strength = i.more.x;
                hl_now = i.more.y / max(i.more.z, 1e-4) + _TimeOffset;
                float3 c; float a;
                HGMarkFrag(i.uv.xy, c, a);
                return float4(c, saturate(a) * _Fade);
            }
            ENDHLSL
        }
    }
}
