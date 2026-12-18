// Arcane Light: a tongue of flame (the Arcane Brazier's): a streak of light on one particle that stands upright about
// the world's up, turned to the camera, its middle on the floor, and licks by the effect's clock: the shader works out
// its height, width and sway at the particle's age from sines that never repeat, so the fire burns for as long as it
// lasts without a loop's seam. Nothing of it lives in the Particle System's curves; the particle only gives the clock.
//   Lick: its phase (rad), width and height (m) at rest, the seconds it takes to kindle
//   Sway: where it stands from the fire's middle (x, z in the effect's space, m) and how far it wanders (m)
// The renderer must send these vertex streams, in this order: Position, Color, UV, Center, AgePercent,
// InvStartLifetime (the prefabs do). Additive. Plain HLSL: Built-in renderer and URP alike.
Shader "Arcane Light/Tongue"
{
    Properties
    {
        [Enum(Soft,0,Star,1,Ring,2,Spark,3,Feather,4,Streak,5,Cross,6)] _Kind ("Kind", Float) = 5
        [HDR] _Tint ("Tint", Color) = (0.62, 0.36, 1, 1)
        [HDR] _Core ("Core (where it runs hot)", Color) = (0.84, 0.95, 1, 1)
        _Intensity ("Intensity", Float) = 0.9
        _Rays ("Rays (star)", Float) = 4
        _RaySharp ("Ray Sharpness (star)", Float) = 26
        _Lick ("Lick: phase, width (m), height (m), kindle (s)", Vector) = (0, 0.45, 3.2, 0.6)
        _Sway ("Sway: stands at x, z (m), wanders (m)", Vector) = (0, 0, 0.02, 0)
        _Grow ("Size (set by the effect: its radius against the built one)", Float) = 1
        _Low ("Burning (1) .. guttering low (0.3) (set by the effect when it is put out)", Range(0, 1)) = 1
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
        _SoftDepth ("Soft Depth (> 0: fades where it meets the floor over this many metres)", Float) = 0
        _FloorY ("Floor Height (set by the effect)", Float) = 0
        _TimeOffset ("Born at (s)", Float) = 0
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
            #include "UnityCG.cginc"
            #include "Include/ALPTurn.hlsl"
            #include "Include/ALPSprite.hlsl"
            #include "Include/ALPSoft.hlsl"

            float _Kind, _Intensity, _Rays, _RaySharp, _Grow, _Low, _Fade, _SoftDepth, _FloorY, _TimeOffset;
            float4 _Tint, _Core, _Lick, _Sway;

            // streams: Position, Color, UV (xy) + Center.xy (zw), Center.z + AgePercent + InvStartLifetime
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float3 more : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 w : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 centre = float3(v.uv.z, v.uv.w, v.more.x);
                float now = v.more.y / max(v.more.z, 1e-6) + _TimeOffset;
                float ph = _Lick.x;
                float lick = 0.8 + 0.14 * sin(now * 8.7 + ph) + 0.08 * sin(now * 15.3 + ph * 2.0) + 0.05 * sin(now * 23.0 + ph * 3.0);
                // (it kindles out of nothing, easing out)
                float k = 1.0 - saturate(now / max(_Lick.w, 1e-4));
                float up = 1.0 - k * k * k;
                float grow = max(_Grow, 0.0);
                float sx = _Lick.y * (1.0 + 0.1 * sin(now * 10.0 + ph)) * grow;
                float sy = _Lick.z * max(lick * up * _Low, 0.001) * grow;
                // (where it stands, in the effect's own space: x mirrored from the Godot original, as the stored x is)
                float3 at = float3(_Sway.x * grow - sin(now * 3.1 + ph) * _Sway.z * grow, 0.0, _Sway.y * grow + cos(now * 2.7 + ph) * _Sway.z * grow);
                float3 c = centre + FxToWorld(at);
                float3 upAxis = float3(0, 1, 0);
                float3 back = UNITY_MATRIX_I_V._m02_m12_m22;
                float3 side = cross(upAxis, back);
                side = dot(side, side) > 1e-8 ? normalize(side) : float3(1, 0, 0);
                float3 w = c + side * (v.uv.x - 0.5) * sx + upAxis * (v.uv.y - 0.5) * sy;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
                o.w = w;
                o.uv = v.uv.xy;
                o.color = v.color;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 q = i.uv * 2.0 - 1.0;
                q.y = -q.y;
                float2 shape = ArcaneSprite((int)round(_Kind), q, _Rays, _RaySharp, 0.0);
                if (_SoftDepth > 0.0) shape.x *= SoftFloor(i.w, _FloorY, _SoftDepth);
                float3 col = lerp(_Tint.rgb, _Core.rgb, saturate(shape.y));
                return float4(col * i.color.rgb * _Intensity, saturate(shape.x) * i.color.a * _Fade);
            }
            ENDHLSL
        }
    }
}
