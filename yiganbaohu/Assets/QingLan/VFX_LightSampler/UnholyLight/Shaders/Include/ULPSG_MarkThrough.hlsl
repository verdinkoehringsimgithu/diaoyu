// Unholy Light, Shader Graph side (VFX Graph outputs): a mark's see-through outline.
#ifndef ULPSG_MARK_THROUGH
#define ULPSG_MARK_THROUGH
#include "ULPSG_MarkCommon.hlsl"
#include "ULPMarkThrough.hlsl"
void ULPMarkThrough_float(float2 UV, float Shape, float Radius, float Inner, float Arc, float Len, float Width, float4 Size, float4 Offset,
                          float Contrast, float Mute, float4 Colour, float Strength, float Age, float TimeOffset, float Fade, float4 Hole0, float4 Hole1, float4 Hole2, float4 Hole3, out float3 Color, out float A)
{
    ULPMarkSet(Shape, Radius, Inner, Arc, Len, Width, Size, Offset, Colour, Contrast, Mute, Strength, Age + TimeOffset);
    holes[0] = Hole0; holes[1] = Hole1; holes[2] = Hole2; holes[3] = Hole3;
    float3 c; float a;
    HGMarkThroughFrag(UV, c, a);
    Color = c; A = saturate(a) * Fade;
}
#endif
