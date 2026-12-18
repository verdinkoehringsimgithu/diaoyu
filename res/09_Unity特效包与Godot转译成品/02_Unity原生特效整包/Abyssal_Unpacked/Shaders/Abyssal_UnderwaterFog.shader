// ============================================================================
//  ABYSSAL / Underwater Fog  (Unity 6 URP fullscreen pass, Render Graph)
//  Driven by AbyssalUnderwaterFeature (Renderer Feature) + the "Abyssal /
//  Underwater" Volume override. You do not assign this shader manually.
//
//  Per pixel:  scene * T  +  inscatter * (1 - T),   T = exp(-absorption * density * distance)
//  - Per-channel Beer-Lambert absorption (red dies first, like real water)
//  - Inscatter colour blends shallow -> deep by depth below the surface
//  - Sun glow + radial god rays from the main light direction
//  - Skybox pixels use the distance to the water surface (Snell's window)
//  - Optional refraction wobble and vignette
// ============================================================================
Shader "Hidden/Abyssal/Underwater Fog"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "AbyssalUnderwaterFog"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "AbyssalCommon.hlsl"

            // Set every frame by AbyssalUnderwaterFeature from the Volume stack.
            float4 _AbyssalAbsorption;     // rgb = absorption per channel, a = density
            float4 _AbyssalShallowColor;
            float4 _AbyssalDeepColor;
            float4 _AbyssalSunColor;       // rgb, a = glow strength
            float4 _AbyssalShaftColor;     // rgb, a = intensity
            float4 _AbyssalParams0;        // x = surfaceY, y = depthRange, z = sunGlowPower, w = shaftScale
            float4 _AbyssalParams1;        // x = maxDistance, y = distortion, z = vignette, w = intensity (blend)
            float4 _AbyssalSunDirection;   // xyz = override dir, w = 1 use main light

            float3 Abyssal_UnderwaterFog(float3 scene, float dist, float3 ro, float3 rd, float pointY, float t)
            {
                float3 T = exp(-_AbyssalAbsorption.rgb * _AbyssalAbsorption.a * dist);
                float depth = _AbyssalParams0.x - lerp(ro.y, pointY, 0.5);
                float3 inscatter = lerp(_AbyssalShallowColor.rgb, _AbyssalDeepColor.rgb, saturate(depth / max(_AbyssalParams0.y, 1e-3)));
                float3 sunDir = _AbyssalSunDirection.w > 0.5 ? _MainLightPosition.xyz : normalize(_AbyssalSunDirection.xyz);
                inscatter += _AbyssalSunColor.rgb * pow(saturate(dot(rd, sunDir)), _AbyssalParams0.z) * _AbyssalSunColor.a;
                inscatter += _AbyssalShaftColor.rgb * Abyssal_GodRays(rd, sunDir, _AbyssalParams0.w, t) * _AbyssalShaftColor.a;
                return scene * T + inscatter * (1.0 - T);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float t = _Time.y;

                // Refraction wobble (screen space, tiny)
                float2 wob = float2(Abyssal_Noise(uv * 6.0 + t * 0.35), Abyssal_Noise(uv * 6.0 - t * 0.3 + 7.1)) - 0.5;
                float2 suv = uv + wob * _AbyssalParams1.y;

                half3 scene = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, suv).rgb;

                float rawDepth = SampleSceneDepth(suv);
            #if !UNITY_REVERSED_Z
                rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
            #endif
                float3 posWS = ComputeWorldSpacePosition(suv, rawDepth, UNITY_MATRIX_I_VP);
                float3 ro = _WorldSpaceCameraPos;
                float3 toP = posWS - ro;
                float dist = length(toP);
                float3 rd = toP / max(dist, 1e-4);

            #if UNITY_REVERSED_Z
                bool isSky = rawDepth <= 1e-6;
            #else
                bool isSky = rawDepth >= 1.0 - 1e-6;
            #endif
                float maxDist = _AbyssalParams1.x;
                if (isSky)
                    dist = rd.y > 0.0 ? min(maxDist, max(_AbyssalParams0.x - ro.y, 0.0) / rd.y) : maxDist;
                dist = min(dist, maxDist);
                float pointY = ro.y + rd.y * dist;

                float3 col = Abyssal_UnderwaterFog(scene, dist, ro, rd, pointY, t);

                // Vignette
                float2 q = uv;
                float vig = pow(16.0 * q.x * q.y * (1.0 - q.x) * (1.0 - q.y), 0.22);
                col *= lerp(1.0 - _AbyssalParams1.z, 1.0, vig);

                col = lerp(scene, col, _AbyssalParams1.w);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
