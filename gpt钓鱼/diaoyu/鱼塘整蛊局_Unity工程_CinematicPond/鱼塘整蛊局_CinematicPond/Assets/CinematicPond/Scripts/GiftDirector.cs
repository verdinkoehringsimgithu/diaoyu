using UnityEngine;

namespace CinematicPond
{
    /// <summary>
    /// 礼物总导演：9 款计费 3D 礼物的触发入口。
    /// 负责：计费累计（钻石 / 次数）、选择整蛊对象（主播 / 随机观众）、实例化对应 FX 模型并驱动主播与观众反应、震屏。
    /// 挂在场景里的 "GiftDirector" 物体上；FX 模板由编辑器构建脚本自动填好。
    /// </summary>
    public class GiftDirector : MonoBehaviour
    {
        [System.Serializable]
        public class GiftDef
        {
            public string id;
            public string displayName;
            public string title;
            public string desc;
            public int price;
            public float duration = 4.5f;
            public GameObject fxTemplate;     // Models/FX_<id>.glb 的预制体/模板（置于 FX_Library 下，未激活）
        }

        public GiftDef[] gifts;
        public StreamerController streamer;
        public ViewerActor[] viewers;
        public Transform fxRoot;
        public PondCamera pondCamera;
        public ViewerJoinManager joinManager;   // 弹幕「加入」观众管理器（可空）
        public bool targetRandomViewer = false;

        [Header("计费 HUD（可选 UI 文本）")]
        public UnityEngine.UI.Text diamondsText;
        public UnityEngine.UI.Text giftCountText;
        public UnityEngine.UI.Text bannerText;

        [Header("运行时统计数据")]
        public int diamonds;
        public int giftCount;

        System.Collections.Generic.List<ActiveFx> _active = new System.Collections.Generic.List<ActiveFx>();

        class ActiveFx { public Transform pivot; public float age, dur; public float baseScale; }

        void Awake()
        {
            if (fxRoot == null) fxRoot = transform;
        }

        /// <summary>按礼物 id 触发（wand / pill / mirror / donut / battery / heart / mic / airdrop / jet）</summary>
        public void TriggerGift(string id)
        {
            GiftDef def = null;
            foreach (var g in gifts) if (g != null && g.id == id) { def = g; break; }
            if (def == null) return;

            diamonds += def.price;
            giftCount += 1;
            _toast = "▶ " + def.displayName + " · " + def.title + "（" + def.price + " 钻）";
            _toastUntil = Time.unscaledTime + 2.6f;
            RefreshHud(def);

            // 第一人称下触发礼物：自动切到第三人称展示整蛊效果，礼物结束后自动回到第一人称
            if (pondCamera != null) pondCamera.ForceThirdPerson(def.duration + 0.9f);

            // 礼物整蛊：原本潜在水底的鱼群上浮亮相助阵，礼物结束后自动沉回去
            FishSwimmer.Surprise(def.duration + 0.6f);

            ViewerActor target = PickViewer();
            SpawnFx(def);

            switch (id)
            {
                case "wand":
                    if (streamer) streamer.ApplyGift("wand");
                    break;
                case "pill":
                    if (streamer) streamer.ApplyGift("pill");
                    break;
                case "mirror":
                    if (streamer) streamer.ApplyGift("mirror");
                    break;
                case "donut":
                    if (streamer) streamer.ApplyGift("donut");
                    break;
                case "battery":
                    if (streamer) streamer.ApplyGift("battery");
                    foreach (var v in viewers) if (v != null) v.Electric(3.0f);
                    if (pondCamera) pondCamera.Shake(0.3f, 0.35f);
                    break;
                case "heart":
                    if (streamer) streamer.ApplyGift("heart");
                    foreach (var v in viewers) if (v != null) v.Launch(Random.Range(2.2f, 3.2f), 1.25f, 1f, 0.6f);
                    if (pondCamera) pondCamera.Shake(0.42f, 0.45f);
                    break;
                case "mic":
                    if (streamer) streamer.ApplyGift("mic");
                    foreach (var v in viewers) if (v != null) { v.Sway(3.2f); v.Gold(2.4f); }
                    break;
                case "airdrop":
                    if (target != null) target.Gold(4.0f);
                    foreach (var v in viewers) if (v != null) v.Cheer(3.0f);
                    break;
                case "jet":
                    if (streamer) streamer.ApplyGift("jet");
                    foreach (var v in viewers) if (v != null) { v.Cheer(6.5f); v.Gold(3.2f); }
                    if (pondCamera) pondCamera.Shake(0.45f, 0.5f);
                    break;
            }
        }

