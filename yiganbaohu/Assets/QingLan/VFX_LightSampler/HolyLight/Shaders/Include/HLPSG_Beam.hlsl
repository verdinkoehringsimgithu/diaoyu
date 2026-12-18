// Holy Light, Shader Graph side (VFX Graph outputs): light that stands, the same maths as the Beam shader.
// The noise is the graph's texture property _HLPNoise.
#ifndef HLPSG_BEAM
#define HLPSG_BEAM
void HLPBeam_float(float2 UV, float3 N, float3 V, float4 Tint, float4 Core, float Intensity, float Scroll, float Streaks, float Twist,
                   float FadeTop, float FadeFoot, float Body, float Rim, float Grow, float Dissolve, float Age, float TimeOffset, float Alpha, float FadeSides,
                   out float3 Color, out float A)
{
    float now = Age + TimeOffset;
    float facing = abs(dot(normalize(N), normalize(V)));
    float v = UV.y;
    float n = SAMPLE_TEXTURE2D(_HLPNoise, sampler_HLPNoise, float2(UV.x * Streaks + v * Twist, v * 0.5 + now * Scroll * 0.5)).g;
    float n2 = SAMPLE_TEXTURE2D(_HLPNoise, sampler_HLPNoise, float2(UV.x * Streaks * 2.3 - v * Twist, v * 1.1 + now * Scroll * 0.9)).a;
    float streak = smoothstep(0.42, 0.78, n * 0.55 + n2 * 0.6);
    float ends = smoothstep(0.0, FadeTop, v) * (1.0 - smoothstep(1.0 - FadeFoot, 1.0, v));
    float reach = 1.0 - smoothstep(Grow - 0.08, Grow, v);
    float rag = smoothstep(Dissolve, Dissolve + 0.18, n * 0.7 + n2 * 0.4);
    float sides = FadeSides > 0.0 ? smoothstep(0.0, FadeSides, UV.x) * smoothstep(0.0, FadeSides, 1.0 - UV.x) : 1.0;
    float a = (Body * pow(facing, 1.5) + streak * 0.85 + Rim * pow(1.0 - facing, 3.0)) * ends * reach * rag * sides;
    float hot = pow(facing, 4.0) * 0.8 + streak * 0.35;
    Color = lerp(Tint.rgb, Core.rgb, saturate(hot)) * Intensity;
    A = saturate(a) * Alpha;
}
#endif
