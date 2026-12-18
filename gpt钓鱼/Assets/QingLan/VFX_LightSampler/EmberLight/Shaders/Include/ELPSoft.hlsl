// Shared: soft depth for a sprite that reaches into the floor (fading where it meets it, not cut off along a
// straight line): the floor is the plane at height floorY (the effect's), so its depth along the view ray is known.
#ifndef ELP_SOFT
#define ELP_SOFT
float SoftFloor(float3 w, float floorY, float soft)
{
    float3 cam = _WorldSpaceCameraPos;
    float3 d = w - cam;
    float t = length(d);
    d /= max(t, 1e-5);
    if (d.y > -1e-4) return 1.0;
    float tFloor = (cam.y - floorY) / -d.y;
    float3 fwd = -UNITY_MATRIX_V[2].xyz;
    return saturate((tFloor - t) * dot(d, fwd) / soft);
}
#endif
