using System.Collections.Generic;
using UnityEngine;

namespace CinematicPond
{
    /// <summary>
    /// 弹幕「加入」观众管理器：
    ///  · 观众发弹幕「加入」→ 调用 Join(昵称)：在岸上空位生成观众、从天上落到站位、头顶显示 ID 名牌；
    ///  · 站位用完（满员）后循环复用最早站位的观众（换 ID 重新入场），可无限加入；
    ///  · 新观众会自动登记到 GiftDirector.viewers，9 款整蛊礼物同样作用到他们身上；
    ///  · 试玩时按 J 键 = 模拟一条「加入」弹幕。
    /// 接入直播弹幕时：解析到「加入」指令 → ViewerJoinManager.Join(观众昵称)。
    /// </summary>
    public class ViewerJoinManager : MonoBehaviour
    {
        [Header("模板与根节点")]
        public ViewerActor template;              // 主模板（兼容旧引用）
        public ViewerActor[] templates;           // 多套外观模板（不同头饰 / 衣色 / 体型，轮流实例化）
        public Transform viewersRoot;             // 新观众挂载父节点
        public Camera cam;
        public GiftDirector giftDirector;
        public ViewerActor[] initialViewers;      // 场景里预置的 9 位观众（占前 9 个站位）

        [Header("站位（世界坐标，岸面高度）")]
        public Vector3[] slots;
        public Vector3 lookCenter = new Vector3(0f, 0.6f, 0f);
        public float viewerScale = 1.32f;

        [Header("头顶 ID 名牌")]
        public float tagHeight = 2.36f;
        public float tagScale = 0.94f;
        [Tooltip("名牌分层间距（米）：同排观众按 3 层错开，避免互相压字")]
        public float tagTierStep = 0.50f;
        [Tooltip("后排（半径大于该值）名牌整体抬高")]
        public float backRowRadius = 12.6f;
        public float backRowLift = 1.10f;

        [Header("试玩模拟")]
        public bool simulateKey = true;

        readonly Dictionary<int, ViewerActor> _slotViewer = new Dictionary<int, ViewerActor>();
        readonly Dictionary<ViewerActor, NameTag> _tags = new Dictionary<ViewerActor, NameTag>();
        bool _inited;
        int _cursor;
        int _seq;

        void Awake() { EnsureInit(); }

        /// <summary>登记预置观众占用的前 N 个站位（Awake 自动调用；编辑器预览脚本也会手动调用）</summary>
        public void EnsureInit()
        {
            if (_inited) return;
            _inited = true;
            if (viewersRoot == null) viewersRoot = transform;
            if (cam == null) cam = Camera.main;
            if (initialViewers != null)
            {
                for (int i = 0; i < initialViewers.Length && slots != null && i < slots.Length; i++)
                    if (initialViewers[i] != null) _slotViewer[i] = initialViewers[i];
                _cursor = initialViewers.Length;
            }
        }

        /// <summary>名牌高度：按站位半径分前后排 + 同排 3 层错开</summary>
        public float TagHeightFor(Vector3 pos, int idx)
        {
            float rr = new Vector2(pos.x, pos.z).magnitude;
            return tagHeight + (rr > backRowRadius ? backRowLift : 0f) + (idx % 3) * tagTierStep;
        }

        /// <summary>当前已加入的观众数（含预置 9 位）</summary>
        public int JoinedCount { get { return _slotViewer.Count; } }

        /// <summary>弹幕「加入」入口：生成/复用一位观众并显示头顶 ID，返回该观众</summary>
        ViewerActor TemplateFor(int idx)
        {
            if (templates != null && templates.Length > 0)
            {
                var t = templates[idx % templates.Length];
                if (t != null) return t;
            }
            return template;
        }

        public ViewerActor Join(string id)
        {
            EnsureInit();
            if (TemplateFor(0) == null || slots == null || slots.Length == 0) return null;
            if (string.IsNullOrEmpty(id)) { _seq++; id = "观众" + _seq; }
            int idx = _cursor % slots.Length;
            _cursor++;
            Vector3 pos = slots[idx];
            Quaternion rot = Quaternion.LookRotation(new Vector3(lookCenter.x, pos.y, lookCenter.z) - pos, Vector3.up);

            ViewerActor va;
            if (_slotViewer.TryGetValue(idx, out va) && va != null)
            {
                // 站位已有人：复用（换 ID、重新入场），可无限加入
                va.transform.position = pos;
                va.transform.rotation = rot;
                va.Configure(id, false);
                va.DropIn(0f);
            }
            else
            {
                ViewerActor tpl = TemplateFor(idx);
                GameObject go = Instantiate(tpl.gameObject, viewersRoot);
                go.name = "SM_Viewer_" + id;
                go.transform.position = pos;
                go.transform.rotation = rot;
                go.transform.localScale = tpl.transform.localScale;   // 模板自带体型微差（已含 viewerScale）
                go.SetActive(true);
                va = go.GetComponent<ViewerActor>();
                if (va == null) va = go.AddComponent<ViewerActor>();
                va.Configure(id, false);
                if (va.waterRing != null) va.waterRing.gameObject.SetActive(false);
                if (va.halo != null) va.halo.gameObject.SetActive(false);
                _slotViewer[idx] = va;

                // 登记到礼物导演：新加入的观众也会被整蛊礼物波及
                if (giftDirector != null)
                {
                    var arr = giftDirector.viewers;
                    if (arr == null) arr = new ViewerActor[0];
                    System.Array.Resize(ref arr, arr.Length + 1);
                    arr[arr.Length - 1] = va;
                    giftDirector.viewers = arr;
                }
            }

            // 名牌：后排整体抬高 + 同排 3 层错开，避免压字；人越多字越小一点
            float h = TagHeightFor(pos, idx);
            NameTag tag;
            if (!_tags.TryGetValue(va, out tag) || tag == null)
            {
                tag = NameTag.Create(transform, va.transform, id, cam, h, tagScale);
                _tags[va] = tag;
            }
            tag.height = h;
            tag.SetText(id);
            RefreshTagScales();
            return va;
        }

        float CountFactor()
        {
            int n = JoinedCount;
            if (n <= 14) return 1f;
            if (n <= 22) return 0.86f;
            if (n <= 34) return 0.74f;
            return 0.64f;
        }

        /// <summary>按当前人数统一刷新所有名牌大小并重新贴合相机</summary>
        public void RefreshTagScales()
        {
            float f = CountFactor();
            foreach (var kv in _tags)
            {
                if (kv.Value == null) continue;
                kv.Value.baseScale = tagScale * f;
                kv.Value.Follow();
            }
        }

        static readonly string[] DemoPool =
        {
            "夜钓阿强", "不空军", "翘嘴爱好者", "电子木鱼", "打窝仙人", "路亚小王子", "塘边老六", "今天必爆护",
            "鱼见愁", "小锦鲤", "空军司令", "竿竿有口", "浮漂不动", "爆护锦鲤", "隔壁老王", "钓到天亮",
            "一杆入魂", "大板鲫", "听风者", "水边散步", "老塘主铁粉", "锦鲤附体", "手竿战神", "野钓达人"
        };

        /// <summary>模拟一条弹幕「加入」：随机昵称（会带序号避免重名）</summary>
        public ViewerActor JoinRandom()
        {
            _seq++;
            string id = DemoPool[Random.Range(0, DemoPool.Length)] + _seq;
            return Join(id);
        }

        void Update()
        {
            if (simulateKey && Input.GetKeyDown(KeyCode.J)) JoinRandom();
        }
    }
}
