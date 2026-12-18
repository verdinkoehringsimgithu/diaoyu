using UnityEngine;
using System;
using System.Collections.Generic;

namespace QingLan
{
    [Serializable]
    public class LakeGift
    {
        public string title, caption;
        public GameObject model;
        public Color color = Color.white;
        [Min(.1f)] public float seconds = 3;
        [Range(.1f, 3)] public float scale = 1;
        [Range(0, 3)] public float power = 1;
        public AudioClip sound;
    }

    [RequireComponent(typeof(AudioSource))]
    public partial class LakeDirector : MonoBehaviour
    {
        [Header("对局规则")]
        [Min(5)] public float duration = 240;
        [Min(1)] public int goal = 1000;
        [Min(.5f)] public float reelSeconds = 8.5f;
        [Range(.01f, 1)] public float likeBoost = .25f;
        [Range(1, 6)] public float speedBoost = 2;
        [Range(1, 5)] public int bigFish = 2;
        [Range(0, 100)] public int lostFish = 15;
        [Range(0, 5)] public int bonus = 1;

        [Header("镜头与声音")]
        [Range(0, 2)] public float cameraMotion = 1;
        [Range(0, 1)] public float volume = .5f;
        public bool autoPortrait = true, hidePanel;
        public Camera main;
        public Transform portrait;
        public Font font, brush;
        public Texture2D icons, likeIcon;
        public Material lineMaterial, particleMaterial;
        public GameObject carp, boot, koi;
        public LakeActor[] seats;

        [Header("原始演出配置 · 点赞独立，魔法镜使用光环")]
        public LakeGift[] gifts;

        [HideInInspector] public LakeEffects fx;
        public LakeFleet Fleet { get; private set; }

        bool playingTour, finished;
        int strong, shoe, guard, pillStacks, donutStacks, bangTier, fastTier, lastBombBounceIdx;
        float t, fast, spin, bang, bangStart, bangSpan, jet, jetStart, jetSpan, donutSpinAngle, next, toastEnd, shock, camVerticalFollow;
        int nextIndex;
        int[] order = { 7, 6, 4, 2, 3, 0, 1, 5, 8 };
        string nickname = "摸鱼小王", chat = "加入", message;
        Vector3[] widePos, wideFloats, wideScale;
        Quaternion[] wideAngle;
        bool lastVertical;

        readonly float[,] mobile =
        {
            {-2.844f,.934f,2.37f,2.16f},{-2.32f,-26.21f,1.6f,1.193f},{4.3f,-16.3f,-1.43f,1.26f},{-1.92f,-4.25f,-1.72f,.996f},
            {-1.7f,-9.4f,1.82f,1.012f},{-7.44f,-17.1f,1.377f,1.23f},{7.24f,-29.54f,1.81f,1.213f},{-11.3f,-36.8f,1.547f,1.147f},
            {-6,-10,1.5f,.98f},{3,-10,-1.5f,.98f},{-2,-17,1.5f,1.08f},
            {-9.8f,-25,1.5f,1.16f},{2.6f,-24,-1.5f,1.18f},{-6.2f,-27,1.5f,1.15f},
            {-6,-38,1.5f,1.35f},{0,-37,-1.5f,1.35f},{6,-39,-1.5f,1.35f},
            {12,-41,-1.5f,1.4f},{-16,-46,1.5f,1.4f},{-9,-51,1.5f,1.55f},{4,-51,-1.5f,1.55f}
        };

        // 能力药丸：平稳阶梯式明显变大一点点（1.14x -> 1.21x -> ... 封顶 1.42x，绝不忽大忽小）
        float HostBodyScale => strong > 0
            ? (1f + Mathf.Min(0.42f, 0.14f + 0.07f * Mathf.Max(0, pillStacks - 1)))
            : 1f;

        // 能力药丸（尤其组刷 ×5 / ×10）让钓上来的鱼明显变成巨型大鱼！
        public float PillFishScaleBoost => strong <= 0
            ? 1f
            : (pillStacks >= 4 ? 2.25f : pillStacks >= 2 ? 1.78f : 1.42f);

