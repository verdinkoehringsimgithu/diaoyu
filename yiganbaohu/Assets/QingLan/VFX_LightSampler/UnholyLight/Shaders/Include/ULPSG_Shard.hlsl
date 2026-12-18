// Unholy Light, Shader Graph side (VFX Graph outputs): a shard of the Profane Shield, the same maths as the Shard
// shader's fragment (where it stands, how it leans, flies and tumbles is the graph's, by its clock). LP: the pixel's place
// on the mesh (its own position). Blended over, not added.
#ifndef ULPSG_SHARD
#define ULPSG_SHARD
void ULPShard_float(float3 LP, float3 N, float3 V, float4 Tint, float4 Core, float4 Shade, float Intensity, float Glass, float Cells, float Cracks,
                    float Rim, float Foot, float Tall, float Flash, float Dissolve, float Age, float Alpha, out float3 Color, out float A)
{
    float now = Age;
    float facing = abs(dot(normalize(N), normalize(V)));
    float fres = pow(1.0 - facing, 3.0);
    float3 lp = LP * float3(-1, 1, 1);
    float c = SAMPLE_TEXTURE2D(_ULPNoise, sampler_ULPNoise, float2(lp.x + lp.z, lp.y) * Cells * 0.35 + 0.2).r;
    float crack = 1.0 - smoothstep(0.02, 0.08, c);
    float drift = SAMPLE_TEXTURE2D(_ULPNoise, sampler_ULPNoise, float2(lp.x + lp.z, lp.y) * 0.5 + float2(0.0, -now * 0.08)).g;
    float rise = Foot * exp(-lp.y / max(Tall, 0.01) * 4.0);
    float rag = smoothstep(Dissolve, Dissolve + 0.15, drift * 0.6 + c * 0.6);
    float lit = saturate(crack * Cracks * (0.6 + 0.4 * drift) + fres * Rim + rise * (0.5 + 0.5 * drift) + Flash);
    float hot = crack * 0.3 + Flash * 0.8 + rise * 0.2;
    float3 col = lerp(Tint.rgb, Core.rgb, saturate(hot)) * Intensity;
    Color = lerp(Shade.rgb, col, lit);
    A = saturate(max(Glass, lit)) * Alpha * rag;
}
#endif
