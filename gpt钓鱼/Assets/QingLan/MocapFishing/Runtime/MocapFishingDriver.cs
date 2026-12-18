using System;
using UnityEngine;

namespace QingLan.Mocap
{
    /// <summary>
    /// 通用人形动捕钓鱼状态机驱动器：
    /// 支持路亚纺车竿（Spinning）与台钓手竿（Pole）两套完整动捕闭环：
    /// 待机 -> 举竿准备 -> 蓄力后摆 -> 挥竿抛投（鱼漂抛物线入水） -> 持竿守漂（含随机微动作）
    /// -> 抽竿逗钓（Twitch） -> 咬钩搏鱼摇轮（鱼竿多节弧度弯弓 + 左手摇轮叠加层） -> 刺鱼提竿 -> 抄网/抱大鱼展示。
    /// 可独立驱动拆包钓手预制体，也可挂载在任何 Unity Humanoid 角色上。
    /// </summary>
    public class MocapFishingDriver : MonoBehaviour
    {
        public enum RodStyle
        {
            SpinningLure = 0, // 路亚纺车竿（双手高抛/侧抛 + 抽竿逗钓 + 左手摇轮 + 刺鱼 + 抄网/抱大鱼）
            PoleFloat = 1     // 台钓长节手竿（举竿送漂 + 守漂 + 刺鱼提竿 + 回拉溜鱼）
        }

        public enum CastVariant
        {
            Overhead = 0, // 高抛（spinning_cast_up）
            Side = 1,     // 侧抛（spinning_cast_side）
            OneHand = 2,  // 单手快抛（spinning_cast_onehand）
            Skipping = 3  // 打水漂平抛（spinning_cast_skipping）
        }

        public enum FishingPhase
        {
            Idle,
            Ready,
            CastWindup,
            CastRelease,
            CastSettle,
            Waiting,
            Twitching,
            BitingFight,
            Strike,
            LandingNet,
            ShowcaseFish
        }

        [Header("核心引用")]
        public Animator animator;
        public MocapRodBender spinningRod;
        public MocapRodBender poleRod;
        public Transform bobberTarget;

        [Header("钓法与演示配置")]
        public RodStyle rodStyle = RodStyle.SpinningLure;
        public CastVariant castVariant = CastVariant.Overhead;
        public bool autoCycleDemo = true;
        [Range(4f, 18f)] public float castDistance = 8.5f;
        public float waterLevelY = 0.0f;

        [Header("实时状态（只读观察）")]
        public FishingPhase phase = FishingPhase.Idle;
        [Range(0f, 1f)] public float fightProgress = 0f;
        public bool fishBiting = false;

        float phaseTimer;
        float phaseDuration;
        float nextFidgetTime;
        float currentBend;
        float targetBend;
        float reelLayerWeight;
        Vector3 bobberStartPos;
        Vector3 bobberLandPos;
        bool manualOverrideClip;
        string currentStateName = "Stand_Idle";

        public MocapRodBender ActiveRod => rodStyle == RodStyle.SpinningLure ? spinningRod : poleRod;
        public string CurrentClipLabel => currentStateName;

        void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        void Start()
        {
            ApplyRodVisibility();
            ResetBobberNearTip();
            EnterPhase(autoCycleDemo ? FishingPhase.Ready : FishingPhase.Idle);
        }

        public void SetRodStyle(RodStyle style)
        {
            if (rodStyle == style && (spinningRod != null || poleRod != null)) return;
            rodStyle = style;
            ApplyRodVisibility();
            manualOverrideClip = false;
            EnterPhase(FishingPhase.Ready);
        }

        public void ApplyRodVisibility()
        {
            if (spinningRod != null) spinningRod.gameObject.SetActive(rodStyle == RodStyle.SpinningLure);
            if (poleRod != null) poleRod.gameObject.SetActive(rodStyle == RodStyle.PoleFloat);
        }

        void ResetBobberNearTip()
        {
            if (bobberTarget == null) return;
            var rod = ActiveRod;
            bobberTarget.position = rod != null
                ? rod.TipWorldPosition + Vector3.down * 0.35f
                : transform.position + transform.forward * 1.5f + Vector3.up * 1.1f;
        }

        public void PlayDirectState(string stateName, float fade = 0.18f, float bend = 0.06f, float reelWeight = 0f)
        {
            manualOverrideClip = true;
            currentStateName = stateName;
            targetBend = bend;
            reelLayerWeight = reelWeight;
            if (animator != null)
            {
                animator.CrossFadeInFixedTime(stateName, fade, 0);
                if (animator.layerCount > 1)
                    animator.SetLayerWeight(1, reelWeight);
            }
        }

        public void ResumeStateMachine()
        {
            manualOverrideClip = false;
            EnterPhase(FishingPhase.Ready);
        }

