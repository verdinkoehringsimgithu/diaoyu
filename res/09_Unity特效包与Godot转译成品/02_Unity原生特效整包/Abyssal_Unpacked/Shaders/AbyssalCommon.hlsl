// ============================================================================
//  ABYSSAL — Deep-Sea Atmosphere Shaders for Unity 6 URP
//  AbyssalCommon.hlsl : shared, dependency-free math (noise, caustics,
//  absorption fog, god rays, bioluminescence, particle profile).
//
//  Every function here is pure math with no texture lookups, so the whole
//  pack ships without a single texture dependency.
//  Include AFTER "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl".
// ============================================================================
#ifndef ABYSSAL_COMMON_INCLUDED
#define ABYSSAL_COMMON_INCLUDED

#define ABYSSAL_TAU 6.28318530718

// ---------------------------------------------------------------------------
// Hashes and value noise (cheap, stable across platforms; float precision)
// ---------------------------------------------------------------------------
float Abyssal_Hash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float2 Abyssal_Hash22(float2 p)
{
    float n = Abyssal_Hash21(p);
    return float2(n, Abyssal_Hash21(p + n + 17.17));
}

float Abyssal_Noise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = Abyssal_Hash21(i);
    float b = Abyssal_Hash21(i + float2(1, 0));
    float c = Abyssal_Hash21(i + float2(0, 1));
    float d = Abyssal_Hash21(i + float2(1, 1));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

// 4-octave fractal noise in [0..~0.94]
float Abyssal_Fbm(float2 p)
{
    float s = 0.0;
    float a = 0.5;
    [unroll] for (int i = 0; i < 4; i++)
    {
        s += a * Abyssal_Noise(p);
        p = p * 2.03 + float2(1.7, 9.2);
        a *= 0.5;
    }
    return s;
}

// ---------------------------------------------------------------------------
// Caustics: two animated Voronoi edge layers (F2 - F1), domain-warped.
// Cost: 2 x 9 cell evaluations per channel. RGB version = 3 calls.
// ---------------------------------------------------------------------------
float Abyssal_VoronoiEdge(float2 p, float t)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float f1 = 8.0;
    float f2 = 8.0;
    [unroll] for (int y = -1; y <= 1; y++)
    {
        [unroll] for (int x = -1; x <= 1; x++)
        {
            float2 g = float2(x, y);
            float2 o = Abyssal_Hash22(i + g);
            o = 0.5 + 0.42 * sin(t + ABYSSAL_TAU * o);
            float d = length(g + o - f);
            if (d < f1) { f2 = f1; f1 = d; }
            else if (d < f2) { f2 = d; }
        }
    }
    return f2 - f1;
}

float Abyssal_Caustic(float2 p, float t)
{
    float2 w = float2(Abyssal_Noise(p * 0.6 + t * 0.07), Abyssal_Noise(p * 0.6 - t * 0.07 + 5.2)) - 0.5;
    p += w * 0.9;
    float a = Abyssal_VoronoiEdge(p, t);
    float b = Abyssal_VoronoiEdge(p * 1.43 + float2(3.1, 1.7), t * 1.27 + 1.3);
    float la = exp(-a * 9.0);
    float lb = exp(-b * 11.0);
    return la * 0.65 + lb * 0.55 + la * lb * 1.6;
}

// Chromatic (dispersion) caustics. chroma = UV offset between R/G/B samples.
float3 Abyssal_CausticRGB(float2 p, float t, float chroma)
{
    [branch] if (chroma <= 1e-4)            // uniform branch: 1 sample instead of 3
        return Abyssal_Caustic(p, t).xxx;
    float2 o = float2(chroma, chroma * 0.6);
    return float3(Abyssal_Caustic(p + o, t), Abyssal_Caustic(p, t), Abyssal_Caustic(p - o, t));
}

// Caustic UV: world XZ projected along the light direction so the pattern
// slides correctly over slopes and vertical surfaces.
float2 Abyssal_CausticUV(float3 positionWS, float3 lightDirWS, float scale)
{
    float ly = max(lightDirWS.y, 0.15);
    return (positionWS.xz - lightDirWS.xz / ly * positionWS.y) * scale;
}

// ---------------------------------------------------------------------------
// God rays radiating from the sun direction (view-direction based, no march).
// Sampled on a circle -> no atan seam.
// ---------------------------------------------------------------------------
float Abyssal_GodRays(float3 viewDirWS, float3 sunDirWS, float scale, float t)
{
    float3 refAxis = abs(sunDirWS.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0);
    float3 u = normalize(cross(refAxis, sunDirWS));
    float3 v = cross(sunDirWS, u);
    float ang = atan2(dot(viewDirWS, v), dot(viewDirWS, u));
    float2 c = float2(cos(ang), sin(ang)) * scale;
    float r = Abyssal_Noise(c + float2(t * 0.11, 0.0)) * Abyssal_Noise(c * 2.3 + float2(4.0, -t * 0.07));
    r = smoothstep(0.08, 0.55, r);
    float facing = dot(viewDirWS, sunDirWS);
    return r * smoothstep(-0.1, 0.85, facing);
}

// ---------------------------------------------------------------------------
// Bioluminescent emission: fresnel rim + travelling bands + heartbeat pulse.
// yLocal = object-space height, phase = per-object random [0..1].
// ---------------------------------------------------------------------------
float3 Abyssal_Biolum(float3 normalWS, float3 viewDirWS, float yLocal, float3 colA, float3 colB,
                      float t, float phase, float rimPower, float bandFreq, float bandSpeed,
                      float pulseSpeed, float rimIntensity, float bandIntensity, float baseIntensity)
{
    float fres = pow(1.0 - abs(dot(normalWS, viewDirWS)), rimPower);
    float band = smoothstep(0.55, 1.0, frac(yLocal * bandFreq - t * bandSpeed + phase));
    float pulse = 0.65 + 0.35 * sin(t * pulseSpeed + phase * ABYSSAL_TAU);
    float3 col = lerp(colA, colB, fres);
    return col * (fres * rimIntensity + band * bandIntensity * (1.0 - fres) + baseIntensity) * pulse;
}

// Per-object random value from the object's world position (SRP-Batcher safe).
float Abyssal_ObjectPhase()
{
    float3 o = float3(UNITY_MATRIX_M[0].w, UNITY_MATRIX_M[1].w, UNITY_MATRIX_M[2].w);
    return Abyssal_Hash21(o.xz * 0.731 + o.y * 0.177);
}

// ---------------------------------------------------------------------------
// Soft particle disc (marine snow). uv01 in [0,1].
// ---------------------------------------------------------------------------
float Abyssal_SnowDisc(float2 uv01, float softness)
{
    float d = length(uv01 * 2.0 - 1.0);
    return pow(saturate(1.0 - d), softness);
}

#endif // ABYSSAL_COMMON_INCLUDED
