using UnityEngine;

namespace CinematicPond
{
    /// <summary>
    /// 直播电影机位（抖音弹幕互动版）：
    ///  · 第三人称（默认）：高机位在主播身后俯视，一眼看全整塘（竖屏 9:16 与横屏 16:9 各一套构图）；
    ///  · 第一人称：相机放到主播眼位看向浮漂，隐藏主播本体，由挂在相机下的 FP_Rig（双手 + 鱼竿 + 鱼线）出镜；
    ///  · 按 V 键或点 HUD 按钮切换；触发礼物时自动强制第三人称展示整蛊效果，礼物结束后恢复原视角。
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PondCamera : MonoBehaviour
    {
        [Header("主播锚点（由构建脚本绑定）")]
        public Transform streamerRoot;
        public Vector3 streamerBase = new Vector3(0f, 0.62f, -5.6f);
        [Tooltip("第三人称机位的参照点（以鱼塘中央构图为准，不随主播在栈桥上前后挪动而改变取景）")]
        public Vector3 tpAnchor = new Vector3(0f, 0.62f, -4f);

        [Header("第三人称 · 竖屏 9:16（抖音直播默认）：主播身后高位俯视全景")]
        public Vector3 tpOffsetPortrait = new Vector3(0f, 11.88f, -16.5f);
        public Vector3 tpLookPortrait = new Vector3(0f, -0.30f, 4.8f);
        public float tpFovPortrait = 66f;

        [Header("第三人称 · 横屏 16:9：主播身后高位俯视全景")]
        public Vector3 tpOffsetLandscape = new Vector3(0f, 9.98f, -13.2f);
        public Vector3 tpLookLandscape = new Vector3(0f, -0.37f, 4.8f);
        public float tpFovLandscape = 46f;

        [Header("第一人称 · 主播眼位（相对主播 basePos）")]
        public Vector3 fpEye = new Vector3(0f, 1.84f, 0.30f);
        public Vector3 fpLook = new Vector3(0.06f, -0.06f, 6.5f);
        public float fpFov = 60f;

        [Header("第一人称道具（由构建脚本绑定：双手 + 鱼竿 + 鱼线）")]
        public Transform fpRigRoot;
        public Transform fpRodTip;
        public LineRenderer fpLine;
        public Vector3 fpLineEndOffset = new Vector3(-1.42f, -0.52f, 8.04f);   // 鱼线落水点（相对主播 basePos，≈ 浮漂位置）

        [Header("呼吸漂移 / 鼠标视差 / 震屏")]
        public Vector2 driftAmplitude = new Vector2(0.10f, 0.04f);
        public float driftSpeedX = 0.11f;
        public float driftSpeedY = 0.17f;
        public float parallaxX = 0.22f;
        public float parallaxY = 0.12f;
        public float lookParallax = 0.10f;

        [Header("状态")]
        public bool firstPerson = false;

        Camera _cam;
        float _shake, _shakeT;
        float _forceThirdUntil = -1f;
        Renderer[] _streamerRenderers;
        Vector3 _tpOffset, _tpLook;
        float _tpFov = 46f;
        float _aspect = 16f / 9f;
        bool _hidden;
        Vector3 _rigBasePos;

        public bool IsFirstPerson => firstPerson && Time.time >= _forceThirdUntil;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            float aspect = (Screen.width > 0 && Screen.height > 0) ? Mathf.Max(0.2f, (float)Screen.width / Screen.height) : (16f / 9f);
            if (fpRigRoot != null) _rigBasePos = fpRigRoot.localPosition;
            ApplyAspectPreset(aspect);
            CacheStreamerRenderers();
            ApplyVisibility();
        }

