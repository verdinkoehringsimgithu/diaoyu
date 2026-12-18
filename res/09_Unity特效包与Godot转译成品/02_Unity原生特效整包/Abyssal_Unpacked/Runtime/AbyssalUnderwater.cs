// ABYSSAL — Deep-Sea Atmosphere Shaders for Unity 6 URP
// Volume override that drives the fullscreen underwater pass.
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Abyssal
{
    [Serializable]
    [VolumeComponentMenu("Abyssal/Underwater")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    public sealed class AbyssalUnderwater : VolumeComponent
    {
        [Header("Master")]
        [Tooltip("0 = off. Blends the whole effect in/out (great for surfacing/diving transitions).")]
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, 0f, 1f);
        [Tooltip("Skip the effect while the camera is above the water surface.")]
        public BoolParameter onlyBelowSurface = new BoolParameter(true);
        [Tooltip("World-space Y of the water surface.")]
        public FloatParameter surfaceHeight = new FloatParameter(0f);

        [Header("Absorption")]
        [Tooltip("Overall water thickness. Higher = murkier.")]
        public MinFloatParameter density = new MinFloatParameter(0.12f, 0f);
        [Tooltip("Per-channel absorption. Real water absorbs red fastest, so keep R highest.")]
        public ColorParameter absorption = new ColorParameter(new Color(0.65f, 0.20f, 0.12f), false, false, true);
        [Tooltip("Distance used for the skybox and as an upper clamp (metres).")]
        public MinFloatParameter maxDistance = new MinFloatParameter(70f, 1f);

        [Header("Scattering colour")]
        public ColorParameter shallowColor = new ColorParameter(new Color(0.02f, 0.14f, 0.25f), true, false, true);
        public ColorParameter deepColor = new ColorParameter(new Color(0.002f, 0.012f, 0.035f), true, false, true);
        [Tooltip("Metres below the surface at which the scattering reaches Deep Color.")]
        public MinFloatParameter depthRange = new MinFloatParameter(30f, 0.01f);

        [Header("Sun")]
        public BoolParameter useMainLight = new BoolParameter(true);
        [Tooltip("Direction TO the sun, used when Use Main Light is off.")]
        public Vector3Parameter sunDirection = new Vector3Parameter(new Vector3(0.15f, 1f, 0.55f));
        public ColorParameter sunColor = new ColorParameter(new Color(0.55f, 0.85f, 0.95f), true, false, true);
        public ClampedFloatParameter sunGlow = new ClampedFloatParameter(0.45f, 0f, 4f);
        public ClampedFloatParameter sunGlowPower = new ClampedFloatParameter(18f, 1f, 128f);

        [Header("God rays")]
        public ColorParameter shaftColor = new ColorParameter(new Color(0.30f, 0.62f, 0.72f), true, false, true);
        public ClampedFloatParameter shaftIntensity = new ClampedFloatParameter(0.6f, 0f, 4f);
        [Tooltip("Number/thinness of the rays.")]
        public ClampedFloatParameter shaftScale = new ClampedFloatParameter(7f, 0.5f, 30f);

        [Header("Lens")]
        [Tooltip("Screen-space refraction wobble.")]
        public ClampedFloatParameter distortion = new ClampedFloatParameter(0.002f, 0f, 0.02f);
        public ClampedFloatParameter vignette = new ClampedFloatParameter(0.45f, 0f, 1f);

        public bool IsActive() => active && intensity.value > 0f;
    }
}