        public void Reframe()
        {
            bool v = Vertical;
            if (lastVertical == v) return;
            for (int i = 0; i < seats.Length; i++)
            {
                var a = seats[i]; float yaw = mobile[i, 2], s = mobile[i, 3];
                var p = a.transform;
                p.position = v ? new Vector3(mobile[i, 0], widePos[i].y, -mobile[i, 1]) : widePos[i];
                if (v)
                {
                    p.localScale = wideScale[i] * (s / a.rig.parent.localScale.x);
                    p.localRotation = Quaternion.Euler(0, -yaw * Mathf.Rad2Deg, 0) * Quaternion.Inverse(a.rig.parent.localRotation);
                    a.hook.position = i == 0 ? new Vector3(1.38f, .06f, 8.75f) : p.position + new Vector3(Mathf.Sin(yaw) * s * 2.05f, .04f, -Mathf.Cos(yaw) * s * 2.15f - .73f);
                }
                else
                {
                    p.localScale = wideScale[i]; p.localRotation = wideAngle[i]; a.hook.position = wideFloats[i];
                }
                a.Anchor();
            }
            lastVertical = v;
        }

        Vector3 home; Quaternion angle; float fov;
        AudioSource audioOut;
        LakeActor host { get { return seats[0]; } }
        public int Count => (Fleet?.Count ?? 0) + 1;
        public bool Touring { get { return playingTour; } }
        public bool Vertical { get { return autoPortrait && main.aspect < 1; } }
        public float Clock { get { return t; } }
        public void Hint(string s, float d = 2.3f) { message = s; toastEnd = t + d; }

        void Start()
        {
            audioOut = GetComponent<AudioSource>();
            home = main.transform.position; angle = main.transform.rotation; fov = main.fieldOfView;
            int authored = seats.Length;
            Array.Resize(ref seats, mobile.GetLength(0));
            for (int i = authored; i < seats.Length; i++)
            {
                var a = seats[i] = Instantiate(seats[1 + (i - 1) % (authored - 1)], seats[1].transform.parent);
                a.gameObject.SetActive(false);
                a.name = "远湖钓位 " + i;
                int row = (i - authored) / 5, col = (i - authored) % 5;
                a.transform.position = new Vector3((col - 2) * (8 + row * 2), .028f, 33 + row * 12);
                foreach (var lamp in a.GetComponentsInChildren<Light>(true)) lamp.enabled = false;
            }
            int n = seats.Length;
            widePos = new Vector3[n]; wideFloats = new Vector3[n]; wideScale = new Vector3[n]; wideAngle = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                var a = seats[i]; a.Prepare(lineMaterial);
                widePos[i] = a.transform.position; wideFloats[i] = a.hook.position;
                wideScale[i] = a.transform.localScale; wideAngle[i] = a.transform.localRotation;
            }
            Fleet = new LakeFleet(seats);
            BuildSpring();
            Reframe();
            fx = gameObject.AddComponent<LakeEffects>(); fx.Setup(this); RestartRound();
        }

        readonly Dictionary<string, float> baitTimes = new Dictionary<string, float>();
        int bait;
        float frenzyEnd;
        bool landing;
        public bool Closing => finished || landing;
        bool Rush => duration - t <= Mathf.Min(45, duration * .2f);
        readonly System.Random haulRolls = new System.Random();
        bool paired, steady;
        int compensation;
        readonly HashSet<string> raiders = new HashSet<string>(StringComparer.Ordinal);

        int Haul()
        {
            int variation = paired ? compensation : haulRolls.Next(-4, 5);
            compensation = -variation; paired = !paired;
            return (Rush ? 43 : t >= duration * .5f ? 35 : 31) + variation;
        }

        void NewCast() { steady = false; raiders.Clear(); }

        public void Steady()
        {
            if (Closing || steady) return;
            if (t < jet || t < drain || t < spin || t < bang) { Hint("先等主播站稳", .8f); return; }
            if (host.progress < .75f) { Hint("收线到 75% 再按空格", .8f); return; }
            steady = true;
            if (fx) fx.PlaySteadyResolve(host.transform.position);
            Hint("稳竿成功 · 本竿防抢，出鱼额外 +8", 1.5f);
        }

        void Contest(string who)
        {
            var v = Fleet.Find(who);
            bool ready = v != null && v.progress >= .7f;
            string result = Fleet.Reel(who, t, fx, carp);
            if (!ready) { Hint(result); return; }
            if (steady || host.progress >= .9f) { Hint(result + " · 主播已稳住"); return; }
            if (host.progress < .35f || raiders.Count >= 2 || !raiders.Add(who)) { Hint(result); return; }
            host.progress -= .06f;
            Hint(who + " 抢鱼 +2 条 · 主播收线回退 6%", 1.6f);
        }