        public void TriggerCast()
        {
            manualOverrideClip = false;
            fightProgress = 0f;
            fishBiting = false;
            EnterPhase(FishingPhase.CastWindup);
        }

        public void TriggerTwitch()
        {
            if (manualOverrideClip) manualOverrideClip = false;
            if (phase == FishingPhase.Waiting || phase == FishingPhase.BitingFight)
                EnterPhase(FishingPhase.Twitching);
        }

        public void TriggerBiteFight()
        {
            manualOverrideClip = false;
            fishBiting = true;
            EnterPhase(FishingPhase.BitingFight);
        }

        public void TriggerStrike()
        {
            manualOverrideClip = false;
            EnterPhase(FishingPhase.Strike);
        }

        public void TriggerShowcase()
        {
            manualOverrideClip = false;
            EnterPhase(FishingPhase.ShowcaseFish);
        }

        void CrossFade(string stateName, float fade = 0.18f)
        {
            currentStateName = stateName;
            if (animator != null)
                animator.CrossFadeInFixedTime(stateName, fade, 0);
        }

        void EnterPhase(FishingPhase next)
        {
            phase = next;
            phaseTimer = 0f;
            bool isSpin = rodStyle == RodStyle.SpinningLure;

            switch (next)
            {
                case FishingPhase.Idle:
                    CrossFade("Stand_Idle", 0.22f);
                    phaseDuration = 2.0f;
                    targetBend = 0.03f;
                    reelLayerWeight = 0f;
                    break;

                case FishingPhase.Ready:
                    CrossFade(isSpin ? "Spin_EquipReady" : "Pole_EquipReady", 0.2f);
                    phaseDuration = isSpin ? 1.0f : 1.45f;
                    targetBend = 0.05f;
                    reelLayerWeight = 0f;
                    ResetBobberNearTip();
                    break;

                case FishingPhase.CastWindup:
                    if (isSpin)
                    {
                        string windup = castVariant == CastVariant.Side ? "Spin_CastSide_Windup"
                                      : castVariant == CastVariant.OneHand ? "Spin_CastOneHand_Windup"
                                      : castVariant == CastVariant.Skipping ? "Spin_CastSkip_Windup"
                                      : "Spin_CastUp_Windup";
                        CrossFade(windup, 0.15f);
                        phaseDuration = castVariant == CastVariant.Overhead ? 1.25f : 0.9f;
                    }
                    else
                    {
                        CrossFade("Pole_ReadyIdle", 0.15f);
                        phaseDuration = 0.55f;
                    }
                    targetBend = 0.22f;
                    reelLayerWeight = 0f;
                    break;

                case FishingPhase.CastRelease:
                    if (isSpin)
                    {
                        string rel = castVariant == CastVariant.Side ? "Spin_CastSide_Throw"
                                   : castVariant == CastVariant.OneHand ? "Spin_CastOneHand_Throw"
                                   : castVariant == CastVariant.Skipping ? "Spin_CastSkip_Throw"
                                   : "Spin_CastUp_Throw";
                        CrossFade(rel, 0.08f);
                        phaseDuration = castVariant == CastVariant.Overhead ? 1.45f : 1.15f;
                    }
                    else
                    {
                        CrossFade("Pole_CastRelease", 0.08f);
                        phaseDuration = 0.42f;
                    }
                    bobberStartPos = ActiveRod != null
                        ? ActiveRod.TipWorldPosition
                        : transform.position + transform.forward * 1.4f + Vector3.up * 1.8f;
                    Vector3 sideOffset = transform.right * UnityEngine.Random.Range(-0.8f, 0.8f);
                    bobberLandPos = transform.position + transform.forward * castDistance + sideOffset;
                    bobberLandPos.y = waterLevelY;
                    targetBend = 0.34f;
                    reelLayerWeight = 0f;
                    break;

                case FishingPhase.CastSettle:
                    if (isSpin)
                    {
                        string settle = castVariant == CastVariant.Side ? "Spin_CastSide_ToWait"
                                      : castVariant == CastVariant.OneHand ? "Spin_CastOneHand_ToWait"
                                      : castVariant == CastVariant.Skipping ? "Spin_CastSkip_ToWait"
                                      : "Spin_CastUp_ToWait";
                        CrossFade(settle, 0.14f);
                        phaseDuration = 1.65f;
                    }
                    else
                    {
                        CrossFade("Pole_Waiting_Mid", 0.2f);
                        phaseDuration = 0.5f;
                    }
                    targetBend = 0.08f;
                    reelLayerWeight = 0f;
                    break;

                case FishingPhase.Waiting:
                    CrossFade(isSpin ? "Spin_Waiting_Loop" : "Pole_Waiting_Mid", 0.25f);
                    phaseDuration = UnityEngine.Random.Range(4.2f, 6.5f);
                    nextFidgetTime = UnityEngine.Random.Range(2.4f, 4.0f);
                    targetBend = 0.07f;
                    reelLayerWeight = 0f;
                    break;

                case FishingPhase.Twitching:
                    if (isSpin)
                    {
                        int r = UnityEngine.Random.Range(0, 3);
                        CrossFade(r == 0 ? "Spin_Twitch_Up" : (r == 1 ? "Spin_Twitch_Side" : "Spin_Twitch_Down"), 0.1f);
                        phaseDuration = r == 0 ? 1.35f : 0.48f;
                    }
                    else
                    {
                        CrossFade("Pole_Waiting_Up", 0.15f);
                        phaseDuration = 0.9f;
                    }
                    targetBend = 0.32f;
                    reelLayerWeight = isSpin ? 0.45f : 0f;
                    break;

                case FishingPhase.BitingFight:
                    fishBiting = true;
                    CrossFade(isSpin ? "Spin_Waiting_Up" : "Pole_Retrieve", 0.16f);
                    phaseDuration = 3.2f;
                    targetBend = 0.95f;
                    reelLayerWeight = isSpin ? 1f : 0f;
                    break;

                case FishingPhase.Strike:
                    fishBiting = false;
                    CrossFade(isSpin ? "Spin_Strike" : "Pole_Strike", 0.07f);
                    phaseDuration = isSpin ? 1.38f : 0.98f;
                    targetBend = 1.22f;
                    reelLayerWeight = 0f;
                    break;

                case FishingPhase.LandingNet:
                    CrossFade(isSpin ? "Spin_LandingNet" : "Pole_PutDownRod", 0.18f);
                    phaseDuration = isSpin ? 3.5f : 2.2f;
                    targetBend = 0.25f;
                    reelLayerWeight = 0f;
                    break;

                case FishingPhase.ShowcaseFish:
                    if (spinningRod != null) spinningRod.gameObject.SetActive(false);
                    if (poleRod != null) poleRod.gameObject.SetActive(false);
                    int pick = UnityEngine.Random.Range(0, 3);
                    CrossFade(pick == 0 ? "Catch_BigFish_Hold" : (pick == 1 ? "Catch_Trout_Photo" : "Catch_SmallFish_Photo"), 0.22f);
                    phaseDuration = 4.2f;
                    targetBend = 0f;
                    reelLayerWeight = 0f;
                    break;
            }
        }

