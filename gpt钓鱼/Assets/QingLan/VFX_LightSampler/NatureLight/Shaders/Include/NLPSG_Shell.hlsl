// Nature's Light, Shader Graph side (VFX Graph outputs): a shell of light, the same maths as the Shell shader. LP: where the
// pixel sits on the shell (the mesh's own position); Hit0..3 (xyz direction, w its moment on HitNow; w < 0 none).
#ifndef NLPSG_SHELL
#define NLPSG_SHELL
float NLPShellRipple(float3 lp, float4 h, float now)
{
    if (h.w < 0.0 || dot(h.xyz, h.xyz) <= 0.0) return 0.0;
    float age = now - h.w;
    if (age < 0.0 || age >= 1.2) return 0.0;
    float d = acos(clamp(dot(lp, normalize(h.xyz * float3(-1, 1, 1))), -1.0, 1.0));
    float front = age * 2.6;
    return exp(-pow((d - front) / 0.12, 2.0)) * (1.0 - age / 1.2) + exp(-d * d * 30.0) * exp(-age * 6.0) * 2.0;
}
void NLPShell_float(float3 LP, float3 N, float3 V, float4 Tint, float4 Core, float Intensity, float Cells, float Pattern, float Flash, float Dissolve,
                    float Age, float TimeOffset, float Alpha, float4 Hit0, float4 Hit1, float4 Hit2, float4 Hit3, float HitNow, out float3 Color, out float A)
{
    float now = Age + TimeOffset;
    float facing = abs(dot(normalize(N), normalize(V)));
    float fres = pow(1.0 - facing, 2.5);
    float3 lp = normalize(LP * float3(-1, 1, 1));
    float3 w = abs(lp); w /= (w.x + w.y + w.z);
    float c = SAMPLE_TEXTURE2D(_NLPNoise, sampler_NLPNoise, lp.yz * Cells * 0.5 + 0.1).r * w.x + SAMPLE_TEXTURE2D(_NLPNoise, sampler_NLPNoise, lp.xz * Cells * 0.5 + 0.3).r * w.y
            + SAMPLE_TEXTURE2D(_NLPNoise, sampler_NLPNoise, lp.xy * Cells * 0.5 + 0.7).r * w.z;
    float edge = 1.0 - smoothstep(0.02, 0.07, c);
    float drift = SAMPLE_TEXTURE2D(_NLPNoise, sampler_NLPNoise, lp.xz * 0.8 + float2(now * 0.05, now * 0.03)).g;
    float ripple = NLPShellRipple(lp, Hit0, HitNow) + NLPShellRipple(lp, Hit1, HitNow) + NLPShellRipple(lp, Hit2, HitNow) + NLPShellRipple(lp, Hit3, HitNow);
    float rag = smoothstep(Dissolve, Dissolve + 0.15, drift * 0.6 + c * 0.6);
    float a = (fres * 0.9 + 0.06 + edge * Pattern * (0.15 + 0.6 * fres) * (0.6 + 0.4 * drift) + ripple * (0.5 + edge) + Flash * 0.6) * rag;
    float hot = fres * fres + ripple * 0.5 + Flash;
    Color = lerp(Tint.rgb, Core.rgb, saturate(hot)) * Intensity;
    A = saturate(a) * Alpha;
}
// Dark: the same shape in the Shade, blended over the light (the Shell Dark shader).
void NLPShellDark_float(float3 LP, float3 N, float3 V, float4 Tint, float4 Core, float Intensity, float Cells, float Pattern, float Flash, float Dissolve,
                        float Age, float TimeOffset, float Alpha, float4 Hit0, float4 Hit1, float4 Hit2, float4 Hit3, float HitNow, float4 Shade, float Density,
                        out float3 Color, out float A)
{
    float3 c; float a;
    NLPShell_float(LP, N, V, Tint, Core, 1.0, Cells, Pattern, Flash, Dissolve, Age, TimeOffset, Alpha, Hit0, Hit1, Hit2, Hit3, HitNow, c, a);
    Color = Shade.rgb; A = saturate(Density * a * saturate(Intensity));
}
#endif