        public string Tide => steady ? "已稳竿  ·  防抢  ·  出鱼 +8" :
            host.progress >= .75f ? "主播按空格稳竿 +8  ·  " + (host.progress >= .9f ? "已防抢" : "还能抢鱼") :
            host.progress >= .35f && raiders.Count < 2 ? "发「提竿」抢鱼  ·  本竿剩 " + (2 - raiders.Count) + " 次  ·  打窝 " + bait + "/3" :
             (Rush ? "末段鱼汛  ×1.5" : "发「打窝」聚鱼  " + bait + "/3")
            + (frenzyEnd > t ? "   ·   鱼群聚集 " + Mathf.CeilToInt(frenzyEnd - t - .0001f) + " 秒" : Rush ? "   ·   打窝 " + bait + "/3" : "   ·   咬钩时发「提竿」");

        void Bait(string who)
        {
            if (who.Length == 0) { Hint("请先输入观众 ID"); return; }
            if (baitTimes.TryGetValue(who, out float ready) && ready > t) { Hint("还需 " + Mathf.CeilToInt(ready - t) + " 秒可再次打窝"); return; }
            if (frenzyEnd > t) { Hint("鱼群已聚集，趁现在提竿！"); return; }
            baitTimes[who] = t + 8;
            if (++bait == 3)
            {
                bait = 0; frenzyEnd = t + 12;
                Hint(who + " 引来了鱼群！全场收线加快 50%", 2.6f);
                fx.Splash(host.Lure, new Color(.34f, .84f, 1), 36);
                fx.PlayBaitBarrage(host.rig.position + Vector3.up * 1.3f, host.Lure);
            }
            else Hint(who + " 撒下鱼饵，还差 " + (3 - bait) + " 次");
        }

        public void RestartRound()
        {
            StopDonut(); NewCast(); paired = false; baitTimes.Clear(); bait = 0; frenzyEnd = 0; landing = false;
            playingTour = finished = false;
            t = fast = spin = bang = bangStart = bangSpan = jet = jetStart = jetSpan = donutSpinAngle = shock = camVerticalFollow = 0;
            strong = shoe = guard = pillStacks = donutStacks = bangTier = fastTier = lastBombBounceIdx = 0;
            hostPancakeY = 1f;
            ResetGifts();
            seats[0].ClearCharredSoot();
            seats[0].ResetForNewRound(0f);
            for (int i = 1; i < seats.Length; i++) seats[i].ResetForNewRound(((i) * 0.381966f) % 0.64f);
            Fleet.Reset();
            if (fx) fx.ClearAll();
            Hint("发「加入」登船，进度变金时发「提竿」", 3.3f);
        }

        public void Tour() { if (landing) return; if (finished) RestartRound(); playingTour = !playingTour; nextIndex = 0; next = t; }

        public void JoinViewer(string id)
        {
            if (Closing || !fx) return;
            id = (id ?? "").Trim();
            if (id.Length == 0) { Hint("请先输入观众 ID"); return; }
            var actor = Fleet.Join(id, t, out bool added);
            Hint(id + (added ? " 已上船" : " 已定位") + " · 共 " + Fleet.Count + " 位钓友");
            if (added) fx.Splash(actor.transform.position, Color.cyan, 36);
        }

        public void Submit(string who, string s)
        {
            if (Closing || !fx) return;
            who = (who ?? "").Trim();
            s = (s ?? "").Trim();
            if (s == "加入" || s == "钓鱼" || s == "")
            {
                JoinViewer(who); return;
            }
            if (s == "打窝") { Bait(who); return; }
            if (s == "提竿" || s == "起竿" || s == "起杆") { Contest(who); return; }
            if (s == "排行" || s == "渔获")
            {
                Fleet.Rank(); var leader = Fleet.Leader(0);
                Hint(leader == null ? "暂无钓友" : "钓友第一  " + leader.id + "  " + leader.caught + " 条"); return;
            }
            if (TryGift(who, s)) return;
            Hint(who + "  " + s);
        }

