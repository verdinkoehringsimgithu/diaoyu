// Shared by Winter Light's parts that are laid out by a texture of their timelines (circles, runes, lightning, streams,
// folded sprites and chips, the lens): one mesh particle holds the part (or many alike), and what each is doing at the
// effect's moment is read from _Lanes: a column a recorded sample, a row a lane group (four numbers). The forge writes
// the texture from the recording, so a scrubbed frame and a played one agree, and many parts need one Particle System.
// The streams every such renderer has: Position, (Normal,) Color, UV, UV2, UV3, UV4, Center, AgePercent,
// InvStartLifetime (TEXCOORD0 = UV and UV2, 1 = UV3 and UV4, 2 = the particle's centre and its age 0..1, 3 = 1 / its life).
#ifndef WLP_LANES
#define WLP_LANES
#include "WLPTurn.hlsl"
sampler2D _Lanes;
float4 _LaneSpan;       // the first sample's moment, seconds a sample, samples, rows
float4 _FxOffset;       // the effect's origin from the particle's centre (the particle stands in the middle of its part's reach)
float4 _Loop;           // a lasting effect: from this moment (x) the timeline runs round every y seconds (0: it does not)
float _TimeOffset;      // the particle's birth on the effect's clock
float _StrikeBuilt;     // the strike moment the timeline was recorded with (0: the effect has none)
float _StrikeNow;       // the strike moment now (set by the effect's component: a longer wind-up stretches what comes before it)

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

// The effect's moment, on the clock the timeline was recorded by, before a lasting effect's loop comes round.
float WLPRawNow(float agePercent, float invLife)
{
    float t = agePercent / max(invLife, 1e-6) + _TimeOffset;
    if (_StrikeBuilt > 0.0 && _StrikeNow > 0.0) t = t < _StrikeNow ? t * _StrikeBuilt / _StrikeNow : _StrikeBuilt + (t - _StrikeNow);
    return t;
}

// The effect's moment, on the clock the timeline was recorded by (a lasting effect's runs round its loop).
float WLPNow(float agePercent, float invLife)
{
    float t = WLPRawNow(agePercent, invLife);
    if (_Loop.y > 0.0 && t > _Loop.x) t = _Loop.x + fmod(t - _Loop.x, _Loop.y);
    return t;
}

float4 WLPLaneAt(float row, float i)
{
    return tex2Dlod(_Lanes, float4((i + 0.5) / max(_LaneSpan.z, 1.0), (row + 0.5) / max(_LaneSpan.w, 1.0), 0, 0));
}

// A lane group at the moment t, between its two samples.
float4 WLPLane(float row, float t)
{
    float n = max(_LaneSpan.z, 2.0);
    float u = clamp((t - _LaneSpan.x) / max(_LaneSpan.y, 1e-5), 0.0, n - 1.0);
    float i0 = floor(u);
    return lerp(WLPLaneAt(row, i0), WLPLaneAt(row, min(i0 + 1.0, n - 1.0)), u - i0);
}

// A lane group that jumps (which throw of lightning shows): its last sample at or before t.
float4 WLPLaneStep(float row, float t)
{
    float n = max(_LaneSpan.z, 2.0);
    return WLPLaneAt(row, floor(clamp((t - _LaneSpan.x) / max(_LaneSpan.y, 1e-5) + 1e-3, 0.0, n - 1.0)));
}

// A point of the effect's own space in the world, for a particle whose centre is centre.
float3 WLPWorld(float3 centre, float3 fx)
{
    return centre + FxToWorld(FxS(fx + _FxOffset.xyz));
}

// (all of a hidden part's corners at one point: nothing is drawn)
#define WLP_NOWHERE float4(0.0, 0.0, -1.0, 1.0)
#endif
