// Nature's Light: a mark's outline drawn faintly through whatever stands on it (bodies, props), so its shape
// always reads. Same particle and streams as the Mark (Custom Data 1 z: Strength).
// Its tuned twin: the same shader with the ground circle settings (rim, edge fade, opacity). The effect's component
// draws a warning's see-through outline with it while those settings are not as shipped (rim 1, edge fade 0, opacity 1).
Shader "Nature's Light/Tuned/Mark Through"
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
        contrast ("Ground brightness", Float) = 0
        mute ("Ground noise", Float) = 0
        _TimeOffset ("Time Offset (s)", Float) = 0
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
        circle_rim ("Circle Rim (0 none .. 1 as built)", Range(0, 1)) = 0
        circle_edge_fade ("Circle Edge Fade (the fill only)", Range(0, 1)) = 1
        circle_opacity ("Circle Opacity", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+4" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float shape, radius, inner, arc, len, width, contrast, mute, _TimeOffset, _Fade;
            static float strength, hl_now;
            float4 _Size, _Offset;
            static float2 size, offset;
            float4 holes[4];
            float4 _Colour;
            #define color _Colour
            #define NL_TIME hl_now
            #define HG_TUNED
            float circle_rim, circle_edge_fade, circle_opacity;
            #include "Include/NLPMarkThroughTuned.hlsl"
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };
            v2f vert (appdata i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.uv; o.more = i.more; return o; }
            float4 frag (v2f i) : SV_Target
            {
                size = _Size.xy; offset = _Offset.xy;
                strength = i.more.x;
                hl_now = i.more.y / max(i.more.z, 1e-4) + _TimeOffset;
                float3 c; float a;
                HGMarkThroughFrag(i.uv.xy, c, a);
                return float4(c, saturate(a) * _Fade);
            }
            ENDHLSL
        }
    }
}