        /// <summary>按序号触发（1~9，对应礼物栏快捷键）</summary>
        public void TriggerGiftByIndex(int index1Based)
        {
            if (gifts == null || index1Based < 1 || index1Based > gifts.Length) return;
            TriggerGift(gifts[index1Based - 1].id);
        }

        ViewerActor PickViewer()
        {
            if (viewers == null || viewers.Length == 0) return null;
            if (!targetRandomViewer) return null;
            return viewers[Random.Range(0, viewers.Length)];
        }

        void SpawnFx(GiftDef def)
        {
            if (def.fxTemplate == null) return;
            var go = Instantiate(def.fxTemplate, fxRoot);
            go.name = "FX_" + def.id;
            go.SetActive(true);

            // 以 FX 的包围盒中心为轴心做弹出/消退，避免缩放时绕世界原点漂移
            var pivot = new GameObject("FX_Pivot_" + def.id).transform;
            pivot.SetParent(fxRoot, false);
            Bounds b = CalcBounds(go);
            pivot.position = b.center;
            go.transform.SetParent(pivot, true);

            float popDur = 0.32f;
            _active.Add(new ActiveFx { pivot = pivot, age = 0f, dur = Mathf.Max(def.duration, popDur + 0.5f) });
        }

        static Bounds CalcBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.5f);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        void RefreshHud(GiftDef def)
        {
            if (diamondsText != null) diamondsText.text = diamonds.ToString();
            if (giftCountText != null) giftCountText.text = giftCount.ToString();
            if (bannerText != null && def != null) bannerText.text = def.displayName + " · " + def.title + "（" + def.price + " 钻）";
        }

        string _toast;
        float _toastUntil;
        int _hotkeyFrame = -1;

        /// <summary>快捷键 1–9 触发对应礼物（帧号去重：Update 的 Input 与 OnGUI 的 KeyDown 事件谁先到谁触发，只触发一次）。</summary>
        void FireHotkey(int n)
        {
            if (gifts == null || n < 1 || n > gifts.Length) return;
            if (Time.frameCount == _hotkeyFrame) return;
            _hotkeyFrame = Time.frameCount;
            TriggerGiftByIndex(n);
        }

