// Winter Light: runes of light from the rune sheet (16 runes, 4 x 4, a distance field), each a quad of one mesh particle
// with a clean stroke of any weight and a glow round it. All the runes of an effect that are drawn alike are one
// Particle System: the mesh holds a quad a rune (UV2: which rune of the system, which glyph 0..15), and where each
// is, its size and what it is doing at each moment is read from the timeline texture (Include/WLPLanes.hlsl; four rows a
// rune: its place and alpha, its turn (a quaternion), its size with Write and Dissolve, then Flash).
// _Billboard: they turn to the camera (_Upright: about the world's up only); off: each lies as the effect turned it.
//   Write    0..1 the rune is written from its foot up
//   Dissolve 0..1 it burns out: its strokes thin to hairs and break up
//   Flash    it runs hot (white) for a moment
// Additive. Plain HLSL: Built-in renderer and URP alike.
Shader "Winter Light/Rune"
{
    Properties
    {
        [NoScaleOffset] _Runes ("Rune sheet (16 runes, 4 x 4, a distance field)", 2D) = "black" {}
        [HDR] _Tint ("Tint", Color) = (0.4, 0.74, 1, 1)
        [HDR] _Core ("Core (where it runs hot)", Color) = (0.93, 0.98, 1, 1)
        _Intensity ("Intensity", Float) = 2.2
        _Weight ("Weight (half the stroke's width, of the cell)", Float) = 0.028
        _Glow ("Glow round the strokes", Float) = 0.45
        [Toggle] _Billboard ("Turn to the camera", Float) = 1
        [Toggle] _Upright ("Upright (about the world's up only)", Float) = 0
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
            #include "Include/WLPLanes.hlsl"
            float4 _Tint, _Core;
            float _Intensity, _Weight, _Glow, _Billboard, _Upright, _Fade;
            sampler2D _Runes, _Noise;
            static const float RUNE_REACH = 0.16;      // the sheet's MAXD

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 t0 : TEXCOORD0; float4 t1 : TEXCOORD1; float4 t2 : TEXCOORD2; float t3 : TEXCOORD3; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 a : TEXCOORD1; float2 b : TEXCOORD2; };

            v2f vert (appdata i)
            {
                v2f o;
                float t = WLPNow(i.t2.w, i.t3);
                float row = i.t0.z * 4.0;
                float4 place = WLPLane(row, t), turn = WLPLane(row + 1.0, t), size = WLPLane(row + 2.0, t), more = WLPLane(row + 3.0, t);
                float2 corner = (i.t0.xy - 0.5) * size.xy;
                float3 w;
                if (_Billboard > 0.5)
                {
                    float3 right = UNITY_MATRIX_I_V._m00_m10_m20;
                    float3 up = UNITY_MATRIX_I_V._m01_m11_m21;
                    if (_Upright > 0.5)
                    {
                        up = float3(0, 1, 0);
                        right = normalize(cross(up, UNITY_MATRIX_I_V._m02_m12_m22));
                    }
                    w = WLPWorld(i.t2.xyz, place.xyz) + (right * corner.x + up * corner.y) * FxS(float3(1, 1, 1)).x;
                    // (Godot's sprite space: its v runs down a quad that faces the camera)
                    o.uv = float2(i.t0.x, 1.0 - i.t0.y);
                }
                else
                {
                    w = WLPWorld(i.t2.xyz, place.xyz + QuatTurn(turn, float3(corner, 0.0)));
                    // (a quad the effect turns itself: Godot's turned into Unity's axes, its u running with -x)
                    o.uv = float2(1.0 - i.t0.x, 1.0 - i.t0.y);
                }
                o.pos = place.w > 0.0005 ? mul(UNITY_MATRIX_VP, float4(w, 1.0)) : WLP_NOWHERE;
                o.a = float4(size.z, size.w, more.x, i.t0.w);       // write, dissolve, flash, its glyph
                o.b = float2(place.w, 0.0);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float write = i.a.x, dissolve = i.a.y, flash = i.a.z;
                float g = floor(i.a.w + 0.5);
                float2 cell = float2(g - 4.0 * floor(g / 4.0), floor(g / 4.0));
                float2 uv = (cell + clamp(i.uv, 0.004, 0.996)) * 0.25;
                // (the sheet's first row is its top one: Unity's v runs up a texture)
                float d = (1.0 - tex2D(_Runes, float2(uv.x, 1.0 - uv.y)).r) * RUNE_REACH;
                float aa = fwidth(d) * 0.8 + 0.0015;
                float wgt = _Weight * (1.0 - 0.8 * dissolve);
                float stroke = 1.0 - smoothstep(wgt - aa, wgt + aa, d);
                float haze = exp(-max(d - wgt, 0.0) / 0.035) * (1.0 - smoothstep(RUNE_REACH * 0.7, RUNE_REACH, d)) * (1.0 - dissolve);
                float wr = 1.0 - smoothstep(write * 1.15 - 0.15, write * 1.15, 1.0 - i.uv.y);
                float n = tex2D(_Noise, i.uv * 2.6 + float2(g * 0.13, g * 0.31)).g;
                float rag = smoothstep(dissolve * 1.4 - 0.4, dissolve * 1.4, n) * (1.0 - smoothstep(0.85, 1.0, dissolve));
                float a = (stroke + haze * _Glow * (1.0 + flash)) * wr * rag;
                float hot = saturate(stroke * (0.45 + flash));
                float3 col = lerp(_Tint.rgb, _Core.rgb, hot) * _Intensity * (1.0 + flash * 0.8);
                return float4(col, saturate(a) * i.b.x * _Fade);
            }
            ENDHLSL
        }
    }
}