        void Update()
        {
            UpdateRodAndBobber();

            if (manualOverrideClip) return;

            phaseTimer += Time.deltaTime;

            if (phase == FishingPhase.Waiting && phaseTimer >= nextFidgetTime && phaseTimer < phaseDuration - 1.2f)
            {
                nextFidgetTime = phaseDuration + 10f;
                CrossFade(UnityEngine.Random.value < 0.5f ? "Waiting_Fidget01" : "Waiting_Fidget02", 0.25f);
            }

            if (phase == FishingPhase.BitingFight)
            {
                fightProgress = Mathf.Clamp01(fightProgress + Time.deltaTime * 0.32f);
                if (fightProgress >= 1f)
                {
                    EnterPhase(FishingPhase.Strike);
                    return;
                }
            }

            if (!autoCycleDemo)
            {
                // 非自动演示模式下：一次性过渡动作完成后自动回到稳定状态，等待玩家下一次输入
                if (phaseTimer >= phaseDuration)
                {
                    if (phase == FishingPhase.Ready) { /* 保持持竿待命 */ }
                    else if (phase == FishingPhase.CastWindup) EnterPhase(FishingPhase.CastRelease);
                    else if (phase == FishingPhase.CastRelease) EnterPhase(FishingPhase.CastSettle);
                    else if (phase == FishingPhase.CastSettle || phase == FishingPhase.Twitching) EnterPhase(FishingPhase.Waiting);
                    else if (phase == FishingPhase.Strike) EnterPhase(FishingPhase.LandingNet);
                    else if (phase == FishingPhase.LandingNet) EnterPhase(FishingPhase.ShowcaseFish);
                    else if (phase == FishingPhase.ShowcaseFish) { ApplyRodVisibility(); EnterPhase(FishingPhase.Ready); }
                }
                return;
            }

            // 自动完整循环演示
            if (phaseTimer >= phaseDuration)
            {
                switch (phase)
                {
                    case FishingPhase.Idle: EnterPhase(FishingPhase.Ready); break;
                    case FishingPhase.Ready: EnterPhase(FishingPhase.CastWindup); break;
                    case FishingPhase.CastWindup: EnterPhase(FishingPhase.CastRelease); break;
                    case FishingPhase.CastRelease: EnterPhase(FishingPhase.CastSettle); break;
                    case FishingPhase.CastSettle: EnterPhase(FishingPhase.Waiting); break;
                    case FishingPhase.Waiting:
                        if (!fishBiting && UnityEngine.Random.value < 0.5f)
                            EnterPhase(FishingPhase.Twitching);
                        else
                        {
                            fightProgress = 0f;
                            EnterPhase(FishingPhase.BitingFight);
                        }
                        break;
                    case FishingPhase.Twitching:
                        fightProgress = 0f;
                        EnterPhase(FishingPhase.BitingFight);
                        break;
                    case FishingPhase.BitingFight: EnterPhase(FishingPhase.Strike); break;
                    case FishingPhase.Strike: EnterPhase(FishingPhase.LandingNet); break;
                    case FishingPhase.LandingNet: EnterPhase(FishingPhase.ShowcaseFish); break;
                    case FishingPhase.ShowcaseFish:
                        ApplyRodVisibility();
                        EnterPhase(FishingPhase.Ready);
                        break;
                }
            }
        }

