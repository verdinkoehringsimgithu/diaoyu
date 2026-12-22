using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan
{
    public partial class LakeDirector
    {
        enum Fight { Cast, Bite, Control, Assist }
        Fight fight;
        public bool Manual { get; private set; }
        bool FrogActive => shows[1] != null && shows[1].end > t;
        bool Interrupted => FrogActive || t < jet || t < spin || t < drain || t < bang;
        public bool AnglerView => Manual && !finished && !Interrupted;
        public bool PlayingFish => fight == Fight.Control;
        public bool WaitingStrike => fight == Fight.Bite;
        public float SlackLeft => 4.5f - slack;
        public bool Pulling { get; private set; }
        public float Fish => fishLeft;
        public float Rod => endurance;
        public float WaitLeft => 3f - elapsed;
        public bool Warning => PlayingFish && bursts < pattern && phase >= calm - 1f && !Surging;
        public bool Surging => PlayingFish && bursts < pattern && phase >= calm;
        public string Temper => types[pattern];
        public string Miss { get; private set; }
        public bool Assisted => fight == Fight.Assist;
        static readonly string[] types = { "温顺鱼", "冲刺鱼", "顽强鱼", "鱼王" };
        static readonly int[] rewards = { 38, 46, 58, 88 };
        int pattern, bursts, lastKeyFrame = -1;
        float elapsed, phase, slack, fishLeft, endurance, calm;
        AudioClip bell;

        public void FishingKey(KeyCode key)
        {
            if (FrogActive || Closing || lastKeyFrame == Time.frameCount) return;
            lastKeyFrame = Time.frameCount;
            if (key == KeyCode.V)
            {
                Manual = !Manual;
                firstPersonYaw = 0f;
                PlaySfx(SfxKind.ViewSwitch);
                if (!Manual)
                {
                    if (PlayingFish || WaitingStrike)
                    {
                        fight = Fight.Assist;
                        steady = false;
                    }
                    ClearPrize();
                }
                Hint(Manual ? "第一视角 · 咬钩后按空格" : "全景 · 自动钓鱼", 1.2f);
                return;
            }
            if (Interrupted) return;
            if (!Manual) { Steady(); return; }
            if (WaitingStrike)
            {
                fight = Fight.Control;
                elapsed = 0;
                Pulling = true;
                PlaySfx(SfxKind.StrikeHook);
            }
            else if (PlayingFish)
            {
                Pulling = !Pulling;
                slack = 0;
                PlaySfx(Pulling ? SfxKind.PullOn : SfxKind.ReleaseOn);
            }
        }

        int ManualHaul() => RoundToInt(rewards[pattern] * (Rush ? 1.37f : t >= duration / 2 ? 1.13f : 1f));

        void ResetFight()
        {
            Miss = null;
            fight = Fight.Cast;
            fishLeft = endurance = 1;
            elapsed = phase = slack = 0;
            bursts = 0;
            Pulling = false;
        }

        void StepFishing(float advance, float dt)
        {
            if (!Manual || Assisted || fight == Fight.Cast)
            {
                host.StepHostProgress(advance, dt, fx.Fast);
                if (!Manual || Assisted || host.Age < LakeActor.Cycle || host.progress < host.BitePoint) return;
                ResetFight();
                fight = Fight.Bite;
                float roll = Random.value;
                pattern = roll < .45f ? 0 : roll < .75f ? 1 : roll < .95f ? 2 : 3;
                calm = 1.9f;
                host.SetFight(0, false);
                KickCamera(.28f);
                fx.Splash(host.waterSpot, new Color(.65f, .98f, 1f), 32);
                PlaySfx(SfxKind.BiteAlarm);
                return;
            }

            elapsed += dt;
            if (WaitingStrike)
            {
                if (elapsed >= 3) fight = Fight.Assist;
                return;
            }

            bool warned = Warning, charging = Surging;
            phase += dt;
            if (!warned && Warning)
            {
                PlaySfx(SfxKind.SurgeWarning);
                fx.Splash(host.waterSpot, Color.cyan, 16);
            }
            if (!charging && Surging)
            {
                KickCamera(.34f);
                PlaySfx(SfxKind.SurgeStart);
                fx.Splash(host.hook.position, new Color(.32f, .88f, 1f), 40);
            }
            if (Surging && phase >= calm + 1.65f)
            {
                phase = 0;
                bursts++;
                calm = 1.85f;
            }

            if (Pulling)
            {
                float boost = (strong > 0 ? 1.22f : 1f) * (fx.Fast ? 1.4f : Rush || frenzyEnd > t ? 1.15f : 1);
                fishLeft -= dt * (Surging ? .045f : boost / (3.3f + pattern * 1.36f));
                endurance -= dt * (Surging ? .64f : .065f);
            }
            else
            {
                slack += dt;
                endurance = Min(1, endurance + dt * .44f);
                if (Surging) fishLeft -= dt * .032f;
            }

            if (endurance <= 0 || slack >= 4.5f || elapsed >= 19)
            {
                string reason = endurance <= 0 ? "鱼竿耗尽" : slack >= 4.5f ? "放线太久" : "遛鱼超时";
                bool snapped = endurance <= 0;
                host.PullWithResult(true, false);
                NewCast();
                ResetFight();
                fx.Water(host.waterSpot, false, 2);
                Miss = reason;
                Hint(reason + "，跑鱼了！本竿 +0", 2.4f);
                PlaySfx(snapped ? SfxKind.FishEscapeLineBreak : SfxKind.FishEscapeSlack);
                return;
            }
            host.SetFight(1 - fishLeft, Surging);
            if (host.progress >= .75f) steady = true;
        }

        // Update once per frame. Both the wrist pose and the final camera use this same movement.
        void StepAnglerView()
        {
            host.eyeCamera = AnglerView ? main : null;
            if (AnglerView && Input.mousePresent)
                firstPersonYaw = Clamp(firstPersonYaw + Input.GetAxisRaw("Mouse X") * mouseYawSensitivity,
                    -firstPersonYawLimit, firstPersonYawLimit);
            host.givingLine = PlayingFish && !Pulling;
            // The fish pulls even when the streamer leaves the key alone.
            float dt = Time.deltaTime;
            float k = 1f - Exp(-12f * dt);
            float bite = WaitingStrike ? .72f + .28f * Cos(elapsed * 10f) : 0f;
            float surge = Surging ? .83f + .17f * Cos((phase - calm) * 12f) : 0f;
            float windup = Warning ? SmoothStep(0, 1, 1f + phase - calm) : 0f;
            float side = (bursts & 1) == 0 ? 1f : -1f;
            float tension = PlayingFish && Pulling ? .90f + .10f * Cos(phase * 5f) :
                Assisted ? .45f : WaitingStrike ? .28f : 0f;
            host.lift = AnglerView ? Lerp(host.lift, tension, k) : 0f;
            host.biteJolt = AnglerView ? Lerp(host.biteJolt, bite, 1f - Exp(-20f * dt)) : 0f;
            host.resistance = AnglerView ? Lerp(host.resistance, surge + .32f * windup, k) : 0f;
            host.sidePull = AnglerView ? Lerp(host.sidePull, side * (.32f * windup + surge)
                + bite * .37f * Sin(elapsed * 8f), k) : 0f;
            UpdateAnglerView();
        }

        void UpdateAnglerView()
        {
            if (!AnglerView) return;
            Vector3 forward = Vector3.ProjectOnPlane(host.waterSpot - host.transform.position, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float pull = host.lift * Clamp01(cameraMotion);
            float tug = host.resistance * Clamp01(cameraMotion);
            float strike = host.biteJolt * Clamp01(cameraMotion);
            float pump = pull - .76f * tug - .22f * strike;
            Vector3 eye = host.transform.position + (Vector3.up * (2.05f + pump * .12f)
                + forward * (.26f - .27f * pump) - right * .04f)
                * host.transform.lossyScale.y * host.CurrentBodyScale;
            Quaternion aim = Quaternion.LookRotation(host.waterSpot - eye + Vector3.up * .42f)
                * Quaternion.Euler(-4.5f * pump, 3f * host.sidePull * Clamp01(cameraMotion), 0);
            main.transform.SetPositionAndRotation(eye, Quaternion.AngleAxis(firstPersonYaw, Vector3.up) * aim);
            main.fieldOfView = (Vertical ? 82 : 62) - 5f * pull - 8f * strike - 3f * tug;
        }
    }
}
