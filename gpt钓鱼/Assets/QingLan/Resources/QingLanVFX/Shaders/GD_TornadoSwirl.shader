// Translated from REEBOO vfx_magic_swirl.gdshader + Godot Tornado VFX whiteT.tres
// Works on tornado.obj, sm_21_aura_cylinder_open.obj, or a unit open cylinder mesh.
Shader "QingLan/GD_TornadoSwirl"
{
    Properties
    {
        [HDR] _BottomColor ("Bottom Color", Color) = (1.0, 0.46, 0.74, 1.0)
        [HDR] _TopColor ("Top Color", Color) = (0.85, 0.25, 0.65, 1.0)
        [HDR] _HotColor ("Core Streak Color", Color) = (1.0, 0.92, 0.98, 1.0)
        _Emission ("Emission Energy", Range(0.2, 12.0)) = 2.4
        _NoiseTex ("Noise Texture", 2D) = "white" {}
        _UseTexNoise ("Use Noise Texture", Float) = 1.0
        _MeshMinY ("Mesh Min Y", Float) = -0.5
        _MeshMaxY ("Mesh Max Y", Float) = 0.5
        _RadiusMin ("Bottom Radius Scale", Float) = 0.35
        _RadiusMax ("Top Radius Scale", Float) = 1.15
        _RadiusCurve ("Funnel Taper Curve", Range(0.2, 4.0)) = 1.1
        _Tiles ("Horizontal Tiles", Float) = 3.0
        _VerticalTiles ("Vertical Tiles", Float) = 2.0
        _Twist ("Spiral Twist", Float) = 1.8
        _SpinSpeed ("Spin Speed", Float) = 1.4
        _RiseSpeed ("Rise Speed", Float) = 1.5
        _Wobble ("Sway / Wobble Amount", Float) = 0.14
        _WobbleSpeed ("Wobble Speed", Float) = 2.8
        _EdgePower ("Fresnel Edge Power", Range(0.2, 6.0)) = 1.25
        _BottomFade ("Bottom Fade", Range(0.01, 0.6)) = 0.14
        _TopFade ("Top Fade", Range(0.01, 0.7)) = 0.32
        _Contrast ("Band Contrast", Range(0.2, 4.0)) = 1.2
        _Fade ("Master Fade", Range(0.0, 1.0)) = 1.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        Cull Off
        Lighting Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "GodotVfxCommon.cginc"

            sampler2D _NoiseTex;
            half4 _BottomColor, _TopColor, _HotColor;
            float _Emission, _UseTexNoise, _MeshMinY, _MeshMaxY, _RadiusMin, _RadiusMax, _RadiusCurve;
            float _Tiles, _VerticalTiles, _Twist, _SpinSpeed, _RiseSpeed, _Wobble, _WobbleSpeed;
            float _EdgePower, _BottomFade, _TopFade, _Contrast, _Fade;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float vh : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                float3 worldNormal : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float spanY = max(_MeshMaxY - _MeshMinY, 0.001);
                float vh = saturate((v.vertex.y - _MeshMinY) / spanY);
                float k = lerp(_RadiusMin, _RadiusMax, pow(max(vh, 0.0), _RadiusCurve));

                float3 p = v.vertex.xyz;
                p.xz *= k;
                // Combined REEBOO sway + whiteT.tres harmonic wobble
                float wobPhase = vh * 8.0 - _Time.y * _WobbleSpeed;
                p.xz += _Wobble * vh * float2(sin(wobPhase), cos(wobPhase * 0.85));

                o.pos = UnityObjectToClipPos(float4(p, 1.0));
                o.color = v.color;
                o.uv = v.uv;
                o.vh = vh;
                o.worldPos = mul(unity_ObjectToWorld, float4(p, 1.0)).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float sample_swirl_noise(float2 uv)
            {
                float tVal = tex2Dlod(_NoiseTex, float4(uv, 0.0, 0.0)).r;
                float pVal = fx_fbm(uv * 3.5);
                return lerp(pVal, tVal, step(0.5, _UseTexNoise));
            }

            half4 frag(v2f i) : SV_Target
            {
                float vh = i.vh;
                float2 uv = float2(i.uv.x * _Tiles + vh * _Twist + _Time.y * _SpinSpeed,
                                   vh * _VerticalTiles - _Time.y * _RiseSpeed);
                float n1 = sample_swirl_noise(uv);
                float n2 = sample_swirl_noise(uv * float2(2.0, 1.7) + float2(0.37, -_Time.y * 0.35));
                float bands = smoothstep(0.28, 0.76, n1 * 0.55 + n2 * 0.65);

                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float ndotv = abs(dot(normalize(i.worldNormal), viewDir));
                float edge = pow(saturate(1.0 - ndotv), _EdgePower);

                float vertical = smoothstep(0.0, max(_BottomFade, 0.001), vh)
                               * (1.0 - smoothstep(1.0 - max(_TopFade, 0.001), 1.0, vh));
                float m = (0.12 + 0.88 * pow(max(bands, 0.0001), _Contrast)) * lerp(0.35, 1.0, edge) * vertical;

                float3 col = lerp(_BottomColor.rgb, _TopColor.rgb, vh);
                col = lerp(col, _HotColor.rgb, bands * bands * (1.0 - vh * 0.6) * 0.75);
                col *= _Emission;

                float alpha = saturate(m * _BottomColor.a * _Fade);
                return half4(col, alpha);
            }
            ENDCG
        }
    }
}
