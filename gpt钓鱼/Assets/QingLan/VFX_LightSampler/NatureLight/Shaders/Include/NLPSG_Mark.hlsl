// Nature's Light, Shader Graph side (VFX Graph outputs): a mark of Hazard Ground, the same code as the Mark shader.
#ifndef NLPSG_MARK
#define NLPSG_MARK
#include "NLPSG_MarkCommon.hlsl"
#include "NLPMark.hlsl"
void NLPMark_float(float2 UV, float Shape, float Radius, float Inner, float Arc, float Len, float Width, float4 Size, float4 Offset,
                   float4 Seed, float Look, float Element, float Contrast, float Mute, float Hush, float Live, float Detail, float4 Colour,
                   float Progress, float Flash, float Strength, float Age, float TimeOffset, float Fade, float4 Hole0, float4 Hole1, float4 Hole2, float4 Hole3, out float3 Color, out float A)
{
    NLPMarkSet(Shape, Radius, Inner, Arc, Len, Width, Size, Offset, Colour, Contrast, Mute, Strength, Age + TimeOffset);
    holes[0] = Hole0; holes[1] = Hole1; holes[2] = Hole2; holes[3] = Hole3;
    seed = Seed.xy; look = Look; element = Element; hush = Hush; live = Live; detail = Detail; progress = Progress; flash = Flash;
    float3 c; float a;
    HGMarkFrag(UV, c, a);
    Color = c; A = saturate(a) * Fade;
}
#endif
