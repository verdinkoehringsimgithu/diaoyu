// Holy Light, Shader Graph side (VFX Graph outputs): a sprite of light, the same maths as the Glow shader.
#ifndef HLPSG_GLOW
#define HLPSG_GLOW
#include "HLPSprite.hlsl"
void HLPGlow_float(float2 UV, float Kind, float Rays, float RaySharp, float Flat, float4 Tint, float4 Core, float Intensity,
                   float Alpha, float Age, float TimeOffset, float Spin, out float3 Color, out float A)
{
    // (clamped: a quad's uv can run a hair past 0..1, and the streak's pow() of a negative is NaN, drawn black)
    float2 q = clamp(UV * 2.0 - 1.0, -1.0, 1.0);
    if (Flat > 0.5) q.x = -q.x; else q.y = -q.y;
    float2 s = HolySprite((int)round(Kind), q, Rays, RaySharp, (Age + TimeOffset) * Spin);
    Color = lerp(Tint.rgb, Core.rgb, saturate(s.y)) * Intensity;
    A = saturate(s.x) * Alpha;
}
#endif
