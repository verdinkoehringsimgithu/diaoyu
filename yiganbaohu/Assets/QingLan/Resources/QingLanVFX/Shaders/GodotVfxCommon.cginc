#ifndef QINGLAN_GODOT_VFX_COMMON_INCLUDED
#define QINGLAN_GODOT_VFX_COMMON_INCLUDED

#include "UnityCG.cginc"

#define GD_PI  3.14159265359
#define GD_TAU 6.28318530718

// GLSL mod(x, y) equivalent (always positive for y > 0, unlike HLSL fmod)
inline float gd_mod(float x, float y)
{
    return x - y * floor(x / max(y, 1e-6));
}

inline float2 gd_mod2(float2 x, float2 y)
{
    return x - y * floor(x / max(y, float2(1e-6, 1e-6)));
}

// Translated from Godot4_Earth_Water_Wind_Spells/fx/shared/common.gdshaderinc
inline float fx_hash(float2 p)
{
    float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
    q += dot(q, float3(q.y, q.z, q.x) + 33.33);
    return frac((q.x + q.y) * q.z);
}

inline float fx_noise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = fx_hash(i);
    float b = fx_hash(i + float2(1.0, 0.0));
    float c = fx_hash(i + float2(0.0, 1.0));
    float d = fx_hash(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

inline float fx_fbm(float2 p)
{
    return fx_noise(p) * 0.5 + fx_noise(p * 2.03 + 17.0) * 0.3 + fx_noise(p * 4.1 + 43.0) * 0.2;
}

// Translated from BinbunVFX blend_util.gdshaderinc & hsl_util.gdshaderinc
inline float gd_overlay(float baseVal, float blendVal)
{
    return (baseVal < 0.5) ? (2.0 * baseVal * blendVal) : (1.0 - 2.0 * (1.0 - baseVal) * (1.0 - blendVal));
}

inline float3 gd_shift_hue(float3 col, float shiftTurns)
{
    float angle = shiftTurns * GD_TAU;
    float s = sin(angle);
    float c = cos(angle);
    float3 k = float3(0.57735, 0.57735, 0.57735);
    return col * c + cross(k, col) * s + k * dot(k, col) * (1.0 - c);
}

// Unpack Shuriken Custom Vertex Stream (UV.xy, AgePercent.z, StableRandomX.w)
// Falls back to _ManualAge when driven on a MeshRenderer (_ManualAge >= 0)
inline float gd_resolve_age(float streamAge, float manualAge)
{
    return (manualAge >= 0.0) ? saturate(manualAge) : saturate(streamAge);
}

#endif
