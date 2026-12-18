// ABYSSAL — Deep-Sea Atmosphere Shaders for Unity 6 URP
// Renderer Feature: fullscreen underwater absorption fog + god rays.
// Built on the Unity 6 Render Graph API (RecordRenderGraph).
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

namespace Abyssal
{
    [DisallowMultipleRendererFeature("Abyssal Underwater")]
    public sealed class AbyssalUnderwaterFeature : ScriptableRendererFeature
    {
        [SerializeField] RenderPassEvent m_PassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        [Tooltip("Hidden/Abyssal/Underwater Fog. Keep this assigned so the shader is included in builds.")]
        [SerializeField] Shader m_Shader;

        Material m_Material;
        AbyssalUnderwaterPass m_Pass;

        public override void Create()
        {
#if UNITY_EDITOR
            if (m_Shader == null)
            {
                m_Shader = Shader.Find("Hidden/Abyssal/Underwater Fog");
                if (m_Shader != null) UnityEditor.EditorUtility.SetDirty(this);
            }
#endif
            if (m_Shader != null && m_Material == null)
                m_Material = CoreUtils.CreateEngineMaterial(m_Shader);

            m_Pass = new AbyssalUnderwaterPass { renderPassEvent = m_PassEvent };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (m_Material == null) return;
            var cameraType = renderingData.cameraData.cameraType;
            if (cameraType == CameraType.Preview || cameraType == CameraType.Reflection) return;

            var settings = VolumeManager.instance.stack.GetComponent<AbyssalUnderwater>();
            if (settings == null || !settings.IsActive()) return;

            m_Pass.Setup(m_Material, settings);
            m_Pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(m_Pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(m_Material);
            m_Material = null;
        }

        sealed class AbyssalUnderwaterPass : ScriptableRenderPass
        {
            static readonly int s_Absorption = Shader.PropertyToID("_AbyssalAbsorption");
            static readonly int s_Shallow = Shader.PropertyToID("_AbyssalShallowColor");
            static readonly int s_Deep = Shader.PropertyToID("_AbyssalDeepColor");
            static readonly int s_Sun = Shader.PropertyToID("_AbyssalSunColor");
            static readonly int s_Shaft = Shader.PropertyToID("_AbyssalShaftColor");
            static readonly int s_Params0 = Shader.PropertyToID("_AbyssalParams0");
            static readonly int s_Params1 = Shader.PropertyToID("_AbyssalParams1");
            static readonly int s_SunDir = Shader.PropertyToID("_AbyssalSunDirection");

            Material m_Material;
            AbyssalUnderwater m_Settings;

            class PassData
            {
                public TextureHandle source;
                public Material material;
            }

            public AbyssalUnderwaterPass()
            {
                profilingSampler = new ProfilingSampler("Abyssal Underwater");
                requiresIntermediateTexture = true;
            }

            public void Setup(Material material, AbyssalUnderwater settings)
            {
                m_Material = material;
                m_Settings = settings;
            }

            void PushProperties()
            {
                var s = m_Settings;
                Color a = s.absorption.value;
                m_Material.SetVector(s_Absorption, new Vector4(a.r, a.g, a.b, s.density.value));
                m_Material.SetColor(s_Shallow, s.shallowColor.value);
                m_Material.SetColor(s_Deep, s.deepColor.value);
                Color sun = s.sunColor.value; sun.a = s.sunGlow.value;
                m_Material.SetColor(s_Sun, sun);
                Color shaft = s.shaftColor.value; shaft.a = s.shaftIntensity.value;
                m_Material.SetColor(s_Shaft, shaft);
                m_Material.SetVector(s_Params0, new Vector4(s.surfaceHeight.value, s.depthRange.value, s.sunGlowPower.value, s.shaftScale.value));
                m_Material.SetVector(s_Params1, new Vector4(s.maxDistance.value, s.distortion.value, s.vignette.value, s.intensity.value));
                Vector3 d = s.sunDirection.value.sqrMagnitude > 1e-6f ? s.sunDirection.value.normalized : Vector3.up;
                m_Material.SetVector(s_SunDir, new Vector4(d.x, d.y, d.z, s.useMainLight.value ? 1f : 0f));
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                if (m_Material == null || m_Settings == null) return;

                var resourceData = frameData.Get<UniversalResourceData>();
                var cameraData = frameData.Get<UniversalCameraData>();
                if (resourceData.isActiveTargetBackBuffer) return;

                if (m_Settings.onlyBelowSurface.value &&
                    cameraData.camera.transform.position.y > m_Settings.surfaceHeight.value)
                    return;

                PushProperties();

                TextureHandle source = resourceData.activeColorTexture;
                TextureDesc desc = renderGraph.GetTextureDesc(source);
                desc.name = "_AbyssalUnderwaterColor";
                desc.clearBuffer = false;
                TextureHandle destination = renderGraph.CreateTexture(desc);

                using (var builder = renderGraph.AddRasterRenderPass<PassData>("Abyssal Underwater Fog", out var passData, profilingSampler))
                {
                    passData.source = source;
                    passData.material = m_Material;
                    builder.UseTexture(source, AccessFlags.Read);
                    if (resourceData.cameraDepthTexture.IsValid())
                        builder.UseTexture(resourceData.cameraDepthTexture, AccessFlags.Read);
                    builder.UseAllGlobalTextures(true);
                    builder.SetRenderAttachment(destination, 0, AccessFlags.Write);
                    builder.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
                    {
                        Blitter.BlitTexture(ctx.cmd, (RTHandle)data.source, new Vector4(1f, 1f, 0f, 0f), data.material, 0);
                    });
                }

                resourceData.cameraColor = destination;
            }
        }
    }
}
