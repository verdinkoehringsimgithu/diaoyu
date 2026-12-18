// Fold adjacent views at their outer banks. Water and sky share a shoreline.
float2 DayView(float3 ray, float shift) {
    float wide = step(1.0,_ScreenParams.x/_ScreenParams.y);
    float yaw = atan2(ray.x,ray.z);
    float u = .5+shift+yaw*lerp(1.2732395,.63661977,wide);
    float pitch = atan2(ray.y,max(.001,length(ray.xz)));
    float v=.169 + (pitch+lerp(.017,.011,wide))*lerp(2.22,2.58,wide);
    return float2(1-abs(frac(.5*u)*2-1),clamp(v,.005,.995));
}
