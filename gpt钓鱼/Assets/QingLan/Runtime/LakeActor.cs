using System;
using System.Collections.Generic;
using UnityEngine;

namespace QingLan
{
    public class LakeActor : MonoBehaviour
    {
        public enum ActionState
        {
            Casting,
            Waiting,
            Biting,
            Fighting,
            Landing
        }

        public string nickname;
        public Transform hook;
        [HideInInspector] public int caught;
        [HideInInspector] public float progress;
        [HideInInspector] public Transform rig;

        [HideInInspector] public ActionState state = ActionState.Waiting;
        [HideInInspector] public Vector3 waterSpot;
        [HideInInspector] public bool lastCatchWasBoot;
        [HideInInspector] public bool lastCatchWasBig;

        // 单竿阈值：20% 抛竿落水，40%±10% (0.30..0.50) 中竿进入往后拉角力僵持
        public const float CastLandProgress = 0.20f;
        public const float Cycle = 2.68f;
        public const float LandingDuration = 2.58f;

        [HideInInspector] public float hookThreshold = 0.40f;
        [HideInInspector] public float pace = 1.0f;
        [HideInInspector] public bool fishPulling;
        float boutTimer;
        float boutTotal;
        float pendingLikeBoost;

        public float CurrentBodyScale { get; private set; } = 1f;

        // 组刷 10 炸弹焦黑冒烟状态
        Renderer[] outfitRenderers;
        MaterialPropertyBlock charMpb;
        float charredUntil = -10f;
        bool wasCharredApplied;
        public bool IsCharred => Time.time < charredUntil;

        // Special Slapstick Pose Flags
        bool activeForceAPose;
        bool activePanicDance;
        float activeJetFactor;
        float activeBangProgress;
        float activePancakeY = 1f;

        public bool IsHooked => Age >= Cycle && progress >= hookThreshold;
        public bool FishPulling => IsHooked && fishPulling;
        public float HookedElapsed => IsHooked ? (Time.time - hookedAtTime) : 0f;

        public Transform ChestBone => chestBone != null ? chestBone : rig;
        public Transform HeadBone => headBone != null ? headBone : (head != null ? head : rig);
        public Transform LeftHandBone => leftHandBone != null ? leftHandBone : rig;
        public Transform RightHandBone => rightHandBone != null ? rightHandBone : (rightLowerArmBone != null ? rightLowerArmBone : rig);

        public Vector3 HeadWorldPos => head != null
            ? head.position
            : (rig != null ? rig.position + Vector3.up * (1.56f * rig.lossyScale.y) : transform.position + Vector3.up * 1.56f);

        public Vector3 HeadTopWorldPos
        {
            get
            {
                float worldScale = rig != null ? rig.lossyScale.y : 1f;
                return HeadWorldPos + Vector3.up * (0.28f * worldScale);
            }
        }

        // 8 套不重样钓手穿搭
        static readonly string[][] SeatOutfits = new[]
        {
            // 0 主播·老周
            new[] {
                "Male_BallCap_01", "Male_SunGlasses_01",
                "Male_Ch_01_Head", "Male_Ch_01_Eye_L", "Male_Ch_01_Eye_R", "Male_Ch_01_Teeth",
                "Male_Ch_01_Hair2", "Male_Ch_01_Hand_02",
                "Male_Long_Shirt_half_001", "Male_Fly_Fishing_vest_01",
                "Male_Pants_01", "Male_Ch_Shoe_003", "Male_Bagpack_01"
            },
            // 1 山野阿远
            new[] {
                "Male_Fly_Fishing_hat_01",
                "Male_Ch_02_Head", "Male_Ch_02_Eye_L", "Male_Ch_02_Eye_R", "Male_Ch_02_Teeth",
                "Male_Ch_02_Hand02",
                "Male_Jacket_001", "Male_Wader_002", "Male_Ch_Shoe_003"
            },
            // 2 江上清风
            new[] {
                "Male_Ch_03_Head", "Male_Ch_03_Eye_L", "Male_Ch_03_Eye_R", "Male_Ch_03_Teeth",
                "Male_Ch_01_Hair", "Male_Ch_03_Hand", "Male_CH_03_Leg",
                "Male_Shirt_001", "Male_ShortPants_01", "Male_Ch_Shoe_003"
            },
            // 3 空军队长
            new[] {
                "Male_Fly_Fishing_hat_01", "Male_SunGlasses_01",
                "Male_Ch_04_Head", "Male_Ch_04_Eye_L", "Male_Ch_04_Eye_R", "Male_Ch_04_Teeth",
                "Male_Ch_04_Hair02", "Male_Ch_04_Hand_02",
                "Male_Long_Shirt_half_001", "Male_Wader_001", "Male_Ch_Shoe_003"
            },
            // 4 钓友五
            new[] {
                "Male_BallCap_01",
                "Male_Ch_02_Head", "Male_Ch_02_Eye_L", "Male_Ch_02_Eye_R", "Male_Ch_02_Teeth",
                "Male_Ch_02_Hand",
                "Male_Shirt_001", "Male_Pants_01", "Male_Ch_Shoe_003", "Male_Bagpack_01"
            },
            // 5 钓友六
            new[] {
                "Male_Ch_04_Head", "Male_Ch_04_Eye_L", "Male_Ch_04_Eye_R", "Male_Ch_04_Teeth",
                "Male_Ch_04_Hair01", "Male_Ch_04_Hand_02",
                "Male_Jacket_001", "Male_Pants_01", "Male_Ch_Shoe_003"
            },
            // 6 钓友七
            new[] {
                "Male_Fly_Fishing_hat_01",
                "Male_Ch_01_Head", "Male_Ch_01_Eye_L", "Male_Ch_01_Eye_R", "Male_Ch_01_Teeth",
                "Male_Ch_01_Hair2", "Male_Ch_01_Hand",
                "Male_Shirt_half_001", "Male_Fly_Fishing_vest_01", "Male_Pants_01", "Male_Ch_Shoe_003"
            },
            // 7 钓友八
            new[] {
                "Male_BallCap_01", "Male_SunGlasses_01",
                "Male_Ch_03_Head", "Male_Ch_03_Eye_L", "Male_Ch_03_Eye_R", "Male_Ch_03_Teeth",
                "Male_Ch_03_Hand02",
                "Male_Jacket_001", "Male_Wader_002", "Male_Ch_Shoe_003"
            }
        };

        Animator animator;
        Transform rod, tip, head, reelHandle, reelBail, reelOrigin;
        Transform[] rodJoints;
        Quaternion[] jointRestRots;
        Transform[] guideJoints;

        // Humanoid 骨骼缓存
        Transform hipsBone, spineBone, chestBone, upperChestBone, neckBone, headBone;
        Transform leftUpperArmBone, leftLowerArmBone, leftHandBone;
        Transform rightUpperArmBone, rightLowerArmBone, rightHandBone;
        Transform leftUpperLegBone, leftLowerLegBone, leftFootBone;
        Transform rightUpperLegBone, rightLowerLegBone, rightFootBone;

        // 旧静态节点兼容字段
        Transform torso, legs, leftArm, rightArm, reelPart;
        Quaternion pitch, nod, torsoBase, legsBase, leftArmBase, rightArmBase, reelPartBase;

        Vector3 start, scale;
        Quaternion turn, handleRestRot, bailRestRot;
        LineRenderer line, wave;

        int seatId;
        float nextFidgetAt = 4f;
        float reel = -10f, rippleAt;
        float reelSpinAngle;
        bool fastReeling;

        bool castCycleActive;
        bool castThrown;
        bool castReleased;
        bool castSplashDone;
        float throwStartTime;
        float releaseCastU = 0.68f;
        float castRippleStart = -10f;

