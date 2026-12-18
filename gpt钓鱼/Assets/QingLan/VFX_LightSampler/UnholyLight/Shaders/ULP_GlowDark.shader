// Unholy Light: a sprite of light on a particle (every flare, mote, spark, ring and streak). The shape is drawn
// in code (Kind), coloured from Tint to Core where it runs hot; the particle's colour multiplies it (Color over
// Lifetime, Start Color), so fades and timing live in the Particle System's modules. Dark: the same shape in the Shade, blended over the light behind it (not added).
// Move on: Custom Data 2 xyz moves it (metres from where it was born; the streams then: Position, Color, UV, UV2,
// Custom2.xyz).
// Plain HLSL with no lighting pass: it draws in the Built-in renderer and in URP alike.
//   Kind 0 soft, 1 star (Rays), 2 ring, 3 spark, 4 feather, 5 streak, 6 cross
Shader "Unholy Light/Glow Dark"
{
    Properties
    {
        [Enum(Soft,0,Star,1,Ring,2,Spark,3,Feather,4,Streak,5,Cross,6)] _Kind ("Kind", Float) = 0
        [HDR] _Tint ("Tint", Color) = (1, 0.7, 0.26, 1)
        [HDR] _Core ("Core (where it runs hot)", Color) = (1, 0.93, 0.7, 1)
        _Intensity ("Intensity", Float) = 2.2
        _Shade ("Shade", Color) = (0.05, 0, 0.02, 1)
        _Density ("Density", Float) = 2
        _Rays ("Rays (star)", Float) = 4
        _RaySharp ("Ray Sharpness (star)", Float) = 26
        [Toggle] _Flat ("Lies flat (a floor glow: mirrored as on the floor)", Float) = 0
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
        [Toggle] _AlphaData ("Alpha from Custom Data 2 x (a part that flickers faster than Color over Lifetime can say)", Float) = 0
        [Toggle] _SwapUV ("Swap UV (a stretched billboard: its shape runs along the stretch)", Float) = 0
        [Toggle] _Blood ("Blood (dark: the Shade is the effect's blood red, set by the effect)", Float) = 0
        [Toggle] _Move ("Moves by Custom Data 2 (xyz: metres from where it was born, in world space)", Float) = 0
        _SoftDepth ("Soft Depth (> 0: fades where it meets the floor over this many metres)", Float) = 0
        _FloorY ("Floor Height (set by the effect)", Float) = 0
        [Toggle] _Pin ("Pinned to the floor (a splash: its middle at Floor Height + Pin Lift; streams then: Position, Color, UV, UV2, Center)", Float) = 0
        _PinLift ("Pin Lift (m)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Include/ULPTurn.hlsl"
            #include "Include/ULPSprite.hlsl"
            #include "Include/ULPSoft.hlsl"

            float _Kind, _Intensity, _Rays, _RaySharp, _Flat, _Fade, _AlphaData, _Move, _SwapUV, _Blood, _SoftDepth, _FloorY, _Pin, _PinLift;
            float4 _Tint, _Core;
            float4 _Shade; float _Density;

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; float3 move : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float more : TEXCOORD1; float3 w : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o;
                float4 p = v.vertex;
                if (_Move > 0.5) p.xyz += FxToWorld(v.move);
                // (pinned: a splash born where its drop crossed the floor, a step's fall below it, lies on it)
                if (_Pin > 0.5) p.y += _FloorY + _PinLift - v.move.y;
                o.pos = UnityObjectToClipPos(p);
                o.w = mul(unity_ObjectToWorld, p).xyz;
                o.uv = v.uv.xy;
                o.more = _AlphaData > 0.5 ? max(v.uv.z, 0.0) : 1.0;
                o.color = v.color;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 q = i.uv * 2.0 - 1.0;
                if (_Flat > 0.5) q.x = -q.x; else q.y = -q.y;
                if (_SwapUV > 0.5) q = q.yx;
                float2 shape = UnholySprite((int)round(_Kind), q, _Rays, _RaySharp, 0.0);
                if (_SoftDepth > 0.0) shape.x *= SoftFloor(i.w, _FloorY, _SoftDepth);
                float3 col = lerp(_Tint.rgb, _Core.rgb, saturate(shape.y));
                return float4(_Shade.rgb * i.color.rgb, saturate(_Density * (saturate(shape.x) * i.color.a * i.more * _Fade) * saturate(_Intensity)));
            }
            ENDHLSL
        }
    }
}