        void PollGiftHotkeys()
        {
            if (gifts == null || gifts.Length == 0) return;
            for (int i = 0; i < 9 && i < gifts.Length; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) { FireHotkey(i + 1); return; }
            }
        }

        void Update()
        {
            // 试玩：按 J 模拟一条弹幕「加入」（正式接入时由直播弹幕回调调用 ViewerJoinManager.Join(id)）
            if (joinManager != null && joinManager.simulateKey && Input.GetKeyDown(KeyCode.J)) joinManager.JoinRandom();

            // 键盘 1–9 触发 9 款礼物（主键盘 / 小键盘）
            PollGiftHotkeys();

            float dt = Time.deltaTime;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var a = _active[i];
                a.age += dt;
                float k = Mathf.Clamp01(a.age / a.dur);
                float boot = a.age < 0.32f ? EaseOutBack(Mathf.Clamp01(a.age / 0.32f)) : 1f;
                float tail = 1f - Mathf.Clamp01((a.age - (a.dur - 0.4f)) / 0.4f);
                float s = Mathf.Max(0.001f, boot * tail);
                a.pivot.localScale = Vector3.one * s;
                if (a.age >= a.dur)
                {
                    Destroy(a.pivot.gameObject);
                    _active.RemoveAt(i);
                }
            }
        }

        static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            k = Mathf.Clamp01(k) - 1f;
            return 1f + c3 * k * k * k + c1 * k * k;
        }

        GUIStyle _labelStyle, _btnStyle, _viewStyle, _panelStyle, _hintStyle;
        Texture2D _panelTex;

        void EnsureHudStyles()
        {
            if (_btnStyle != null) return;
            _panelTex = new Texture2D(1, 1);
            _panelTex.SetPixel(0, 0, new Color(0.04f, 0.06f, 0.11f, 0.74f));
            _panelTex.Apply();
            _panelStyle = new GUIStyle { normal = { background = _panelTex } };
            _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 27, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.88f, 0.62f) }, alignment = TextAnchor.MiddleLeft };
            _hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 21, normal = { textColor = new Color(0.92f, 0.95f, 1f, 0.92f) }, alignment = TextAnchor.MiddleLeft };
            _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 22, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(16, 10, 6, 6) };
            _viewStyle = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        void OnDestroy()
        {
            if (_panelTex != null) Destroy(_panelTex);
        }

        void OnGUI()
        {
            // 输入框 / 按钮抢焦点时 Update 里的按键可能收不到：OnGUI 的 KeyDown 事件再兜底一次（同一帧去重）
            if (Event.current != null && Event.current.type == EventType.KeyDown)
            {
                KeyCode kc = Event.current.keyCode;
                int n = 0;
                if (kc >= KeyCode.Alpha1 && kc <= KeyCode.Alpha9) n = (int)(kc - KeyCode.Alpha1) + 1;
                else if (kc >= KeyCode.Keypad1 && kc <= KeyCode.Keypad9) n = (int)(kc - KeyCode.Keypad1) + 1;
                if (n > 0) { FireHotkey(n); Event.current.Use(); }
            }

            // 竖屏 9:16（抖音直播默认）与横屏都按 1080 逻辑宽度缩放
            EnsureHudStyles();
            float s = Mathf.Max(0.5f, Screen.width / 1080f);
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float W = 1080f, H = Screen.height / s;

            // 顶部：标题 + 计费 + 观众数
            float topH = joinManager != null ? 148f : 96f;
            GUI.Box(new Rect(0, 0, W, topH), GUIContent.none, _panelStyle);
            GUI.Label(new Rect(28, 10, W - 360, 38), "鱼塘整蛊局 · 暮色山塘", _labelStyle);
            string sub = "本场计费 " + diamonds + " 钻 / " + giftCount + " 次 3D 礼物";
            if (joinManager != null) sub += " · 观众 " + joinManager.JoinedCount + " 人";
            GUI.Label(new Rect(28, 50, W - 360, 34), sub, _hintStyle);

            // 右上角：第一 / 第三人称切换 + 模拟弹幕「加入」
            bool fp = pondCamera != null && pondCamera.IsFirstPerson;
            string vtxt = fp ? "视角：第一人称 [V]" : "视角：第三人称 [V]";
            if (GUI.Button(new Rect(W - 322, 20, 296, 56), vtxt, _viewStyle) && pondCamera != null) pondCamera.ToggleView();
            if (joinManager != null)
            {
                if (GUI.Button(new Rect(W - 322, 84, 296, 50), "＋ 模拟「加入」[J]", _viewStyle)) joinManager.JoinRandom();
            }

            // 底部礼物栏：2 列 × 5 行
            float bw = 500f, bh = 62f, gap = 12f;
            float x0 = (W - (bw * 2f + gap)) * 0.5f;
            float y0 = H - 24f - (bh + gap) * 5f + gap;
            GUI.Box(new Rect(0, y0 - 58, W, (bh + gap) * 5f + 58f + 24f), GUIContent.none, _panelStyle);
            GUI.Label(new Rect(x0, y0 - 48, W - 2f * x0, 34), "礼物触发（点按钮 / 键盘 1-9）", _hintStyle);
            if (gifts != null)
            {
                for (int i = 0; i < gifts.Length; i++)
                {
                    var g = gifts[i];
                    if (g == null) continue;
                    int col = i % 2, row = i / 2;
                    Rect r = new Rect(x0 + col * (bw + gap), y0 + row * (bh + gap), bw, bh);
                    if (GUI.Button(r, (i + 1) + "  " + g.displayName + "  ·  " + g.price + " 钻", _btnStyle))
                        TriggerGift(g.id);
                }
            }
            float hintY = topH + 10f;
            if (fp) GUI.Label(new Rect(28, hintY, W - 56, 34), "第一人称中 · 触发礼物会自动切到第三人称展示整蛊效果", _hintStyle);
            if (joinManager != null && !fp) GUI.Label(new Rect(28, hintY, W - 56, 34), "弹幕发「加入」→ 观众上塘、头顶亮 ID（按 J 模拟）", _hintStyle);

            // 礼物触发回执（键盘 1–9 或点击按钮都会弹出，2.6 秒后消失）
            if (Time.unscaledTime < _toastUntil && !string.IsNullOrEmpty(_toast))
            {
                float a = Mathf.Clamp01((_toastUntil - Time.unscaledTime) / 0.5f);
                var ts = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                ts.normal.textColor = new Color(1f, 0.86f, 0.45f, a);
                float ty = topH + 58f;
                GUI.Label(new Rect(60, ty + 2, W - 120, 50), _toast, new GUIStyle(ts) { normal = { textColor = new Color(0f, 0f, 0f, a * 0.8f) } });
                GUI.Label(new Rect(60, ty, W - 120, 50), _toast, ts);
            }

            GUI.matrix = old;
        }
    }
}
