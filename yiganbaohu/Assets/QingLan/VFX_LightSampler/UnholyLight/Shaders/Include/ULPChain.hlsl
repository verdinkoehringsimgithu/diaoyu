// Shared by Unholy Light/Chain and Chain Dark: sprites strung along a chain from where its particle sits to the far end
// of its mesh, bent as the chain is (it sags, whips about, and its links are flung apart when it bursts).
// The mesh: a quad per sprite, its four corners at the sprite's place on the straight chain; UV the corner, UV2.x its
// place along the chain (0..1), UV2.y + UV3.xy which way it is flung, UV4 its corner's offset (m, toward the camera).
// Custom Data 1: x how far out the chain has reached (0..1), y its sag, z its whip, w where the beat drawn back along it
// is (1 at the target .. 0 at the caster). Custom Data 2 x: seconds since the chain burst (0 before), y: whether a beat
// is on its way (1) or not (0).
// The renderer sends: Position, Color, UV, UV2, UV3, UV4, Center, AgePercent, Custom1.xyzw, Custom2.xy, InvStartLifetime.
#ifndef ULP_CHAIN
#define ULP_CHAIN
#include "ULPSprite.hlsl"

float _Kind, _Intensity, _Rays, _RaySharp, _Spin, _Mode, _TimeOffset, _Fade;
float4 _Tint, _Core;

struct appdata
{
    float4 vertex : POSITION; float4 color : COLOR;
    float4 t0 : TEXCOORD0;      // corner uv, along, fling x
    float4 t1 : TEXCOORD1;      // fling y z, corner offset
    float4 t2 : TEXCOORD2;      // centre, age (0..1)
    float4 t3 : TEXCOORD3;      // out, sag, whip, beat
    float3 t4 : TEXCOORD4;      // since it burst, a beat on its way, 1 / lifetime
};
struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 k : TEXCOORD1; };

float ChainRamp(float x, float a, float b) { return saturate((x - a) / max(b - a, 1e-4)); }
float ChainPulse(float x, float at, float attack, float hold, float release)
{
    if (x < at) return 0.0;
    if (x < at + attack) return ChainRamp(x, at, at + attack);
    if (x < at + attack + hold) return 1.0;
    return 1.0 - ChainRamp(x, at + attack + hold, at + attack + hold + release);
}

// _Mode 0: links (each its place along the chain; flung apart when it bursts; a beat passing lights it up)
//       1: the thread through them (the same, not flung)
//       2: the head, at how far out the chain has reached
//       3: the beat drawn back, where it is (shown only while there is one)
v2f vert (appdata v)
{
    v2f o;
    float3 P = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
    float3 C = mul(unity_ObjectToWorld, float4(v.t2.xyz, 1)).xyz;
    float along = max(v.t0.z, 1e-4);
    float3 D = (P - C) / along;             // the straight chain, from its foot to its far end
    float reach = v.t3.x, sag = v.t3.y, whip = v.t3.z, beat = saturate(v.t3.w), flung = v.t4.x;
    bool beating = v.t4.y > 0.5;
    float age = v.t2.w / max(v.t4.z, 1e-4);
    float s = _Mode < 1.5 ? v.t0.z : (_Mode < 2.5 ? saturate(reach) : beat);
    float L = length(D);
    float3 dir = normalize(float3(D.x, 0, D.z) + float3(1e-6, 0, 0));
    float3 side = float3(dir.z, 0, -dir.x);
    float ph = age * 22.0;
    const float PI = 3.14159265;
    float3 p = C + D * s - float3(0, 0.44 * sag * L * s * (1.0 - s), 0);
    p += side * whip * sin(s * PI * 3.0 - ph) * sin(s * PI) + float3(0, whip * 0.4 * sin(s * PI * 2.0 - ph * 1.3) * sin(s * PI), 0);
    float show = 1.0, glow = 1.0;
    if (_Mode < 0.5)
    {
        if (flung > 0.0) p += float3(v.t0.w, v.t1.x, v.t1.y) * 2.5 * flung + float3(0, -7.0 * flung * flung, 0);
        show = (s <= reach ? 1.0 : 0.0) * (1.0 - ChainRamp(flung, 0.05, 0.32));
        glow = (1.0 + (beating ? 2.5 * exp(-pow((s - beat) / 0.07, 2.0)) : 0.0)) * (1.0 + 1.5 * ChainPulse(flung, 0.0, 0.02, 0.05, 0.2));
    }
    else if (_Mode < 1.5) show = (s <= reach ? 1.0 : 0.0) * 0.8 * (1.0 - ChainRamp(flung, 0.0, 0.12));
    else if (_Mode > 2.5) show = beating ? 1.0 : 0.0;
    float3 right = UNITY_MATRIX_I_V._m00_m10_m20;
    float3 up = UNITY_MATRIX_I_V._m01_m11_m21;
    float3 w = p + (right * v.t1.z + up * v.t1.w) * (show > 0.0 ? 1.0 : 0.0);
    o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
    o.uv = v.t0.xy;
    o.color = v.color;
    o.k = float3(show, glow, _TimeOffset + age);
    return o;
}

// (the sprite's shape: x how much of it is there, y how hot)
float2 ChainShape(v2f i)
{
    float2 q = i.uv * 2.0 - 1.0;
    q.y = -q.y;
    return UnholySprite((int)round(_Kind), q, _Rays, _RaySharp, i.k.z * _Spin);
}
#endif
