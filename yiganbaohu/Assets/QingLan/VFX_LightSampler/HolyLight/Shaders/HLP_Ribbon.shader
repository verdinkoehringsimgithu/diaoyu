// Holy Light: a fraying trail of light (a thrown orb's), drawn by a Particle System's Trails module: u runs along the
// trail from its head, v across it; its fade is the trail's Color over Trail. _Now, the effect's clock, moves the fray
// (set by the effect). Additive. Plain HLSL: Built-in renderer and URP alike.
Shader "Holy Light/Ribbon"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1, 0.7, 0.26, 1)
        [HDR] _Core ("Core", Color) = (1, 0.93, 0.7, 1)
        _Intensity ("Intensity", Float) = 1.8
        [Toggle] _HeadAtEnd ("Head at u = 1", Float) = 0
        _Noise ("Noise", 2D) = "gray" {}
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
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
            #include "UnityCG.cginc"
            float4 _Tint, _Core;
            float _Intensity, _Now, _HeadAtEnd, _Fade;
            sampler2D _Noise;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            v2f vert (appdata i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.uv; o.color = i.color; return o; }
            float4 frag (v2f i) : SV_Target
            {
                float t = _HeadAtEnd > 0.5 ? 1.0 - i.uv.x : i.uv.x;
                float across = abs(i.uv.y * 2.0 - 1.0);
                float n = tex2D(_Noise, float2(t * 2.0 - _Now * 1.5, i.uv.y * 0.7)).g;
                float fray = smoothstep(0.3 + 0.5 * t, 0.9, n + (1.0 - across) * 0.6);
                float body = (1.0 - smoothstep(0.0, 1.0, across)) * (1.0 - t);
                float a = body * lerp(1.0, fray, smoothstep(0.1, 0.7, t)) * i.color.a;
                float hot = (1.0 - smoothstep(0.0, 0.3, across)) * (1.0 - smoothstep(0.0, 0.4, t));
                return float4(lerp(_Tint.rgb, _Core.rgb, hot) * _Intensity * i.color.rgb, saturate(a) * _Fade);
            }
            ENDHLSL
        }
    }
}
