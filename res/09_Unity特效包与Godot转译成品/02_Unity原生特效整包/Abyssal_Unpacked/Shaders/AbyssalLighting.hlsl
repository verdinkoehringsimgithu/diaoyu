// ============================================================================
//  ABYSSAL — AbyssalLighting.hlsl
//  Lightweight lit model shared by Seabed and Kelp: wrapped Lambert main light
//  with shadows, underwater caustics, SH ambient, URP additional lights
//  (Forward and Forward+), plus shadow-caster helpers.
//  Include AFTER Lighting.hlsl and AbyssalCommon.hlsl.
// ============================================================================
#ifndef ABYSSAL_LIGHTING_INCLUDED
#define ABYSSAL_LIGHTING_INCLUDED

struct AbyssalSurface
{
    float3 albedo;
    float3 normalWS;
    float3 positionWS;
    float2 normalizedScreenUV;
    float  wrap;              // 0 = Lambert, 0.5 = soft wrap (good for organic stuff)
    float  translucency;      // back-light transmission strength
    float3 viewDirWS;
};

struct AbyssalCausticParams
{
    float scale;
    float speed;
    float strength;
    float chroma;
    float surfaceY;           // world height of the water surface
    float depthFalloff;       // caustics fade per metre below the surface
    float3 tint;
};

half3 Abyssal_EvaluateCaustics(float3 positionWS, float3 lightDirWS, AbyssalCausticParams c)
{
    float depth = max(c.surfaceY - positionWS.y, 0.0);
    float2 uv = Abyssal_CausticUV(positionWS, lightDirWS, c.scale);
    float3 caus = Abyssal_CausticRGB(uv, _Time.y * c.speed, c.chroma);
    return (half3)(caus * c.strength * c.tint * exp(-depth * c.depthFalloff));
}

half3 Abyssal_DiffuseLight(Light light, AbyssalSurface s, half3 caustics)
{
    float ndl = dot(s.normalWS, light.direction);
    float wrapped = saturate((ndl + s.wrap) / (1.0 + s.wrap));
    half3 radiance = light.color * (light.distanceAttenuation * light.shadowAttenuation);
    half3 col = s.albedo * radiance * wrapped * (1.0 + caustics);
    if (s.translucency > 0.0)
    {
        float back = pow(saturate(dot(-s.viewDirWS, light.direction)), 3.0);
        col += s.albedo * radiance * back * s.translucency;
    }
    return col;
}

half3 Abyssal_Shade(AbyssalSurface s, AbyssalCausticParams c)
{
    float4 shadowCoord = TransformWorldToShadowCoord(s.positionWS);
    Light mainLight = GetMainLight(shadowCoord);

    half3 caustics = Abyssal_EvaluateCaustics(s.positionWS, mainLight.direction, c) * mainLight.shadowAttenuation;
    half3 col = Abyssal_DiffuseLight(mainLight, s, caustics);
    col += s.albedo * SampleSH(s.normalWS);

#if defined(_ADDITIONAL_LIGHTS)
    uint lightCount = GetAdditionalLightsCount();
    InputData inputData = (InputData)0;          // used by the Forward+ light loop macros
    inputData.positionWS = s.positionWS;
    inputData.normalizedScreenSpaceUV = s.normalizedScreenUV;
    LIGHT_LOOP_BEGIN(lightCount)
        Light light = GetAdditionalLight(lightIndex, s.positionWS);
        col += Abyssal_DiffuseLight(light, s, 0);
    LIGHT_LOOP_END
#endif
    return col;
}

// ---------------------------------------------------------------------------
// Shadow caster helper (same maths as URP's ShadowCasterPass.hlsl)
// ---------------------------------------------------------------------------
float3 _LightDirection;
float3 _LightPosition;

float4 Abyssal_ShadowPositionCS(float3 positionWS, float3 normalWS)
{
#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
#else
    float3 lightDirectionWS = _LightDirection;
#endif
    float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
#if UNITY_REVERSED_Z
    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
#else
    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
#endif
    return positionCS;
}

#endif // ABYSSAL_LIGHTING_INCLUDED
