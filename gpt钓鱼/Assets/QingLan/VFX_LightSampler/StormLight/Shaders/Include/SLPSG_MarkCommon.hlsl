// Storm Light, Shader Graph side: what the mark and its outline share (the uniforms as statics).
#ifndef SLPSG_MARK_COMMON
#define SLPSG_MARK_COMMON
#define SLP_NOISE(uv) SAMPLE_TEXTURE2D(_SLPNoise, sampler_SLPNoise, uv)
static float shape, radius, inner, arc, len, width, progress, flash, strength, contrast, mute, element, look, hush, live, detail, hl_now;
static float2 size, offset, seed;
static float4 holes[4];
static float4 color;
#define SL_TIME hl_now
void SLPMarkSet(float Shape, float Radius, float Inner, float Arc, float Len, float Width, float4 Size, float4 Offset, float4 Colour,
                float Contrast, float Mute, float Strength, float Now)
{
    shape = Shape; radius = Radius; inner = Inner; arc = Arc; len = Len; width = Width; size = Size.xy; offset = Offset.xy;
    color = Colour; contrast = Contrast; mute = Mute; strength = Strength; hl_now = Now;
    for (int i = 0; i < 4; i++) holes[i] = 0;
}
#endif
