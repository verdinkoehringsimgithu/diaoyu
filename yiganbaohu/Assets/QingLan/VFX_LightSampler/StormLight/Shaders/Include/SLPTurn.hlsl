// Shared: an effect's moves and turns are recorded in its own space; _FxQuat (set by the effect's component) is how
// the effect stands in the world, so they follow it when it is turned (aimed, laid along a line).
#ifndef SLP_TURN
#define SLP_TURN
float4 _FxQuat;
float3 FxToWorld(float3 v)
{
    float4 q = dot(_FxQuat, _FxQuat) > 1e-6 ? _FxQuat : float4(0, 0, 0, 1);
    return v + 2.0 * cross(q.xyz, cross(q.xyz, v) + q.w * v);
}
// The radius now over the one it was built with, in the effect's own space ((k, 1, k) for parts spread on the ground,
// k every way for sprites; set by the component; unset, nothing is scaled): parts laid out from a timeline follow it.
float4 _FxScale;
float3 FxScaled(float3 v)
{
    return dot(_FxScale.xyz, _FxScale.xyz) > 1e-6 ? v * _FxScale.xyz : v;
}
#endif