        void Update()
        {
            if (finished || !fx) return;
            RestoreLake(); RestoreBoats(); Reframe();
            if (landing)
            {
                for (int i = 0; i < seats.Length; i++) if (seats[i].gameObject.activeSelf)
                        seats[i].Pose(t, i, 1f, 0f, false, 0f, 0f, 0f, 1, false, 1f, fx);
                fx.FollowLines();
                if (host.Age >= LakeActor.Cycle) { landing = false; finished = true; fx.ClearAll(); }
                return;
            }
            float dt = Mathf.Min(Time.deltaTime, Mathf.Max(0, duration - t));
            t += dt;
            if (playingTour && t >= next)
            {
                if (nextIndex >= order.Length) playingTour = false;
                else { int k = order[nextIndex++]; SendGift("演示", k, k == 0 ? 1 : GroupSize); next = Mathf.Max(t + ShowLength(k), Mathf.Max(spin, Mathf.Max(jet, drain))) + .25f; }
            }
            ResolveGifts();
            fx.Fast = fast > t;
            fx.Step(t);

            float mirrorShowFade = 0f;
            if (shows[Mirror] != null)
            {
                float mu = shows[Mirror].Phase(t);
                mirrorShowFade = Blend(0f, 0.12f, mu) * Blend(1f, 0.85f, mu);
            }
            bool suppressCurse = (shows[1] != null && shows[1].level >= 2) || (t < bang);
            fx.StepBuffAuras(shoe, strong, pillStacks, guard, mirrorShowFade, fx.Fast, suppressCurse);

            // 推进甜甜圈陀螺旋转积分
            StepDonutSpin(dt);

            if (fast <= t) fastTier = 0;
            // 组刷电池随等级拥有更高超频倍速（单刷 1.25x，×5 组刷 2.0x，×10 组刷 2.85x 叠加 speedBoost！）
            float batteryMul = fast > t ? speedBoost * (fastTier >= 3 ? 2.85f : fastTier == 2 ? 2.00f : 1.25f) : 1f;
            float rate = batteryMul * (Rush ? 1.5f : 1f) * (frenzyEnd > t ? 1.5f : 1f);
            float advance = dt * Mathf.Min(1 / 3f, rate / Mathf.Max(.5f, reelSeconds));
            Fleet.Step(t, advance, dt, fx, carp, boot);

            float bangU = (t < bang && bangSpan > 0.05f) ? Mathf.Clamp01((t - bangStart) / bangSpan) : 0f;
            if (bangU > 0f && bangTier == 2)
            {
                LakeActor.EvaluateBombFlight(bangU, bangTier, out _, out _, out int curBounceIdx);
                if (curBounceIdx > lastBombBounceIdx && curBounceIdx >= 1)
                {
                    lastBombBounceIdx = curBounceIdx;
                    shock = Mathf.Max(shock, 0.85f);
                    fx.SpawnGroundBounceProps(host.transform.position, curBounceIdx);
                }
            }

            float jetU = (t < jet && jetSpan > 0.05f) ? Mathf.Clamp01((t - jetStart) / jetSpan) : 0f;
            float jetPoseFactor = jetU > 0f ? Blend(0f, 0.12f, jetU) * Blend(1f, 0.88f, jetU) : 0f;
            hostPancakeY = EvaluateHostPancakeY();

            for (int i = 0; i < seats.Length; i++)
            {
                var a = seats[i]; if (!a.gameObject.activeSelf) continue;
                bool h = i == 0;
                if (h && t >= jet && t >= spin && t >= drain && t >= bang)
                {
                    a.StepHostProgress(advance, dt, fx.Fast);
                    if (a.progress >= 1 && a.Age >= LakeActor.Cycle)
                    {
                        bool fail = shoe > 0;
                        bool isBig = !fail && (Rush || strong > 0);
                        int add = fail ? 0 : Haul() * (strong > 0 ? bigFish : 1) + (steady ? 8 : 0);
                        NewCast();
                        a.caught += add;
                        a.PullWithResult(fail, isBig);

                        string bestPull = "";
                        if (fail)
                        {
                            fx.Catch(a, boot, false);
                            shoe--;
                        }
                        else
                        {
                            bestPull = fx.CatchGachaStreak(a, strong > 0 ? 5 : 4, isBig, PillFishScaleBoost);
                            if (strong > 0)
                            {
                                strong--;
                                if (strong <= 0) pillStacks = 0;
                            }
                        }
                        Hint(fail ? "黑红厄运发作 · 竟然钓出一只破靴子！" : ("老周连钓出货  +" + add + " 条" + (string.IsNullOrEmpty(bestPull) ? "" : " · 抽中【" + bestPull + "】")), 2.0f);
                    }
                }

                bool donutActive = h && spin > t;
                bool wandPanic = h && shows[1] != null && shows[1].level >= 2 && !donutActive && bangU <= 0f && jetU <= 0f;
                float hoverH = (donutActive && donutLevel < 3) ? DonutHoverHeight() : 0f;
                float spinYaw = (donutActive && donutLevel < 3) ? donutSpinAngle : 0f;
                float squashY = (h && wandPanic && shows[1].level == 3) ? hostPancakeY : 1f;

                a.Pose(
                    t, i,
                    h ? HostBodyScale : 1f,
                    spinYaw,
                    donutActive,
                    hoverH,
                    h ? jetPoseFactor : 0f,
                    h ? bangU : 0f,
                    bangTier,
                    wandPanic,
                    squashY,
                    fx);
            }

            UpdateDonut();
            RunShows();
            SpringStep();
            fx.FollowLines();

            if (host.caught >= goal || t >= duration)
            {
                ClearShows(); StopDonut();
                host.Pose(t, 0, 1f, 0f, false, 0f, 0f, 0f, 1, false, 1f, fx);
                playingTour = false; Fleet.Rank(); landing = host.Age < LakeActor.Cycle; finished = !landing;
                if (finished) fx.ClearAll();
            }
        }

