// Shared by Ember Light's parts that are laid out by a texture of their timelines (circles, runes, lightning, streams,
// folded sprites and chips, the lens): one mesh particle holds the part (or many alike), and what each is doing at the
// effect's moment is read from _Lanes: a column a recorded sample, a row a lane group (four numbers). The forge writes
// the texture from the recording, so a scrubbed frame and a played one agree, and many parts need one Particle System.
// The streams every such renderer has: Position, (Normal,) Color, UV, UV2, UV3, UV4, Center, AgePercent,
// InvStartLifetime (TEXCOORD0 = UV and UV2, 1 = UV3 and UV4, 2 = the particle's centre and its age 0..1, 3 = 1 / its life).
#ifndef ELP_LANES
#define ELP_LANES
#include "ELPTurn.hlsl"
sampler2D _Lanes;
float4 _LaneSpan;       // the first sample's moment, seconds a sample, samples, rows
float4 _FxOffset;       // the effect's origin from the particle's centre (the particle stands in the middle of its part's reach)
float4 _Loop;           // a lasting effect: from this moment (x) the timeline runs round every y seconds (0: it does not)
float _TimeOffset;      // the particle's birth on the effect's clock
float _StrikeBuilt;     // the strike moment the timeline was recorded with (0: the effect has none)
float _StrikeNow;       // the strike moment now (set by the effect's component: a longer wind-up stretches what comes before it)
float4 _FxScale;        // a radius other than built (set by the effect's component): (k, 1, k) spreads where parts stand; w 1 once set

float3 FxFromWorld(float3 v)
{
    float4 q = dot(_FxQuat, _FxQuat) > 1e-6 ? float4(-_FxQuat.xyz, _FxQuat.w) : float4(0, 0, 0, 1);
    return v + 2.0 * cross(q.xyz, cross(q.xyz, v) + q.w * v);
}

float3 QuatTurn(float4 q, float3 v)
{
    q = dot(q, q) > 1e-6 ? normalize(q) : float4(0, 0, 0, 1);
    return v + 2.0 * cross(q.xyz, cross(q.xyz, v) + q.w * v);
}

// The effect's moment, on the clock the timeline was recorded by.
float ELPNow(float agePercent, float invLife)
{
    float t = agePercent / max(invLife, 1e-6) + _TimeOffset;
    if (_StrikeBuilt > 0.0 && _StrikeNow > 0.0) t = t < _StrikeNow ? t * _StrikeBuilt / _StrikeNow : _StrikeBuilt + (t - _StrikeNow);
    if (_Loop.y > 0.0 && t > _Loop.x) t = _Loop.x + fmod(t - _Loop.x, _Loop.y);
    return t;
}

// The same moment before a lasting effect's loop runs it round (what the loop took off: ELPNowRaw - ELPNow).
float ELPNowRaw(float agePercent, float invLife)
{
    float t = agePercent / max(invLife, 1e-6) + _TimeOffset;
    if (_StrikeBuilt > 0.0 && _StrikeNow > 0.0) t = t < _StrikeNow ? t * _StrikeBuilt / _StrikeNow : _StrikeBuilt + (t - _StrikeNow);
    return t;
}

float4 ELPLaneAt(float row, float i)
{
    return tex2Dlod(_Lanes, float4((i + 0.5) / max(_LaneSpan.z, 1.0), (row + 0.5) / max(_LaneSpan.w, 1.0), 0, 0));
}

// A lane group at the moment t, between its two samples.
float4 ELPLane(float row, float t)
{
    float n = max(_LaneSpan.z, 2.0);
    float u = clamp((t - _LaneSpan.x) / max(_LaneSpan.y, 1e-5), 0.0, n - 1.0);
    float i0 = floor(u);
    return lerp(ELPLaneAt(row, i0), ELPLaneAt(row, min(i0 + 1.0, n - 1.0)), u - i0);
}

// A lane group that jumps (which throw of lightning shows): its last sample at or before t.
float4 ELPLaneStep(float row, float t)
{
    float n = max(_LaneSpan.z, 2.0);
    return ELPLaneAt(row, floor(clamp((t - _LaneSpan.x) / max(_LaneSpan.y, 1e-5) + 1e-3, 0.0, n - 1.0)));
}

// A point of the effect's own space spread by the radius (unchanged until the component sets _FxScale).
float3 ELPScaled(float3 fx)
{
    return _FxScale.w > 0.5 ? fx * _FxScale.xyz : fx;
}

// A point of the effect's own space in the world, for a particle whose centre is centre (the particle stands at the
// effect's origin plus its offset: centre + FxToWorld(_FxOffset) is the origin).
float3 ELPWorld(float3 centre, float3 fx)
{
    return centre + FxToWorld(ELPScaled(fx) + _FxOffset.xyz);
}

// (all of a hidden part's corners at one point: nothing is drawn)
#define ELP_NOWHERE float4(0.0, 0.0, -1.0, 1.0)
#endif
