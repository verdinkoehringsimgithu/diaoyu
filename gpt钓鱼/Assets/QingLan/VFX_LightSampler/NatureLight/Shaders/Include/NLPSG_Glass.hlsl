// Nature's Light, Shader Graph side (VFX Graph outputs): dark glass (the Profane Burst's orb), the same maths as the Glass
// shader. LP: where the pixel sits on the mesh (its own position). Blended over, not added; the far side not drawn.
#ifndef NLPSG_GLASS
#define NLPSG_GLASS
void NLPGlass_float(float3 LP, float3 N, float3 V, float4 Tint, float4 Core, float4 Shade, float Intensity, float Glass, float Cells,
                    float Cracks, float Rim, float Flash, float Dissolve, float Age, float TimeOffset, float Alpha, out float3 Color, out float A)
{
    float now = Age + TimeOffset;
    float side = dot(normalize(N), normalize(V));
    float facing = abs(side);
    float fres = pow(1.0 - facing, 2.5);
    float3 lp = normalize(LP * float3(-1, 1, 1));
    float3 w = pow(abs(lp), 6.0); w /= (w.x + w.y + w.z);
    float c = SAMPLE_TEXTURE2D(_NLPNoise, sampler_NLPNoise, lp.yz * Cells * 0.5 + 0.1).r * w.x
            + SAMPLE_TEXTURE2D(_NLPNoise, sampler_NLPNoise, lp.xz * Cells * 0.5 + 0.3).r * w.y
            + SAMPLE_TEXTURE2D(_NLPNoise, sampler_NLPNoise, lp.xy * Cells * 0.5 + 0.7).r * w.z;
    float crack = 1.0 - smoothstep(0.02, 0.08, c);
    float drift = SAMPLE_TEXTURE2D(_NLPNoise, sampler_NLPNoise, lp.xz * 0.8 + float2(now * 0.05, now * 0.03)).g;
    float rag = smoothstep(Dissolve, Dissolve + 0.15, drift * 0.6 + c * 0.6);
    float lit = saturate(crack * Cracks * (0.6 + 0.4 * drift) + fres * Rim + Flash);
    float hot = crack * 0.25 + Flash;
    float3 col = lerp(Tint.rgb, Core.rgb, saturate(hot)) * Intensity;
    Color = lerp(Shade.rgb, col, lit);
    A = side < 0.0 ? 0.0 : saturate(max(Glass * (0.8 + 0.2 * fres), lit)) * Alpha * rag;
}
#endif
