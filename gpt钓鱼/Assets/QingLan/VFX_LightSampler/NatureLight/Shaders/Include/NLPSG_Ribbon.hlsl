// Nature's Light, Shader Graph side (VFX Graph strips): a fraying trail of light, the same maths as the Ribbon shader. UV.x
// runs along the strip from its head, UV.y across it.
#ifndef NLPSG_RIBBON
#define NLPSG_RIBBON
void NLPRibbon_float(float2 UV, float4 Tint, float4 Core, float Intensity, float Now, float Alpha, out float3 Color, out float A)
{
    float t = UV.x;
    float across = abs(UV.y * 2.0 - 1.0);
    float n = SAMPLE_TEXTURE2D(_NLPNoise, sampler_NLPNoise, float2(t * 2.0 - Now * 1.5, UV.y * 0.7)).g;
    float fray = smoothstep(0.3 + 0.5 * t, 0.9, n + (1.0 - across) * 0.6);
    float body = (1.0 - smoothstep(0.0, 1.0, across)) * (1.0 - t);
    float a = body * lerp(1.0, fray, smoothstep(0.1, 0.7, t)) * Alpha;
    float hot = (1.0 - smoothstep(0.0, 0.3, across)) * (1.0 - smoothstep(0.0, 0.4, t));
    Color = lerp(Tint.rgb, Core.rgb, hot) * Intensity;
    A = saturate(a);
}
#endif