        bool wasHooked;
        float hookedAtTime = -10f;
        float lastTrackedProgress;

        bool hookAttachedToTip;
        bool stowed;
        bool hasWaterSpot;

        float currentBend;
        float targetBend;
        float currentLineSag = 0.14f;
        float currentReelWeight;
        float desiredReelWeight;
        float reelCrankSpeed;
        float crankAngle;
        bool bailOpen;

        float smoothLeanBack;
        float smoothArmPump;
        float smoothTorsoTwist;
        float smoothSideTilt;
        float phaseSeed;

        Vector3 castOriginWorld;
        Vector3 currentFloatPos;
        string currentAnimState = "";

        public float Age => Time.time - reel;
        public Vector3 Lure => hook.position;
        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        public Vector3 ShowcasePosition
        {
            get
            {
                // 头顶微缩鱼与卫星环绕中心，保持恰到好处的世界高度（不随竖屏 2.16x 夸张拉高出镜）
                float lift = seatId == 0 ? 0.56f : 0.42f;
                return HeadTopWorldPos + Vector3.up * lift;
            }
        }

        public Vector3 LabelPosition
        {
            get
            {
                float lift = Age < Cycle ? (seatId == 0 ? 0.98f : 0.78f) : 0.24f;
                return HeadTopWorldPos + Vector3.up * lift;
            }
        }

        public void Anchor() { UpdateWaterSpot(hook.position); }

        public void TriggerCharredSoot(float duration = 7.5f)
        {
            charredUntil = Mathf.Max(charredUntil, Time.time + duration);
        }

        public void ClearCharredSoot()
        {
            charredUntil = -10f;
            if (wasCharredApplied && outfitRenderers != null)
            {
                for (int i = 0; i < outfitRenderers.Length; i++)
                    if (outfitRenderers[i] != null) outfitRenderers[i].SetPropertyBlock(null);
                wasCharredApplied = false;
            }
        }

        void UpdateCharredVisuals()
        {
            if (outfitRenderers == null || outfitRenderers.Length == 0) return;
            float rem = charredUntil - Time.time;
            if (rem <= 0f)
            {
                if (wasCharredApplied) ClearCharredSoot();
                return;
            }
            if (charMpb == null) charMpb = new MaterialPropertyBlock();
            float soot = Mathf.Clamp01(rem / 1.5f);
            Color c = Color.Lerp(Color.white, new Color(0.11f, 0.10f, 0.12f, 1f), soot);
            charMpb.SetColor("_Color", c);
            charMpb.SetColor("_Tint", c);
            for (int i = 0; i < outfitRenderers.Length; i++)
            {
                var r = outfitRenderers[i];
                if (r != null && r.gameObject.activeInHierarchy)
                    r.SetPropertyBlock(charMpb);
            }
            wasCharredApplied = true;
        }

        public void Bind(string id, int fish, float lineProgress)
        {
            bool changed = nickname != id;
            nickname = id;
            caught = fish;
            progress = lineProgress;
            if (changed)
            {
                reel = -10f;
                wasHooked = lineProgress >= hookThreshold;
                castCycleActive = false;
                castSplashDone = lineProgress >= CastLandProgress;
                currentAnimState = "";
                if (hook != null && lineProgress >= CastLandProgress)
                {
                    currentFloatPos = waterSpot;
                    hook.position = waterSpot;
                }
            }
        }

        public void SyncViewerBout(float viewerHookAt, bool viewerFishPulling, float viewerPace)
        {
            hookThreshold = viewerHookAt;
            fishPulling = viewerFishPulling;
            pace = viewerPace;
        }

        public void Stow(bool hide)
        {
            stowed = hide;
            if (rod) rod.gameObject.SetActive(!hide);
            if (line) line.enabled = !hide;
            if (hook) hook.gameObject.SetActive(!hide);
            if (hide && wave) wave.enabled = false;
        }

        public static Transform Find(Transform root, string key)
        {
            foreach (var n in root.GetComponentsInChildren<Transform>(true))
                if (n.name == key) return n;
            return null;
        }

        public void Prepare(Material mat)
        {
            seatId = transform.GetSiblingIndex();
            phaseSeed = seatId * 2.718f + UnityEngine.Random.Range(0f, 3.14f);
            rig = Find(transform, "angler");
            rod = Find(transform, "rod");
            tip = Find(transform, "tip");
            animator = GetComponentInChildren<Animator>(true);
            head = Find(transform, "Character01_Head") ?? Find(transform, "head");

            if (rig != null)
            {
                start = rig.localPosition;
                turn = rig.localRotation;
                scale = rig.localScale;
            }

            ApplySeatOutfit(seatId);
            Transform graphics = Find(transform, "Graphics");
            if (graphics != null)
                outfitRenderers = graphics.GetComponentsInChildren<Renderer>(true);
            else if (rig != null)
                outfitRenderers = rig.GetComponentsInChildren<Renderer>(true);

            DiscoverFlexibleRod();
            CacheHumanoidBones();

            if (animator == null)
            {
                torso = Find(transform, "body");
                legs = Find(transform, "part_02");
                leftArm = Find(transform, "part_15");
                rightArm = Find(transform, "part_17");
                reelPart = Find(transform, "part_09");
                if (rod != null) pitch = rod.localRotation;
                if (head != null) nod = head.localRotation;
                if (torso != null) torsoBase = torso.localRotation;
                if (legs != null) legsBase = legs.localRotation;
                if (leftArm != null) leftArmBase = leftArm.localRotation;
                if (rightArm != null) rightArmBase = rightArm.localRotation;
                if (reelPart != null) reelPartBase = reelPart.localRotation;
            }

            int linePts = (guideJoints != null && guideJoints.Length > 0) ? (guideJoints.Length + 12) : 12;
            if (line == null)
                line = LakeEffects.Ribbon("银丝", transform, mat, new Color(.95f, .86f, .61f, .76f), .009f, linePts);
            else
                line.positionCount = linePts;

            if (hook != null)
            {
                waterSpot = hook.position;
                currentFloatPos = waterSpot;
                hasWaterSpot = true;
            }

            if (!wave) wave = LakeEffects.Ribbon("漂纹", transform, mat, Color.white, .02f, 33);
            ResetForNewRound(0f);
        }

        void CacheHumanoidBones()
        {
            if (animator == null || !animator.isHuman) return;
            hipsBone = animator.GetBoneTransform(HumanBodyBones.Hips);
            spineBone = animator.GetBoneTransform(HumanBodyBones.Spine);
            chestBone = animator.GetBoneTransform(HumanBodyBones.Chest);
            upperChestBone = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            neckBone = animator.GetBoneTransform(HumanBodyBones.Neck);
            headBone = animator.GetBoneTransform(HumanBodyBones.Head);
            leftUpperArmBone = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            leftLowerArmBone = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            leftHandBone = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rightUpperArmBone = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rightLowerArmBone = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rightHandBone = animator.GetBoneTransform(HumanBodyBones.RightHand);
            leftUpperLegBone = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            leftLowerLegBone = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            leftFootBone = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightUpperLegBone = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            rightLowerLegBone = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            rightFootBone = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        }

        void ApplySeatOutfit(int idx)
        {
            Transform graphics = Find(transform, "Graphics");
            if (graphics == null) return;
            var activeNames = new HashSet<string>(SeatOutfits[Mathf.Abs(idx) % SeatOutfits.Length]);
            for (int i = 0; i < graphics.childCount; i++)
            {
                Transform c = graphics.GetChild(i);
                c.gameObject.SetActive(activeNames.Contains(c.name));
            }
        }

