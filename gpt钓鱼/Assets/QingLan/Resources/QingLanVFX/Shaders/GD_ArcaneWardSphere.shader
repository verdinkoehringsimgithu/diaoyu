Shader "QingLan/GD_ArcaneWardSphere"
{
    Properties
    {
        _NoiseTex ("Voronoi / Cell Noise", 2D) = "gray" {}
        [HDR] _RimColor ("Rim Color", Color) = (0.98, 0.42, 0.92, 1.0)
        [HDR] _LatticeColor ("Lattice Color", Color) = (0.55, 0.92, 1.0, 1.0)
        [HDR] _CoreColor ("Inner Tint", Color) = (0.32, 0.12, 0.58, 1.0)
        _Cells ("Cell Scale", Float) = 3.6
        _Pulse ("Pulse Phase", Float) = 0.0
        _Flash ("Impact Flash", Range(0.0, 2.0)) = 0.0
        _Opacity ("Master Opacity", Range(0.0, 1.0)) = 0.85
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        Lighting Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _NoiseTex;
            half4 _RimColor, _LatticeColor, _CoreColor;
            float _Cells, _Pulse, _Flash, _Opacity;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 localDir : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 viewDir : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.localDir = normalize(v.vertex.xyz);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = normalize(_WorldSpaceCameraPos - wp);
                o.uv = v.uv;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float t = _Time.y + _Pulse;
                float3 n = normalize(i.worldNormal);
                float3 v = normalize(i.viewDir);
                float ndotv = dot(n, v);
                float frontFace = ndotv >= 0.0 ? 1.0 : 0.38;
                float fresnel = pow(saturate(1.0 - abs(ndotv)), 2.15);

                // Triplanar Voronoi cellular lattice on unit sphere
                float3 lp = normalize(i.localDir);
                float3 w = abs(lp);
                w /= max(w.x + w.y + w.z, 1e-4);
                float2 drift = float2(t * 0.06, -t * 0.04);
                float cX = tex2D(_NoiseTex, lp.yz * _Cells * 0.5 + drift).r;
                float cY = tex2D(_NoiseTex, lp.xz * _Cells * 0.5 - drift).r;
                float cZ = tex2D(_NoiseTex, lp.xy * _Cells * 0.5 + drift * 0.7).r;
                float cell = cX * w.x + cY * w.y + cZ * w.z;

                float hexEdge = 1.0 - smoothstep(0.035, 0.13, cell);

                // Two tilted latitude energy bands sweeping around the sphere
                float bandA = abs(sin((lp.y * 3.2 + lp.x * 0.55) - t * 1.9));
                float bandLine = pow(saturate(1.0 - bandA), 8.0);

                // Ground contact glow ring near feet (lp.y ~ -0.78)
                float footRing = exp(-pow((lp.y + 0.76) * 8.5, 2.0));

                float energy = saturate(fresnel * 0.95 + hexEdge * (0.36 + 0.55 * fresnel) + bandLine * 0.35 + footRing * 0.65 + _Flash * 0.55);
                half3 col = lerp(_CoreColor.rgb, _RimColor.rgb, saturate(fresnel * 1.15 + footRing * 0.5));
                col = lerp(col, _LatticeColor.rgb * 1.45, saturate(hexEdge * 0.75 + bandLine * 0.55 + _Flash * 0.45));
                col *= (1.25 + _Flash * 0.85);

                float alpha = saturate((0.14 + energy * 0.78) * frontFace * _Opacity);
                return half4(col, alpha);
            }
            ENDCG
        }
    }
}
