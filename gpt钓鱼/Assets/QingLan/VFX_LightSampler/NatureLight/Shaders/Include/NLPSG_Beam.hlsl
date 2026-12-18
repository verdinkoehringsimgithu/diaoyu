// Nature's Light, Shader Graph side (VFX Graph outputs): light that stands, the same maths as the Beam shader.
// The noise is the graph's texture property _NLPNoise.
#ifndef NLPSG_BEAM
#define NLPSG_BEAM
void NLPBeam_float(float2 UV, float3 N, float3 V, float4 Tint, float4 Core, float Intensity, float Scroll, float Streaks, float Twist,
                   float FadeTop, float FadeFoot, float Body, float Rim, float Grow, float Dissolve, float Age, float TimeOffset, float Alpha, float FadeSides, float FromFoot,
                   out float3 Color, out float A)
{
    float now = Age + TimeOffset;
    float facing = abs(dot(normalize(N), normalize(V)));
    float v = UV.y;
    float n = SAMPLE_TEXTURE2D(_NLPNoise, sampler_NLPNoise, float2(UV.x * Streaks + v * Twist, v * 0.5 + now * Scroll * 0.5)).g;
    float n2 = SAMPLE_TEXTURE2D(_NLPNoise, sampler_NLPNoise, float2(UV.x * Streaks * 2.3 - v * Twist, v * 1.1 + now * Scroll * 0.9)).a;
    float streak = smoothstep(0.42, 0.78, n * 0.55 + n2 * 0.6);
    // (a fade of 0 would divide by 0 in smoothstep: a hair instead)
    float ends = smoothstep(0.0, max(FadeTop, 1e-4), v) * (1.0 - smoothstep(1.0 - max(FadeFoot, 1e-4), 1.0, v));
    float reach = FromFoot > 0.5 ? smoothstep(1.0 - Grow, 1.0 - Grow + 0.08, v) : 1.0 - smoothstep(Grow - 0.08, Grow, v);
    float rag = smoothstep(Dissolve, Dissolve + 0.18, n * 0.7 + n2 * 0.4);
    float sides = FadeSides > 0.0 ? smoothstep(0.0, max(FadeSides, 1e-4), UV.x) * smoothstep(0.0, max(FadeSides, 1e-4), 1.0 - UV.x) : 1.0;
    float a = (Body * pow(facing, 1.5) + streak * 0.85 + Rim * pow(1.0 - facing, 3.0)) * ends * reach * rag * sides;
    float hot = pow(facing, 4.0) * 0.8 + streak * 0.35;
    Color = lerp(Tint.rgb, Core.rgb, saturate(hot)) * Intensity;
    A = saturate(a) * Alpha;
}
// its dark twin: the same shape in the effect's shade, blended over the light
void NLPBeamDark_float(float2 UV, float3 N, float3 V, float4 Tint, float4 Core, float Intensity, float Scroll, float Streaks, float Twist,
                       float FadeTop, float FadeFoot, float Body, float Rim, float Grow, float Dissolve, float Age, float TimeOffset, float Alpha, float FadeSides, float FromFoot,
                       float4 Shade, float Density, out float3 Color, out float A)
{
    float3 c; float a;
    NLPBeam_float(UV, N, V, Tint, Core, 1.0, Scroll, Streaks, Twist, FadeTop, FadeFoot, Body, Rim, Grow, Dissolve, Age, TimeOffset, Alpha, FadeSides, FromFoot, c, a);
    Color = Shade.rgb; A = saturate(Density * a * saturate(Intensity));
}
#endif
