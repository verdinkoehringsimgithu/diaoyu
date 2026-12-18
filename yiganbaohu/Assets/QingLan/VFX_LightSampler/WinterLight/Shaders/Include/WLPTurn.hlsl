// Shared: an effect's moves and turns are recorded in its own space; _FxQuat (set by the effect's component) is how
// the effect stands in the world, so they follow it when it is turned (aimed, laid along a line).
#ifndef WLP_TURN
#define WLP_TURN
float4 _FxQuat;
float3 FxToWorld(float3 v)
{
    float4 q = dot(_FxQuat, _FxQuat) > 1e-6 ? _FxQuat : float4(0, 0, 0, 1);
    return v + 2.0 * cross(q.xyz, cross(q.xyz, v) + q.w * v);
}
// How much bigger the effect's own space is drawn than it was built (set by the effect's component: the scale its
// part's holder has in the world, which its radius gives it; 0: as built). A part laid out by its timeline is placed
// in that space, so the radius moves and sizes it as it does a part made of the Particle System's own particles.
float4 _FxScale;
float3 FxS(float3 v)
{
    return dot(_FxScale.xyz, _FxScale.xyz) > 1e-8 ? v * _FxScale.xyz : v;
}
#endif
