// Arcane Light: rock thrown up by an effect (slabs of the floor heaving, stones flying) on a mesh particle: lit by the
// sun and the sky, in its Colour (match your floor). It moves and turns by its Custom Data as Solid's parts do (Move,
// Turn). Opaque, lit on both sides by the sun, the sky and point lights (an effect's flashes). Built-in renderer and URP
// (forward) alike.
Shader "Arcane Light/Rock"
{
    Properties
    {
        _RockColour ("Colour", Color) = (0.13, 0.12, 0.12, 1)
        [Toggle] _Move ("Moves by Custom Data 2 (xyz: metres from where it was born)", Float) = 0
        [Toggle] _Turn ("Turns by Custom Data (a rotation vector: Custom1 z, w and Custom2 w)", Float) = 0
        [HDR] _Tint ("Glow colour (set by the effect: its tint)", Color) = (0.62, 0.36, 1, 1)
        _Intensity ("Glow (0: none; times the effect's brightness)", Float) = 0
        [Toggle] _Fold ("Many stones on one mesh, laid out by the timeline texture (UV2.x: which stone)", Float) = 0
        [NoScaleOffset] _Lanes ("Timeline (written by the forge)", 2D) = "black" {}
        _LaneSpan ("Timeline: first moment, step, samples, rows", Vector) = (0, 0.008333, 2, 3)
        _FxOffset ("The effect's origin from the particle", Vector) = (0, 0, 0, 0)
        _Loop ("Loop: from, every (s)", Vector) = (0, 0, 0, 0)
        _TimeOffset ("Born at (s)", Float) = 0
        _StrikeBuilt ("Strike as built (s)", Float) = 0
        _StrikeNow ("Strike now (set by the effect)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex RockVert
            #pragma target 3.0
            #pragma fragment frag
            #include "Include/ALPRock.hlsl"
            float4 _MainLightPosition, _MainLightColor;
            // (URP's forward lights for this object: its own list of up to eight, as its Lighting.hlsl reads them)
            float4 _AdditionalLightsPosition[32], _AdditionalLightsColor[32], _AdditionalLightsAttenuation[32];
            float4 unity_LightData, unity_LightIndices[2];
            float4 frag (v2f i) : SV_Target
            {
                float4 c = RockShade(i, normalize(_MainLightPosition.xyz), _MainLightColor.rgb);
                float3 n = RockNormal(i);
                int count = min((int)unity_LightData.y, 8);
                for (int j = 0; j < count; j++)
                {
                    uint jj = (uint)j;
                    int idx = (int)unity_LightIndices[jj >> 2][jj & 3];
                    float3 rel = _AdditionalLightsPosition[idx].xyz - i.wp;
                    float d2 = max(dot(rel, rel), 1e-4);
                    // (URP's distance fade: 1 / d^2, faded out toward the range)
                    float f = d2 * _AdditionalLightsAttenuation[idx].x;
                    float fade = saturate(1.0 - f * f);
                    float att = fade * fade / d2;
                    c.rgb += RockAlbedo(i) * _AdditionalLightsColor[idx].rgb * att * saturate(dot(n, rel * rsqrt(d2)));
                }
                c.rgb += RockGlow();
                return c;
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex RockVert
            #pragma target 3.0
            #pragma fragment shadow
            #include "Include/ALPRock.hlsl"
            float4 shadow (v2f i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex RockVert
            #pragma target 3.0
            #pragma fragment frag
            #include "Include/ALPRock.hlsl"
            float4 _LightColor0;
            float4 frag (v2f i) : SV_Target { float4 c = RockShade(i, normalize(_WorldSpaceLightPos0.xyz), _LightColor0.rgb); c.rgb += RockGlow(); return c; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ForwardAdd" }
            Cull Off
            Blend One One
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex RockVert
            #pragma target 3.0
            #pragma fragment fragAdd
            #pragma multi_compile_fwdadd
            #include "Include/ALPRock.hlsl"
            #include "AutoLight.cginc"
            float4 _LightColor0;
            float4 fragAdd (v2f i) : SV_Target
            {
                float3 n = RockNormal(i);
                float3 rel = _WorldSpaceLightPos0.xyz - i.wp * _WorldSpaceLightPos0.w;
                UNITY_LIGHT_ATTENUATION(att, 0, i.wp);
                return float4(RockAlbedo(i) * _LightColor0.rgb * att * saturate(dot(n, normalize(rel))), 0);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex RockVert
            #pragma target 3.0
            #pragma fragment shadow
            #include "Include/ALPRock.hlsl"
            float4 shadow (v2f i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
