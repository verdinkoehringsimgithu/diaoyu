// Arcane Light: many sprites of light that each go their own way (motes wound in on spirals, the heads of streams),
// all quads of one mesh particle. The mesh holds a quad a sprite (UV2: which sprite, its kind; UV3: which colour 0 tint
// .. 1 second, its rays; UV4: its ray sharpness, its own brightness), and where each is, how bright and how big at
// each moment is read from the timeline texture (Include/ALPLanes.hlsl; two rows a sprite: its place and alpha, its
// size). They turn to the camera. Kinds as Arcane Light/Glow: 0 soft, 1 star, 2 ring, 3 spark, 4 feather, 5 streak,
// 6 cross. Additive. Plain HLSL: Built-in renderer and URP alike.
Shader "Arcane Light/Sprites"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (0.62, 0.36, 1, 1)
        [HDR] _Core ("Core (where it runs hot)", Color) = (0.84, 0.95, 1, 1)
        [HDR] _Second ("Second colour (set by the effect: its accent)", Color) = (0.32, 0.78, 1, 1)
        _Intensity ("Intensity (times each sprite's own)", Float) = 1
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
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Include/ALPSprite.hlsl"
            #include "Include/ALPLanes.hlsl"
            float4 _Tint, _Core, _Second;
            float _Intensity, _Fade;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 t0 : TEXCOORD0; float4 t1 : TEXCOORD1; float4 t2 : TEXCOORD2; float t3 : TEXCOORD3; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 a : TEXCOORD1; float4 b : TEXCOORD2; };

            v2f vert (appdata i)
            {
                v2f o;
                float t = ALPNow(i.t2.w, i.t3);
                float row = i.t0.z * 2.0;
                float4 place = ALPLane(row, t), size = ALPLane(row + 1.0, t);
                float2 corner = (i.t0.xy - 0.5) * size.xy;
                float3 w = ALPWorld(i.t2.xyz, place.xyz) + UNITY_MATRIX_I_V._m00_m10_m20 * corner.x + UNITY_MATRIX_I_V._m01_m11_m21 * corner.y;
                o.pos = place.w > 0.0005 ? mul(UNITY_MATRIX_VP, float4(w, 1.0)) : ALP_NOWHERE;
                o.uv = i.t0.xy;
                o.a = float4(i.t0.w, i.t1.x, i.t1.y, i.t1.z);      // kind, which colour, rays, ray sharpness
                o.b = float4(place.w, i.t1.w, 0.0, 0.0);           // alpha, its own brightness
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                // (Godot's sprite space: its v runs down a quad that faces the camera)
                float2 q = i.uv * 2.0 - 1.0;
                q.y = -q.y;
                float2 shape = ArcaneSprite((int)round(i.a.x), q, i.a.z, i.a.w, 0.0);
                float3 col = lerp(lerp(_Tint.rgb, _Second.rgb, saturate(i.a.y)), _Core.rgb, saturate(shape.y));
                return float4(col * _Intensity * i.b.y, saturate(shape.x) * i.b.x * _Fade);
            }
            ENDHLSL
        }
    }
}
