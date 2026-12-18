using UnityEngine;

namespace CinematicPond
{
    /// <summary>
    /// 环境漂浮物动画：孔明灯（缓慢升空 + 左右摇 + 明暗闪烁）、萤火虫（原地盘旋 + 闪烁）、远岸灯火等。
    /// 挂在背景里的小物件上，只动 localPosition / localScale，开销极小。
    /// </summary>
    public class AmbientFloat : MonoBehaviour
    {
        [Header("漂浮")]
        [Tooltip("横/纵深方向漂移幅度（米）")]
        public Vector3 drift = new Vector3(0.6f, 0f, 0.25f);
        public float driftSpeed = 0.35f;
        [Tooltip("上下浮动幅度（米）")]
        public float bobAmp = 0.25f;
        public float bobSpeed = 0.7f;
        [Tooltip("升空循环：每个周期上升的高度（米），0 = 不升空")]
        public float riseSpan = 0f;
        [Tooltip("升空周期（秒）")]
        public float risePeriod = 46f;

        [Header("闪烁")]
        public float flashAmp = 0.18f;
        public float flashSpeed = 1.4f;

        Vector3 _home;
        Vector3 _baseScale;
        float _phase;
        float _rnd;

        void Awake()
        {
            _home = transform.localPosition;
            _baseScale = transform.localScale;
            _phase = Random.value * 6.283f;
            _rnd = Random.value;
        }

        void Update()
        {
            float t = Time.time + _phase;
            Vector3 p = _home;
            p.x += Mathf.Sin(t * driftSpeed) * drift.x + Mathf.Sin(t * driftSpeed * 2.3f + _rnd * 6f) * drift.x * 0.25f;
            p.z += Mathf.Cos(t * driftSpeed * 0.8f + _rnd * 3f) * drift.z;
            p.y += Mathf.Sin(t * bobSpeed) * bobAmp;
            float s = 1f;
            if (riseSpan > 0f)
            {
                float k = Mathf.Repeat(Time.time / Mathf.Max(1f, risePeriod) + _rnd, 1f);
                p.y += k * riseSpan;
                // 刚升空与快升到顶时略微淡入淡出（用缩放近似）
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 0.12f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - k) / 0.16f));
                s *= 0.25f + 0.75f * fade;
            }
            if (flashAmp > 0f) s *= 1f + Mathf.Sin(t * flashSpeed) * flashAmp * (0.6f + 0.4f * Mathf.Sin(t * flashSpeed * 0.37f + _rnd * 9f));
            transform.localPosition = p;
            transform.localScale = _baseScale * s;
        }
    }
}
