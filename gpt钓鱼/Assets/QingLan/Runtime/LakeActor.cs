using UnityEngine;
using QingLan.Mocap;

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

        Transform rod, tip, head, torso, legs, leftArm, rightArm, reelPart;
        Vector3 start, scale;
        Quaternion turn, pitch, nod, torsoBase, legsBase, leftArmBase, rightArmBase, reelPartBase;
        LineRenderer line;
        MocapFishingDriver mocapDriver;

        float stateStartTime = -5f;
        float reelSpinAngle;
        bool fastReeling;
        bool splashPending;
        Vector3 castOriginWorld;
        Vector3 currentFloatPos;
        bool hasWaterSpot;

        public const float CastDuration = 0.80f;
        public const float LandingDuration = 1.25f;
        public const float BiteStartProgress = 0.66f;
        public const float FightStartProgress = 0.84f;

        public Vector3 LabelPosition
        {
            get { return rig.position + Vector3.up * (1.55f * rig.lossyScale.y); }
        }

        public static Transform Find(Transform root, string key)
        {
            foreach (var n in root.GetComponentsInChildren<Transform>(true))
                if (n.name == key) return n;
            return null;
        }

        public void Prepare(Material mat)
        {
            rig = Find(transform, "angler");
            rod = Find(transform, "rod");
            tip = Find(transform, "tip");
            head = Find(transform, "head");
            torso = Find(transform, "body");
            legs = Find(transform, "part_02");
            leftArm = Find(transform, "part_15");
            rightArm = Find(transform, "part_17");
            reelPart = Find(transform, "part_09");
            mocapDriver = GetComponentInChildren<MocapFishingDriver>(true);

            if (rig != null)
            {
                start = rig.localPosition;
                turn = rig.localRotation;
                scale = rig.localScale;
            }
            if (rod != null) pitch = rod.localRotation;
            if (head != null) nod = head.localRotation;
            if (torso != null) torsoBase = torso.localRotation;
            if (legs != null) legsBase = legs.localRotation;
            if (leftArm != null) leftArmBase = leftArm.localRotation;
            if (rightArm != null) rightArmBase = rightArm.localRotation;
            if (reelPart != null) reelPartBase = reelPart.localRotation;

            if (line == null)
                line = LakeEffects.Ribbon("银丝", transform, mat, new Color(.95f, .86f, .61f, .76f), .009f, 12);

            if (hook != null)
            {
                waterSpot = hook.position;
                currentFloatPos = waterSpot;
                hasWaterSpot = true;
            }

            ResetForNewRound(0f);
        }

        public void UpdateWaterSpot(Vector3 spot)
        {
            waterSpot = spot;
            hasWaterSpot = true;
            if (state != ActionState.Casting && state != ActionState.Landing && hook != null)
                hook.position = spot;
        }

        public void ResetForNewRound(float staggerDelay = 0f)
        {
            caught = 0;
            progress = 0f;
            lastCatchWasBoot = false;
            lastCatchWasBig = false;
            BeginCast(staggerDelay);
        }

        void BeginCast(float delay = 0f)
        {
            state = ActionState.Casting;
            stateStartTime = Time.time + delay;
            castOriginWorld = tip != null ? tip.position : transform.position + Vector3.up * 1.6f;
            splashPending = true;
            if (mocapDriver != null)
                mocapDriver.TriggerCast();
        }

        public bool AdvanceFishingLifecycle(float deltaProgress, bool isFastBoost, out Vector3 splashWorldPos)
        {
            splashWorldPos = waterSpot;
            fastReeling = isFastBoost;
            float now = Time.time;
            progress += deltaProgress;

            if (state == ActionState.Landing)
            {
                if (now - stateStartTime >= LandingDuration || progress > 0.25f)
                    BeginCast(0f);
                return false;
            }

            if (state == ActionState.Casting)
            {
                float elapsed = now - stateStartTime;
                if (elapsed < 0f) return false;
                if (splashPending && elapsed >= CastDuration * 0.86f)
                {
                    splashPending = false;
                    splashWorldPos = waterSpot;
                    if (elapsed >= CastDuration)
                    {
                        state = ActionState.Waiting;
                        stateStartTime = now;
                    }
                    return true;
                }
                if (elapsed >= CastDuration)
                {
                    state = ActionState.Waiting;
                    stateStartTime = now;
                }
                return false;
            }

            if (progress >= FightStartProgress && state != ActionState.Fighting)
            {
                state = ActionState.Fighting;
                stateStartTime = now;
                if (mocapDriver != null) mocapDriver.TriggerBiteFight();
            }
            else if (progress >= BiteStartProgress && progress < FightStartProgress && state == ActionState.Waiting)
            {
                state = ActionState.Biting;
                stateStartTime = now;
            }

            return false;
        }

        public void Pull()
        {
            PullWithResult(false, false);
        }

        public void PullWithResult(bool isBoot, bool isBigFish)
        {
            lastCatchWasBoot = isBoot;
            lastCatchWasBig = isBigFish;
            state = ActionState.Landing;
            stateStartTime = Time.time;
            if (mocapDriver != null)
                mocapDriver.TriggerStrike();
        }

        public void Pose(float t, int id, bool giant, float spin, float jet, float bang)
        {
            if (rig == null || rod == null || tip == null || hook == null) return;
            if (!hasWaterSpot) { waterSpot = hook.position; hasWaterSpot = true; }

            float now = Time.time;
            float idle = Mathf.Sin(t * 1.45f + id * 1.1f);

            float torsoPitch = 0f, torsoYaw = 0f, torsoRoll = 0f;
            float rodPitch = 5f + 2f * idle, rodYaw = 0f;
            float leftArmPitch = 0f, rightArmPitch = 0f, armSpread = 0f;
            float headPitch = -5f + 2.8f * idle, headYaw = 5.5f * Mathf.Sin(t * 0.85f + id);
            float rigBounceY = (id > 0 ? 0.014f * idle : 0.008f * idle);
            float lineSag = 0.14f;

            Vector3 targetFloat = waterSpot;
            targetFloat.y += 0.036f * Mathf.Sin(t * 3.0f + id);

            switch (state)
            {
                case ActionState.Casting:
                {
                    float elapsed = now - stateStartTime;
                    if (elapsed <= 0f)
                    {
                        rodPitch = 18f;
                        targetFloat = tip.position + Vector3.down * 0.35f;
                        lineSag = 0.02f;
                        break;
                    }
                    float u = Mathf.Clamp01(elapsed / CastDuration);
                    if (u < 0.36f)
                    {
                        float w = Mathf.SmoothStep(0f, 1f, u / 0.36f);
                        torsoPitch = 18f * w;
                        torsoYaw = -10f * w;
                        rodPitch = Mathf.Lerp(20f, 52f, w);
                        leftArmPitch = 30f * w;
                        rightArmPitch = 38f * w;
                        headPitch = 8f * w;
                        rigBounceY += 0.04f * w;
                        targetFloat = tip.position - rig.forward * (0.18f * w) + Vector3.down * 0.34f;
                        lineSag = 0.015f;
                    }
                    else
                    {
                        float f = Mathf.Clamp01((u - 0.36f) / 0.64f);
                        float snap = Mathf.Sin(Mathf.PI * Mathf.Pow(f, 0.65f));
                        torsoPitch = Mathf.Lerp(18f, -11f, Mathf.SmoothStep(0f, 1f, f * 1.6f)) * (1f - 0.5f * f);
                        torsoYaw = Mathf.Lerp(-10f, 5f, f) * (1f - f);
                        rodPitch = Mathf.Lerp(52f, -13f, Mathf.SmoothStep(0f, 1f, f * 1.45f)) + 10f * Mathf.Sin(f * Mathf.PI * 2f) * (1f - f);
                        leftArmPitch = Mathf.Lerp(30f, -15f, f) * (1f - 0.4f * f);
                        rightArmPitch = Mathf.Lerp(38f, -18f, f) * (1f - 0.4f * f);
                        rigBounceY += 0.045f * snap;

                        float arcU = Mathf.Clamp01(f / 0.86f);
                        Vector3 launchFrom = Vector3.Lerp(castOriginWorld, tip.position, 0.35f);
                        targetFloat = Vector3.Lerp(launchFrom, waterSpot, arcU);
                        targetFloat.y += Mathf.Sin(Mathf.PI * arcU) * 1.85f;
                        lineSag = Mathf.Lerp(0.01f, 0.13f, arcU);
                    }
                    break;
                }

                case ActionState.Waiting:
                {
                    float microShift = Mathf.Sin(t * 0.55f + id * 2.3f);
                    torsoPitch = 1.8f * idle;
                    torsoYaw = 2.5f * microShift;
                    rodPitch = 6f + 2.2f * idle;
                    rodYaw = 2.5f * microShift;
                    leftArmPitch = 3f * idle;
                    rightArmPitch = 3.5f * idle;

                    float nibble = progress > 0.42f ? Mathf.Sin(t * 11f + id) * Mathf.Clamp01((progress - 0.42f) * 3.5f) : 0f;
                    rodPitch -= 2.5f * Mathf.Max(0f, nibble);
                    targetFloat.y -= 0.035f * Mathf.Max(0f, nibble);
                    lineSag = Mathf.Lerp(0.15f, 0.06f, Mathf.Abs(nibble));
                    break;
                }

                case ActionState.Biting:
                {
                    float bitePulse = Mathf.Sin(t * 24f + id);
                    float heavyPull = 0.5f + 0.5f * Mathf.Sin(t * 6.8f);
                    torsoPitch = 5f + 3f * heavyPull;
                    rodPitch = -9f - 7f * heavyPull + 4.5f * bitePulse;
                    leftArmPitch = -6f + 4f * heavyPull;
                    rightArmPitch = -8f + 5f * heavyPull;
                    headPitch = -9f;
                    headYaw = 0f;

                    targetFloat = waterSpot + new Vector3(
                        0.045f * Mathf.Sin(t * 17f + id),
                        -0.09f - 0.04f * heavyPull + 0.02f * bitePulse,
                        0.045f * Mathf.Cos(t * 15f + id));
                    lineSag = 0.012f;
                    break;
                }

                case ActionState.Fighting:
                {
                    float pumpFreq = fastReeling ? 11.5f : 7.2f;
                    float pump = Mathf.Sin(t * pumpFreq + id);
                    float fightU = Mathf.Clamp01((progress - FightStartProgress) / (1f - FightStartProgress));

                    torsoPitch = 13f + 5.5f * pump;
                    torsoRoll = 3.0f * Mathf.Sin(t * 5.2f);
                    rodPitch = 14f + 13f * pump + 5.0f * Mathf.Sin(t * 26f);
                    rodYaw = 6.5f * Mathf.Sin(t * 3.8f + id);
                    leftArmPitch = 16f + 14f * Mathf.Cos(t * (fastReeling ? 18f : 11f));
                    rightArmPitch = 18f + 9f * pump;
                    rigBounceY += 0.035f * Mathf.Abs(pump);
                    reelSpinAngle += Time.deltaTime * (fastReeling ? 1080f : 640f);

                    Vector3 shoreDir = (rig.position - waterSpot);
                    shoreDir.y = 0f;
                    Vector3 lateral = Vector3.Cross(Vector3.up, shoreDir.normalized);
                    targetFloat = Vector3.Lerp(waterSpot, waterSpot + shoreDir * 0.45f, fightU)
                                + lateral * (0.22f * Mathf.Sin(t * 4.6f + id));
                    targetFloat.y = waterSpot.y - 0.04f + 0.035f * Mathf.Sin(t * 21f);
                    lineSag = 0.008f;
                    break;
                }

                case ActionState.Landing:
                {
                    float u = Mathf.Clamp01((now - stateStartTime) / LandingDuration);
                    float kick = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u / 0.88f));

                    if (lastCatchWasBoot && u > 0.42f)
                    {
                        float sigh = Mathf.SmoothStep(0f, 1f, (u - 0.42f) / 0.58f);
                        torsoPitch = Mathf.Lerp(18f * kick, -14f, sigh);
                        rodPitch = Mathf.Lerp(42f * kick, -6f, sigh);
                        headPitch = Mathf.Lerp(-4f, -22f, sigh);
                        headYaw = 16f * Mathf.Sin(sigh * Mathf.PI * 3f);
                        leftArmPitch = -12f * sigh;
                        rightArmPitch = -10f * sigh;
                    }
                    else
                    {
                        float cheer = lastCatchWasBig ? 1.32f : 1f;
                        torsoPitch = 19f * kick * cheer;
                        rodPitch = 8f + 42f * kick;
                        leftArmPitch = 28f * kick * cheer;
                        rightArmPitch = 34f * kick * cheer;
                        headPitch = 10f * kick * cheer;
                        rigBounceY += (lastCatchWasBig ? 0.21f : 0.13f) * kick;
                    }

                    targetFloat = Vector3.Lerp(waterSpot, tip.position + Vector3.down * 0.35f, Mathf.SmoothStep(0f, 1f, u));
                    lineSag = 0.04f;
                    break;
                }
            }

            if (spin > 0.01f || jet > 0.01f || bang > 0.01f)
            {
                float chaos = Mathf.Clamp01(jet + bang + (spin > 0.01f ? 0.65f : 0f));
                armSpread += 38f * chaos + 18f * Mathf.Sin(t * 19f) * chaos;
                leftArmPitch += 45f * chaos * Mathf.Sin(t * 15f);
                rightArmPitch += 35f * chaos * Mathf.Cos(t * 14f);
                headPitch += 16f * bang;
            }

            rig.localPosition = start + Vector3.up * (rigBounceY + .99f * jet + .64f * bang);
            rig.localScale = scale * ((giant ? 1.25f : 1f) * (1f - .18f * jet - .1f * bang));
            rig.localRotation = turn * Quaternion.Euler(33f * bang, spin, jet * 10f * Mathf.Sin(7f * t) + 12f * bang);

            if (torso != null)
                torso.localRotation = torsoBase * Quaternion.Euler(torsoPitch, torsoYaw, torsoRoll);
            if (legs != null)
                legs.localRotation = legsBase * Quaternion.Euler(-torsoPitch * 0.22f, 0f, 0f);
            if (head != null)
                head.localRotation = nod * Quaternion.Euler(headPitch, headYaw, 0f);
            if (leftArm != null)
                leftArm.localRotation = leftArmBase * Quaternion.Euler(leftArmPitch, 0f, -armSpread);
            if (rightArm != null)
                rightArm.localRotation = rightArmBase * Quaternion.Euler(rightArmPitch, 0f, armSpread);
            if (reelPart != null)
                reelPart.localRotation = reelPartBase * Quaternion.Euler(reelSpinAngle, 0f, 0f);

            rod.localRotation = pitch * Quaternion.Euler(rodPitch, rodYaw, 0f);

            currentFloatPos = Vector3.Lerp(currentFloatPos, targetFloat, Time.deltaTime * 22f);
            hook.position = currentFloatPos;

            Vector3 lineEnd = currentFloatPos + Vector3.up * 0.15f;
            if (line != null)
            {
                for (int k = 0; k < 12; k++)
                {
                    float f = k / 11f;
                    line.SetPosition(k, Vector3.Lerp(tip.position, lineEnd, f) - Vector3.up * (lineSag * Mathf.Sin(Mathf.PI * f)));
                }
            }
        }
    }
}
