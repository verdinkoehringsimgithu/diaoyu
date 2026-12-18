using UnityEngine;

namespace CinematicPond
{
    /// <summary>
    /// 鱼塘水面：每帧用镜像相机渲染平面反射到 RT，并把反射矩阵 / 贴图 / 时间喂给 CinematicPond/PondWater 着色器。
    /// 挂在带 MeshRenderer 的水面对象上（内置 Plane 缩放 1.92 → 19.2m 见方，水面高度 waterY=0）。
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Renderer))]
    public class PondWater : MonoBehaviour
    {
        [Header("反射相机")]
        public Camera mainCamera;
        public float waterY = 0f;
        public LayerMask reflectionMask = ~0;
        [Range(0.25f, 1f)] public float reflectionResolution = 0.6f;
        public float clipPlaneOffset = 0.05f;

        [Header("水面外观")]
        public Color deepColor = new Color(0.031f, 0.067f, 0.106f, 1f);
        public Color shallowColor = new Color(0.047f, 0.208f, 0.251f, 1f);
        public Color reflTint = new Color(0.77f, 0.84f, 0.95f, 1f);
        [Range(0f, 1f)] public float opacity = 0.8f;
        [Range(0f, 1f)] public float distortion = 0.4f;
        public float pondRadius = 9.44f;
        public Color sunColor = new Color(1f, 0.77f, 0.56f, 1f);
        public Vector3 sunDirection = new Vector3(0.52f, 0.31f, -0.79f);

        Material _mat;
        Camera _reflCam;
        RenderTexture _rt;

        void OnEnable()
        {
            var r = GetComponent<Renderer>();
            if (r != null) _mat = r.sharedMaterial;
        }

        void OnDisable()
        {
            if (_rt != null) { _rt.Release(); DestroyImmediate(_rt); _rt = null; }
            if (_reflCam != null) { DestroyImmediate(_reflCam.gameObject); _reflCam = null; }
        }

        void LateUpdate()
        {
            UpdateMaterial();
            RenderReflection();
        }

        void UpdateMaterial()
        {
            if (_mat == null) return;
            // Linear 色彩空间：自定义着色器的颜色属性是线性值，sRGB 色值必须 .linear 转换，否则水面会被整体提亮成亮青色
            _mat.SetColor("_DeepColor", deepColor.linear);
            _mat.SetColor("_ShallowColor", shallowColor.linear);
            _mat.SetColor("_ReflTint", reflTint.linear);
            _mat.SetColor("_SunColor", sunColor.linear);
            _mat.SetVector("_SunDir", sunDirection.normalized);
            _mat.SetFloat("_Opacity", opacity);
            _mat.SetFloat("_Distort", distortion);
            _mat.SetFloat("_PondRadius", pondRadius);
            _mat.SetFloat("_PondTime", Application.isPlaying ? Time.time : 0f);
        }

        void RenderReflection()
        {
            if (!mainCamera) mainCamera = Camera.main;
            if (!mainCamera) return;
            if (_mat == null) return;

            int w = Mathf.Max(256, Mathf.RoundToInt(mainCamera.pixelWidth * reflectionResolution));
            int h = Mathf.Max(256, Mathf.RoundToInt(mainCamera.pixelHeight * reflectionResolution));
            if (_rt == null || _rt.width != w || _rt.height != h)
            {
                if (_rt != null) { _rt.Release(); DestroyImmediate(_rt); }
                _rt = new RenderTexture(w, h, 16, RenderTextureFormat.Default)
                {
                    name = "PondReflection", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave
                };
            }

            if (_reflCam == null)
            {
                var go = new GameObject("PondReflectionCamera") { hideFlags = HideFlags.HideAndDontSave };
                _reflCam = go.AddComponent<Camera>();
                _reflCam.enabled = false;
            }

            _reflCam.CopyFrom(mainCamera);
            _reflCam.enabled = false;

            // 镜像主相机：位置/朝向关于 y = waterY 镜像
            Transform mt = mainCamera.transform;
            Vector3 mp = mt.position;
            Vector3 fp = mt.forward;
            Vector3 up = mt.up;
            _reflCam.transform.position = new Vector3(mp.x, 2f * waterY - mp.y, mp.z);
            _reflCam.transform.rotation = Quaternion.LookRotation(new Vector3(fp.x, -fp.y, fp.z), new Vector3(up.x, -up.y, up.z));
            _reflCam.cullingMask = reflectionMask.value & ~(1 << gameObject.layer);

            // 斜裁剪近平面：只保留水面以上的物体进入反射
            Vector3 planePos = new Vector3(0f, waterY, 0f);
            Vector4 plane = CameraSpacePlane(_reflCam, planePos, Vector3.up, 1f);
            _reflCam.projectionMatrix = mainCamera.CalculateObliqueMatrix(plane);

            _reflCam.targetTexture = _rt;
            _reflCam.Render();

            Matrix4x4 bias = Matrix4x4.TRS(new Vector3(0.5f, 0.5f, 0.5f), Quaternion.identity, new Vector3(0.5f, 0.5f, 0.5f));
            Matrix4x4 m = bias * _reflCam.projectionMatrix * _reflCam.worldToCameraMatrix;
            _mat.SetMatrix("_ReflectionMatrix", m);
            _mat.SetTexture("_ReflectionTex", _rt);
            _reflCam.targetTexture = null;
        }

        Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal, float sideSign)
        {
            Vector3 offsetPos = pos + normal * clipPlaneOffset;
            Matrix4x4 m = cam.worldToCameraMatrix;
            Vector3 cpos = m.MultiplyPoint(offsetPos);
            Vector3 cnormal = m.MultiplyVector(normal).normalized * sideSign;
            return new Vector4(cnormal.x, cnormal.y, cnormal.z, -Vector3.Dot(cpos, cnormal));
        }
    }
}
