Shader "QingLan/StreamerLit"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0, 2)) = 0.0
        _Color ("Body Tint (MPB Curse/Tint)", Color) = (1, 1, 1, 1)
        _BaseTint ("Material Tint", Color) = (0.86, 0.85, 0.84, 1)
        _ToneBright ("TwoTone Bright", Color) = (1, 1, 1, 1)
        _ToneDark ("TwoTone Dark", Color) = (0.2, 0.2, 0.25, 1)
        _TwoToneMix ("TwoTone Mix", Range(0, 1)) = 0
        _Subsurface ("Warm Subsurface", Color) = (0.96, 0.44, 0.32, 0.10)
        _Wrap ("Half-Lambert Wrap", Range(0, 0.5)) = 0.18
        _Glossiness ("Smoothness", Range(0, 1)) = 0.24
        _SpecColor ("Spec Tint", Color) = (1, 0.93, 0.82, 1)
        _SpecStrength ("Spec Strength", Range(0, 1)) = 0.08
        _RimColor ("Warm Rim", Color) = (1.0, 0.90, 0.72, 0.14)
        _AquaRim ("Lake Bounce Rim", Color) = (0.36, 0.80, 0.96, 0.09)
        _RimPower ("Rim Power", Range(2.0, 7.0)) = 4.2
        [HDR] _EmissionColor ("Golden Aura Glow (MPB)", Color) = (0, 0, 0, 0)
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300
        Cull Back

        CGPROGRAM
        #pragma surface surf StreamerToon fullforwardshadows addshadow
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _BumpMap;
        half _BumpScale;
        half4 _Color;
        half4 _BaseTint;
        half4 _ToneBright;
        half4 _ToneDark;
        half _TwoToneMix;
        half4 _Subsurface;
        half _Wrap;
        half _Glossiness;
        half _SpecStrength;
        half4 _RimColor;
        half4 _AquaRim;
        half _RimPower;
        half4 _EmissionColor;
        half _Cutoff;

        struct SurfaceOutputStreamer
        {
            fixed3 Albedo;
            fixed3 Normal;
            fixed3 Emission;
            half Specular;
            fixed Gloss;
            fixed Alpha;
        };

        inline half4 LightingStreamerToon(SurfaceOutputStreamer s, half3 lightDir, half3 viewDir, half atten)
        {
            // Unity Surface Shader automatically adds ShadeSH9 (~0.30..0.34 * Albedo) for ambient fill.
            // Keep directional diffuse strictly energy-conserving (0.03 in shadow -> 0.56 in full sun)
            // so peak sunlit pixels stay <= 0.72 (below LakeLens 0.73 bloom threshold) with rich 2.2:1 3D contrast!
            half ndl = dot(s.Normal, lightDir);
            half wrapped = saturate((ndl + _Wrap) / (1.0 + _Wrap));
            half litBand = smoothstep(0.16, 0.72, wrapped * saturate(atten * 0.92 + 0.08));
            half directFactor = lerp(0.03, 0.56, litBand);

            // Subtle warm terminator band between sunlit & shadowed side
            half terminator = saturate(1.0 - abs(wrapped * atten - 0.42) * 3.8);
            half3 sss = _Subsurface.rgb * (_Subsurface.a * terminator * saturate(atten + 0.25));

            // Soft pinpoint sheen on sunlit facets (straw weave / hair buns)
            half3 h = normalize(lightDir + viewDir);
            half ndh = saturate(dot(s.Normal, h));
            half specPow = exp2(4.5 + s.Specular * 6.0);
            half3 spec = _SpecColor.rgb * (pow(ndh, specPow) * _SpecStrength * saturate(ndl * 1.8) * atten);

            half4 c;
            c.rgb = s.Albedo * (_LightColor0.rgb * directFactor + sss) + spec * _LightColor0.rgb;
            c.a = s.Alpha;
            return c;
        }

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float3 viewDir;
            float3 worldNormal;
            INTERNAL_DATA
        };

        void surf(Input IN, inout SurfaceOutputStreamer o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex);
            if (_Cutoff > 0.01)
                clip(tex.a - _Cutoff);

            half3 col = tex.rgb;
            if (_TwoToneMix > 0.001)
            {
                half lum = dot(col, half3(0.299, 0.587, 0.114));
                half mask = smoothstep(0.24, 0.68, lum);
                half3 twoTone = lerp(_ToneDark.rgb, _ToneBright.rgb, mask) * lerp(0.70, 0.96, lum);
                col = lerp(col, twoTone, _TwoToneMix);
            }

            col *= _BaseTint.rgb * _Color.rgb;

            half3 n = _BumpScale > 0.001
                ? UnpackScaleNormal(tex2D(_BumpMap, IN.uv_BumpMap), _BumpScale)
                : half3(0, 0, 1);

            o.Normal = n;
            o.Albedo = col;
            o.Specular = _Glossiness;
            o.Gloss = _SpecStrength;
            o.Alpha = tex.a;

            // Delicate grazing rim only on thin outer silhouette edges
            half3 vDir = normalize(IN.viewDir);
            half fres = pow(1.0 - saturate(dot(vDir, o.Normal)), _RimPower);
            half3 wn = WorldNormalVector(IN, o.Normal);
            half sunSide = saturate(dot(wn, normalize( half3(-0.55, 0.72, 0.42) )) * 0.65 + 0.35);
            half upperRim = saturate(wn.y * 0.5 + 0.5);
            half3 rimGlow = _RimColor.rgb * (_RimColor.a * fres * upperRim * sunSide)
                          + _AquaRim.rgb * (_AquaRim.a * fres * (1.0 - upperRim * 0.5));

            half curseLum = saturate(dot(_Color.rgb, half3(0.33, 0.34, 0.33)));
            half3 pillGold = _EmissionColor.rgb * (0.32 + 1.25 * fres);
            o.Emission = rimGlow * curseLum + pillGold;
        }
        ENDCG
    }
    FallBack "Standard"
}