        void LateUpdate()
        {
            if (!fx) return;
            shock *= Mathf.Exp(-6 * Time.deltaTime);
            bool v = Vertical && portrait != null;
            var origin = v ? portrait.position : home;

            // 纯垂直 Y 轴镜头跟随：直接读取炸弹/水柱高度曲线（不绑定旋转翻滚中的角色骨骼，不改镜头旋转，零左右乱晃！）
            float pureVerticalLift = 0f;
            if (t < bang && bangSpan > 0.05f)
            {
                float bU = Mathf.Clamp01((t - bangStart) / bangSpan);
                LakeActor.EvaluateBombFlight(bU, bangTier, out pureVerticalLift, out _, out _);
            }
            else if (t < jet && skyLift <= 0.05f && host != null && host.rig != null)
            {
                pureVerticalLift = Mathf.Max(0f, host.rig.position.y - host.transform.position.y);
            }

            float targetCamLift = pureVerticalLift * 0.80f;
            camVerticalFollow = Mathf.Lerp(camVerticalFollow, targetCamLift, 1f - Mathf.Exp(-9.5f * Time.deltaTime));

            bool verticalTracking = camVerticalFollow > 0.03f || t < bang;
            Vector3 shakeVec = verticalTracking
                ? Vector3.up * (Mathf.Sin(t * 79f) * (.020f * cameraMotion * shock))
                : (Vector3.right * Mathf.Sin(t * 127f) + Vector3.up * Mathf.Sin(t * 79f)) * (.046f * cameraMotion * shock);

            Quaternion baseRot = v ? portrait.rotation : angle;
            main.transform.SetPositionAndRotation(origin + new Vector3(0f, camVerticalFollow, 0f) + shakeVec, baseRot);
            FlightCamera();
            main.fieldOfView = (v ? Mathf.Clamp(2 * Mathf.Rad2Deg * Mathf.Atan(.345f / main.aspect), 58, 93) : fov) * (1 - Mathf.Clamp(fx.zoom * cameraMotion, 0, .25f));
        }

        public string Status
        {
            get
            {
                if (finished) return host.caught >= goal ? "老周挑战成功！" : "捣蛋队获胜！";
                if (landing) return "最后一竿 · 收网";
                if (spin > t) return DonutStatus();
                if (t < bang) return bangTier >= 3 ? "被十连炸成焦炭 · 浑身冒黑烟！" : (bangTier == 2 ? "连环炸飞弹地 · 道具抖一地！" : "被炸上天 · 空中翻滚中！");
                if (showText != null) return showText;
                if (host.Age < LakeActor.Cycle) return t < toastEnd ? message : (host.lastCatchWasBoot ? "乌云淋头 · 垂头丧气中" : "连钓爆奖 · 欢呼展示中");
                if (t < toastEnd) return message;
                if (host.IsHooked) return host.HookedElapsed < .55f ? "中竿！大鱼咬钩！" : (host.FishPulling ? "角力僵持 · 大鱼发力往回拽！" : "往后猛拉 · 正在角力收线！");
                if (frenzyEnd > t) return "鱼群聚集 · 收线加速 50%";
                if (drain > t) return "强力抽水中 · " + Mathf.CeilToInt(drain - t) + " 秒";
                if (fast > t) return "全员雷电超频加速 · " + Mathf.CeilToInt(fast - t) + " 秒";
                return shoe > 0 ? "黑红厄运缠身  剩 " + shoe + " 竿" : strong > 0 ? "巨人神力 (" + HostBodyScale.ToString("0.0") + "x)  剩 " + strong + " 竿" : guard > 0 ? "3D 魔法镜护盾  " + guard + " 层" : host.progress < LakeActor.CastLandProgress ? "蓄力挥竿中" : "浮漂等口 · 静候咬钩";
            }
        }

        LakeHud hud;
        void OnDestroy() { ClearShows(); ReleaseColors(); hud?.Dispose(); }
        void OnGUI()
        {
            if (!fx || !main) return;
            if (hud == null) hud = new LakeHud(this);
            hud.Draw(ref nickname, ref chat, finished);
        }
    }
}