        void DiscoverFlexibleRod()
        {
            if (rod == null) return;
            var all = rod.GetComponentsInChildren<Transform>(true);
            var jList = new List<Transform>();
            for (int k = 1; k <= 25; k++)
            {
                string n1 = "joint" + k;
                string n2 = "Joint_" + k;
                foreach (var t in all)
                {
                    if (string.Equals(t.name, n1, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(t.name, n2, StringComparison.OrdinalIgnoreCase))
                    {
                        jList.Add(t);
                        break;
                    }
                }
            }
            rodJoints = jList.ToArray();
            if (rodJoints.Length > 0)
            {
                jointRestRots = new Quaternion[rodJoints.Length];
                for (int i = 0; i < rodJoints.Length; i++)
                    jointRestRots[i] = rodJoints[i].localRotation;

                var gList = new List<Transform>();
                reelOrigin = Find(rod, "RopeAttachPoint");
                if (reelOrigin != null) gList.Add(reelOrigin);
                int[] pick = rodJoints.Length >= 10 ? new[] { 1, 3, 5, 7, 8 } : new[] { 1, rodJoints.Length / 2 };
                foreach (int pi in pick)
                {
                    if (pi >= 0 && pi < rodJoints.Length)
                        gList.Add(rodJoints[pi]);
                }
                guideJoints = gList.ToArray();
            }

            reelHandle = Find(rod, "Handle");
            reelBail = Find(rod, "Bail");
            if (reelHandle != null) handleRestRot = reelHandle.localRotation;
            if (reelBail != null) bailRestRot = reelBail.localRotation;
        }

        void PlayAnim(string stateName, float fade = 0.16f, float timeOffset = -1f)
        {
            if (animator == null || currentAnimState == stateName) return;
            currentAnimState = stateName;
            if (timeOffset >= 0f)
                animator.CrossFadeInFixedTime(stateName, fade, 0, timeOffset);
            else
                animator.CrossFadeInFixedTime(stateName, fade, 0);
        }

        string CastWindupState =>
            (seatId % 3 == 1) ? "Spin_CastSide_Windup" :
            (seatId % 3 == 2) ? "Spin_CastOneHand_Windup" : "Spin_CastUp_Windup";

        string CastThrowState =>
            (seatId % 3 == 1) ? "Spin_CastSide_Throw" :
            (seatId % 3 == 2) ? "Spin_CastOneHand_Throw" : "Spin_CastUp_Throw";

        float CastWindupOffset => (seatId % 3 == 0) ? 0.35f : 0.15f;

        float CastThrowOffset =>
            (seatId % 3 == 1) ? 0.18f :
            (seatId % 3 == 2) ? 0.24f : 0.56f;

        public static void StepProgressWithTug(
            ref float prog, ref float hookAt, ref float actorPace,
            ref bool pullingBack, ref float timer, ref float total,
            float baseAdvance, float dt, bool isFastBoost)
        {
            if (dt <= 0f || baseAdvance <= 0f) return;
            if (hookAt < 0.28f || hookAt > 0.52f) hookAt = UnityEngine.Random.Range(0.30f, 0.50f);
            if (actorPace < 0.7f || actorPace > 1.35f) actorPace = UnityEngine.Random.Range(0.85f, 1.16f);

            float scaled = baseAdvance * actorPace * 1.30f;

            if (prog < CastLandProgress)
            {
                pullingBack = false;
                timer = 0f;
                total = 0f;
                prog += scaled * 1.38f;
                return;
            }

            if (prog < hookAt)
            {
                pullingBack = false;
                timer = 0f;
                total = 0f;
                prog += scaled * 1.26f;
                return;
            }

            timer -= dt;
            if (timer <= 0f)
            {
                if (total <= 0.001f)
                {
                    pullingBack = false;
                    total = UnityEngine.Random.Range(0.46f, 0.68f);
                }
                else
                {
                    pullingBack = !pullingBack;
                    total = pullingBack
                        ? UnityEngine.Random.Range(0.34f, 0.54f)
                        : UnityEngine.Random.Range(0.54f, 0.86f);
                }
                timer = total;
            }

            float u = total > 0.01f ? Mathf.Clamp01(1f - timer / total) : 0.5f;
            float pulse = 0.55f + 0.75f * Mathf.Sin(Mathf.PI * u);

            if (pullingBack)
            {
                float drag = isFastBoost ? 0.22f : 1.32f;
                prog = Mathf.Max(hookAt + 0.012f, prog - scaled * drag * pulse);
            }
            else
            {
                prog += scaled * 2.58f * pulse;
            }
        }

        public void StepHostProgress(float baseAdvance, float dt, bool isFastBoost)
        {
            if (Age < Cycle)
            {
                if (progress > 0.001f)
                {
                    pendingLikeBoost = Mathf.Min(0.75f, pendingLikeBoost + progress);
                    progress = 0f;
                }
                return;
            }
            if (pendingLikeBoost > 0.001f)
            {
                progress = Mathf.Clamp01(progress + pendingLikeBoost);
                pendingLikeBoost = 0f;
            }
            if (seatId == 0) pace = 1.0f;
            StepProgressWithTug(ref progress, ref hookThreshold, ref pace, ref fishPulling, ref boutTimer, ref boutTotal, baseAdvance, dt, isFastBoost);
        }

        void RollNextCastProfile(bool randomizePace)
        {
            hookThreshold = UnityEngine.Random.Range(0.30f, 0.50f);
            if (randomizePace)
                pace = seatId == 0 ? 1.0f : UnityEngine.Random.Range(0.83f, 1.19f);
            fishPulling = false;
            boutTimer = 0f;
            boutTotal = 0f;
        }

        public void UpdateWaterSpot(Vector3 spot)
        {
            waterSpot = spot;
            hasWaterSpot = true;
            if (progress >= CastLandProgress && Age >= Cycle && hook != null)
            {
                currentFloatPos = spot;
                hook.position = spot;
            }
        }

        public void ResetForNewRound(float initialProgress = 0f)
        {
            reel = -10f;
            rippleAt = 0f;
            if (wave) wave.enabled = false;
            caught = 0;
            pendingLikeBoost = 0f;
            lastCatchWasBoot = false;
            lastCatchWasBig = false;
            currentAnimState = "";
            CurrentBodyScale = 1f;
            activeForceAPose = false;
            activePanicDance = false;
            activeJetFactor = 0f;
            activeBangProgress = 0f;
            activePancakeY = 1f;
            ClearCharredSoot();
            RollNextCastProfile(true);

            progress = initialProgress >= 0.10f ? Mathf.Clamp(initialProgress, 0f, 0.72f) : 0f;
            lastTrackedProgress = progress;
            wasHooked = progress >= hookThreshold;
            castCycleActive = false;
            castThrown = false;
            castReleased = false;
            castSplashDone = progress >= CastLandProgress;
            smoothLeanBack = 0f;
            smoothArmPump = 0f;
            smoothTorsoTwist = 0f;
            smoothSideTilt = 0f;

            if (progress >= CastLandProgress)
            {
                hookAttachedToTip = false;
                currentFloatPos = waterSpot;
                if (hook != null) hook.position = waterSpot;
                state = wasHooked ? ActionState.Fighting : ActionState.Waiting;
                PlayAnim(wasHooked ? "Spin_Waiting_Up" : "Spin_Waiting_Loop", 0.1f, (seatId * 2.7f) % 12f);
            }
            else
            {
                BeginCastCycle();
            }
        }

        void BeginCastCycle()
        {
            state = ActionState.Casting;
            castCycleActive = true;
            castThrown = false;
            castReleased = false;
            castSplashDone = false;
            wasHooked = false;
            hookAttachedToTip = true;
            releaseCastU = 0.68f;
            castOriginWorld = tip != null ? (tip.position + Vector3.down * 0.22f) : (transform.position + Vector3.up * 1.6f);
            PlayAnim(CastWindupState, 0.12f, CastWindupOffset);
        }

        void EnterWaiting(float now)
        {
            state = ActionState.Waiting;
            hookAttachedToTip = false;
            nextFidgetAt = now + UnityEngine.Random.Range(2.2f, 4.6f);
            PlayAnim("Spin_Waiting_Loop", 0.22f, (seatId * 2.9f + UnityEngine.Random.Range(0f, 3f)) % 12f);
        }

        public void Pull()
        {
            PullWithResult(false, false);
        }

        public void PullWithResult(bool isBoot, bool isBigFish)
        {
            reel = Time.time;
            progress = 0f;
            lastTrackedProgress = 0f;
            lastCatchWasBoot = isBoot;
            lastCatchWasBig = isBigFish;
            state = ActionState.Landing;
            castCycleActive = false;
            castThrown = false;
            castReleased = false;
            castSplashDone = false;
            wasHooked = false;
            hookAttachedToTip = true;
            RollNextCastProfile(seatId != 0);

            currentAnimState = "";
            PlayAnim("Stand_Idle_Freehand", 0.12f, (seatId * 1.7f) % 6f);
        }

        public void Pose(float t, int id, bool giant, float spin, float jet, float bang, LakeEffects fx)
        {
            Pose(t, id, giant ? 1.18f : 1f, spin, false, 0f, jet, bang, 1, false, 1f, fx);
        }

        public static void EvaluateBombFlight(float bangProgress, int bangTier, out float worldAirY, out Quaternion spinRot, out int bounceIdx)
        {
            worldAirY = 0f;
            spinRot = Quaternion.identity;
            bounceIdx = -1;
            if (bangProgress <= 0.001f || bangProgress >= 0.999f) return;

            if (bangTier == 2)
            {
                // 组刷 5 炸弹：飞起来 -> 啪叽落回地面 -> 再被炸飞 -> 再落下 -> 再弹飞（地上连摔 3 次抖出道具！）
                float segU;
                float peakWorld;
                float dirSign;
                if (bangProgress < 0.36f)
                {
                    bounceIdx = 0;
                    segU = bangProgress / 0.36f;
                    peakWorld = 2.15f;
                    dirSign = 1f;
                }
                else if (bangProgress < 0.68f)
                {
                    bounceIdx = 1;
                    segU = (bangProgress - 0.36f) / 0.32f;
                    peakWorld = 1.75f;
                    dirSign = -1f;
                }
                else if (bangProgress < 0.94f)
                {
                    bounceIdx = 2;
                    segU = (bangProgress - 0.68f) / 0.26f;
                    peakWorld = 1.25f;
                    dirSign = 1f;
                }
                else
                {
                    bounceIdx = 3;
                    float settle = (bangProgress - 0.94f) / 0.06f;
                    worldAirY = 0f;
                    spinRot = Quaternion.Slerp(Quaternion.Euler(28f, 0f, -15f), Quaternion.identity, settle);
                    return;
                }

                worldAirY = Mathf.Sin(Mathf.PI * segU) * peakWorld;
                spinRot = Quaternion.Euler(
                    dirSign * segU * 720f + 45f * Mathf.Sin(segU * 12f),
                    segU * 480f * dirSign,
                    dirSign * segU * 760f);
                return;
            }

            // 单刷 (Tier 1) 与 10连刷 (Tier 3)：适中可见高度（由跟随镜头平稳追踪，绝不飞出屏幕外！）
            float peak = bangTier >= 3 ? 2.85f : 1.95f;
            if (bangProgress < 0.86f)
            {
                float fU = bangProgress / 0.86f;
                bounceIdx = 0;
                worldAirY = Mathf.Sin(Mathf.PI * fU) * peak;
                spinRot = Quaternion.Euler(
                    fU * 960f + 75f * Mathf.Sin(fU * 17f),
                    fU * 680f + 55f * Mathf.Cos(fU * 13f),
                    fU * 1080f + 70f * Mathf.Sin(fU * 21f));
            }
            else
            {
                bounceIdx = 1;
                float bU = (bangProgress - 0.86f) / 0.14f;
                worldAirY = Mathf.Abs(Mathf.Sin(bU * Mathf.PI * 2f)) * 0.35f * (1f - bU);
                spinRot = Quaternion.Slerp(Quaternion.Euler(26f, 0f, -16f), Quaternion.identity, bU);
            }
        }

        public void Pose(
            float t, int id, float targetBodyScale,
            float spinYaw, bool forceAPose, float hoverWorldHeight,
            float jetFactor, float bangProgress, int bangTier,
            bool panicDance, float pancakeSquashY,
            LakeEffects fx)
        {
            if (rig == null || rod == null || tip == null || hook == null) return;
            if (!hasWaterSpot) { waterSpot = hook.position; hasWaterSpot = true; }

            seatId = id;
            bool host = id == 0;
            fastReeling = fx != null && fx.Fast;
            activeForceAPose = forceAPose;
            activePanicDance = panicDance;
            activeJetFactor = jetFactor;
            activeBangProgress = bangProgress;
            activePancakeY = pancakeSquashY;

            float now = Time.time;
            float age = Age;

            // 能力药丸：单调平稳过渡到目标体型（绝不忽大忽小抖动！）
            float desiredScale = Mathf.Clamp(targetBodyScale, 0.90f, 1.50f);
            CurrentBodyScale = Mathf.MoveTowards(CurrentBodyScale, desiredScale, Time.deltaTime * 1.45f);

            UpdateCharredVisuals();

            if (age >= Cycle && progress < 0.08f && lastTrackedProgress >= CastLandProgress)
            {
                RollNextCastProfile(seatId != 0);
                BeginCastCycle();
            }
            lastTrackedProgress = progress;

            float speedJitter = 0.94f + 0.04f * (id % 4);
            float idle = Mathf.Sin(t * (1.35f + 0.07f * (id % 5)) + phaseSeed);
            float rigBounceY = (id > 0 ? 0.014f * idle : 0f);

            if (fastReeling && age >= Cycle)
                rigBounceY += 0.022f * Mathf.Abs(Mathf.Sin(t * 28f + phaseSeed));

            if (panicDance && Mathf.Abs(pancakeSquashY - 1f) < 0.02f)
                rigBounceY += 0.16f * Mathf.Abs(Mathf.Sin(t * 16.5f));

            Vector3 targetFloat = waterSpot;
            targetFloat.y += 0.034f * Mathf.Sin(t * 2.9f + phaseSeed);
            float lineSag = 0.14f;
            hookAttachedToTip = false;

            float ring = 2f;
            Vector3 ringCenter = waterSpot + Vector3.up * .04f;

            if (animator != null)
            {
                if (forceAPose || bangProgress > 0.001f || panicDance || jetFactor > 0.05f)
                {
                    animator.speed = panicDance ? 1.85f : 1.0f;
                    desiredReelWeight = 0f;
                    reelCrankSpeed = 0f;
                    hookAttachedToTip = true;
                    PlayAnim("Stand_Idle_Freehand", 0.08f);
                }
                else if (age < Cycle)
                {
                    state = ActionState.Landing;
                    animator.speed = lastCatchWasBoot ? 0.65f : 1.12f;
                    bailOpen = false;
                    desiredReelWeight = 0f;
                    reelCrankSpeed = 0f;
                    hookAttachedToTip = true;
                    targetBend = lastCatchWasBoot ? 0.04f : 0.15f;
                    lineSag = 0.02f;

                    PlayAnim("Stand_Idle_Freehand", 0.14f);

                    if (age < 0.72f)
                        ring = age / 0.72f;

                    float env = ShowcaseEnvelope(age);
                    if (!lastCatchWasBoot)
                        rigBounceY += env * (lastCatchWasBig ? 0.076f : 0.054f) * Mathf.Abs(Mathf.Sin(age * 10.5f));
                    else
                        rigBounceY -= env * 0.038f;
                }
                else if (progress < CastLandProgress)
                {
                    if (!castCycleActive) BeginCastCycle();
                    state = ActionState.Casting;
                    bailOpen = true;
                    desiredReelWeight = 0f;
                    reelCrankSpeed = 0f;

                    float castU = Mathf.Clamp01(progress / CastLandProgress);
                    float castAnimSpeed = (fastReeling ? 2.25f : 1.42f) * Mathf.Clamp(pace, 0.85f, 1.2f);
                    animator.speed = castAnimSpeed;

                    if (castU < 0.35f)
                    {
                        PlayAnim(CastWindupState, 0.10f, CastWindupOffset);
                        hookAttachedToTip = true;
                        targetBend = 0.12f;
                        lineSag = 0.015f;
                    }
                    else
                    {
                        if (!castThrown)
                        {
                            castThrown = true;
                            throwStartTime = now;
                            PlayAnim(CastThrowState, 0.06f, CastThrowOffset);
                        }

                        float throwClipElapsed = (now - throwStartTime) * castAnimSpeed;
                        if (!castReleased && castU >= 0.64f && (throwClipElapsed >= 0.46f || castU >= 0.84f))
                        {
                            castReleased = true;
                            releaseCastU = Mathf.Min(castU, 0.86f);
                        }

                        if (!castReleased)
                        {
                            hookAttachedToTip = true;
                            float whipPulse = Mathf.Sin(Mathf.PI * Ease(0.35f, 0.75f, castU));
                            targetBend = 0.12f + 0.34f * whipPulse;
                            lineSag = 0.015f;
                        }
                        else
                        {
                            hookAttachedToTip = false;
                            float fly = Ease(releaseCastU, 1.0f, castU);
                            targetBend = 0.24f * (1f - fly);
                            targetFloat = Vector3.Lerp(castOriginWorld, waterSpot + Vector3.up * .04f, fly)
                                        + Vector3.up * (4f * fly * (1f - fly) * (host ? 1.35f : 0.95f));
                            lineSag = Mathf.Lerp(0.01f, 0.13f, fly);
                        }
                    }
                }
                else
                {
                    if (castCycleActive || !castSplashDone)
                    {
                        castCycleActive = false;
                        castSplashDone = true;
                        castRippleStart = now;
                        if (fx != null) fx.Water(waterSpot, host, 2);
                        EnterWaiting(now);
                    }

                    if (progress < hookThreshold)
                    {
                        wasHooked = false;
                        state = ActionState.Waiting;
                        animator.speed = (fastReeling ? 1.75f : 1.0f) * speedJitter;
                        bailOpen = false;

                        if (now >= nextFidgetAt)
                        {
                            nextFidgetAt = now + (fastReeling ? UnityEngine.Random.Range(1.0f, 2.0f) : UnityEngine.Random.Range(2.8f, 5.4f));
                            int pick = (id + Mathf.FloorToInt(now * 1.3f)) % 4;
                            PlayAnim(
                                pick == 0 ? "Spin_Twitch_Up" :
                                pick == 1 ? "Waiting_Fidget01" :
                                pick == 2 ? "Spin_Twitch_Side" : "Waiting_Fidget02",
                                0.20f);
                        }

                        bool isTwitch = currentAnimState.StartsWith("Spin_Twitch");
                        desiredReelWeight = isTwitch ? 0.65f : (fastReeling ? 0.38f : 0f);
                        reelCrankSpeed = isTwitch ? (fastReeling ? 4.2f : 1.8f) : (fastReeling ? 2.2f : 0f);

                        float preBite = Mathf.Clamp01((progress - (hookThreshold - 0.07f)) / 0.07f);
                        float nibble = preBite > 0f ? Mathf.Sin(t * 14f + phaseSeed) * preBite : 0f;
                        targetBend = 0.08f + (isTwitch ? 0.18f : 0f) + 0.16f * Mathf.Max(0f, nibble);
                        targetFloat.y -= 0.045f * Mathf.Max(0f, nibble);
                        lineSag = Mathf.Lerp(0.15f, 0.05f, Mathf.Max(isTwitch ? 0.75f : 0f, preBite));
                    }
                    else
                    {
                        if (!wasHooked)
                        {
                            wasHooked = true;
                            hookedAtTime = now;
                            castRippleStart = now;
                            if (fx != null)
                            {
                                fx.Water(waterSpot, host, 1);
                                if (host) fx.Splash(waterSpot, new Color(.42f, .88f, 1f), 20);
                            }
                            currentAnimState = "";
                            PlayAnim("Spin_Strike", 0.05f);
                        }

                        state = ActionState.Fighting;
                        bailOpen = false;
                        float sinceHook = now - hookedAtTime;
                        if (sinceHook >= 0.46f)
                            PlayAnim("Spin_Waiting_Up", 0.18f);

                        animator.speed = (fishPulling ? (fastReeling ? 1.35f : 0.85f) : (fastReeling ? 2.15f : 1.16f)) * speedJitter;
                        desiredReelWeight = fishPulling ? 0.35f : 1.0f;
                        reelCrankSpeed = fishPulling ? (fastReeling ? 2.6f : 0.75f) : (fastReeling ? 8.5f : 3.3f);

                        float fightSpan = Mathf.Max(0.15f, 1f - hookThreshold);
                        float fightU = Mathf.Clamp01((progress - hookThreshold) / fightSpan);
                        float struggle = 0.18f * Mathf.Sin(t * (fastReeling ? 31f : 21f) + phaseSeed) + 0.11f * Mathf.Sin(t * 8.3f + id);

                        bool isGiant = CurrentBodyScale > 1.10f;
                        float baseArch = fishPulling ? (isGiant ? 1.40f : 1.28f) : (isGiant ? 1.12f : 0.96f);
                        targetBend = baseArch + struggle;

                        Vector3 shoreDir = rig.position - waterSpot;
                        shoreDir.y = 0f;
                        Vector3 shoreNorm = shoreDir.sqrMagnitude > 0.001f ? shoreDir.normalized : -transform.forward;
                        Vector3 lateral = Vector3.Cross(Vector3.up, shoreNorm);
                        float dart = Mathf.Sin(t * (fishPulling ? 6.8f : 3.9f) + phaseSeed);
                        float pullDist = Mathf.Lerp(0.05f, 0.48f, fightU) - (fishPulling ? 0.12f : 0f);
                        targetFloat = waterSpot + shoreNorm * Mathf.Max(0f, pullDist)
                                    + lateral * ((fishPulling ? 0.34f : 0.18f) * dart);
                        targetFloat.y = waterSpot.y - (fishPulling ? 0.07f : 0.03f) + 0.035f * Mathf.Sin(t * 23f + phaseSeed);
                        lineSag = 0.006f;

                        ring = Mathf.Repeat(t * (fishPulling ? 2.4f : 1.65f) + id * 0.31f, 1f);
                        ringCenter = new Vector3(targetFloat.x, waterSpot.y + 0.04f, targetFloat.z);
                        if (fx != null && t >= rippleAt && (host || fishPulling))
                        {
                            rippleAt = t + (host ? (fishPulling ? 0.20f : 0.32f) : 0.54f);
                            fx.Splash(ringCenter, new Color(.40f, .86f, 1f), host ? (fishPulling ? 18 : 11) : 6);
                        }
                    }
                }

                if (animator.layerCount > 1)
                {
                    currentReelWeight = Mathf.MoveTowards(currentReelWeight, desiredReelWeight, Time.deltaTime * 5.0f);
                    animator.SetLayerWeight(1, currentReelWeight);
                }
            }
            else
            {
                PoseLegacyNodes(t, id, now, idle, spinYaw, jetFactor, bangProgress, ref rigBounceY, ref targetFloat, ref lineSag);
            }

            if (ring >= 1f && now - castRippleStart < 0.68f)
            {
                ring = (now - castRippleStart) / 0.68f;
                ringCenter = waterSpot + Vector3.up * .04f;
            }

            float parentScaleY = Mathf.Max(0.45f, transform.lossyScale.y);

            // 组刷 10 仙女棒压扁成饼缩放计算
            Vector3 squashVec = Vector3.one;
            if (Mathf.Abs(pancakeSquashY - 1f) > 0.002f)
            {
                float yS = Mathf.Clamp(pancakeSquashY, 0.035f, 1.24f);
                float xzS = yS < 1f
                    ? Mathf.Lerp(1.78f, 1.0f, yS)
                    : Mathf.Lerp(1.0f, 0.88f, (yS - 1f) / 0.24f);
                squashVec = new Vector3(xzS, yS, xzS);
            }

            if (bangProgress > 0.001f && bangProgress < 0.999f)
            {
                EvaluateBombFlight(bangProgress, bangTier, out float worldAirY, out Quaternion chaoticSpin, out _);
                float localAirY = worldAirY / parentScaleY;
                Vector3 pivotLift = Vector3.up * 0.88f;
                rig.localScale = Vector3.Scale(scale * CurrentBodyScale, squashVec);
                rig.localRotation = turn * chaoticSpin;
                rig.localPosition = start + Vector3.up * (rigBounceY + localAirY) + pivotLift - (chaoticSpin * pivotLift);
            }
            else
            {
                float localHoverY = hoverWorldHeight / parentScaleY;
                rig.localPosition = start + Vector3.up * (rigBounceY + localHoverY);
                rig.localScale = Vector3.Scale(scale * CurrentBodyScale, squashVec);
                rig.localRotation = turn * Quaternion.Euler(0f, spinYaw, jetFactor * 18f * Mathf.Sin(6.5f * t));
            }

            if (wave != null)
            {
                wave.enabled = !stowed && ring < 1f;
                if (wave.enabled)
                {
                    float radius = .1f + ring * (state == ActionState.Fighting ? .62f : 1.22f);
                    wave.startColor = wave.endColor = new Color(.52f, .91f, 1f, .84f * (1f - ring));
                    for (int k = 0; k <= 32; k++)
                    {
                        float a = k * Mathf.PI / 16f;
                        wave.SetPosition(k, ringCenter + new Vector3(Mathf.Cos(a) * radius, .028f, Mathf.Sin(a) * radius));
                    }
                }
            }

            currentLineSag = lineSag;
            bool directTrack = (age < Cycle) || (progress < CastLandProgress);
            currentFloatPos = directTrack ? targetFloat : Vector3.Lerp(currentFloatPos, targetFloat, Time.deltaTime * 20f);
            hook.position = currentFloatPos;
        }

        static float ShowcaseEnvelope(float age)
        {
            float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - 0.06f) / 0.22f));
            float fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Cycle - 0.06f - age) / 0.28f));
            return fadeIn * fadeOut;
        }

        void LateUpdate()
        {
            if (rig == null || rod == null || tip == null || hook == null) return;

            if (animator != null)
            {
                ApplyCharacterExpression();

                if (!stowed)
                {
                    currentBend = Mathf.Lerp(currentBend, Mathf.Max(0f, targetBend), Time.deltaTime * 11f);
                    ApplyMultiJointRodBend();
                    ApplyReelMechanics();

                    if (hookAttachedToTip)
                    {
                        Vector3 hangPos = tip.position + Vector3.down * 0.24f - rod.forward * 0.05f;
                        currentFloatPos = hangPos;
                        hook.position = hangPos;
                        castOriginWorld = hangPos;
                    }
                }
            }

            if (!stowed && line != null)
            {
                line.enabled = true;
                UpdateFishingLine();
            }
        }

        static void AimLimb(Transform upper, Transform lower, Transform end, Vector3 targetDir, float weight = 1f)
        {
            if (upper == null || lower == null) return;
            Vector3 curUpper = (lower.position - upper.position).normalized;
            if (curUpper.sqrMagnitude > 0.001f)
                upper.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(curUpper, targetDir), weight) * upper.rotation;

            if (end != null)
            {
                Vector3 curLower = (end.position - lower.position).normalized;
                if (curLower.sqrMagnitude > 0.001f)
                    lower.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(curLower, targetDir), weight) * lower.rotation;
            }
        }

        void ApplyCharacterExpression()
        {
            if (spineBone == null || chestBone == null) return;
            if (activePancakeY < 0.35f) return; // 已被巨型蛤蟆压扁成薄饼时不再额外扭转关节

            float t = Time.time;
            float dt = Time.deltaTime;
            float age = Age;
            float rigScale = rig.lossyScale.y;

            Vector3 bodyRight = (rightUpperArmBone != null && leftUpperArmBone != null)
                ? (rightUpperArmBone.position - leftUpperArmBone.position).normalized
                : rig.right;
            Vector3 bodyUp = (neckBone != null && hipsBone != null)
                ? (neckBone.position - hipsBone.position).normalized
                : rig.up;

            // 1. 【甜甜圈僵直 A-Pose】 或 【炸飞空中无序翻滚】
            if (activeForceAPose || (activeBangProgress > 0.001f && activeBangProgress < 0.92f))
            {
                float spread = activeForceAPose ? 0.74f : (0.86f + 0.14f * Mathf.Sin(t * 24f));
                float down   = activeForceAPose ? 0.67f : 0.45f;

                Vector3 leftArmDir  = (-bodyRight * spread - bodyUp * down).normalized;
                Vector3 rightArmDir = ( bodyRight * spread - bodyUp * down).normalized;
                AimLimb(leftUpperArmBone, leftLowerArmBone, leftHandBone, leftArmDir, 1f);
                AimLimb(rightUpperArmBone, rightLowerArmBone, rightHandBone, rightArmDir, 1f);

                float legSpread = activeForceAPose ? 0.19f : 0.36f;
                Vector3 leftLegDir  = (-bodyUp - bodyRight * legSpread).normalized;
                Vector3 rightLegDir = (-bodyUp + bodyRight * legSpread).normalized;
                AimLimb(leftUpperLegBone, leftLowerLegBone, leftFootBone, leftLegDir, 0.92f);
                AimLimb(rightUpperLegBone, rightLowerLegBone, rightFootBone, rightLegDir, 0.92f);
                return;
            }

            // 2. 【仙女棒组刷慌乱挥手整蛊舞】
            if (activePanicDance)
            {
                Vector3 bodyFwd = Vector3.Cross(bodyRight, bodyUp).normalized;
                float wig = Mathf.Sin(t * 21f);
                ApplyTorsoTilt(bodyRight, bodyFwd, 10f * Mathf.Cos(t * 17f), 18f * wig, 24f * wig);

                if (headBone != null)
                    headBone.rotation = Quaternion.AngleAxis(24f * Mathf.Sin(t * 26f), bodyUp) * headBone.rotation;

                Vector3 lFlail = (-bodyRight * 0.62f + bodyUp * (0.95f + 0.48f * wig) + bodyFwd * 0.25f).normalized;
                Vector3 rFlail = ( bodyRight * 0.62f + bodyUp * (0.95f - 0.48f * wig) + bodyFwd * 0.25f).normalized;
                AimLimb(leftUpperArmBone, leftLowerArmBone, leftHandBone, lFlail, 0.95f);
                AimLimb(rightUpperArmBone, rightLowerArmBone, rightHandBone, rFlail, 0.95f);
                return;
            }

            // 3. 【超能喷射：被水柱顶在半空手舞足蹈左右摇晃找平衡】
            if (activeJetFactor > 0.08f)
            {
                Vector3 bodyFwd = Vector3.Cross(bodyRight, bodyUp).normalized;
                float sway = Mathf.Sin(t * 7.5f);
                float kick = Mathf.Sin(t * 16f);
                float wJet = Mathf.Clamp01(activeJetFactor * 1.4f);

                ApplyTorsoTilt(bodyRight, bodyFwd, 12f * Mathf.Cos(t * 6.2f) * wJet, 20f * sway * wJet, 15f * sway * wJet);

                Vector3 lWave = (-bodyRight * 0.85f + bodyUp * (0.35f + 0.52f * sway)).normalized;
                Vector3 rWave = ( bodyRight * 0.85f + bodyUp * (0.35f - 0.52f * sway)).normalized;
                AimLimb(leftUpperArmBone, leftLowerArmBone, leftHandBone, lWave, wJet);
                AimLimb(rightUpperArmBone, rightLowerArmBone, rightHandBone, rWave, wJet);

                Vector3 lKick = (-bodyUp + bodyFwd * (0.32f * kick) - bodyRight * 0.18f).normalized;
                Vector3 rKick = (-bodyUp - bodyFwd * (0.32f * kick) + bodyRight * 0.18f).normalized;
                AimLimb(leftUpperLegBone, leftLowerLegBone, leftFootBone, lKick, wJet * 0.72f);
                AimLimb(rightUpperLegBone, rightLowerLegBone, rightFootBone, rKick, wJet * 0.72f);
                return;
            }

            if (stowed) return;

            Vector3 toLake = Vector3.ProjectOnPlane(waterSpot - rig.position, Vector3.up);
            if (toLake.sqrMagnitude < 0.001f) toLake = -rig.forward;
            toLake.Normalize();

            Vector3 backDir = -toLake;
            Vector3 rightDir = Vector3.Cross(Vector3.up, toLake).normalized;
            Vector3 leanBackAxis = Vector3.Cross(Vector3.up, backDir).normalized;
            Vector3 tiltRightAxis = Vector3.Cross(Vector3.up, rightDir).normalized;

            float targetLean = 0f;
            float targetPump = 0f;
            float targetTwist = 0f;
            float targetSide = 0f;

            if (age < Cycle)
            {
                float w = ShowcaseEnvelope(age);
                if (!lastCatchWasBoot)
                {
                    float cheerWave = Mathf.Sin(age * 13.5f);
                    targetLean = (11f + 4f * cheerWave) * w;
                    targetPump = (30f + 10f * cheerWave) * w;
                    targetSide = 7f * Mathf.Sin(age * 8.5f) * w;
                    targetTwist = -10f * w;

                    smoothLeanBack = Mathf.Lerp(smoothLeanBack, targetLean, dt * 14f);
                    smoothArmPump = Mathf.Lerp(smoothArmPump, targetPump, dt * 14f);
                    smoothSideTilt = Mathf.Lerp(smoothSideTilt, targetSide, dt * 12f);
                    smoothTorsoTwist = Mathf.Lerp(smoothTorsoTwist, targetTwist, dt * 12f);

                    ApplyTorsoTilt(leanBackAxis, tiltRightAxis, smoothLeanBack, smoothSideTilt, smoothTorsoTwist);

                    if (headBone != null)
                        headBone.rotation = Quaternion.AngleAxis(22f * w, leanBackAxis) * headBone.rotation;

                    if (rightUpperArmBone != null)
                        rightUpperArmBone.rotation = Quaternion.AngleAxis(smoothArmPump, leanBackAxis) * rightUpperArmBone.rotation;

                    if (leftUpperArmBone != null && leftLowerArmBone != null)
                    {
                        Vector3 curUpper = (leftLowerArmBone.position - leftUpperArmBone.position).normalized;
                        Vector3 pumpUpperDir = (Vector3.up * (1.25f + 0.35f * cheerWave) - rightDir * 0.45f + toLake * 0.18f).normalized;
                        Quaternion aimUpper = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(curUpper, pumpUpperDir), w);
                        leftUpperArmBone.rotation = aimUpper * leftUpperArmBone.rotation;

                        if (leftHandBone != null)
                        {
                            Vector3 curLower = (leftHandBone.position - leftLowerArmBone.position).normalized;
                            Vector3 pumpLowerDir = (Vector3.up * 1.45f - rightDir * 0.12f + toLake * (0.22f - 0.12f * cheerWave)).normalized;
                            Quaternion aimLower = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(curLower, pumpLowerDir), w);
                            leftLowerArmBone.rotation = aimLower * leftLowerArmBone.rotation;
                        }
                    }
                    return;
                }
                else
                {
                    float sob = Mathf.Sin(age * 26f);
                    targetLean = (-33f + 2.5f * sob) * w;
                    targetPump = -26f * w;
                    targetSide = 6f * Mathf.Sin(age * 4.5f) * w;
                    targetTwist = 0f;

                    smoothLeanBack = Mathf.Lerp(smoothLeanBack, targetLean, dt * 11f);
                    smoothArmPump = Mathf.Lerp(smoothArmPump, targetPump, dt * 11f);
                    smoothSideTilt = Mathf.Lerp(smoothSideTilt, targetSide, dt * 11f);
                    smoothTorsoTwist = Mathf.Lerp(smoothTorsoTwist, targetTwist, dt * 11f);

                    if (hipsBone != null)
                        hipsBone.position += Vector3.down * ((0.065f + 0.012f * Mathf.Abs(sob)) * rigScale * w);

                    ApplyTorsoTilt(leanBackAxis, tiltRightAxis, smoothLeanBack, smoothSideTilt, smoothTorsoTwist);

                    float headShake = 21f * Mathf.Sin(age * 10.5f) * w;
                    if (neckBone != null)
                        neckBone.rotation = Quaternion.AngleAxis(-16f * w, leanBackAxis) * neckBone.rotation;
                    if (headBone != null)
                        headBone.rotation = Quaternion.AngleAxis(headShake, Vector3.up)
                                          * Quaternion.AngleAxis(-28f * w, leanBackAxis)
                                          * headBone.rotation;

                    if (rightUpperArmBone != null)
                        rightUpperArmBone.rotation = Quaternion.AngleAxis(smoothArmPump, leanBackAxis) * rightUpperArmBone.rotation;

                    if (leftUpperArmBone != null && leftLowerArmBone != null)
                    {
                        Vector3 curUpper = (leftLowerArmBone.position - leftUpperArmBone.position).normalized;
                        Vector3 droopDir = (Vector3.down * 1.35f + toLake * 0.28f - rightDir * 0.12f).normalized;
                        leftUpperArmBone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(curUpper, droopDir), w * 0.92f)
                                                  * leftUpperArmBone.rotation;
                    }
                    return;
                }
            }

            if (state == ActionState.Fighting && progress >= hookThreshold)
            {
                float heaveSpeed = fastReeling ? 15f : 7.2f;
                float heave = 0.5f + 0.5f * Mathf.Sin(t * heaveSpeed + phaseSeed);
                float dart = Mathf.Sin(t * (fishPulling ? 6.8f : 3.9f) + phaseSeed);

                if (!fishPulling)
                {
                    targetLean = 24f + 9f * heave;
                    targetPump = 16f + 11f * heave;
                    targetSide = -6f * dart;
                    targetTwist = 8f * dart;
                }
                else
                {
                    targetLean = 5f + 3f * heave;
                    targetPump = -7f + 4f * Mathf.Sin(t * 19f + phaseSeed);
                    targetSide = 10f * dart;
                    targetTwist = 16f * dart;
                }

                float resp = fastReeling ? 14f : 8.5f;
                smoothLeanBack = Mathf.Lerp(smoothLeanBack, targetLean, dt * resp);
                smoothArmPump = Mathf.Lerp(smoothArmPump, targetPump, dt * (resp + 1f));
                smoothSideTilt = Mathf.Lerp(smoothSideTilt, targetSide, dt * resp);
                smoothTorsoTwist = Mathf.Lerp(smoothTorsoTwist, targetTwist, dt * resp);

                float braceRatio = Mathf.Clamp01(smoothLeanBack / 30f);
                if (hipsBone != null)
                {
                    hipsBone.position += (backDir * (0.068f * braceRatio) + Vector3.down * (0.045f * (0.4f + 0.6f * braceRatio))) * rigScale;
                }

                ApplyTorsoTilt(leanBackAxis, tiltRightAxis, smoothLeanBack, smoothSideTilt, smoothTorsoTwist);

                if (headBone != null)
                    headBone.rotation = Quaternion.AngleAxis(smoothLeanBack * 0.32f, leanBackAxis) * headBone.rotation;

                if (rightUpperArmBone != null)
                    rightUpperArmBone.rotation = Quaternion.AngleAxis(smoothArmPump, leanBackAxis) * rightUpperArmBone.rotation;
                if (leftUpperArmBone != null)
                    leftUpperArmBone.rotation = Quaternion.AngleAxis(smoothArmPump * 0.72f, leanBackAxis) * leftUpperArmBone.rotation;
                return;
            }

            if (Mathf.Abs(smoothLeanBack) > 0.05f || Mathf.Abs(smoothArmPump) > 0.05f ||
                Mathf.Abs(smoothSideTilt) > 0.05f || Mathf.Abs(smoothTorsoTwist) > 0.05f)
            {
                smoothLeanBack = Mathf.Lerp(smoothLeanBack, 0f, dt * 10f);
                smoothArmPump = Mathf.Lerp(smoothArmPump, 0f, dt * 10f);
                smoothSideTilt = Mathf.Lerp(smoothSideTilt, 0f, dt * 10f);
                smoothTorsoTwist = Mathf.Lerp(smoothTorsoTwist, 0f, dt * 10f);
                ApplyTorsoTilt(leanBackAxis, tiltRightAxis, smoothLeanBack, smoothSideTilt, smoothTorsoTwist);
            }
        }

        void ApplyTorsoTilt(Vector3 leanBackAxis, Vector3 tiltRightAxis, float leanDeg, float sideDeg, float twistDeg)
        {
            float wSpine = upperChestBone != null ? 0.42f : 0.54f;
            float wChest = upperChestBone != null ? 0.34f : 0.46f;
            float wUpper = 0.24f;

            spineBone.rotation = Quaternion.AngleAxis(twistDeg * wSpine, Vector3.up)
                               * Quaternion.AngleAxis(sideDeg * wSpine, tiltRightAxis)
                               * Quaternion.AngleAxis(leanDeg * wSpine, leanBackAxis)
                               * spineBone.rotation;

            chestBone.rotation = Quaternion.AngleAxis(twistDeg * wChest, Vector3.up)
                               * Quaternion.AngleAxis(sideDeg * wChest, tiltRightAxis)
                               * Quaternion.AngleAxis(leanDeg * wChest, leanBackAxis)
                               * chestBone.rotation;

            if (upperChestBone != null)
            {
                upperChestBone.rotation = Quaternion.AngleAxis(twistDeg * wUpper, Vector3.up)
                                        * Quaternion.AngleAxis(sideDeg * wUpper, tiltRightAxis)
                                        * Quaternion.AngleAxis(leanDeg * wUpper, leanBackAxis)
                                        * upperChestBone.rotation;
            }
        }

        void ApplyMultiJointRodBend()
        {
            if (rodJoints == null || rodJoints.Length < 2 || jointRestRots == null) return;

            for (int i = 0; i < rodJoints.Length; i++)
            {
                if (rodJoints[i] != null)
                    rodJoints[i].localRotation = jointRestRots[i];
            }

            float load = Mathf.Clamp(currentBend, 0f, 1.50f);
            if (load <= 0.001f) return;

            int n = rodJoints.Length;
            float maxAnglePerJoint = n > 12 ? 3.8f : 7.5f;

            for (int i = 1; i < n; i++)
            {
                Transform j = rodJoints[i];
                if (j == null) continue;

                float ratio = (float)i / (n - 1);
                float flex = Mathf.Pow(ratio, 1.55f);

                Vector3 toFloat = currentFloatPos - j.position;
                Vector3 pullDir = toFloat.sqrMagnitude > 0.001f
                    ? Vector3.Lerp(Vector3.down, toFloat.normalized, 0.82f).normalized
                    : Vector3.down;

                Vector3 segDir = (i + 1 < n && rodJoints[i + 1] != null)
                    ? (rodJoints[i + 1].position - j.position).normalized
                    : (j.position - rodJoints[i - 1].position).normalized;

                Vector3 bendAxis = Vector3.Cross(segDir, pullDir);
                float sinA = bendAxis.magnitude;
                if (sinA < 0.001f) continue;

                j.rotation = Quaternion.AngleAxis(load * maxAnglePerJoint * flex, bendAxis / sinA) * j.rotation;
            }
        }

        void ApplyReelMechanics()
        {
            if (reelHandle != null)
            {
                if (reelCrankSpeed > 0.01f)
                    crankAngle = (crankAngle + reelCrankSpeed * 360f * Time.deltaTime) % 360f;
                reelHandle.localRotation = handleRestRot * Quaternion.Euler(crankAngle, 0f, 0f);
            }
            if (reelBail != null)
            {
                Quaternion desired = bailRestRot * Quaternion.Euler(bailOpen ? -78f : 0f, 0f, 0f);
                reelBail.localRotation = Quaternion.Slerp(reelBail.localRotation, desired, Time.deltaTime * 14f);
            }
        }

        void UpdateFishingLine()
        {
            int idx = 0;
            if (guideJoints != null && guideJoints.Length > 0)
            {
                for (int i = 0; i < guideJoints.Length; i++)
                {
                    Vector3 gp = guideJoints[i] != null ? guideJoints[i].position : tip.position;
                    if (i > 0) gp -= rod.up * 0.012f;
                    line.SetPosition(idx++, gp);
                }
            }

            int remain = line.positionCount - idx;
            Vector3 from = tip.position;
            Vector3 to = currentFloatPos;
            for (int k = 0; k < remain; k++)
            {
                float f = remain <= 1 ? 1f : (float)k / (remain - 1);
                line.SetPosition(idx++, Vector3.Lerp(from, to, f) - Vector3.up * (currentLineSag * Mathf.Sin(Mathf.PI * f)));
            }
        }

        void PoseLegacyNodes(float t, int id, float now, float idle, float spin, float jet, float bang,
                             ref float rigBounceY, ref Vector3 targetFloat, ref float lineSag)
        {
            float kick = Mathf.Sin(Mathf.PI * Mathf.Clamp01(Age / 1.43f));
            rigBounceY += .127f * kick;
            float rodPitch = 5f + 39f * kick + 2f * idle + Mathf.Sin(t * 21f) * Mathf.Clamp01(progress * 6f - 5f) * 4f;
            if (head != null) head.localRotation = nod * Quaternion.Euler(-5f + 3f * idle, 6f * Mathf.Sin(t + id), 0f);
            if (rod != null) rod.localRotation = pitch * Quaternion.Euler(rodPitch, 0f, 0f);
            reelSpinAngle += Time.deltaTime * (fastReeling ? 1440f : 540f);
            if (reelPart != null) reelPart.localRotation = reelPartBase * Quaternion.Euler(reelSpinAngle, 0f, 0f);
        }
    }
}
