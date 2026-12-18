// Nature's Light, Shader Graph side (VFX Graph outputs): a ground of Hazard Ground, the same code as the Ground
// shader (NLPGround.hlsl), its uniforms as statics filled from the function's inputs. Premultiplied.
#ifndef NLPSG_GROUND
#define NLPSG_GROUND
#define NLP_NOISE(uv) SAMPLE_TEXTURE2D(_NLPNoise, sampler_NLPNoise, uv)
static float now, detail, pale, marks;
static float2 clock;
static float4 shape, style, c_core, c_body, c_accent, c_dark;
#include "NLPGround.hlsl"
void NLPGround_float(float2 UV, float4 Shape, float4 Style, float4 CCore, float4 CBody, float4 CAccent, float4 CDark,
                     float Age, float Life, float TimeOffset, float Detail, float Fade, float Pad, float Lead, out float3 Color, out float A)
{
    shape = Shape; style = Style; c_core = CCore; c_body = CBody; c_accent = CAccent; c_dark = CDark;
    detail = Detail; pale = 0.0; marks = 1.0;
    now = Age + TimeOffset;
    clock = float2(TimeOffset + Pad - Lead, max(Life - Pad, 0.001));   // (born Pad after its particle; a frame ahead: Lead)
    float3 c; float a;
    HGGroundFrag(UV, c, a);
    Color = c * Fade; A = saturate(a) * Fade;
}
#endif
