// Nature's Light, Shader Graph side (VFX Graph outputs): solid light (a blade, a halo), the same maths as the Solid shader.
#ifndef NLPSG_SOLID
#define NLPSG_SOLID
void NLPSolid_float(float3 LP, float3 N, float3 V, float4 Tint, float4 Core, float Intensity, float Flash, float Dissolve,
                    float Age, float TimeOffset, float Alpha, out float3 Color, out float A)
{
    float now = Age + TimeOffset;
    float3 lp = LP * float3(-1, 1, 1);
    float facing = abs(dot(normalize(N), normalize(V)));
    float n = SAMPLE_TEXTURE2D(_NLPNoise, sampler_NLPNoise, lp.xy * 1.3 + float2(0.0, -now * 0.4)).g;
    float rag = smoothstep(Dissolve, Dissolve + 0.2, n * 0.8 + 0.2);
    float a = (0.35 + 0.65 * pow(1.0 - facing, 2.0) + 0.3 * pow(facing, 6.0) + Flash) * rag;
    float hot = pow(facing, 3.0) * 0.6 + Flash;
    float burn = smoothstep(Dissolve - 0.05, Dissolve, n * 0.8 + 0.2) * (1.0 - rag) * step(0.001, Dissolve);
    Color = lerp(Tint.rgb, Core.rgb, saturate(hot + burn)) * Intensity;
    A = saturate(a + burn) * Alpha;
}
// its dark twin: the same shape in the effect's shade, blended over the light
void NLPSolidDark_float(float3 LP, float3 N, float3 V, float4 Tint, float4 Core, float Intensity, float Flash, float Dissolve,
                        float Age, float TimeOffset, float Alpha, float4 Shade, float Density, out float3 Color, out float A)
{
    float3 c; float a;
    NLPSolid_float(LP, N, V, Tint, Core, 1.0, Flash, Dissolve, Age, TimeOffset, Alpha, c, a);
    Color = Shade.rgb; A = saturate(Density * a * saturate(Intensity));
}
#endif
