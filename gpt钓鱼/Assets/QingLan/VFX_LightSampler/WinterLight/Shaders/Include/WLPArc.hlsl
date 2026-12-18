// Shared by Winter Light/Arc and Winter Light/Stream: a spine drawn out to a ribbon that faces the camera, a hair-thin
// hot thread in a soft glow, never thinner than _MinPx pixels (an arc too fine for the screen gets fainter instead of
// breaking into dots). Same maths as the Godot fx_arc.
#ifndef WLP_ARC
#define WLP_ARC
float4 _Tint, _Core, _Second;
float _Intensity, _MinPx, _Thread, _Halo, _Flicker, _FadeAlong, _Fade;
sampler2D _Noise;
struct arcv2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 a : TEXCOORD1; float4 b : TEXCOORD2; };

// p: a point of the spine and along: the way it runs there (world); side 0 or 1; hw half its width (m).
// Returns the clip position; fine: how much of its width the screen can show (it dims by it).
float4 ArcRibbon(float3 p, float3 along, float side, float hw, out float fine)
{
    // (in view space: the camera looks down -z)
    float3 v = mul(UNITY_MATRIX_V, float4(p, 1.0)).xyz;
    float3 av = mul((float3x3)UNITY_MATRIX_V, along);
    bool flatView = unity_OrthoParams.w > 0.5;
    float3 eye = flatView ? float3(0.0, 0.0, -1.0) : normalize(v);
    float3 s = cross(av, eye);
    float sl = length(s);
    s = sl > 0.00001 ? s / sl : float3(1.0, 0.0, 0.0);
    // (metres a pixel covers at this depth; the projection's y is turned over when drawing into a texture)
    float px = (flatView ? 2.0 : -v.z * 2.0) / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
    float least = _MinPx * 0.5 * px;
    fine = saturate(hw / max(least, 0.000001));
    v += s * max(hw, least) * (side * 2.0 - 1.0);
    return mul(UNITY_MATRIX_P, float4(v, 1.0));
}

// uv: along 0..1, side 0..1, when reached 0..1, fine. a: which colour, its random number, its own alpha, the clock.
// b: grow, tail, the part's alpha.
float4 ArcLook(arcv2f i)
{
    float across = abs(i.uv.y * 2.0 - 1.0);
    float thread = exp(-across * across * 22.0);
    float glow = exp(-across * across * 2.4) * (1.0 - across);
    float reached = 1.0 - smoothstep(i.b.x - 0.06, i.b.x + 0.001, i.uv.z);
    float left = smoothstep(i.b.y - 0.12, i.b.y + 0.001, i.uv.z);
    float f = tex2D(_Noise, float2(i.a.y * 7.3 + i.a.w * 1.9, i.a.y * 3.1)).g;
    float fl = lerp(1.0, smoothstep(0.3, 0.62, f) * 1.3, _Flicker);
    float3 base = lerp(_Tint.rgb, _Second.rgb, saturate(i.a.x));
    float3 col = lerp(base, _Core.rgb, saturate(thread * 0.7)) * _Intensity;
    float al = saturate(thread * _Thread + glow * _Halo) * i.uv.w * reached * left * fl * i.b.z * i.a.z * lerp(1.0, pow(max(1.0 - i.uv.x, 0.0), 1.4), _FadeAlong);
    return float4(col, al * _Fade);
}
#endif
