// Shared by the Unholy Light shaders: the shapes of the sprites (glows, feathers, sparks).
#ifndef ULP_COMMON
#define ULP_COMMON

float UnholyFeather(float2 q)
{
    float y = q.y;
    float bend = 0.12 * (y + 1.0) * (y + 1.0) * 0.25;
    float x = q.x - bend;
    float len = 1.0 - smoothstep(0.85, 1.0, abs(y));
    float width = 0.42 * sin(saturate((y + 0.95) / 1.85) * 3.14159) * lerp(0.15, 1.0, smoothstep(-0.88, -0.55, y));
    float vane = 1.0 - smoothstep(width - 0.05, width, abs(x));
    float barb = 0.75 + 0.25 * sin((y - abs(x) * 0.9) * 70.0);
    float shaft = 1.0 - smoothstep(0.0, 0.035, abs(x));
    return max(vane * barb * 0.7, shaft) * len;
}

// x: how much of the sprite is there (alpha), y: how hot (toward the core colour)
float2 UnholySprite(int kind, float2 uv, float rays, float raySharp, float turn)
{
    float r = length(uv);
    if (kind == 0) return float2(exp(-r * r * 4.5) * (1.0 - smoothstep(0.85, 1.0, r)), exp(-r * r * 18.0));
    if (kind == 1)
    {
        float ang = atan2(uv.y, uv.x) + turn;
        float d = r * abs(sin(ang * rays * 0.5));
        return float2(exp(-d * raySharp) * exp(-r * 2.6) * (1.0 - smoothstep(0.9, 1.0, r)) + exp(-r * r * 10.0) * 0.8, exp(-r * r * 30.0));
    }
    if (kind == 2)
    {
        float a = (exp(-pow((r - 0.78) / 0.07, 2.0)) + 0.15 * exp(-pow((r - 0.78) / 0.25, 2.0))) * (1.0 - smoothstep(0.9, 1.0, r));
        return float2(a, exp(-pow((r - 0.78) / 0.03, 2.0)));
    }
    if (kind == 3)
    {
        float d = min(abs(uv.x), abs(uv.y));
        return float2(exp(-d * 18.0) * exp(-r * 3.5) + exp(-r * r * 30.0), exp(-r * r * 60.0));
    }
    if (kind == 4)
    {
        float hot = (1.0 - smoothstep(0.0, 0.05, abs(uv.x - 0.12 * (uv.y + 1.0) * (uv.y + 1.0) * 0.25))) * 0.6;
        return float2(UnholyFeather(uv) * 0.9, hot);
    }
    if (kind == 5) return float2(exp(-uv.x * uv.x * 14.0) * pow(1.0 - abs(uv.y), 1.5), exp(-uv.x * uv.x * 60.0) * pow(1.0 - abs(uv.y), 3.0));
    float arm = max(exp(-abs(uv.x) * 16.0 / max(1.0 - abs(uv.y), 0.05)) * (1.0 - abs(uv.y)), exp(-abs(uv.y) * 16.0 / max(1.0 - abs(uv.x), 0.05)) * (1.0 - abs(uv.x)));
    return float2(arm + exp(-r * r * 12.0) * 0.6, exp(-r * r * 40.0) + arm * 0.4);
}

#endif
