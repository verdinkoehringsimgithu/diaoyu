// Unholy Light: a fraying trail of light behind something that moves along a known path, drawn by one mesh particle.
// The strip's vertices are laid along the path by this shader: _Path holds the path's places (in the effect's own
// space, every _PathSpan.y s from _PathSpan.x), Custom Data 1 x and y the moments of its head and its tail, so the trail
// is exact at any moment (a scrubbed frame, a played one). u runs from the head (0) to the tail (1), v across it.
// The strip faces the camera. Dark: the same shape in the Shade, blended over the light. Plain HLSL: Built-in renderer and URP alike.
Shader "Unholy Light/Trail Dark"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1, 0.7, 0.26, 1)
        [HDR] _Core ("Core", Color) = (1, 0.93, 0.7, 1)
        _Intensity ("Intensity", Float) = 1.8
        _Shade ("Shade", Color) = (0.05, 0, 0.02, 1)
        _Density ("Density", Float) = 2
        _Width ("Half width (m)", Float) = 0.35
        _Noise ("Noise", 2D) = "gray" {}
        [NoScaleOffset] _Path ("Path (places, effect space)", 2D) = "black" {}
        _PathSpan ("Path: first moment, step, samples", Vector) = (0, 0.008333, 2, 0)
        _PathOffset ("Path offset (from the particle)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Include/ULPTurn.hlsl"
            float4 _Tint, _Core, _PathSpan, _PathOffset, _Shade; float _Density;
            float _Intensity, _Width;
            sampler2D _Noise, _Path;
            // streams: Position, Color, UV (xy) + Custom1.xy (zw), Center
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float3 center : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; float4 color : COLOR; };

            float3 PathAt(float t)
            {
                float n = max(_PathSpan.z, 2.0);
                float u = clamp((t - _PathSpan.x) / max(_PathSpan.y, 1e-5), 0.0, n - 1.0);
                float i0 = floor(u);
                float i1 = min(i0 + 1.0, n - 1.0);
                float3 a = tex2Dlod(_Path, float4((i0 + 0.5) / n, 0.5, 0, 0)).xyz;
                float3 b = tex2Dlod(_Path, float4((i1 + 0.5) / n, 0.5, 0, 0)).xyz;
                return lerp(a, b, u - i0);
            }

            v2f vert (appdata i)
            {
                v2f o;
                float f = i.uv.x;
                float to = i.uv.z, from = i.uv.w;
                float tm = lerp(to, from, f);
                float e = max((to - from) / 24.0, 1e-4);
                float3 p = i.center + FxToWorld(PathAt(tm) + _PathOffset.xyz);
                float3 ph = i.center + FxToWorld(PathAt(min(tm + e, to)) + _PathOffset.xyz);
                float3 pt = i.center + FxToWorld(PathAt(max(tm - e, from)) + _PathOffset.xyz);
                float3 d = ph - pt;
                d = dot(d, d) > 1e-12 ? normalize(d) : float3(0, 1, 0);
                float3 side = cross(d, _WorldSpaceCameraPos - p);
                side = dot(side, side) > 1e-12 ? normalize(side) : float3(1, 0, 0);
                float w = _Width * (0.4 + 0.6 * f) * (1.0 - f * f * 0.5);
                float3 wp = p + side * w * (i.uv.y < 0.5 ? 1.0 : -1.0);
                o.pos = to - from > 0.001 ? mul(UNITY_MATRIX_VP, float4(wp, 1.0)) : float4(0, 0, -1, 1);
                o.uv = float3(f, i.uv.y, to);
                o.color = float4(i.color.rgb, i.color.a * (1.0 - f));
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float t = i.uv.x;
                float across = abs(i.uv.y * 2.0 - 1.0);
                float n = tex2D(_Noise, float2(t * 2.0 - i.uv.z * 1.5, i.uv.y * 0.7)).g;
                float fray = smoothstep(0.3 + 0.5 * t, 0.9, n + (1.0 - across) * 0.6);
                float body = (1.0 - smoothstep(0.0, 1.0, across)) * (1.0 - t);
                float a = body * lerp(1.0, fray, smoothstep(0.1, 0.7, t)) * i.color.a;
                float hot = (1.0 - smoothstep(0.0, 0.3, across)) * (1.0 - smoothstep(0.0, 0.4, t));
                return float4(_Shade.rgb, saturate(_Density * saturate(a) * saturate(_Intensity)));
            }
            ENDHLSL
        }
    }
}
