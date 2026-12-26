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
        [Min(1)] public int goal = 50000;
        [Min(.5f)] public float reelSeconds = 8.5f;
        [Range(1, 6)] public float speedBoost = 2;
        [Range(1, 5)] public int bigFish = 2;
        [Range(0, 10000)] public int lostFish = 1000;
        [Range(0, 5)] public int bonus = 1;

        [Header("镜头")]
        [Range(0, 2)] public float cameraMotion = 1;
        [Header("第一视角")]
        [Range(8, 30)] public float firstPersonYawLimit = 20f;
        [Range(.2f, 4f)] public float mouseYawSensitivity = 1.4f;
        [Header("湖景分层")]
        [Range(0, 2)] public float scenicDepth = 1f;
        [Range(0, 2)] public float cloudSpeed = 1f;
        [Range(0, 2)] public float shoreWind = 1f;
        [Header("声音与画面")]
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

        bool playingTour, finished, roundSettled;
        int strong, shoe, pillStacks, donutStacks, bangTier;
        float t, fast, spin, bang, bangStart, bangSpan, jet, jetStart, jetSpan, donutSpinAngle, next, toastEnd, shock, camVerticalFollow;
        int nextIndex;
        int[] order = { 1, 2, Mirror, 6, 3, 4, 5, GreenWand };
        string nickname = "摸鱼小王", chat = "加入", message;
        Vector3[] widePos, wideFloats, wideScale;
        Quaternion[] wideAngle;
        bool lastVertical;
        float firstPersonYaw;

        readonly float[,] mobile =
        {
            {-2.844f,.934f,2.37f,2.16f},{-2.32f,-26.21f,1.6f,1.193f},{4.3f,-16.3f,-1.43f,1.26f},{-1.92f,-4.25f,-1.72f,.996f},
            {-1.7f,-9.4f,1.82f,1.012f},{-7.44f,-17.1f,1.377f,1.23f},{7.24f,-29.54f,1.81f,1.213f},{-11.3f,-36.8f,1.547f,1.147f},
            {-6,-10,1.5f,.98f},{3,-10,-1.5f,.98f},{-2,-17,1.5f,1.08f},
            {-9.8f,-25,1.5f,1.16f},{2.6f,-24,-1.5f,1.18f},{-6.2f,-27,1.5f,1.15f},
            {-6,-38,1.5f,1.35f},{0,-37,-1.5f,1.35f},{6,-39,-1.5f,1.35f},
            {12,-41,-1.5f,1.4f},{-16,-46,1.5f,1.4f},{-9,-51,1.5f,1.55f},{4,-51,-1.5f,1.55f}
        };

        // 仙女棒越送人越小 (0.80x -> 0.65x -> 0.53x -> 0.43x)，能力药丸越送人越大 (1.24x -> 1.40x -> 1.56x -> 1.72x)！
        float HostBodyScale
        {
            get
            {
                if (strong > 0 || t < goldAuraEnd)
                    return 1f + Mathf.Min(0.78f, 0.24f + 0.14f * Mathf.Max(0, pillStacks - 1));
                if (shoe > 0)
                    return shoe == 1 ? 0.80f : shoe == 2 ? 0.65f : shoe == 3 ? 0.53f : Mathf.Max(0.42f, 0.53f - (shoe - 3) * 0.04f);
                return 1f;
            }
        }

        public float PillFishScaleBoost => (strong > 0 || t < goldAuraEnd)
            ? (pillStacks >= 3 ? 1.95f : 1.55f)
            : 1f;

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
            for(int cell=0;cell<ActiveGiftCount;cell++){ int id=GiftAt(cell); Gift(id).seconds=ShowLength(id); }
            audioOut = GetComponent<AudioSource>();
            InitAudioSystem();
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
            SetupStreamerLighting();
            fx = gameObject.AddComponent<LakeEffects>(); fx.Setup(this); RestartRound();
        }

        void SetupStreamerLighting()
        {
            // 开启高质量柔和实时投影并精确控制亮度区间（不突破 0.73 泛光阈值），让草帽女主播拥有自然通透的晨阳明暗体积感与清晰的木栈道实时投影！
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowDistance = 42f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.45f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.28f, 0.34f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.19f, 0.18f);

            Light sun = RenderSettings.sun;
            if (sun == null)
            {
                foreach (var l in FindObjectsOfType<Light>())
                    if (l.type == LightType.Directional) { sun = l; break; }
            }
            if (sun != null)
            {
                // 左前上方晨阳（约 46° 俯角、-48° 偏航）：女主播左肩与草帽迎光温暖明亮、右侧背阴层次分明，并将完整草帽与持竿身影清晰投射到脚边木栈道甲板上！
                sun.transform.rotation = Quaternion.Euler(46f, -48f, 0f);
                sun.color = new Color(1.0f, 0.95f, 0.86f);
                sun.intensity = 1.16f;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.82f;
                sun.shadowBias = 0.018f;
                sun.shadowNormalBias = 0.22f;
            }

            // 确保木栈道与岸边所有不透明网格开启实时阴影接收
            foreach (var mr in FindObjectsOfType<MeshRenderer>())
            {
                if (mr != null && mr.sharedMaterial != null && mr.sharedMaterial.renderQueue <= 2500)
                    mr.receiveShadows = true;
            }
        }

        readonly Dictionary<string, float> baitTimes = new Dictionary<string, float>();
        int bait;
        float frenzyEnd;
        bool landing;
        public bool Closing => finished || landing;
        bool Halfway => host.caught >= CurrentGoal * .5f;
        bool Rush => host.caught >= CurrentGoal * .8f;
        readonly System.Random haulRolls = new System.Random();
        bool paired, steady;
        int compensation, haulThirds;
        readonly HashSet<string> raiders = new HashSet<string>(StringComparer.Ordinal);

        int Haul()
        {
            int variation = paired ? compensation : haulRolls.Next(-50, 51);
            compensation = -variation; paired = !paired;
            // 2,000 条/分钟，每 8.5 秒收竿。余数每三竿补一条。
            haulThirds = (haulThirds + 1) % 3;
            return 283 + (haulThirds == 0 ? 1 : 0) + variation;
        }

        void NewCast() { steady = false; raiders.Clear(); }

        public int CurseStacks => shoe;
        public int PowerStacks => strong;

        public void Steady()
        {
            if (Closing || steady) return;
            if (Interrupted) return;
            if (host.progress < .75f) return;
            steady = true;
            if (fx) fx.PlaySteadyResolve(host.transform.position);
            PlaySfx(SfxKind.SteadyLock);
            Hint("锁竿防抢！", 1.2f);
        }

        void Contest(string who)
        {
            var v = Fleet.Find(who);
            bool ready = v != null && v.progress >= .7f;
            string result = Fleet.Reel(who, t, fx, carp);
            if (Interrupted || !ready) { Hint(result, 1.2f); return; }
            if (steady || host.progress >= .9f) { Hint(result, 1.3f); return; }
            if (host.progress < .35f || raiders.Count >= 2 || !raiders.Add(who)) { Hint(result, 1.3f); return; }
            if (WaitingStrike || (PlayingFish && fishLeft >= 1f)) { Hint(result); return; }
            if (PlayingFish) fishLeft = Mathf.Min(1f, fishLeft + .06f);
            else if (!WaitingStrike) host.progress -= .06f;
            Fleet.AddPoints(who, 30);
            if (who == "老周") who = host.nickname;
            PlaySfx(SfxKind.StealFish);
            Hint(who + "  抢走 2 条！", 1.4f);
        }

        public string Tide => "";

        void Bait(string who)
        {
            if (who.Length == 0) { Hint("先填昵称再上船！", 1.4f); return; }
            if (baitTimes.TryGetValue(who, out float ready) && ready > t)
            {
                Hint("打窝冷却中，再等 " + Mathf.CeilToInt(ready - t) + " 秒");
                return;
            }
            if (frenzyEnd > t) { Hint("鱼群狂暴中，快抢！", 1.4f); return; }
            baitTimes[who] = t + 8;
            baitCounts.TryGetValue(who,out int uses);
            if (uses<10) { baitCounts[who]=uses+1; Fleet.AddPoints(who,10); }
            if (++bait == 3)
            {
                bait = 0; frenzyEnd = t + 12;
                PlaySfx(SfxKind.BaitFrenzy);
                Hint(who + " 打窝爆塘！全场狂飙！", 2.0f);
                fx.Splash(host.Lure, new Color(.34f, .84f, 1), 36);
                fx.PlayBaitBarrage(host.rig.position + Vector3.up * 1.3f, host.Lure);
            }
            else
            {
                PlaySfx(SfxKind.BaitToss);
                fx.Splash(host.Lure, new Color(.34f, .84f, 1), 12);
                Hint(who + " 打窝成功 " + bait + (uses<10 ? "/3 · 积分 +10" : "/3 · 本局打窝积分已满"), 3f);
            }
        }

        public void RestartRound()
        {
            kickStrength = 0f;
            ResetFight(); ClearPrize(); StopDonut(); NewCast(); paired = false; haulThirds = 0; baitTimes.Clear(); bait = 0; frenzyEnd = 0; landing = false;
            playingTour = finished = roundSettled = false;
            t = fast = spin = bang = bangStart = bangSpan = jet = jetStart = jetSpan = donutSpinAngle = shock = camVerticalFollow = 0;
            strong = shoe = pillStacks = donutStacks = bangTier = 0;
            ResetGifts();
            ResetAudioRoundState();
            seats[0].ClearCharredSoot();
            seats[0].ResetForNewRound(0f);
            hud?.ResetCounters();
            for (int i = 1; i < seats.Length; i++) seats[i].ResetForNewRound(((i) * 0.381966f) % 0.64f);
            Fleet.Reset();
            if (fx) fx.ClearAll();
            message = "";
            toastEnd = 0f;
        }

        public void Tour() { if (landing) return; if (finished) RestartRound(); playingTour = !playingTour; nextIndex = 0; next = t; }

        public void JoinViewer(string id)
        {
            if (Closing || !fx) return;
            id = (id ?? "").Trim();
            if (id.Length == 0) { Hint("先填昵称再上船！", 1.4f); return; }
            var actor = Fleet.Join(id, t, out bool added);
            if (added)
            {
                PlaySfx(SfxKind.ViewerJoinBoat);
                Hint(id + " 登船参战！", 1.4f);
                fx.Splash(actor.transform.position, Color.cyan, 36);
            }
            else Hint(id + " 已在船上，正在自动钓鱼");
        }

        public void Submit(string who, string s)
        {
            if (Closing || !fx) return;
            who = (who ?? "").Trim();
            s = (s ?? "").Trim();
            if (who.Length == 0) { Hint("请先填写昵称"); return; }
            if (s == "") { Hint("请输入弹幕，例如 加入、提竿、打窝"); return; }
            if (s == "加入" || s == "钓鱼" || s == "上船")
            {
                JoinViewer(who); return;
            }
            if (s == "关注") { Follow(who); return; }
            if (s == "点赞") { PlayGift(0, who); if (LikeProgress > 0) Hint("点赞进度 " + LikeProgress + "/" + LikesPerWave); return; }
            if (s == "点赞x300" || s == "点赞×300" || s == "点赞300") { PlayGift(0, who, 300); return; }
            if (s == "打赏") { Hint("请输入礼物名，例如 仙女棒 或 能力药丸", 3f); return; }
            if (s == "打窝") { Bait(who); return; }
            if (s == "提竿" || s == "提杆" || s == "起竿" || s == "起杆") { Contest(who); return; }
            if (s == "排行" || s == "渔获")
            {
                Fleet.Rank(); var leader = Fleet.Leader(0);
                Hint(leader == null ? "暂无钓友" : "钓友第一  " + leader.id + "  " + leader.caught + " 条"); return;
            }
            if (TryGift(who, s)) return;
            Hint(who + " 说：" + s, 3f);
        }

        // Some desktop shortcuts consume the F8 press but still forward its release.
        bool victoryRequested;

        void Update()
        {
            bool win = victoryRequested || Input.GetKeyUp(KeyCode.F8);
            victoryRequested = false;
            if (fx && Fleet != null && Input.GetKeyDown(KeyCode.F9))
                RestartRound();
            else if (fx && Fleet != null && !finished && win)
            {
                host.caught = System.Math.Max(host.caught, CurrentGoal);
                hud?.ResetCounters();
                BeginVictory(skipLanding: true);
            }
            else
                StepRound();
            hud?.TickCounters(Time.deltaTime);
            StepAudioMix(Time.deltaTime);
            if (fx) StepAnglerView();
        }

        void StepRound()
        {
            if (finished || !fx) return;
            RestoreLake(); RestoreBoats(); Reframe();
            if (landing)
            {
                for (int i = 0; i < seats.Length; i++) if (seats[i].gameObject.activeSelf)
                        seats[i].Pose(t, i, 1f, 0f, false, 0f, 0f, 0f, 1, fx);
                fx.FollowLines();
                if (host.Age >= LakeActor.Cycle) FinishVictory();
                return;
            }
            float dt = Time.deltaTime;
            t += dt;
            if (playingTour && waiting.Count==0 && t>=curtain && host.caught < CurrentGoal && t >= next)
            {
                if (nextIndex >= order.Length) playingTour = false;
                else { int k = order[nextIndex++]; SendGift("演示", k); next = Mathf.Max(t + ShowLength(k), Mathf.Max(spin, Mathf.Max(jet, drain))) + .45f; }
            }
            if (host.caught < CurrentGoal) ResolveGifts();
            fx.Fast = fast > t;
            fx.Step(t);

            float mirrorShowFade = ShieldActive ? Mathf.Clamp01(ShieldRemaining / 0.6f) : 0f;
            bool hasGoldAura = strong > 0 || t < goldAuraEnd;
            host.SetVisualBuffState(0, hasGoldAura);
            fx.StepBuffAuras(t < rainUntil, hasGoldAura ? Mathf.Max(1, strong) : 0, pillStacks, ShieldActive ? 2 : 0, mirrorShowFade, fx.Fast, performing==1);

            // 推进甜甜圈河中旋转积分
            StepDonutSpin(dt);

            float batteryMul = fast > t ? speedBoost * 1.85f : 1f;
            float rate = batteryMul * (frenzyEnd > t ? 1.5f : 1f);
            float advance = dt * Mathf.Min(1 / 3f, rate / Mathf.Max(.5f, reelSeconds));
            Fleet.Step(t, advance, dt, fx, carp, boot);

            float spaceU = t < jet && shows[7] != null ? shows[7].Phase(t) : 0f;
            float spacePoseFactor = spaceU > 0f ? Blend(0f, 0.12f, spaceU) * Blend(1f, 0.88f, spaceU) : 0f;


            for (int i = 0; i < seats.Length; i++)
            {
                var a = seats[i]; if (!a.gameObject.activeSelf) continue;
                bool h = i == 0;
                if (h && !Interrupted && host.caught < CurrentGoal)
                {
                    // 校准主播抛竿、鱼挣扎和收鱼动画的完整周期。
                    StepFishing(advance * .883f, dt);
                    if (a.progress >= 1 && a.Age >= LakeActor.Cycle)
                    {
                        bool fail = shoe > 0;
                        bool controlled = PlayingFish;
                        bool king = controlled && pattern == 3;
                        bool isBig = !fail && (Rush || strong > 0 || king);
                        int add = fail ? 0 : (controlled ? ManualHaul() : Haul()) * (strong > 0 ? bigFish : 1) + (steady && !controlled ? 130 : 0);
                        ResetFight();
                        if (AnglerView) BeginPrize(add, king);
                        NewCast();
                        a.caught += add;
                        a.PullWithResult(fail, isBig);
                        if (!fail) KickCamera(isBig ? .48f : .24f);

                        if (fail)
                        {
                            PlaySfx(SfxKind.CatchBoot);
                            fx.Catch(a, boot, false);
                            shoe--;
                        }
                        else
                        {
                            PlaySfx(isBig ? SfxKind.CatchBig : SfxKind.CatchNormal);
                            fx.CatchGachaStreak(a, strong > 0 || king ? 5 : 4, isBig, PillFishScaleBoost);
                            if (strong > 0)
                            {
                                strong--;
                                if (strong <= 0) pillStacks = 0;
                            }
                        }
                    }
                }

                bool donutActive = h && spin-t > 2f;
                if(h)
                {
                    a.GiftPose=performing;
                    a.GiftAge=performing==0 ? 0 : ShowLength(performing)-(curtain-t);
                }
                a.Pose(
                    t, i,
                    h ? HostBodyScale : 1f,
                    0f,
                    donutActive,
                    0f,
                    h ? spacePoseFactor : 0f,
                    0f,
                    1,
                    fx);
            }

            UpdateDonut();
            RunShows();
            SpringStep();
            fx.FollowLines();

            if (host.caught >= CurrentGoal) BeginVictory(skipLanding: false);
        }

        void BeginVictory(bool skipLanding)
        {
            ClearShows(); StopDonut();
            host.Pose(t, 0, 1f, 0f, false, 0f, 0f, 0f, 1, fx);
            playingTour = false;
            Fleet.Rank();
            landing = !skipLanding && host.Age < LakeActor.Cycle;
            if (!landing) FinishVictory();
        }

        void FinishVictory()
        {
            landing = false;
            finished = true;
            if (roundSettled) return;
            roundSettled = true;
            Fleet.SettleRound();
            PlaySfx(SfxKind.RoundVictory);
            fx.ClearAll();
        }

        float kickStart, kickStrength;

        void KickCamera(float strength)
        {
            kickStart = Time.time;
            kickStrength = strength;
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
            if(shows[9]!=null)
            {
                float age=t-shows[9].start;
                float wide=Blend(0,1.3f,age)*Blend(12f,10.8f,age);
                main.transform.position += (main.transform.right*.6f-main.transform.forward*1.7f)*wide;
            }
            main.fieldOfView = (v ? Mathf.Clamp(2 * Mathf.Rad2Deg * Mathf.Atan(.345f / main.aspect), 58, 93) : fov) * (1 - Mathf.Clamp(fx.zoom * cameraMotion, 0, .25f));
            UpdateAnglerView();
            // Apply after both camera modes. A short vertical impulse returns to zero, without lateral drift.
            float kickAge = Time.time - kickStart;
            if (kickAge < .32f && kickStrength > 0 && cameraMotion > 0)
            {
                float decay = 1f - kickAge / .32f;
                float impulse = kickStrength * cameraMotion * decay * decay * Mathf.Sin(64f * kickAge);
                main.transform.position += main.transform.up * (.09f * impulse);
                main.transform.rotation *= Quaternion.Euler(.82f * impulse, 0f, 0f);
            }
            FrameScenery(origin);
            RenderPrize();
        }

        public string Status
        {
            get
            {
                if (finished) return host.nickname + "爆护 胜利！";
                if (t < toastEnd && !string.IsNullOrEmpty(message)) return message;
                return "";
            }
        }

        LakeHud hud;
        void OnDestroy() { DisposeFishing(); ClearShows(); ReleaseColors(); hud?.Dispose(); }
        void OnGUI()
        {
            if (!fx || !main) return;
            var e = Event.current;
            if (e.type == EventType.KeyUp && e.keyCode == KeyCode.F8)
            {
                victoryRequested = !finished;
                e.Use();
                return;
            }
            if (hud == null) hud = new LakeHud(this);
            hud.Draw(ref nickname, ref chat, finished);
        }
    }
}
