using UnityEngine;

namespace CinematicPond
{
    /// <summary>
    /// 主播「老塘主」：待机摇晃 + 收竿钓鱼 + 九种礼物整蛊挂件状态机
    /// （crown 金冠 / afro 爆炸头 / nose 小丑鼻 / donutHead 甜甜圈 / bigHead 大头 / electric 触电 / sing 开唱 / fly 喷气飞行 / hop 弹跳）。
    /// 挂在 World_DuskPond.glb 的 SM_Fisherman 节点上；挂件 Transform 由编辑器构建脚本自动绑定。
    /// </summary>
    public class StreamerController : MonoBehaviour
    {
        public Vector3 basePos = new Vector3(0f, 0.62f, -4.0f);
        public Transform head;
        public Transform body;
        public Transform crownT, afroT, noseT, donutHeadT, jetpackT;

        [Header("状态剩余时间（秒）")]
        public float bigHead, crown, afro, nose, electric, sing, donutHead, fly, hop;
        public float flyDuration = 7.6f;

        [Header("钓鱼")]
        public float catchIntervalMin = 6f;
        public float catchIntervalMax = 12f;
        public string[] catchNames = { "红白锦鲤", "黄金鲤鱼", "胖鲫鱼", "小白条", "一只旧草鞋", "半瓶汽水", "野生大鲤鱼" };
        public System.Action<string> onCatch;

        float _phase;
        float _flyT;
        float _nextCatch;
        float _hopDur = 0.55f;
        float _bobberDip;
        Vector3 _headBase = Vector3.one;

        void Awake()
        {
            _phase = Random.value * 6.28f;
            _nextCatch = Random.Range(catchIntervalMin, catchIntervalMax);
            if (head != null) _headBase = head.localScale;
            ApplyAccessories();
        }

        /// <summary>礼物触发时调用，设置对应整蛊状态</summary>
        public void ApplyGift(string giftId)
        {
            switch (giftId)
            {
                case "wand": crown = Mathf.Max(crown, 4.2f); hop = _hopDur; break;
                case "pill": bigHead = Mathf.Max(bigHead, 4.4f); hop = _hopDur; break;
                case "mirror": afro = Mathf.Max(afro, 5.0f); nose = Mathf.Max(nose, 5.0f); break;
                case "donut": donutHead = Mathf.Max(donutHead, 4.3f); hop = _hopDur; break;
                case "battery": electric = Mathf.Max(electric, 4.2f); break;
                case "heart": hop = _hopDur; break;
                case "mic": sing = Mathf.Max(sing, 5.8f); break;
                case "airdrop": hop = _hopDur; break;
                case "jet": fly = flyDuration; _flyT = 0f; break;
            }
            ApplyAccessories();
        }

        public void ResetAll()
        {
            bigHead = crown = afro = nose = electric = sing = donutHead = fly = hop = 0f;
            _flyT = 0f;
            ApplyAccessories();
        }

        void ApplyAccessories()
        {
            if (crownT != null) crownT.gameObject.SetActive(crown > 0f);
            if (afroT != null) afroT.gameObject.SetActive(afro > 0f);
            if (noseT != null) noseT.gameObject.SetActive(nose > 0f);
            if (donutHeadT != null) donutHeadT.gameObject.SetActive(donutHead > 0f);
            if (jetpackT != null) jetpackT.gameObject.SetActive(fly > 0f);
        }

        static float EaseOutCubic(float k) { k = 1f - Mathf.Clamp01(k); return 1f - k * k * k; }

        void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

            if (bigHead > 0f) bigHead = Mathf.Max(0f, bigHead - dt);
            if (crown > 0f) crown = Mathf.Max(0f, crown - dt);
            if (afro > 0f) afro = Mathf.Max(0f, afro - dt);
            if (nose > 0f) nose = Mathf.Max(0f, nose - dt);
            if (electric > 0f) electric = Mathf.Max(0f, electric - dt);
            if (sing > 0f) sing = Mathf.Max(0f, sing - dt);
            if (donutHead > 0f) donutHead = Mathf.Max(0f, donutHead - dt);
            if (hop > 0f) hop = Mathf.Max(0f, hop - dt);
            if (fly > 0f) fly = Mathf.Max(0f, fly - dt);
            ApplyAccessories();

            // 基础漂浮 + 呼吸
            Vector3 pos = basePos + new Vector3(0f, Mathf.Sin(t * 1.7f + _phase) * 0.035f, 0f);
            float rotZ = Mathf.Sin(t * 1.1f + _phase) * 0.02f;

            if (hop > 0f)
            {
                float k = 1f - Mathf.Clamp01(hop / _hopDur);
                pos.y += Mathf.Sin(k * Mathf.PI) * 0.4f;
            }

            if (fly > 0f)
            {
                _flyT += dt;
                float flyIn = EaseOutCubic(Mathf.Clamp01(_flyT / 0.9f));
                float flyOut = Mathf.Clamp01(fly / 0.9f);
                float ang = _flyT * 1.05f - 0.9f;
                Vector3 target = new Vector3(Mathf.Sin(ang) * 4.3f, 3.45f + Mathf.Sin(_flyT * 2.2f) * 0.45f, 1.5f + Mathf.Cos(ang) * 2.7f);
                pos = Vector3.Lerp(basePos, target, flyIn * flyOut);
                rotZ = Mathf.Sin(_flyT * 2.2f) * 0.12f - 0.1f;
            }
            else _flyT = 0f;

            if (electric > 0f)
            {
                pos.x += (Random.value - 0.5f) * 0.1f;
                pos.y += (Random.value - 0.5f) * 0.06f;
                rotZ += (Random.value - 0.5f) * 0.3f;
            }
            if (sing > 0f) rotZ += Mathf.Sin(t * 5.4f) * 0.1f;

            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.6f) * 0.06f, rotZ);

            // 大头
            if (head != null)
            {
                float s = bigHead > 0f ? 1f + 0.55f * Mathf.Clamp01(bigHead / 0.25f) : 1f;
                head.localScale = Vector3.Lerp(head.localScale, _headBase * s, 1f - Mathf.Exp(-dt * 10f));
                head.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.3f) * 4f + (sing > 0f ? Mathf.Sin(t * 6f) * 6f : 0f), 0f, 0f);
            }
            // 挂件自转
            if (crownT != null && crownT.gameObject.activeSelf) crownT.Rotate(0f, 60f * dt, 0f, Space.World);
            if (afroT != null && afroT.gameObject.activeSelf) afroT.Rotate(0f, 25f * dt, 0f, Space.World);
            if (donutHeadT != null && donutHeadT.gameObject.activeSelf) donutHeadT.Rotate(0f, 0f, 80f * dt, Space.Self);

            // 到点收竿：给个 4 秒咬钩间隔的简化处理
            _nextCatch -= dt;
            if (_nextCatch <= 0f)
            {
                _nextCatch = Random.Range(catchIntervalMin, catchIntervalMax);
                string fish = catchNames[Random.Range(0, catchNames.Length)];
                if (onCatch != null) onCatch(fish);
            }
        }
    }
}
