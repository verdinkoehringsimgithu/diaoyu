// Shared: an effect's moves and turns are recorded in its own space; _FxQuat (set by the effect's component) is how
// the effect stands in the world, so they follow it when it is turned (aimed, laid along a line).
#ifndef ALP_TURN
#define ALP_TURN
float4 _FxQuat;
float3 FxToWorld(float3 v)
{
    float4 q = dot(_FxQuat, _FxQuat) > 1e-6 ? _FxQuat : float4(0, 0, 0, 1);
    return v + 2.0 * cross(q.xyz, cross(q.xyz, v) + q.w * v);
}
#endif
