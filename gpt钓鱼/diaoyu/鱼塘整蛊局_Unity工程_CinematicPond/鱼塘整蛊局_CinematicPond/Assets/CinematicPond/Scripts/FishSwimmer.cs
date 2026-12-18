using UnityEngine;

namespace CinematicPond
{
    /// <summary>
    /// 池底鱼群：沿椭圆轨道巡游，带摆尾起伏。挂在 Fish_*.glb 实例上。
    /// 默认潜在水底不渲染（第一人称/第三人称都看不到，不穿帮）；
    /// 礼物触发时调用 Surprise()，整塘鱼上浮亮相几秒再沉回去。
    /// </summary>
    public class FishSwimmer : MonoBehaviour
    {
        public Vector3 center = new Vector3(0f, 0f, 0.6f);
        public float radiusX = 2.2f;
        public float radiusZ = 1.8f;
        public float speed = 0.35f;
        public float yBase = -1.02f;
        public float phase;
        public float wiggle = 4.5f;
        public float length = 1.2f;
        [Tooltip("模型朝向修正（度）。若鱼头朝后，填 180")]
        public float yawOffset = 0f;
        [Tooltip("上浮亮相时的高度（仍在水面之下）")]
        public float revealY = -0.40f;
        [Tooltip("是否默认隐藏，等礼物触发才浮上来")]
        public bool hiddenByDefault = true;

        static float _revealUntil = -1f;

        float _angle;
        Vector3 _lastPos;
        float _curY;
        Renderer[] _rends;
        bool _shown;

        /// <summary>让整塘鱼上浮亮相若干秒。</summary>
        public static void Surprise(float seconds)
        {
            _revealUntil = Mathf.Max(_revealUntil, Time.time + Mathf.Max(0.1f, seconds));
        }

        public static bool Revealing { get { return Time.time < _revealUntil; } }

        void Awake()
        {
            _rends = GetComponentsInChildren<Renderer>(true);
            _curY = yBase;
            _shown = !hiddenByDefault;
            ApplyVisible(_shown);
        }

        void OnEnable()
        {
            _angle = phase;
            length = Mathf.Max(0.3f, length);
            transform.localScale = Vector3.one * length;
            UpdateTransform(0f, true);
        }

        void ApplyVisible(bool v)
        {
            if (_rends == null) return;
            for (int i = 0; i < _rends.Length; i++) if (_rends[i] != null) _rends[i].enabled = v;
        }

        void Update()
        {
            bool show = !hiddenByDefault || Time.time < _revealUntil;
            if (show != _shown) { _shown = show; ApplyVisible(show); }
            float targetY = show ? revealY : yBase;
            _curY = Mathf.MoveTowards(_curY, targetY, Time.deltaTime * 1.15f);
            UpdateTransform(Time.deltaTime, false);
        }

        void UpdateTransform(float dt, bool first)
        {
            _angle += speed * dt;
            Vector3 p = center + new Vector3(Mathf.Sin(_angle) * radiusX, _curY + Mathf.Sin(_angle * 2f + phase) * 0.05f, Mathf.Cos(_angle) * radiusZ);
            if (!first)
            {
                Vector3 d = p - _lastPos;
                if (d.sqrMagnitude > 1e-7f)
                {
                    Quaternion look = Quaternion.LookRotation(d.normalized, Vector3.up) * Quaternion.Euler(0f, yawOffset, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-dt * 6f));
                }
            }
            transform.position = p + Vector3.up * Mathf.Sin(Time.time * wiggle + phase) * 0.012f;
            _lastPos = p;
        }
    }
}
