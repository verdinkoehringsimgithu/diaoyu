// Holy Light: a sprite of light on a particle (every flare, mote, spark, ring and streak). The shape is drawn
// in code (Kind), coloured from Tint to Core where it runs hot; the particle's colour multiplies it (Color over
// Lifetime, Start Color), so fades and timing live in the Particle System's modules. Additive; values over 1 feed bloom.
// Plain HLSL with no lighting pass: it draws in the Built-in renderer and in URP alike.
//   Kind 0 soft, 1 star (Rays), 2 ring, 3 spark, 4 feather, 5 streak, 6 cross
Shader "Holy Light/Glow"
{
    Properties
    {
        [Enum(Soft,0,Star,1,Ring,2,Spark,3,Feather,4,Streak,5,Cross,6)] _Kind ("Kind", Float) = 0
        [HDR] _Tint ("Tint", Color) = (1, 0.7, 0.26, 1)
        [HDR] _Core ("Core (where it runs hot)", Color) = (1, 0.93, 0.7, 1)
        _Intensity ("Intensity", Float) = 2.2
        _Rays ("Rays (star)", Float) = 4
        _RaySharp ("Ray Sharpness (star)", Float) = 26
        [Toggle] _Flat ("Lies flat (a floor glow: mirrored as on the floor)", Float) = 0
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
        [Toggle] _AlphaData ("Alpha from Custom Data 2 x (a part that flickers faster than Color over Lifetime can say)", Float) = 0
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
            #include "Include/HLPSprite.hlsl"

            float _Kind, _Intensity, _Rays, _RaySharp, _Flat, _Fade, _AlphaData;
            float4 _Tint, _Core;

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float more : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv.xy;
                o.more = _AlphaData > 0.5 ? v.uv.z : 1.0;
                o.color = v.color;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 q = i.uv * 2.0 - 1.0;
                if (_Flat > 0.5) q.x = -q.x; else q.y = -q.y;
                float2 shape = HolySprite((int)round(_Kind), q, _Rays, _RaySharp, 0.0);
                float3 col = lerp(_Tint.rgb, _Core.rgb, saturate(shape.y));
                return float4(col * i.color.rgb * _Intensity, saturate(shape.x) * i.color.a * i.more * _Fade);
            }
            ENDHLSL
        }
    }
}
