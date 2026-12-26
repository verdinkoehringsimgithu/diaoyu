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
        [HideInInspector] public long caught;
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

        // 霉运渐进变黑 & 能力药丸金光状态
        Renderer[] outfitRenderers;
        MaterialPropertyBlock charMpb;
        float smoothCurseDark;
        float smoothGoldGlow;
        int targetCurseStacks;
        bool targetGoldAura;
        Light hostGoldLight;
        bool isFemaleStreamer;
        int castStyleIndex;
        float smoothTurnToCam;
        Transform footShadowTr;
        MeshRenderer footShadowRenderer;
        static Texture2D sharedContactTex;
        static Material sharedContactMat;

        // Special Slapstick Pose Flags
        bool activeForceAPose;
        float activeSpaceFlight;
        float activeBangProgress;

        public bool IsHooked => Age >= Cycle && progress >= hookThreshold;
        public bool FishPulling => IsHooked && fishPulling;
        public float HookedElapsed => IsHooked ? (Time.time - hookedAtTime) : 0f;

        public Transform ArmRoot => rightUpperArmBone;
        public Transform Elbow => rightLowerArmBone;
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
                float headOffset = isFemaleStreamer ? 0.34f : 0.28f;
                return HeadWorldPos + Vector3.up * (headOffset * worldScale);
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
        Transform leftUpperArmBone, leftLowerArmBone, leftHandBone, leftFingersBone, leftThumbBone;
        Quaternion leftFingersRestRot, leftThumbRestRot;
        Transform rightUpperArmBone, rightLowerArmBone, rightHandBone, rightFingersBone, rightThumbBone;
        Quaternion rightFingersRestRot, rightThumbRestRot;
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
        internal int GiftPose;
        internal float GiftAge;
        float EelTime => LakeDirector.EelBeat(GiftAge);
        internal LineRenderer WhaleThread;
        internal Vector3 WhaleEye;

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

        public void SetVisualBuffState(int curseStacks, bool goldenAura)
        {
            targetCurseStacks = Mathf.Max(0, curseStacks);
            targetGoldAura = goldenAura;
        }

        public void ClearCharredSoot()
        {
            targetCurseStacks = 0;
            targetGoldAura = false;
            smoothCurseDark = 0f;
            smoothGoldGlow = 0f;
            if (outfitRenderers != null)
            {
                for (int i = 0; i < outfitRenderers.Length; i++)
                    if (outfitRenderers[i] != null) outfitRenderers[i].SetPropertyBlock(null);
            }
            if (hostGoldLight != null) hostGoldLight.enabled = false;
        }

        void UpdateCharacterBuffVisuals(float t)
        {
            if (outfitRenderers == null || outfitRenderers.Length == 0) return;

            // 仙女棒：越多越黑 (1层->0.42, 2层->0.66, 3层->0.81, 4层+->0.92 乌黑霉运人!)
            float desiredDark = targetCurseStacks <= 0 ? 0f
                : targetCurseStacks == 1 ? 0.42f
                : targetCurseStacks == 2 ? 0.66f
                : targetCurseStacks == 3 ? 0.81f
                : Mathf.Min(0.93f, 0.81f + (targetCurseStacks - 3) * 0.04f);

            float desiredGold = targetGoldAura ? 1f : 0f;
            float dt = Time.deltaTime;
            smoothCurseDark = Mathf.MoveTowards(smoothCurseDark, desiredDark, dt * 1.8f);
            smoothGoldGlow = Mathf.MoveTowards(smoothGoldGlow, desiredGold, dt * 2.4f);

            if (smoothCurseDark < 0.005f && smoothGoldGlow < 0.005f)
            {
                if (charMpb != null)
                {
                    charMpb.Clear();
                    for (int i = 0; i < outfitRenderers.Length; i++)
                        if (outfitRenderers[i] != null) outfitRenderers[i].SetPropertyBlock(null);
                }
                if (hostGoldLight != null && hostGoldLight.enabled) hostGoldLight.enabled = false;
                return;
            }

            if (charMpb == null) charMpb = new MaterialPropertyBlock();

            Color darkCol = new Color(0.08f, 0.07f, 0.10f, 1f);
            Color baseCol = Color.Lerp(Color.white, new Color(1.10f, 1.03f, 0.88f, 1f), smoothGoldGlow);
            Color finalTint = Color.Lerp(baseCol, darkCol, smoothCurseDark);

            float pulse = 0.52f + 0.18f * Mathf.Sin(t * 6.8f);
            Color goldEmit = new Color(1.25f, 0.82f, 0.16f, 1f) * (smoothGoldGlow * pulse);

            charMpb.SetColor("_Color", finalTint);
            charMpb.SetColor("_Tint", finalTint);
            charMpb.SetColor("_EmissionColor", goldEmit);

            for (int i = 0; i < outfitRenderers.Length; i++)
            {
                var r = outfitRenderers[i];
                if (r != null && r.gameObject.activeInHierarchy)
                    r.SetPropertyBlock(charMpb);
            }

            if (seatId == 0)
            {
                if (hostGoldLight == null && rig != null)
                {
                    var lgo = new GameObject("药丸金光灯");
                    lgo.transform.SetParent(rig, false);
                    lgo.transform.localPosition = new Vector3(0f, 1.15f, -0.45f);
                    hostGoldLight = lgo.AddComponent<Light>();
                    hostGoldLight.type = LightType.Point;
                    hostGoldLight.range = 4.6f;
                    hostGoldLight.color = new Color(1f, 0.82f, 0.28f);
                    hostGoldLight.shadows = LightShadows.None;
                }
                if (hostGoldLight != null)
                {
                    hostGoldLight.enabled = smoothGoldGlow > 0.02f;
                    hostGoldLight.intensity = smoothGoldGlow * (3.2f + 0.8f * Mathf.Sin(t * 7.2f));
                }
            }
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

            if (rig != null)
            {
                start = rig.localPosition;
                turn = rig.localRotation;
                scale = rig.localScale;
            }

            // 主播位 (seatId == 0)：替换为草帽青春女主播模型 (FemaleStreamer)，动态构建标准 T-Pose Humanoid Avatar，修正 180° 面向湖面朝向与精确比例，并继承 10 节柔性鱼竿！
            if (seatId == 0 && rig != null && !isFemaleStreamer)
            {
                if (string.IsNullOrEmpty(nickname) || nickname == "老周")
                    nickname = "小渔";

                var femalePrefab = Resources.Load<GameObject>("Characters/FemaleStreamer");
                if (femalePrefab != null)
                {
                    const float StreamerLocalScale = 1.36f;
                    const float OriginalMocapScale = 0.785f;

                    var femaleInst = Instantiate(femalePrefab, rig);
                    femaleInst.name = "FemaleStreamer";
                    femaleInst.transform.localPosition = Vector3.zero;
                    femaleInst.transform.localRotation = Quaternion.identity;
                    femaleInst.transform.localScale = Vector3.one;

                    var femaleAnim = femaleInst.GetComponent<Animator>();
                    if (femaleAnim != null)
                    {
                        Avatar builtAvatar = BuildStrawHatHumanoidAvatar(femaleInst);
                        if (builtAvatar != null && builtAvatar.isValid && builtAvatar.isHuman)
                            femaleAnim.avatar = builtAvatar;
                    }

                    // 精确继承原 MocapBody 180° Y 朝向，使草帽女主播正面朝向湖面抛竿，不再背对湖面！
                    femaleInst.transform.localPosition = Vector3.zero;
                    femaleInst.transform.localRotation = new Quaternion(0f, 1f, 0f, 0f);
                    femaleInst.transform.localScale = Vector3.one * StreamerLocalScale;

                    Transform newRodAttach = Find(femaleInst.transform, "RodAttach");
                    if (rod != null && newRodAttach != null)
                    {
                        rod.SetParent(newRodAttach, false);
                        rod.localPosition = Vector3.zero;
                        rod.localRotation = new Quaternion(0f, 1f, 0f, 0f);
                        rod.localScale = Vector3.one * (OriginalMocapScale / StreamerLocalScale);
                    }

                    // 立即将旧男角色节点脱离父级并销毁，防止 GetComponentInChildren 误抓已被禁用的旧 Animator 导致无动作及回退旧节点把鱼竿翻转 180°！
                    for (int c = rig.childCount - 1; c >= 0; c--)
                    {
                        Transform ch = rig.GetChild(c);
                        if (ch != femaleInst.transform)
                        {
                            ch.SetParent(null, false);
                            ch.gameObject.SetActive(false);
                            Destroy(ch.gameObject);
                        }
                    }

                    EnsureFootContactShadow();
                    if (femaleAnim != null)
                    {
                        femaleAnim.Rebind();
                        femaleAnim.Update(0f);
                    }

                    animator = femaleAnim;
                    isFemaleStreamer = true;
                }
            }

            if (animator == null)
                animator = GetComponentInChildren<Animator>(false) ?? GetComponentInChildren<Animator>(true);
            head = Find(transform, "Character01_Head") ?? Find(transform, "Head") ?? Find(transform, "head");

            if (!isFemaleStreamer)
                ApplySeatOutfit(seatId);

            if (isFemaleStreamer)
            {
                var smrs = rig != null ? rig.GetComponentsInChildren<SkinnedMeshRenderer>(true) : null;
                if (smrs != null && smrs.Length > 0)
                {
                    var bodyList = new List<Renderer>(smrs.Length);
                    for (int i = 0; i < smrs.Length; i++)
                    {
                        if (smrs[i] != null && (rod == null || !smrs[i].transform.IsChildOf(rod)))
                            bodyList.Add(smrs[i]);
                    }
                    outfitRenderers = bodyList.ToArray();
                }
            }
            if (outfitRenderers == null || outfitRenderers.Length == 0)
            {
                Transform graphics = Find(transform, "Graphics");
                if (graphics != null)
                    outfitRenderers = graphics.GetComponentsInChildren<Renderer>(true);
                else if (rig != null)
                    outfitRenderers = rig.GetComponentsInChildren<Renderer>(true);
            }

            if (outfitRenderers != null)
            {
                for (int i = 0; i < outfitRenderers.Length; i++)
                {
                    if (outfitRenderers[i] != null)
                    {
                        outfitRenderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                        outfitRenderers[i].receiveShadows = true;
                    }
                }
            }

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
            leftFingersBone = Find(rig != null ? rig : transform, "Fingers.L");
            leftThumbBone = Find(rig != null ? rig : transform, "Thumb.L");
            if (leftFingersBone) leftFingersRestRot = leftFingersBone.localRotation;
            if (leftThumbBone) leftThumbRestRot = leftThumbBone.localRotation;
            rightFingersBone = Find(rig != null ? rig : transform, "Fingers.R");
            rightThumbBone = Find(rig != null ? rig : transform, "Thumb.R");
            if (rightFingersBone != null) rightFingersRestRot = rightFingersBone.localRotation;
            if (rightThumbBone != null) rightThumbRestRot = rightThumbBone.localRotation;
        }

        static Avatar BuildStrawHatHumanoidAvatar(GameObject rootGo)
        {
            var allTrs = rootGo.GetComponentsInChildren<Transform>(true);
            var savedRots = new Quaternion[allTrs.Length];
            var byName = new Dictionary<string, Transform>(StringComparer.Ordinal);
            for (int i = 0; i < allTrs.Length; i++)
            {
                savedRots[i] = allTrs[i].localRotation;
                if (!byName.ContainsKey(allTrs[i].name))
                    byName[allTrs[i].name] = allTrs[i];
            }

            // 将 A-Pose 骨骼临时旋至精确标准 T-Pose，构建无偏移 Humanoid Avatar
            void SetTPoseRot(string boneName, Quaternion q)
            {
                if (byName.TryGetValue(boneName, out var b))
                    b.localRotation = q;
            }

            SetTPoseRot("UpperArm.L", new Quaternion(-0.030475f,  0.524405f, -0.016003f, 0.850773f));
            SetTPoseRot("Forearm.L",  new Quaternion( 0.000000f, -0.047544f,  0.000000f, 0.998869f));
            SetTPoseRot("Hand.L",     new Quaternion( 0.000000f,  0.020255f,  0.000000f, 0.999795f));
            SetTPoseRot("UpperArm.R", new Quaternion(-0.030475f, -0.524405f,  0.016003f, 0.850773f));
            SetTPoseRot("Forearm.R",  new Quaternion( 0.000000f,  0.047544f,  0.000000f, 0.998869f));
            SetTPoseRot("Hand.R",     new Quaternion( 0.000000f, -0.020255f,  0.000000f, 0.999795f));
            SetTPoseRot("Thigh.L",    new Quaternion( 0.997293f,  0.000000f, -0.073527f, 0.000000f));
            SetTPoseRot("Shin.L",     new Quaternion( 0.000000f,  0.016552f,  0.000000f, 0.999863f));
            SetTPoseRot("Foot.L",     new Quaternion(-0.395760f,  0.086278f,  0.007912f, 0.914258f));
            SetTPoseRot("Thigh.R",    new Quaternion( 0.997293f,  0.000000f,  0.073527f, 0.000000f));
            SetTPoseRot("Shin.R",     new Quaternion( 0.000000f, -0.016552f,  0.000000f, 0.999863f));
            SetTPoseRot("Foot.R",     new Quaternion(-0.395760f, -0.086278f, -0.007912f, 0.914258f));

            var skel = new SkeletonBone[allTrs.Length];
            for (int i = 0; i < allTrs.Length; i++)
            {
                skel[i] = new SkeletonBone
                {
                    name = allTrs[i].name,
                    position = allTrs[i].localPosition,
                    rotation = allTrs[i].localRotation,
                    scale = allTrs[i].localScale
                };
            }

            (HumanBodyBones human, string bone)[] pairs = new[]
            {
                (HumanBodyBones.Hips, "Hips"),
                (HumanBodyBones.Spine, "Spine"),
                (HumanBodyBones.Chest, "Chest"),
                (HumanBodyBones.Neck, "Neck"),
                (HumanBodyBones.Head, "Head"),
                (HumanBodyBones.LeftShoulder, "Clavicle.L"),
                (HumanBodyBones.LeftUpperArm, "UpperArm.L"),
                (HumanBodyBones.LeftLowerArm, "Forearm.L"),
                (HumanBodyBones.LeftHand, "Hand.L"),
                (HumanBodyBones.RightShoulder, "Clavicle.R"),
                (HumanBodyBones.RightUpperArm, "UpperArm.R"),
                (HumanBodyBones.RightLowerArm, "Forearm.R"),
                (HumanBodyBones.RightHand, "Hand.R"),
                (HumanBodyBones.LeftUpperLeg, "Thigh.L"),
                (HumanBodyBones.LeftLowerLeg, "Shin.L"),
                (HumanBodyBones.LeftFoot, "Foot.L"),
                (HumanBodyBones.LeftToes, "Toe.L"),
                (HumanBodyBones.RightUpperLeg, "Thigh.R"),
                (HumanBodyBones.RightLowerLeg, "Shin.R"),
                (HumanBodyBones.RightFoot, "Foot.R"),
                (HumanBodyBones.RightToes, "Toe.R")
            };

            string[] traitNames = HumanTrait.BoneName;
            var humanList = new List<HumanBone>(pairs.Length);
            for (int i = 0; i < pairs.Length; i++)
            {
                if (!byName.ContainsKey(pairs[i].bone)) continue;
                int traitIdx = (int)pairs[i].human;
                if (traitIdx < 0 || traitIdx >= traitNames.Length) continue;
                var hb = new HumanBone
                {
                    humanName = traitNames[traitIdx],
                    boneName = pairs[i].bone
                };
                hb.limit.useDefaultValues = true;
                humanList.Add(hb);
            }

            var desc = new HumanDescription
            {
                human = humanList.ToArray(),
                skeleton = skel,
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f,
                hasTranslationDoF = false
            };

            Avatar avatar = AvatarBuilder.BuildHumanAvatar(rootGo, desc);
            if (avatar != null)
                avatar.name = "StrawHatStreamer_HumanAvatar";
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
                Debug.LogError("[QingLan] StrawHatStreamer AvatarBuilder failed: valid=" + (avatar != null && avatar.isValid) + ", human=" + (avatar != null && avatar.isHuman));

            for (int i = 0; i < allTrs.Length; i++)
                allTrs[i].localRotation = savedRots[i];

            return avatar;
        }

        void EnsureFootContactShadow()
        {
            if (footShadowTr != null || rig == null) return;
            if (sharedContactTex == null)
            {
                const int sz = 64;
                sharedContactTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                sharedContactTex.wrapMode = TextureWrapMode.Clamp;
                var px = new Color32[sz * sz];
                for (int y = 0; y < sz; y++)
                {
                    float dy = (y + 0.5f) / sz * 2f - 1f;
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x + 0.5f) / sz * 2f - 1f;
                        float r2 = dx * dx + dy * dy;
                        float a = Mathf.Pow(Mathf.Clamp01(1f - r2), 2.1f) * 0.42f;
                        px[y * sz + x] = new Color32(18, 12, 10, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
                sharedContactTex.SetPixels32(px);
                sharedContactTex.Apply();
            }
            if (sharedContactMat == null)
            {
                Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Transparent");
                sharedContactMat = new Material(sh);
                sharedContactMat.mainTexture = sharedContactTex;
                sharedContactMat.renderQueue = 2460;
            }

            var qGo = new GameObject("FootContactShadow");
            qGo.transform.SetParent(transform, false);
            qGo.transform.localPosition = new Vector3(0f, 0.008f, 0f);
            qGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            qGo.transform.localScale = new Vector3(0.62f, 0.52f, 1f);

            var mf = qGo.AddComponent<MeshFilter>();
            var m = new Mesh { name = "FootShadowQuad" };
            m.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f)
            };
            m.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.RecalculateNormals();
            mf.sharedMesh = m;

            footShadowRenderer = qGo.AddComponent<MeshRenderer>();
            footShadowRenderer.sharedMaterial = sharedContactMat;
            footShadowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            footShadowRenderer.receiveShadows = false;
            footShadowTr = qGo.transform;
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
            if (animator == null || !animator.isActiveAndEnabled || !gameObject.activeInHierarchy || currentAnimState == stateName) return;
            currentAnimState = stateName;
            if (timeOffset >= 0f)
                animator.CrossFadeInFixedTime(stateName, fade, 0, timeOffset);
            else
                animator.CrossFadeInFixedTime(stateName, fade, 0);
        }

        int ActiveCastStyle => seatId == 0 ? (castStyleIndex % 3) : (seatId % 3);

        string CastWindupState =>
            (ActiveCastStyle == 1) ? "Spin_CastSide_Windup" :
            (ActiveCastStyle == 2) ? "Spin_CastOneHand_Windup" : "Spin_CastUp_Windup";

        string CastThrowState =>
            (ActiveCastStyle == 1) ? "Spin_CastSide_Throw" :
            (ActiveCastStyle == 2) ? "Spin_CastOneHand_Throw" : "Spin_CastUp_Throw";

        string CastToWaitState =>
            (ActiveCastStyle == 1) ? "Spin_CastSide_ToWait" :
            (ActiveCastStyle == 2) ? "Spin_CastOneHand_ToWait" : "Spin_CastUp_ToWait";

        float CastWindupOffset => (ActiveCastStyle == 0) ? 0.35f : 0.15f;

        float CastThrowOffset =>
            (ActiveCastStyle == 1) ? 0.18f :
            (ActiveCastStyle == 2) ? 0.24f : 0.56f;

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

        public float BitePoint => hookThreshold;
        public void SetFight(float fraction, bool surge)
        {
            progress = Mathf.Lerp(hookThreshold + .012f, 1f, fraction);
            fishPulling = surge;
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
            activeSpaceFlight = 0f;
            activeBangProgress = 0f;
            smoothTurnToCam = 0f;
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
            if (seatId == 0) castStyleIndex = (castStyleIndex + 1) % 3;
            castOriginWorld = tip != null ? (tip.position + Vector3.down * 0.22f) : (transform.position + Vector3.up * 1.6f);
            PlayAnim(CastWindupState, 0.18f, CastWindupOffset);
        }

        void EnterWaiting(float now)
        {
            state = ActionState.Waiting;
            hookAttachedToTip = false;
            nextFidgetAt = now + UnityEngine.Random.Range(2.0f, 3.8f);
            PlayAnim(seatId == 0 ? "Spin_Waiting_Mid" : "Spin_Waiting_Loop", 0.28f, (seatId * 2.9f + UnityEngine.Random.Range(0f, 3f)) % 12f);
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
            if (isBoot)
            {
                PlayAnim(isFemaleStreamer ? "Catch_Knee_Defeat" : "Stand_Idle_Freehand", 0.20f, 0.15f);
            }
            else if (isFemaleStreamer)
            {
                // 持竿动作作底，左臂在 LateUpdate 单独欢呼。
                PlayAnim("Spin_Waiting_Mid", 0.26f, 0.10f);
            }
            else
            {
                PlayAnim("Catch_SmallFish_Photo", 0.18f, (seatId * 0.7f) % 2f);
            }
        }

        public void Pose(float t, int id, bool giant, float spin, float jet, float bang, LakeEffects fx)
        {
            Pose(t, id, giant ? 1.25f : 1f, spin, false, 0f, jet, bang, 1, fx);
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
            float spaceFlightFactor, float bangProgress, int bangTier,
            LakeEffects fx)
        {
            if (rig == null || rod == null || tip == null || hook == null) return;
            if (!hasWaterSpot) { waterSpot = hook.position; hasWaterSpot = true; }

            seatId = id;
            bool host = id == 0;
            fastReeling = fx != null && fx.Fast;
            activeForceAPose = forceAPose;
            activeSpaceFlight = spaceFlightFactor;
            activeBangProgress = bangProgress;

            float now = Time.time;
            float age = Age;

            // 支持仙女棒显著变小 (低至 0.42x) 与能力药丸显著变大 (高达 1.85x)，平滑过渡不抖动！
            float desiredScale = Mathf.Clamp(targetBodyScale, 0.42f, 1.88f);
            CurrentBodyScale = Mathf.Lerp(CurrentBodyScale, desiredScale, 1f - Mathf.Exp(-6.5f * Time.deltaTime));

            UpdateCharacterBuffVisuals(t);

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
                rigBounceY += 0.018f * Mathf.Abs(Mathf.Sin(t * 22f + phaseSeed));

            Vector3 targetFloat = waterSpot;
            targetFloat.y += 0.034f * Mathf.Sin(t * 2.9f + phaseSeed);
            float lineSag = 0.14f;
            hookAttachedToTip = false;

            float ring = 2f;
            Vector3 ringCenter = waterSpot + Vector3.up * .04f;
            float desiredTurnToCam = 0f;

            if (animator != null)
            {
                if (host && (GiftPose==2 || (GiftPose==LakeDirector.Mirror && GiftAge<.78f)))
                {
                    animator.speed=1;
                    desiredReelWeight=.78f;
                    reelCrankSpeed=3;
                    PlayAnim("Spin_Waiting_Up",.14f);
                }
                else if (forceAPose || bangProgress > 0.001f || spaceFlightFactor > 0.05f || (host && GiftPose!=0))
                {
                    animator.speed = 1.0f;
                    desiredReelWeight = 0f;
                    reelCrankSpeed = 0f;
                    hookAttachedToTip = true;
                    PlayAnim(isFemaleStreamer ? "Stand_Female_Idle" : "Stand_Idle_Freehand", 0.12f);
                }
                else if (age < Cycle)
                {
                    state = ActionState.Landing;
                    animator.speed = lastCatchWasBoot ? 0.82f : 1.05f;
                    bailOpen = false;
                    desiredReelWeight = 0f;
                    reelCrankSpeed = 0f;
                    hookAttachedToTip = true;
                    targetBend = lastCatchWasBoot ? 0.04f : 0.12f;
                    lineSag = 0.02f;

                    if (age < 0.72f)
                        ring = age / 0.72f;

                    float env = ShowcaseEnvelope(age);
                    if (host && isFemaleStreamer && !lastCatchWasBoot)
                    {
                        desiredTurnToCam = 24f * env * Mathf.Clamp01(CheerHeight(age)*6);
                        if (!eyeCamera && !stowed)
                            rigBounceY += CheerHeight(age);
                    }
                    else if (!lastCatchWasBoot)
                    {
                        rigBounceY += env * 0.032f * Mathf.Abs(Mathf.Sin(age * 9.0f));
                    }
                }
                else if (progress < CastLandProgress)
                {
                    if (!castCycleActive) BeginCastCycle();
                    state = ActionState.Casting;
                    bailOpen = true;
                    desiredReelWeight = 0f;
                    reelCrankSpeed = 0f;

                    float castU = Mathf.Clamp01(progress / CastLandProgress);
                    float castAnimSpeed = (fastReeling ? 2.15f : 1.32f) * Mathf.Clamp(pace, 0.85f, 1.2f);
                    animator.speed = castAnimSpeed;

                    if (castU < 0.34f)
                    {
                        PlayAnim(CastWindupState, 0.14f, CastWindupOffset);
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
                            PlayAnim(CastThrowState, 0.08f, CastThrowOffset);
                        }

                        float throwClipElapsed = (now - throwStartTime) * castAnimSpeed;
                        if (!castReleased && castU >= 0.62f && (throwClipElapsed >= 0.44f || castU >= 0.82f))
                        {
                            castReleased = true;
                            releaseCastU = Mathf.Min(castU, 0.84f);
                        }

                        // 鱼饵出手后衔接动捕收势缓冲动作 (*_ToWait)，消除硬切卡顿！
                        if (castReleased && castU >= 0.80f)
                            PlayAnim(CastToWaitState, 0.22f);

                        if (!castReleased)
                        {
                            hookAttachedToTip = true;
                            float whipPulse = Mathf.Sin(Mathf.PI * Ease(0.34f, 0.74f, castU));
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
                        animator.speed = (fastReeling ? 1.65f : 1.0f) * speedJitter;
                        bailOpen = false;

                        if (now >= nextFidgetAt)
                        {
                            nextFidgetAt = now + (fastReeling ? UnityEngine.Random.Range(1.1f, 2.0f) : UnityEngine.Random.Range(2.3f, 4.4f));
                            int pick = (id + Mathf.FloorToInt(now * 1.4f)) % 5;
                            PlayAnim(
                                pick == 0 ? "Spin_Twitch_Side" :
                                pick == 1 ? "Waiting_Fidget01" :
                                pick == 2 ? "Spin_Twitch_Up" :
                                pick == 3 ? "Waiting_Fidget02" : "Spin_Waiting_Mid",
                                0.30f);
                        }

                        bool isTwitch = currentAnimState.StartsWith("Spin_Twitch");
                        desiredReelWeight = isTwitch ? 0.65f : (fastReeling ? 0.38f : 0.12f);
                        reelCrankSpeed = isTwitch ? (fastReeling ? 4.2f : 1.8f) : (fastReeling ? 2.2f : 0.35f);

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
                            }
                            currentAnimState = "";
                            PlayAnim("Spin_Strike", 0.08f);
                        }

                        state = ActionState.Fighting;
                        bailOpen = false;
                        float sinceHook = now - hookedAtTime;

                        Vector3 shoreDir = rig.position - waterSpot;
                        shoreDir.y = 0f;
                        Vector3 shoreNorm = shoreDir.sqrMagnitude > 0.001f ? shoreDir.normalized : -transform.forward;
                        Vector3 lateral = Vector3.Cross(Vector3.up, shoreNorm);
                        float dart = Mathf.Sin(t * (fishPulling ? 5.2f : 3.2f) + phaseSeed);

                        // 随大鱼左右挣扎游窜，动态平滑混合动捕库的左控竿、高顶竿、右控竿与起鱼抄网动作！
                        if (sinceHook >= 0.45f)
                        {
                            if (progress >= 0.88f)
                                PlayAnim("Spin_LandingNet", 0.26f);
                            else if (dart < -0.38f)
                                PlayAnim("Spin_Waiting_Left", 0.32f);
                            else if (dart > 0.38f)
                                PlayAnim("Spin_Waiting_Right", 0.32f);
                            else
                                PlayAnim("Spin_Waiting_Up", 0.28f);
                        }

                        animator.speed = (fishPulling ? (fastReeling ? 1.35f : 0.92f) : (fastReeling ? 2.05f : 1.12f)) * speedJitter;
                        desiredReelWeight = fishPulling ? 0.35f : 1.0f;
                        reelCrankSpeed = fishPulling ? (fastReeling ? 2.6f : 0.75f) : (fastReeling ? 8.5f : 3.3f);

                        float fightSpan = Mathf.Max(0.15f, 1f - hookThreshold);
                        float fightU = Mathf.Clamp01((progress - hookThreshold) / fightSpan);
                        float struggle = 0.16f * Mathf.Sin(t * (fastReeling ? 28f : 18f) + phaseSeed) + 0.10f * Mathf.Sin(t * 7.8f + id);

                        bool isGiant = CurrentBodyScale > 1.15f;
                        float baseArch = fishPulling ? (isGiant ? 1.38f : 1.24f) : (isGiant ? 1.10f : 0.94f);
                        targetBend = baseArch + struggle;

                        float pullDist = Mathf.Lerp(0.05f, 0.48f, fightU) - (fishPulling ? 0.12f : 0f);
                        targetFloat = waterSpot + shoreNorm * Mathf.Max(0f, pullDist)
                                    + lateral * ((fishPulling ? 0.34f : 0.18f) * dart);
                        targetFloat.y = waterSpot.y - (fishPulling ? 0.07f : 0.03f) + 0.035f * Mathf.Sin(t * 23f + phaseSeed);
                        lineSag = 0.006f;
                        if (eyeCamera)
                        {
                            float run = Mathf.Clamp((waterSpot - rig.position).magnitude * .16f, .55f, 1.45f);
                            targetFloat -= lateral * (run * sidePull) + shoreNorm * (.48f * resistance);
                            targetFloat.y -= .13f * biteJolt;
                            lineSag = givingLine ? .17f * (1 - resistance) : .006f;
                        }

                        ring = Mathf.Repeat(t * (fishPulling ? 2.4f : 1.65f) + id * 0.31f, 1f);
                        ringCenter = new Vector3(targetFloat.x, waterSpot.y + 0.04f, targetFloat.z);
                        if (fx != null && t >= rippleAt && (host || fishPulling))
                        {
                            if (eyeCamera)
                            {
                                bool active = fishPulling || biteJolt > .25f;
                                rippleAt = t + (active ? .18f : .75f);
                                if (active) fx.Splash(ringCenter, new Color(.5f, .92f, 1f), fishPulling ? 24 : 15);
                            }
                            else
                            {
                                rippleAt = t + (host ? (fishPulling ? 0.20f : 0.32f) : 0.54f);
                                fx.Splash(ringCenter, new Color(.40f, .86f, 1f), host ? (fishPulling ? 18 : 11) : 6);
                            }
                        }
                    }
                }

                if (animator.layerCount > 1)
                {
                    currentReelWeight = Mathf.MoveTowards(currentReelWeight, desiredReelWeight, Time.deltaTime * 4.2f);
                    animator.SetLayerWeight(1, currentReelWeight);
                }
            }
            else
            {
                PoseLegacyNodes(t, id, now, idle, spinYaw, spaceFlightFactor, bangProgress, ref rigBounceY, ref targetFloat, ref lineSag);
            }

            if(seatId==0 && GiftPose==LakeDirector.Mirror)
                desiredTurnToCam=65f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.28f,1.83f,EelTime))
                    *Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.36f,2.72f,EelTime));
            smoothTurnToCam = Mathf.Lerp(smoothTurnToCam, desiredTurnToCam, 1f - Mathf.Exp(-7.5f * Time.deltaTime));

            if (ring >= 1f && now - castRippleStart < 0.68f)
            {
                ring = (now - castRippleStart) / 0.68f;
                ringCenter = waterSpot + Vector3.up * .04f;
            }

            float parentScaleY = Mathf.Max(0.45f, transform.lossyScale.y);

            if (bangProgress > 0.001f && bangProgress < 0.999f)
            {
                EvaluateBombFlight(bangProgress, bangTier, out float worldAirY, out Quaternion chaoticSpin, out _);
                float localAirY = worldAirY / parentScaleY;
                Vector3 pivotLift = Vector3.up * 0.88f;
                rig.localScale = scale * CurrentBodyScale;
                rig.localRotation = turn * chaoticSpin;
                rig.localPosition = start + Vector3.up * (rigBounceY + localAirY) + pivotLift - (chaoticSpin * pivotLift);
            }
            else
            {
                float localHoverY = hoverWorldHeight / parentScaleY;
                rig.localPosition = start + Vector3.up * (rigBounceY + localHoverY);
                rig.localScale = scale * CurrentBodyScale;
                rig.localRotation = turn * Quaternion.Euler(0f, spinYaw + smoothTurnToCam, spaceFlightFactor * 16f * Mathf.Sin(4.2f * t));
            }

            if (footShadowTr != null && footShadowRenderer != null)
            {
                float liftWorld = (bangProgress > 0.001f && bangProgress < 0.999f) ? 2.0f : hoverWorldHeight;
                if (host && isFemaleStreamer && age < Cycle && !lastCatchWasBoot)
                    liftWorld += Mathf.Max(0f, rigBounceY) * parentScaleY;
                bool grounded = !forceAPose && spaceFlightFactor < 0.08f && liftWorld < 1.2f;
                footShadowRenderer.enabled = grounded;
                if (grounded)
                {
                    float airFade = Mathf.Clamp01(1f - liftWorld / 1.2f);
                    float s = CurrentBodyScale * Mathf.Lerp(0.55f, 1.0f, airFade);
                    footShadowTr.localPosition = new Vector3(start.x, 0.008f, start.z);
                    footShadowTr.localScale = new Vector3(0.62f * s, 0.52f * s, 1f);
                }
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

        [System.NonSerialized] public Camera eyeCamera;
        [System.NonSerialized] public bool givingLine;

        [NonSerialized] public float lift, resistance, biteJolt, sidePull;
        SkinnedMeshRenderer bodySkin;
        Mesh fullBody, armsOnly, hatless;

        // Only the personal demo's StrawHat_Mesh has this normalized crown and brim.
        void PrepareHatless()
        {
            if(hatless || !fullBody || !fullBody.name.StartsWith("StrawHat_Mesh"))return;
            hatless=Instantiate(fullBody);
            hatless.name="电鳗演出临时去帽";
            var v=fullBody.vertices;
            for(int sub=0;sub<fullBody.subMeshCount;sub++){
                var src=fullBody.GetTriangles(sub);
                var keep=new List<int>(src.Length);
                for(int i=0;i<src.Length;i+=3){
                    var center=(v[src[i]]+v[src[i+1]]+v[src[i+2]])/3f;
                    if(center.y>.89f || (center.y>.828f && center.x*center.x+center.z*center.z>.012f))continue;
                    keep.Add(src[i]);keep.Add(src[i+1]);keep.Add(src[i+2]);
                }
                hatless.SetTriangles(keep,sub,false);
            }
        }

        // The hat, hair and body share one skin. Keep only limb triangles for the local view.
        internal void SetArmView(bool firstPerson)
        {
            bool showHair=GiftPose==LakeDirector.Mirror && EelTime>1.03f && EelTime<3.18f && isActiveAndEnabled;
            if (!bodySkin && (firstPerson || showHair) && isFemaleStreamer && rightUpperArmBone)
            {
                foreach (var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (skin.transform.IsChildOf(rod) || !skin.sharedMesh || !skin.sharedMesh.isReadable) continue;
                    var bones = skin.bones;
                    var arm = Array.ConvertAll(bones, b => b && b.IsChildOf(rightUpperArmBone));
                    var weights = skin.sharedMesh.boneWeights;
                    if (weights.Length == 0 || !Array.Exists(arm, v => v)) continue;
                    fullBody = skin.sharedMesh;
                    bodySkin = skin;
                    armsOnly = Instantiate(fullBody);
                    armsOnly.name = "第一视角持竿手臂";
                    for (int sub = 0; sub < fullBody.subMeshCount; sub++)
                    {
                        var src = fullBody.GetTriangles(sub);
                        var keep = new List<int>();
                        for (int i = 0; i < src.Length; i += 3)
                        {
                            if (!arm[weights[src[i]].boneIndex0] || !arm[weights[src[i+1]].boneIndex0]
                                || !arm[weights[src[i+2]].boneIndex0]) continue;
                            keep.Add(src[i]); keep.Add(src[i+1]); keep.Add(src[i+2]);
                        }
                        armsOnly.SetTriangles(keep, sub, false);
                    }
                    break;
                }
            }
            if (!bodySkin) return;
            if(showHair)PrepareHatless();
            var desired = firstPerson ? armsOnly : showHair && hatless ? hatless : fullBody;
            if (bodySkin.sharedMesh != desired) bodySkin.sharedMesh = desired;
        }

        void OnDisable() { SetArmView(false); }
        void OnDestroy() { if (armsOnly) Destroy(armsOnly); if(hatless) Destroy(hatless); }

        // Pose the wrist after the humanoid animation, before bending the rod and tracing the line.
        void PoseFirstPerson()
        {
            if (!eyeCamera || !rightHandBone || !rod.IsChildOf(rightHandBone) || Age < Cycle) return;
            var cam = eyeCamera.transform;
            float width = Mathf.Clamp(eyeCamera.aspect, .5f, 1f);
            float bob = Mathf.Sin(Time.time * 4.7f) * (.006f + lift * .018f)
                + resistance * .017f * Mathf.Sin(Time.time * 19f);
            float rise = lift * (1f - .68f * resistance) + .40f * biteJolt;
            Vector3 grip = new Vector3((.32f + .075f * lift + .105f * sidePull) * width,
                -.34f + .245f * rise + bob + .07f * resistance,
                .73f - .18f * rise + .13f * resistance);
            if (eyeCamera.aspect < 1) grip.y -= .06f;
            if (rightLowerArmBone)
                rightLowerArmBone.position = cam.TransformPoint(new Vector3(.48f * width, -.52f, .26f) * CurrentBodyScale);
            rightHandBone.position = cam.TransformPoint(grip * CurrentBodyScale);
            Vector3 shaft = rodJoints != null && rodJoints.Length > 1 ? rodJoints[1].position - rodJoints[0].position : tip.position - rod.position;
            Vector3 aim = cam.TransformDirection(new Vector3((.015f + .074f * lift + .23f * sidePull) * width, .165f + .49f * rise + 1.8f * bob + .105f * resistance, 1));
            rightHandBone.rotation = Quaternion.FromToRotation(shaft, aim) * rightHandBone.rotation;
        }

        // Match the first strike, second run and final lift to the whale animation.
        internal Transform[] ShockJoints() => new[]{
            hipsBone,chestBone,headBone,
            leftUpperArmBone,leftLowerArmBone,leftHandBone,
            rightUpperArmBone,rightLowerArmBone,rightHandBone,
            leftUpperLegBone,leftLowerLegBone,leftFootBone,
            rightUpperLegBone,rightLowerLegBone,rightFootBone
        };
        internal Vector3 MirrorMouth;
        internal Vector3 MirrorFace => headBone ? headBone.position : HeadWorldPos;
        internal LineRenderer MirrorLine;
        float WhaleLoad {
            get {
                float t=GiftAge*1.25f;
                float hit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.26f,.73f,t));
                float slack=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.25f,3.11f,t));
                return hit*slack*(.82f+.18f*Mathf.Cos((t-.71f)*4.1f));
            }
        }

        internal Transform GiftTip => tip ? tip : RightHandBone;
        void LateUpdate()
        {
            if (rig == null || rod == null || tip == null || hook == null) return;

            if (seatId == 0) SetArmView(eyeCamera != null);
            if (animator != null)
            {
                ApplyCharacterExpression();
                if(seatId==0) PlantFeet();
                if(seatId==0 && GiftPose==LakeDirector.Mirror && MirrorLine)
                {
                    bool hooked=GiftAge<.78f;
                    rod.gameObject.SetActive(hooked);
                    MirrorLine.enabled=hooked;
                    if(hooked){
                        currentFloatPos=MirrorMouth;
                        currentBend=.6f;
                        ApplyMultiJointRodBend();
                        MirrorLine.SetPosition(0,tip.position);
                        MirrorLine.SetPosition(1,MirrorMouth);
                    }
                }
                if (seatId==0 && GiftPose==2 && WhaleThread)
                {
                    if (!rod.gameObject.activeSelf) rod.gameObject.SetActive(true);
                    currentFloatPos=WhaleEye;
                    currentBend=.22f+1.23f*WhaleLoad;
                    ApplyMultiJointRodBend();
                    ApplyReelMechanics();
                    for(int j=0;j<=8;j++){
                        float f=j/8f;
                        WhaleThread.SetPosition(j,Vector3.Lerp(tip.position,WhaleEye,f)-Vector3.up*(.042f*Mathf.Sin(f*Mathf.PI)));
                    }
                }
                if (!stowed)
                {
                    float bend = eyeCamera && (givingLine || lift > .02f || biteJolt > .01f)
                        ? Mathf.Min(1.5f, .22f + lift * .70f + resistance * 1.43f + biteJolt * 1.2f) : targetBend;
                    currentBend = Mathf.Lerp(currentBend, Mathf.Max(0f, bend), 1f - Mathf.Exp(-12f * Time.deltaTime));
                    if (eyeCamera && (givingLine || biteJolt > .05f)) reelCrankSpeed = 0;
                    PoseFirstPerson();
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

        const float Takeoff = .32f;
        float AirTime => lastCatchWasBig ? .72f : .62f;

        float CheerHeight(float age)
        {
            float u = Mathf.Clamp01((age - Takeoff) / AirTime);
            // Ballistic arc. Keep the feet on the deck during the wind-up and landing.
            return 4f * u * (1f - u) * (lastCatchWasBig ? .65f : .48f) * CurrentBodyScale;
        }

        static float CheerBeat(float time, float start, float peak, float end)
        {
            return Mathf.SmoothStep(0f, 1f, (time - start) / (peak - start))
                 * Mathf.SmoothStep(1f, 0f, (time - peak) / (end - peak));
        }

        // Solve each leg back to its animated ankle position after lowering the hips.
        static void CushionLeg(Transform thigh, Transform shin, Transform foot, Vector3 drop, Vector3 front)
        {
            if (!thigh || !shin || !foot) return;
            Vector3 target = foot.position - drop;
            Vector3 axis = target - thigh.position;
            float distance = axis.magnitude;
            if (distance < .001f) return;
            axis /= distance;
            Vector3 upper = shin.position - thigh.position;
            float along = (upper.sqrMagnitude - (foot.position - shin.position).sqrMagnitude
                + distance * distance) / (2f * distance);
            Vector3 pole = Vector3.ProjectOnPlane(upper - drop * .5f, axis);
            if (pole.sqrMagnitude < .00001f) pole = Vector3.ProjectOnPlane(front, axis);
            float offset = Mathf.Sqrt(Mathf.Max(0f, upper.sqrMagnitude - along * along));
            Quaternion ankle = foot.rotation;
            thigh.rotation = Quaternion.FromToRotation(upper, axis * along + pole.normalized * offset) * thigh.rotation;
            shin.rotation = Quaternion.FromToRotation(foot.position - shin.position, target - shin.position) * shin.rotation;
            foot.rotation = ankle;
        }

        void CheerJump(float age, Vector3 right, Vector3 lakeDir)
        {
            float land = Takeoff + AirTime;
            if (age >= land + .64f) return;
            Vector3 front = Vector3.Cross(right, Vector3.up).normalized;
            if (Vector3.Dot(front, lakeDir) < 0) front = -front;
            float squat = .13f * CheerBeat(age, .025f, .20f, Takeoff)
                        + .16f * CheerBeat(age, land, land + .115f, land + .41f);
            if (hipsBone && squat > .0001f)
            {
                Vector3 drop = Vector3.down * (squat * rig.lossyScale.y);
                hipsBone.position += drop;
                CushionLeg(leftUpperLegBone, leftLowerLegBone, leftFootBone, drop, front);
                CushionLeg(rightUpperLegBone, rightLowerLegBone, rightFootBone, drop, front);
            }

            if (!leftUpperArmBone || !leftLowerArmBone || !leftHandBone) return;
            float blend = Mathf.SmoothStep(0f, 1f, (age - .04f) / .16f)
                        * Mathf.SmoothStep(1f, 0f, (age - land - .32f) / .32f);
            if (blend <= 0f) return;
            // Lead with a bent elbow in front of the chest, then straighten both segments overhead.
            float reach = Mathf.SmoothStep(0f, 1f, (age - .18f) / .25f)
                        * Mathf.SmoothStep(1f, 0f, (age - land + .04f) / .36f);
            Vector3 high = (Vector3.up + front * .105f - right * .08f).normalized;
            Vector3 upper = Vector3.Slerp((front * .52f - right * .35f - Vector3.up * .78f).normalized, high, reach);
            Vector3 lower = Vector3.Slerp((front * .74f + Vector3.up * .66f).normalized, high, reach);
            AimLimb(leftUpperArmBone, leftLowerArmBone, null, upper, blend);
            AimLimb(leftLowerArmBone, leftHandBone, null, lower, blend);
            if (leftFingersBone) leftFingersBone.localRotation = leftFingersRestRot * Quaternion.Euler(0, 0, -72f * blend);
            if (leftThumbBone) leftThumbBone.localRotation = leftThumbRestRot * Quaternion.Euler(-22f * blend, 0, -28f * blend);
        }

        // Cache support points relative to the rig, so a camera reframe never pins feet in world space.
        Vector3 leftRest,rightRest;
        Quaternion leftSole,rightSole;
        bool planted;
        float contact;
        void PlantFeet()
        {
            if(!leftFootBone || !rightFootBone || !hipsBone || !rig) return;
            bool airborne=GiftPose==3 && GiftAge<8 || GiftPose==5 && GiftAge>=2 && GiftAge<9.18f
                || GiftPose==6 && GiftAge>=3.38f && GiftAge<10.47f || GiftPose==1 && GiftAge>1.29f && GiftAge<2.95f
                || GiftPose==LakeDirector.GreenWand || GiftPose==0 && Age<Cycle && (lastCatchWasBoot || CheerHeight(Age)>.002f);
            if(footShadowRenderer && airborne && GiftPose!=0) footShadowRenderer.enabled=false;
            if(airborne || eyeCamera){contact=0;return;}
            if(!planted){
                leftRest=rig.InverseTransformPoint(leftFootBone.position);
                rightRest=rig.InverseTransformPoint(rightFootBone.position);
                leftSole=Quaternion.Inverse(rig.rotation)*leftFootBone.rotation;
                rightSole=Quaternion.Inverse(rig.rotation)*rightFootBone.rotation;
                planted=true;
            }
            contact=Mathf.MoveTowards(contact,1,Time.deltaTime*8);
            var l=rig.TransformPoint(leftRest);
            var r=rig.TransformPoint(rightRest);
            // A pair of short alternating steps during the eel turn, not a planted spin.
            if(GiftPose==LakeDirector.Mirror && Mathf.Abs(smoothTurnToCam)>.1f){
                float step=Mathf.Clamp01(smoothTurnToCam/65f);
                var basis=rig.rotation*Quaternion.Inverse(Quaternion.Euler(0,smoothTurnToCam,0));
                float strideL=Ease(0,.5f,step),strideR=Ease(.5f,1,step);
                Vector3 StepPoint(Vector3 rest,float stride){
                    return rig.position + basis*Quaternion.Euler(0,65*stride,0)*Vector3.Scale(rig.lossyScale,rest)
                        + Vector3.up*(.094f*Mathf.Sin(Mathf.PI*stride));
                }
                l=StepPoint(leftRest,strideL);r=StepPoint(rightRest,strideR);
            }
            var shift=(l+r-leftFootBone.position-rightFootBone.position)*.5f;
            hipsBone.position+=Vector3.ClampMagnitude(shift,.17f)*contact;
            float Slack(Transform thigh,Transform knee,Transform ankle,Vector3 target){
                if(!thigh || !knee)return 0;
                return Vector3.Distance(thigh.position,target)-Vector3.Distance(thigh.position,knee.position)-Vector3.Distance(knee.position,ankle.position);
            }
            float extra=Mathf.Max(Slack(leftUpperLegBone,leftLowerLegBone,leftFootBone,l),Slack(rightUpperLegBone,rightLowerLegBone,rightFootBone,r));
            hipsBone.position-=Vector3.up*(contact*Mathf.Clamp(extra*1.12f+.003f,0,.12f));
            CushionLeg(leftUpperLegBone,leftLowerLegBone,leftFootBone,(leftFootBone.position-l)*contact,rig.forward);
            CushionLeg(rightUpperLegBone,rightLowerLegBone,rightFootBone,(rightFootBone.position-r)*contact,rig.forward);
            leftFootBone.rotation=Quaternion.Slerp(leftFootBone.rotation,rig.rotation*leftSole,contact);
            rightFootBone.rotation=Quaternion.Slerp(rightFootBone.rotation,rig.rotation*rightSole,contact);
        }

        void React(Vector3 right,Vector3 up)
        {
            float s=GiftAge;
            Vector3 front=Vector3.Cross(right,up).normalized;
            float duck=0,lean=0,tilt=0,twist=0;
            float wave=Mathf.Sin(s*6);
            bool flight=false;
            void Arm(int side,Vector3 upper,Vector3 fore,float w){
                var shoulder=side<0?leftUpperArmBone:rightUpperArmBone;
                var elbow=side<0?leftLowerArmBone:rightLowerArmBone;
                var hand=side<0?leftHandBone:rightHandBone;
                AimLimb(shoulder,elbow,null,upper.normalized,w);
                AimLimb(elbow,hand,null,fore.normalized,w);
            }
            if(GiftPose==1){
                float brace=Ease(.36f,1.12f,s)*Ease(2.71f,2.23f,s);
                lean=-16*Ease(0,.32f,s)+43*brace+16*Ease(2.7f,2.34f,s);
                duck=.19f*brace;tilt=4*brace*Mathf.Sin(32*s);
                for(int k=-1;k<=1;k+=2)Arm(k,front+right*k*.59f+up*.44f,up-right*k*.52f-front*.45f,brace);
            }else if(GiftPose==3){
                if(s<8){
                    lean=13+10*wave;tilt=19*Mathf.Sin(8*s);
                    for(int k=-1;k<=1;k+=2)Arm(k,right*k-up*.75f,front-right*k*.5f-up*.34f,.9f);
                }else{
                    float wobble=Ease(10,9.51f,s);
                    duck=(.09f+.06f*wave)*wobble;tilt=21*Mathf.Sin(6*(s-8))*wobble;
                    lean=14*wobble;twist=15*wave*wobble;
                    Arm(1,right*.6f+front,up-right*.66f, Ease(8,8.32f,s)*wobble);
                    Arm(-1,-right-up*.34f,-right+front*.33f,wobble);
                    if(headBone)headBone.rotation=Quaternion.AngleAxis(23*Mathf.Sin(30*s)*Ease(9.41f,9.63f,s)*wobble,up)*headBone.rotation;
                }
            }else if(GiftPose==5 || GiftPose==6){
                bool bomb=GiftPose==5;
                float lift=bomb?2:3.38f, land=bomb?9.18f:10.47f;
                flight=s>=lift && s<land;
                if(flight){
                    float rate=bomb?4.2f:8.3f;
                    float beat=Mathf.Sin(s*rate);
                    lean=18*beat;tilt=14*wave;twist=18*Mathf.Cos(s*rate);
                    for(int k=-1;k<=1;k+=2){
                        float w=beat*k;
                        Arm(k,right*k+up*(.46f+w)+front*.31f,up*(.6f-w)+front-right*k*.39f,.94f);
                        var thigh=k<0?leftUpperLegBone:rightUpperLegBone;
                        var knee=k<0?leftLowerLegBone:rightLowerLegBone;
                        var ankle=k<0?leftFootBone:rightFootBone;
                        AimLimb(thigh,knee,null,-up+front*(.71f+w)+right*k*.28f,.93f);
                        AimLimb(knee,ankle,null,-up-front*(.69f-.46f*w),.92f);
                    }
                    if(bomb)Arm(1,right+up*.48f,up-right*.87f,Ease(4.4f,5,s)*Ease(6.6f,5.6f,s));
                }else{
                    float w=s<lift?Ease(lift-1.26f,lift,s):Ease(land+(bomb?.81f:1.48f),land,s);
                    duck=.24f*w;lean=(bomb||s>=land?28:-24)*w;
                    for(int k=-1;k<=1;k+=2)Arm(k,front+right*k*.49f-up*.31f,front+up*.47f,w);
                }
            }else duck=.21f*Ease(0,.31f,s)*Ease(3.5f,3.03f,s);
            ApplyTorsoTilt(right,front,lean,tilt,twist);
            if(hipsBone && duck>0){
                var drop=Vector3.down*duck;
                hipsBone.position+=drop;
                CushionLeg(leftUpperLegBone,leftLowerLegBone,leftFootBone,drop,front);
                CushionLeg(rightUpperLegBone,rightLowerLegBone,rightFootBone,drop,front);
            }
        }

        void ApplyCharacterExpression()
        {
            if (spineBone == null || chestBone == null) return;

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

            if (isFemaleStreamer)
            {
                if (leftFingersBone) leftFingersBone.localRotation = leftFingersRestRot;
                if (leftThumbBone) leftThumbBone.localRotation = leftThumbRestRot;
            }

            if(seatId==0 && (GiftPose==1 || GiftPose==3 || GiftPose==5 || GiftPose==6 || GiftPose==LakeDirector.GreenWand)){
                React(bodyRight,bodyUp);
                return;
            }
            // 1. 【甜甜圈丢入河中 A-Pose 高速水上飞轮】 或 【炸飞空中翻滚】
            if (activeForceAPose || (activeBangProgress > 0.001f && activeBangProgress < 0.92f))
            {
                float spread = activeForceAPose ? 0.74f : (0.86f + 0.14f * Mathf.Sin(t * 20f));
                float down = activeForceAPose ? 0.67f : 0.45f;

                Vector3 leftArmDir = (-bodyRight * spread - bodyUp * down).normalized;
                Vector3 rightArmDir = (bodyRight * spread - bodyUp * down).normalized;
                AimLimb(leftUpperArmBone, leftLowerArmBone, leftHandBone, leftArmDir, 1f);
                AimLimb(rightUpperArmBone, rightLowerArmBone, rightHandBone, rightArmDir, 1f);

                float legSpread = activeForceAPose ? 0.19f : 0.34f;
                Vector3 leftLegDir = (-bodyUp - bodyRight * legSpread).normalized;
                Vector3 rightLegDir = (-bodyUp + bodyRight * legSpread).normalized;
                AimLimb(leftUpperLegBone, leftLowerLegBone, leftFootBone, leftLegDir, 0.92f);
                AimLimb(rightUpperLegBone, rightLowerLegBone, rightFootBone, rightLegDir, 0.92f);
                return;
            }

            // 2. 【爱的爆炸：飞入外太空星空背景失重漂浮游泳姿态】
            if (activeSpaceFlight > 0.08f)
            {
                Vector3 bodyFwd = Vector3.Cross(bodyRight, bodyUp).normalized;
                float sway = Mathf.Sin(t * 3.8f);
                float kick = Mathf.Sin(t * 6.4f);
                float wSp = Mathf.Clamp01(activeSpaceFlight * 1.3f);

                ApplyTorsoTilt(bodyRight, bodyFwd, 16f * Mathf.Cos(t * 2.8f) * wSp, 14f * sway * wSp, 12f * sway * wSp);

                Vector3 lSwim = (-bodyRight * 0.80f + bodyUp * (0.45f + 0.38f * sway) + bodyFwd * 0.18f).normalized;
                Vector3 rSwim = (bodyRight * 0.80f + bodyUp * (0.45f - 0.38f * sway) + bodyFwd * 0.18f).normalized;
                AimLimb(leftUpperArmBone, leftLowerArmBone, leftHandBone, lSwim, wSp * 0.88f);
                AimLimb(rightUpperArmBone, rightLowerArmBone, rightHandBone, rSwim, wSp * 0.88f);

                Vector3 lKick = (-bodyUp + bodyFwd * (0.28f * kick) - bodyRight * 0.16f).normalized;
                Vector3 rKick = (-bodyUp - bodyFwd * (0.28f * kick) + bodyRight * 0.16f).normalized;
                AimLimb(leftUpperLegBone, leftLowerLegBone, leftFootBone, lKick, wSp * 0.65f);
                AimLimb(rightUpperLegBone, rightLowerLegBone, rightFootBone, rKick, wSp * 0.65f);
                return;
            }

            if (seatId==0 && GiftPose==2)
            {
                float phase=GiftAge*1.25f;
                float weight=WhaleLoad;
                float pull=Mathf.Sin((phase-1.04f)*4.1f);
                var direction=Vector3.ProjectOnPlane(waterSpot-rig.position,Vector3.up).normalized;
                var axis=Vector3.Cross(direction,Vector3.up);
                ApplyTorsoTilt(axis, direction,weight*(5+29*pull),4*weight,weight*(10*pull-5));
                if(hipsBone){
                    var drop=(Vector3.down*(.18f-.07f*pull)-direction*(.12f+.08f*pull))*weight;
                    hipsBone.position+=drop;
                    CushionLeg(leftUpperLegBone,leftLowerLegBone,leftFootBone,drop,direction);
                    CushionLeg(rightUpperLegBone,rightLowerLegBone,rightFootBone,drop,direction);
                }
                return;
            }
            if (seatId==0 && GiftPose==LakeDirector.Mirror)
            {
                float shock=CheerBeat(EelTime,.79f,.99f,1.82f);
                float jerk=Mathf.Sin(53*GiftAge)*shock;
                float rub=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.74f,2.15f,EelTime))
                    *Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.06f,2.71f,EelTime));
                ApplyTorsoTilt(bodyRight,rig.forward,jerk*10,jerk*6+rub*7,jerk*7+rub*32);
                if(headBone)headBone.rotation=Quaternion.AngleAxis(jerk*14-12* rub,rig.forward)*headBone.rotation;
                if(shock>0){
                    AimLimb(leftUpperArmBone,leftLowerArmBone,leftHandBone,-bodyRight+bodyUp*(.58f-jerk*.5f),shock);
                    AimLimb(rightUpperArmBone,rightLowerArmBone,rightHandBone,bodyRight+bodyUp*(.58f+jerk*.5f),shock);
                }
                if(rub>0 && rightHandBone && headBone){
                    AimLimb(rightUpperArmBone,rightLowerArmBone,null,bodyRight+bodyUp*.65f,rub);
                    var target=headBone.position+bodyUp*(.28f+.06f*Mathf.Sin(GiftAge*21))+bodyRight*.32f;
                    AimLimb(rightLowerArmBone,rightHandBone,null,(target-rightLowerArmBone.position).normalized,rub);
                }
                return;
            }
            if (seatId==0 && GiftPose==4)
            {
                // Follow the net from the lake toward the chest.
                float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4f,5.9f,GiftAge))
                    * Mathf.SmoothStep(0,1,Mathf.InverseLerp(7.2f,6.3f,GiftAge));
                float reach=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(2.9f,6.6f,GiftAge));
                ApplyTorsoTilt(bodyRight,rig.forward,7f*turn-6f*reach,3f*Mathf.Sin(4*GiftAge),-35f*turn);
                AimLimb(rightUpperArmBone,rightLowerArmBone,rightHandBone,
                    (Vector3.Cross(bodyRight,bodyUp)+bodyRight*.45f+bodyUp*(reach-.4f)).normalized,.8f*reach);
                return;
            }
            if (stowed) return;

            // 草帽女主播持竿时右手四指 (+Z 旋向掌心) 与拇指自然合拢握紧鱼竿手柄，不累加无漂移
            if (isFemaleStreamer && rightFingersBone != null)
            {
                if (age >= Cycle || !lastCatchWasBoot)
                {
                    rightFingersBone.localRotation = rightFingersRestRot * Quaternion.Euler(0f, 0f, 52f);
                    if (rightThumbBone != null)
                        rightThumbBone.localRotation = rightThumbRestRot * Quaternion.Euler(-16f, 0f, 22f);
                }
                else
                {
                    rightFingersBone.localRotation = rightFingersRestRot;
                    if (rightThumbBone != null)
                        rightThumbBone.localRotation = rightThumbRestRot;
                }
            }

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

            // 3. 出鱼展示 / 霉运沮丧：保留动捕动作的自然韵律，仅叠加轻盈柔美的微律动，彻底告别生硬掰关节！
            if (age < Cycle)
            {
                float w = ShowcaseEnvelope(age);
                if (!lastCatchWasBoot)
                {
                    if (isFemaleStreamer)
                    {
                        // 右手持竿，起跳时挺胸抬头，落地时收拳屈膝。
                        float airborne = Mathf.Sin(Mathf.PI * Mathf.Clamp01((age - Takeoff) / AirTime));
                        float windup = CheerBeat(age, .03f, .20f, Takeoff);
                        smoothLeanBack = Mathf.Lerp(smoothLeanBack, 5f * airborne - 8f * windup, dt * 14f);
                        smoothSideTilt = Mathf.Lerp(smoothSideTilt, 0f, dt * 8f);
                        smoothTorsoTwist = Mathf.Lerp(smoothTorsoTwist, 5f * w, dt * 8f);
                        ApplyTorsoTilt(leanBackAxis, tiltRightAxis, smoothLeanBack, smoothSideTilt, smoothTorsoTwist);
                        if (!eyeCamera) CheerJump(age, bodyRight, toLake);
                        if (headBone != null)
                            headBone.rotation = Quaternion.AngleAxis(8f * airborne - 4f * windup, leanBackAxis) * headBone.rotation;
                        return;
                    }

                    float cheerWave = Mathf.Sin(age * 10.5f);
                    targetLean = (8f + 3f * cheerWave) * w;
                    targetSide = 5f * Mathf.Sin(age * 7f) * w;
                    smoothLeanBack = Mathf.Lerp(smoothLeanBack, targetLean, dt * 10f);
                    smoothSideTilt = Mathf.Lerp(smoothSideTilt, targetSide, dt * 10f);
                    ApplyTorsoTilt(leanBackAxis, tiltRightAxis, smoothLeanBack, smoothSideTilt, 0f);
                    return;
                }
                else
                {
                    // 钓起垃圾沮丧：配合 Catch_Knee_Defeat 动捕跪地/垂头，轻柔摇头叹气
                    float headShake = 15f * Mathf.Sin(age * 8.5f) * w;
                    if (headBone != null)
                        headBone.rotation = Quaternion.AngleAxis(headShake, Vector3.up)
                                          * Quaternion.AngleAxis(-16f * w, leanBackAxis)
                                          * headBone.rotation;
                    return;
                }
            }

            // 4. 女主播平等待口阶段：自然柔和的呼吸与重心微摆 (Contrapposto)，告别木桩站姿！
            if (isFemaleStreamer && state == ActionState.Waiting && progress >= CastLandProgress && progress < hookThreshold)
            {
                float breath = Mathf.Sin(t * 1.85f);
                float hipSway = Mathf.Sin(t * 1.25f);
                if (hipsBone != null)
                    hipsBone.position += rightDir * (0.014f * hipSway * rigScale);

                targetLean = 2.5f * breath;
                targetSide = -3.8f * hipSway;
                targetTwist = 5.5f * Mathf.Sin(t * 0.92f);

                smoothLeanBack = Mathf.Lerp(smoothLeanBack, targetLean, dt * 5f);
                smoothSideTilt = Mathf.Lerp(smoothSideTilt, targetSide, dt * 5f);
                smoothTorsoTwist = Mathf.Lerp(smoothTorsoTwist, targetTwist, dt * 5f);
                ApplyTorsoTilt(leanBackAxis, tiltRightAxis, smoothLeanBack, smoothSideTilt, smoothTorsoTwist);

                if (headBone != null)
                {
                    float lookTurn = 11f * Mathf.Sin(t * 0.78f + 0.6f);
                    headBone.rotation = Quaternion.AngleAxis(lookTurn, Vector3.up) * headBone.rotation;
                }
                return;
            }

            // 5. 中竿角力阶段：顺应动捕控竿姿态叠加柔和弹性拉扯
            if (state == ActionState.Fighting && progress >= hookThreshold)
            {
                float heaveSpeed = fastReeling ? 11f : 5.8f;
                float heave = 0.5f + 0.5f * Mathf.Sin(t * heaveSpeed + phaseSeed);
                float dart = Mathf.Sin(t * (fishPulling ? 5.2f : 3.2f) + phaseSeed);

                if (!fishPulling)
                {
                    targetLean = 16f + 7f * heave;
                    targetPump = 11f + 8f * heave;
                    targetSide = -5f * dart;
                    targetTwist = 7f * dart;
                }
                else
                {
                    targetLean = 4f + 3f * heave;
                    targetPump = -5f + 3f * Mathf.Sin(t * 14f + phaseSeed);
                    targetSide = 8f * dart;
                    targetTwist = 12f * dart;
                }

                float resp = fastReeling ? 9.5f : 5.8f;
                smoothLeanBack = Mathf.Lerp(smoothLeanBack, targetLean, dt * resp);
                smoothArmPump = Mathf.Lerp(smoothArmPump, targetPump, dt * resp);
                smoothSideTilt = Mathf.Lerp(smoothSideTilt, targetSide, dt * resp);
                smoothTorsoTwist = Mathf.Lerp(smoothTorsoTwist, targetTwist, dt * resp);

                float braceRatio = Mathf.Clamp01(smoothLeanBack / 26f);
                if (hipsBone != null)
                    hipsBone.position += (backDir * (0.045f * braceRatio) + Vector3.down * (0.032f * braceRatio)) * rigScale;

                ApplyTorsoTilt(leanBackAxis, tiltRightAxis, smoothLeanBack, smoothSideTilt, smoothTorsoTwist);

                if (headBone != null)
                    headBone.rotation = Quaternion.AngleAxis(smoothLeanBack * 0.25f, leanBackAxis) * headBone.rotation;

                if (rightUpperArmBone != null)
                    rightUpperArmBone.rotation = Quaternion.AngleAxis(smoothArmPump * 0.75f, leanBackAxis) * rightUpperArmBone.rotation;
                if (leftUpperArmBone != null)
                    leftUpperArmBone.rotation = Quaternion.AngleAxis(smoothArmPump * 0.55f, leanBackAxis) * leftUpperArmBone.rotation;
                return;
            }

            if (Mathf.Abs(smoothLeanBack) > 0.05f || Mathf.Abs(smoothArmPump) > 0.05f ||
                Mathf.Abs(smoothSideTilt) > 0.05f || Mathf.Abs(smoothTorsoTwist) > 0.05f)
            {
                smoothLeanBack = Mathf.Lerp(smoothLeanBack, 0f, dt * 7f);
                smoothArmPump = Mathf.Lerp(smoothArmPump, 0f, dt * 7f);
                smoothSideTilt = Mathf.Lerp(smoothSideTilt, 0f, dt * 7f);
                smoothTorsoTwist = Mathf.Lerp(smoothTorsoTwist, 0f, dt * 7f);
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
            if(seatId==0 && GiftPose==2)maxAnglePerJoint*=1.46f;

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