        void UpdateRodAndBobber()
        {
            if (animator != null && animator.layerCount > 1)
            {
                float cur = animator.GetLayerWeight(1);
                animator.SetLayerWeight(1, Mathf.MoveTowards(cur, reelLayerWeight, Time.deltaTime * 5f));
            }

            var rod = ActiveRod;
            if (rod == null) return;

            float dynamicPulse = 0f;
            if (phase == FishingPhase.BitingFight)
                dynamicPulse = 0.22f * Mathf.Sin(Time.time * 19f) + 0.12f * Mathf.Sin(Time.time * 7.3f);
            else if (phase == FishingPhase.Waiting)
                dynamicPulse = 0.015f * Mathf.Sin(Time.time * 2.1f);

            currentBend = Mathf.Lerp(currentBend, Mathf.Max(0f, targetBend + dynamicPulse), Time.deltaTime * 9f);
            rod.bendAmount = currentBend;
            rod.bailOpen = (phase == FishingPhase.CastWindup || phase == FishingPhase.CastRelease);

            bool cranking = (phase == FishingPhase.BitingFight || phase == FishingPhase.Twitching);
            rod.reelCrankSpeed = cranking ? 3.2f : 0f;
            rod.lineSlack = (phase == FishingPhase.BitingFight || phase == FishingPhase.Strike) ? 0.04f
                          : (phase == FishingPhase.CastWindup || phase == FishingPhase.Ready) ? 0.08f
                          : 0.36f;

            if (bobberTarget != null)
            {
                rod.lineTarget = bobberTarget;
                if (phase == FishingPhase.Idle || phase == FishingPhase.Ready || phase == FishingPhase.CastWindup)
                {
                    bobberTarget.position = Vector3.Lerp(
                        bobberTarget.position,
                        rod.TipWorldPosition + Vector3.down * 0.32f,
                        Time.deltaTime * 18f);
                }
                else if (phase == FishingPhase.CastRelease)
                {
                    float u = Mathf.Clamp01(phaseTimer / Mathf.Max(0.2f, phaseDuration * 0.85f));
                    Vector3 arc = Vector3.Lerp(bobberStartPos, bobberLandPos, u);
                    arc.y += Mathf.Sin(Mathf.PI * u) * 2.6f;
                    bobberTarget.position = arc;
                }
                else if (phase == FishingPhase.BitingFight)
                {
                    Vector3 fightPos = Vector3.Lerp(bobberLandPos, transform.position + transform.forward * 2.2f, fightProgress * 0.65f);
                    fightPos.y = waterLevelY - 0.08f + 0.06f * Mathf.Sin(Time.time * 23f);
                    fightPos.x += 0.25f * Mathf.Sin(Time.time * 5.5f);
                    bobberTarget.position = fightPos;
                }
                else if (phase == FishingPhase.Strike || phase == FishingPhase.LandingNet)
                {
                    float u = Mathf.Clamp01(phaseTimer / Mathf.Max(0.3f, phaseDuration));
                    Vector3 catchPos = Vector3.Lerp(bobberTarget.position, rod.TipWorldPosition + Vector3.down * 0.6f, Time.deltaTime * (3.5f + u * 5f));
                    bobberTarget.position = catchPos;
                }
                else
                {
                    // Waiting / CastSettle / Twitching
                    Vector3 p = bobberLandPos;
                    p.y = waterLevelY + 0.025f * Mathf.Sin(Time.time * 3.1f);
                    if (phase == FishingPhase.Twitching)
                        bobberLandPos = Vector3.MoveTowards(bobberLandPos, new Vector3(transform.position.x, waterLevelY, transform.position.z) + transform.forward * 2.5f, Time.deltaTime * 0.9f);
                    bobberTarget.position = Vector3.Lerp(bobberTarget.position, p, Time.deltaTime * 10f);
                }
            }
        }
    }
}
