// Holy Light, Shader Graph side (VFX Graph outputs): a ground of Hazard Ground, the same code as the Ground
// shader (HLPGround.hlsl), its uniforms as statics filled from the function's inputs. Premultiplied.
#ifndef HLPSG_GROUND
#define HLPSG_GROUND
#define HLP_NOISE(uv) SAMPLE_TEXTURE2D(_HLPNoise, sampler_HLPNoise, uv)
static float now, detail, pale, marks;
static float2 clock;
static float4 shape, style, c_core, c_body, c_accent, c_dark;
#include "HLPGround.hlsl"
void HLPGround_float(float2 UV, float4 Shape, float4 Style, float4 CCore, float4 CBody, float4 CAccent, float4 CDark,
                     float Age, float Life, float TimeOffset, float Detail, float Fade, out float3 Color, out float A)
{
    shape = Shape; style = Style; c_core = CCore; c_body = CBody; c_accent = CAccent; c_dark = CDark;
    detail = Detail; pale = 0.0; marks = 1.0;
    now = Age + TimeOffset;
    clock = float2(TimeOffset, max(Life, 0.001));
    float3 c; float a;
    HGGroundFrag(UV, c, a);
    Color = c * Fade; A = saturate(a) * Fade;
}
#endif
