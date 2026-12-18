using UnityEngine;

namespace CinematicPond
{
    /// <summary>
    /// 水灵小钓客（观众）：落水入场 + 水面漂浮 + 整蛊反应（sway 摇摆 / electric 触电 / cheer 欢呼 / gold 金环 / launch 炸飞）。
    /// 挂在 Characters_Viewers.glb 的实例节点上，由 GiftDirector 统一调度。
    /// </summary>
    public class ViewerActor : MonoBehaviour
    {
        public string viewerName = "观众";
        public bool isMe;
        public Transform head;
        public Transform halo;
        public Renderer waterRing;

        public float swayUntil, electricUntil, cheerUntil, goldUntil;

        float _phase;
        float _dropDelay;
        float _dropT = 1f;
        bool _dropped = true;
        float _launchT = -1f;
        float _launchDur = 1.2f, _launchHeight = 2.6f, _launchTurns = 0.6f, _launchYaw = 0.5f;
        Vector3 _baseScale = Vector3.one;
        Vector3 _home = Vector3.zero;
        float _ringBaseAlpha = 0.5f;
        float _yaw;

        void Awake()
        {
            _phase = Random.value * 6.28f;
            _baseScale = transform.localScale;
            _home = transform.position;                                  // 岸上站位（含岸面高度）
            _yaw = Mathf.Atan2(-_home.x, -_home.z) * Mathf.Rad2Deg;      // 面向塘心（主播方向）
            if (halo != null) halo.gameObject.SetActive(isMe);
            if (waterRing != null) waterRing.gameObject.SetActive(false); // 已上岸，脚下不再需要水环
        }

        public void Configure(string displayName, bool me)
        {
            viewerName = displayName;
            isMe = me;
        }

        /// <summary>从天上掉进鱼塘：delay 秒后开始，约 1 秒落水</summary>
        public void DropIn(float delay = 0f)
        {
            _dropDelay = delay;
            _dropT = 0f;
            _dropped = false;
        }

        public void Sway(float dur) { swayUntil = Mathf.Max(swayUntil, Time.time + dur); }
        public void Electric(float dur) { electricUntil = Mathf.Max(electricUntil, Time.time + dur); }
        public void Cheer(float dur) { cheerUntil = Mathf.Max(cheerUntil, Time.time + dur); }
        public void Gold(float dur) { goldUntil = Mathf.Max(goldUntil, Time.time + dur); }

        public void Launch(float height = 2.6f, float dur = 1.25f, float turns = 1f, float yawTurns = 0.5f)
        {
            _launchT = 0f;
            _launchHeight = height;
            _launchDur = dur;
            _launchTurns = turns;
            _launchYaw = yawTurns;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;
            float dropY = 0f;
            float scale = 1f;

            if (!_dropped)
            {
                if (_dropDelay > 0f) { _dropDelay -= dt; dropY = 10.5f; }
                else
                {
                    _dropT += dt;
                    float p = Mathf.Clamp01(_dropT);
                    dropY = (1f - p * p * p) * 10.5f;
                    scale = 0.88f + 0.12f * p;
                    if (p >= 1f) _dropped = true;
                }
            }

            float y = _home.y + Mathf.Sin(t * 2.0f + _phase) * 0.012f + dropY;
            float rotZ = Mathf.Sin(t * 1.4f + _phase) * 0.035f;
            float rotY = _yaw;

            if (_launchT >= 0f)
            {
                _launchT += dt;
                float k = Mathf.Clamp01(_launchT / _launchDur);
                y += Mathf.Sin(k * Mathf.PI) * _launchHeight;
                rotZ += k * Mathf.PI * 2f * _launchTurns;
                rotY += k * Mathf.PI * 2f * _launchYaw;
                if (_launchT >= _launchDur) _launchT = -1f;
            }

            float xJitter = 0f;
            if (t < electricUntil)
            {
                xJitter = (Random.value - 0.5f) * 0.1f;
                y += (Random.value - 0.5f) * 0.06f;
                rotZ += (Random.value - 0.5f) * 0.3f;
            }
            if (t < swayUntil) rotZ += Mathf.Sin(t * 6.2f + _phase) * 0.2f;
            bool cheering = t < cheerUntil;
            if (cheering)
            {
                y += Mathf.Abs(Mathf.Sin(t * 6.5f + _phase)) * 0.36f;
                rotZ += Mathf.Sin(t * 9f + _phase) * 0.1f;
            }

            transform.position = new Vector3(_home.x + xJitter, y, _home.z);
            transform.rotation = Quaternion.Euler(0f, rotY, rotZ);
            transform.localScale = _baseScale * scale;

            if (head != null) head.localRotation = Quaternion.Euler(0f, 0f, t < swayUntil ? Mathf.Sin(t * 6.2f + _phase) * 0.22f : 0f);
            bool haloOn = isMe || t < goldUntil;
            if (halo != null && halo.gameObject.activeSelf != haloOn) halo.gameObject.SetActive(haloOn);
            if (halo != null && haloOn) halo.Rotate(0f, 0f, 90f * dt, Space.Self);
        }
    }
}
