using UnityEngine;

namespace CinematicPond
{
    /// <summary>电影调色后期：把主相机画面经过 CinematicPond/CinemaGrade 着色器输出。挂在 Main Camera 上。</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    [AddComponentMenu("CinematicPond/Cinema Post FX")]
    public class CinemaPostFX : MonoBehaviour
    {
        public Shader gradeShader;
        [Range(0.2f, 3f)] public float exposure = 0.98f;
        [Range(0.5f, 2f)] public float contrast = 1.07f;
        [Range(0f, 2f)] public float saturation = 1.03f;
        [Range(0f, 1f)] public float vignette = 0.48f;
        [Range(0f, 0.1f)] public float filmGrain = 0.02f;
        [Range(0f, 0.05f)] public float chromaticAberration = 0.004f;

        Material _mat;

        public Material GradeMaterial
        {
            get
            {
                if (_mat == null && gradeShader != null)
                {
                    _mat = new Material(gradeShader) { hideFlags = HideFlags.HideAndDontSave };
                }
                return _mat;
            }
        }

        void OnDisable()
        {
            if (_mat != null) { DestroyImmediate(_mat); _mat = null; }
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            Material m = GradeMaterial;
            if (m == null) { Graphics.Blit(src, dst); return; }
            m.SetFloat("_Exposure", exposure);
            m.SetFloat("_Contrast", contrast);
            m.SetFloat("_Saturation", saturation);
            m.SetFloat("_Vignette", vignette);
            m.SetFloat("_Grain", filmGrain);
            m.SetFloat("_CA", chromaticAberration);
            Graphics.Blit(src, dst, m);
        }
    }
}