        void OnEnable()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
        }

        void OnDisable()
        {
            if (_hidden) { _hidden = false; SetStreamerHidden(false); }
        }

        /// <summary>按画幅套用第三人称构图：aspect &lt; 1 用竖屏 9:16 机位，否则用横屏机位</summary>
        public void ApplyAspectPreset(float aspect)
        {
            _aspect = Mathf.Max(0.2f, aspect);
            if (_aspect < 1.0f)
            {
                _tpOffset = tpOffsetPortrait; _tpLook = tpLookPortrait; _tpFov = tpFovPortrait;
            }
            else
            {
                _tpOffset = tpOffsetLandscape; _tpLook = tpLookLandscape; _tpFov = tpFovLandscape;
            }
            ApplyStatic();
        }

        /// <summary>立即把相机放到当前视角的静态机位（编辑模式 / 预览渲染也生效）</summary>
        public void ApplyStatic()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            ComputePose(false, out Vector3 pos, out Vector3 look, out float fov);
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
            if (_cam != null) { _cam.fieldOfView = fov; _cam.aspect = _aspect; }
            UpdateFpLine();
        }

        void ComputePose(bool withMotion, out Vector3 pos, out Vector3 look, out float fov)
        {
            Vector3 anchor = streamerBase;
            if (IsFirstPerson)
            {
                pos = anchor + fpEye;
                look = anchor + fpLook;
                fov = fpFov;
            }
            else
            {
                // 第三人称：以鱼塘构图锚点为基准（主播在栈桥上往后挪时取景保持稳定）
                pos = tpAnchor + _tpOffset;
                look = tpAnchor + _tpLook;
                fov = _tpFov;
                // 主播喷气飞行 / 弹跳时，注视点跟着上移，保证主播不飞出画面
                if (streamerRoot != null)
                {
                    float dy = Mathf.Clamp(streamerRoot.position.y - streamerBase.y, 0f, 3.2f);
                    look.y += dy * 0.78f;
                    pos.y += dy * 0.30f;
                }
            }

            if (withMotion)
            {
                float t = Time.time;
                float px = 0f, py = 0f;
                if (Application.isPlaying && Input.touchCount == 0 && Screen.width > 0)
                {
                    px = (Input.mousePosition.x / Screen.width - 0.5f) * 2f;
                    py = (Input.mousePosition.y / Screen.height - 0.5f) * 2f;
                }
                pos += new Vector3(Mathf.Sin(t * driftSpeedX) * driftAmplitude.x + px * parallaxX,
                                   Mathf.Sin(t * driftSpeedY) * driftAmplitude.y + py * parallaxY, 0f);
                look += new Vector3(px * lookParallax, py * lookParallax * 0.5f, 0f);
                if (_shakeT > 0f)
                {
                    _shakeT -= Time.deltaTime;
                    float s = _shake * Mathf.Clamp01(_shakeT / 0.25f + 0.15f);
                    pos += new Vector3((Random.value - 0.5f) * s, (Random.value - 0.5f) * s * 0.7f, 0f);
                    if (_shakeT <= 0f) _shake = 0f;
                }
            }
        }

        public void Shake(float amount, float duration = 0.4f)
        {
            _shake = Mathf.Max(_shake, amount);
            _shakeT = Mathf.Max(_shakeT, duration);
        }

        /// <summary>切换 第一人称 / 第三人称</summary>
        public void ToggleView()
        {
            SetFirstPerson(!IsFirstPerson);
        }

        public void SetFirstPerson(bool on)
        {
            firstPerson = on;
            _forceThirdUntil = -1f;
            ApplyVisibility();
            ApplyStatic();
        }

        /// <summary>强制第三人称展示整蛊效果 seconds 秒，之后自动回到原来的视角</summary>
        public void ForceThirdPerson(float seconds)
        {
            _forceThirdUntil = Mathf.Max(_forceThirdUntil, Time.time + Mathf.Max(0.5f, seconds));
            ApplyVisibility();
        }

        void CacheStreamerRenderers()
        {
            if (streamerRoot == null) return;
            _streamerRenderers = streamerRoot.GetComponentsInChildren<Renderer>(true);
        }

        /// <summary>第一人称时隐藏主播本体（手、鱼竿由 FP_Rig 出镜）；第三人称全部恢复</summary>
        void SetStreamerHidden(bool hide)
        {
            if (_streamerRenderers == null) return;
            foreach (var r in _streamerRenderers)
            {
                if (r == null) continue;
                r.enabled = !hide;
            }
        }

        void ApplyVisibility()
        {
            if (streamerRoot != null)
            {
                if (_streamerRenderers == null) CacheStreamerRenderers();
                _hidden = IsFirstPerson;
                SetStreamerHidden(_hidden);
            }
            if (fpRigRoot != null)
            {
                bool showRig = IsFirstPerson;
                if (fpRigRoot.gameObject.activeSelf != showRig) fpRigRoot.gameObject.SetActive(showRig);
            }
        }

        void UpdateFpLine()
        {
            if (fpLine == null || fpRodTip == null) return;
            fpLine.SetPosition(0, fpRodTip.position);
            fpLine.SetPosition(1, streamerBase + fpLineEndOffset);
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            if (Input.GetKeyDown(KeyCode.V)) ToggleView();
            if (_forceThirdUntil > 0f && Time.time >= _forceThirdUntil) { _forceThirdUntil = -1f; ApplyVisibility(); }

            ComputePose(true, out Vector3 pos, out Vector3 look, out float fov);
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
            if (_cam != null) _cam.fieldOfView = fov;

            if (IsFirstPerson && fpRigRoot != null)
            {
                // 第一人称道具轻微呼吸晃动，更有“人在钓鱼”的感觉
                float t = Time.time;
                fpRigRoot.localPosition = _rigBasePos + new Vector3(Mathf.Sin(t * 0.8f) * 0.006f, Mathf.Sin(t * 1.25f) * 0.005f, 0f);
            }
            UpdateFpLine();
        }
    }
}
