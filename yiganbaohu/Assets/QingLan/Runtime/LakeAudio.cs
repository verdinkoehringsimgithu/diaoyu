using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan
{
    public enum SfxKind
    {
        BiteAlarm,
        SurgeWarning,
        SurgeStart,
        StrikeHook,
        PullOn,
        ReleaseOn,
        RodDangerTick,
        FishEscapeLineBreak,
        FishEscapeSlack,
        SteadyLock,
        CastThrow,
        WaterLight,
        WaterMedium,
        WaterHeavy,
        CatchNormal,
        CatchBig,
        CatchBoot,
        RarePrizeReveal,
        CheerTakeoff,
        CheerLand,
        LikeTap,
        WandHex,
        FrogSwarm,
        ToadStomp,
        PowerPill,
        FishFlyWhoosh,
        MirrorActivate,
        MirrorDeflect,
        AnvilBoatCrash,
        DonutTossSplash,
        DonutBoatBump,
        DonutReturnPier,
        DizzyDuck,
        BatteryDrain,
        BombLaunch,
        BombDetonate,
        SpaceReturnLand,
        ViewerJoinBoat,
        BaitToss,
        BaitFrenzy,
        StealFish,
        ViewSwitch,
        UiClick,
        RoundVictory,
        RoundOver
    }

    public partial class LakeDirector
    {
        Transform sfxRigRoot;
        AudioSource srcP0Decision;
        AudioSource srcP1PitchA, srcP1PitchB;
        AudioSource srcP2Gift;
        AudioSource srcP3Subtle;
        AudioSource srcReelLoop;
        AudioSource srcSwirlLoop;
        AudioSource srcAmbWater;
        AudioSource srcAmbWind;
        AudioSource srcSpacePad;
        int pitchToggle;

        float duckUntil;
        float nextBirdAt;
        float nextDizzyDuckAt;
        float nextDangerTickAt;
        float lastHostCheerAge = 99f;
        bool hostWasThrowing;
        bool hostWasAutoFighting;
        bool wasRush;
        int lastCountdownSec = -1;
        readonly Dictionary<SfxKind, float> sfxCooldowns = new Dictionary<SfxKind, float>(48);
        readonly Dictionary<string, AudioClip> sfxCache = new Dictionary<string, AudioClip>(80);

        AudioClip[] clipsCast, clipsSplashLight, clipsSpoolClose, clipsSpoolOpen;
        AudioClip[] clipsStrikePull, clipsShortSpin, clipsWoodStep, clipsBirds;
        AudioClip[] clipsDizzyDuck, clipsToad, clipsFrogs, clipsFishFly;
        AudioClip[] clipsWaterMed, clipsWaterBig, clipsHeavySpikes;
        AudioClip clipBiteAlarm, clipReelSlowLoop, clipReelFastLoop, clipReelSingleTick;
        AudioClip clipLineBreak, clipEscapeError, clipRodLock;
        AudioClip clipCatchFish, clipNetHandle, clipBigStinger, clipRareUnlock, clipPrizeShutter;
        AudioClip clipWaterBoot, clipBoatEnter, clipSlingshot, clipWaterExit;
        AudioClip clipBoatCrashThud, clipToadStomp, clipAuraSwell, clipMirrorShimmer, clipSpaceLandWhoosh;
        AudioClip clipSwirlLoop, clipAmbLake, clipAmbMorning, clipSpaceLoop;

        AudioClip LoadLocalSfx(string name)
        {
            if (sfxCache.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("QingLanSFX/" + name);
            sfxCache[name] = c;
            return c;
        }

        AudioClip[] LoadLocalSfxGroup(params string[] names)
        {
            var list = new List<AudioClip>(names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                var c = LoadLocalSfx(names[i]);
                if (c != null) list.Add(c);
            }
            return list.ToArray();
        }

        static AudioClip PickClip(AudioClip[] arr)
        {
            if (arr == null || arr.Length == 0) return null;
            return arr[Random.Range(0, arr.Length)];
        }

        AudioSource MakeChannel(string channelName, bool loop = false)
        {
            var go = new GameObject(channelName);
            go.transform.SetParent(sfxRigRoot, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            return s;
        }

        void InitAudioSystem()
        {
            if (sfxRigRoot != null) return;

            // 彻底清空场景 Inspector 上挂载的旧版 Cue0~Cue7 引用，确保任何旧音效绝不再响
            if (gifts != null)
            {
                for (int i = 0; i < gifts.Length; i++)
                    if (gifts[i] != null) gifts[i].sound = null;
            }
            mirror.sound = null;
            if (audioOut != null) audioOut.Stop();

            sfxRigRoot = new GameObject("LakeAudioMixerRig").transform;
            sfxRigRoot.SetParent(transform, false);

            srcP0Decision = MakeChannel("P0_Decision");
            srcP1PitchA   = MakeChannel("P1_PitchA");
            srcP1PitchB   = MakeChannel("P1_PitchB");
            srcP2Gift     = MakeChannel("P2_Gifts");
            srcP3Subtle   = MakeChannel("P3_Subtle");
            srcReelLoop   = MakeChannel("Loop_Reel", true);
            srcSwirlLoop  = MakeChannel("Loop_DonutSwirl", true);
            srcAmbWater   = MakeChannel("Loop_AmbWater", true);
            srcAmbWind    = MakeChannel("Loop_AmbMorning", true);
            srcSpacePad   = MakeChannel("Loop_SpaceCosmic", true);

            clipsCast        = LoadLocalSfxGroup("cast_short_01", "cast_short_02", "cast_pole");
            clipsSplashLight = LoadLocalSfxGroup("water_splash_light_01", "water_splash_light_02", "water_splash_light_03", "water_splash_light_04", "water_splash_light_05");
            clipsSpoolClose  = LoadLocalSfxGroup("spool_close_01", "spool_close_02");
            clipsSpoolOpen   = LoadLocalSfxGroup("spool_open_01", "spool_open_02");
            clipsStrikePull  = LoadLocalSfxGroup("rod_strike_pull_01", "rod_strike_pull_02");
            clipsShortSpin   = LoadLocalSfxGroup("rod_short_spin_01", "rod_short_spin_02");
            clipsWoodStep    = LoadLocalSfxGroup("wood_step_01", "wood_step_02", "wood_step_03");
            clipsBirds       = LoadLocalSfxGroup("amb_bird_01", "amb_bird_02", "amb_bird_03");
            clipsDizzyDuck   = LoadLocalSfxGroup("dizzy_duck_01", "dizzy_duck_02", "dizzy_duck_03");
            clipsToad        = LoadLocalSfxGroup("toad_king_01", "toad_king_02", "toad_king_03");
            clipsFrogs       = LoadLocalSfxGroup("frog_swarm_01", "frog_swarm_02", "frog_swarm_03", "frog_swarm_04");
            clipsFishFly     = LoadLocalSfxGroup("fish_fly_whoosh_01", "fish_fly_whoosh_02");
            clipsWaterMed    = LoadLocalSfxGroup("water_hit_med_01", "water_hit_med_02");
            clipsWaterBig    = LoadLocalSfxGroup("water_burst_big_01", "water_burst_big_02");
            clipsHeavySpikes = LoadLocalSfxGroup("heavy_impact_spikes_01", "heavy_impact_spikes_02");

            clipBiteAlarm      = LoadLocalSfx("bite_alarm_double");
            clipReelSlowLoop   = LoadLocalSfx("reel_slow_loop");
            clipReelFastLoop   = LoadLocalSfx("reel_fast_drag_loop");
            clipReelSingleTick = LoadLocalSfx("reel_tick_single");
            clipLineBreak      = LoadLocalSfx("line_break");
            clipEscapeError    = LoadLocalSfx("fish_escape_error");
            clipRodLock        = LoadLocalSfx("rod_lock_change");

            clipCatchFish    = LoadLocalSfx("catch_fish_splash");
            clipNetHandle    = LoadLocalSfx("net_handling_01");
            clipBigStinger   = LoadLocalSfx("big_catch_stinger");
            clipRareUnlock   = LoadLocalSfx("rare_unlock_stinger");
            clipPrizeShutter = LoadLocalSfx("prize_shutter");

            clipWaterBoot       = LoadLocalSfx("water_hit_heavy_boot");
            clipBoatEnter       = LoadLocalSfx("boat_enter");
            clipSlingshot       = LoadLocalSfx("slingshot_bait");
            clipWaterExit       = LoadLocalSfx("water_exit_bounce");
            clipBoatCrashThud   = LoadLocalSfx("boat_crash_thud_01");
            clipToadStomp       = LoadLocalSfx("toad_stomp_thud_01");
            clipAuraSwell       = LoadLocalSfx("aura_swell_start_01");
            clipMirrorShimmer   = LoadLocalSfx("mirror_shimmer_high_01");
            clipSpaceLandWhoosh = LoadLocalSfx("space_land_whoosh_01");
            clipSwirlLoop       = LoadLocalSfx("water_swirl_soft_loop");
            clipAmbLake         = LoadLocalSfx("amb_lake_lap_loop");
            clipAmbMorning      = LoadLocalSfx("amb_morning_breeze_loop");
            clipSpaceLoop       = LoadLocalSfx("water_swirl_soft_loop");

            if (clipAmbLake != null)
            {
                srcAmbWater.clip = clipAmbLake;
                srcAmbWater.volume = 0f;
                srcAmbWater.Play();
            }
            if (clipAmbMorning != null)
            {
                srcAmbWind.clip = clipAmbMorning;
                srcAmbWind.volume = 0f;
                srcAmbWind.Play();
            }
            nextBirdAt = Time.unscaledTime + Random.Range(2.5f, 6f);
        }

        void ResetAudioRoundState()
        {
            sfxCooldowns.Clear();
            duckUntil = 0f;
            wasRush = false;
            lastCountdownSec = -1;
            hostWasThrowing = false;
            hostWasAutoFighting = false;
            lastHostCheerAge = 99f;
            if (srcReelLoop != null && srcReelLoop.isPlaying) srcReelLoop.Stop();
            if (srcSwirlLoop != null && srcSwirlLoop.isPlaying) srcSwirlLoop.Stop();
            if (srcSpacePad != null && srcSpacePad.isPlaying) srcSpacePad.Stop();
        }

        bool AllowSfx(SfxKind kind, float minInterval)
        {
            float now = Time.unscaledTime;
            if (minInterval > 0f && sfxCooldowns.TryGetValue(kind, out float readyAt) && now < readyAt)
                return false;
            sfxCooldowns[kind] = now + minInterval;
            return true;
        }

        float DuckMul => Time.unscaledTime < duckUntil ? 0.48f : 1f;
        // 工程场景默认 volume=0.5f，提升主输出增益使所有新换的本地音效清晰饱满不发虚
        float MasterGain => Clamp(volume * 1.65f, 0f, 1.35f);

        void ShotP0(AudioClip clip, float gain = 1f)
        {
            if (clip == null || volume <= 0f || srcP0Decision == null) return;
            srcP0Decision.pitch = 1f;
            srcP0Decision.PlayOneShot(clip, Clamp(MasterGain * gain, 0f, 1.4f));
        }

        void ShotPitched(AudioClip clip, float gain = 1f, float pitch = 1f, bool duckable = false)
        {
            if (clip == null || volume <= 0f || srcP1PitchA == null) return;
            var s = (pitchToggle++ & 1) == 0 ? srcP1PitchA : srcP1PitchB;
            s.pitch = Clamp(pitch, 0.55f, 1.65f);
            float mul = duckable ? DuckMul : 1f;
            s.PlayOneShot(clip, Clamp(MasterGain * gain * mul, 0f, 1.35f));
        }

        void ShotGift(AudioClip clip, float gain = 0.82f)
        {
            if (clip == null || volume <= 0f || srcP2Gift == null) return;
            srcP2Gift.pitch = 1f;
            srcP2Gift.PlayOneShot(clip, Clamp(MasterGain * gain * DuckMul, 0f, 1.25f));
        }

        void ShotSubtle(AudioClip clip, float gain = 0.65f)
        {
            if (clip == null || volume <= 0f || srcP3Subtle == null) return;
            srcP3Subtle.pitch = 1f;
            srcP3Subtle.PlayOneShot(clip, Clamp(MasterGain * gain * DuckMul, 0f, 1.15f));
        }

        public void PlaySfx(SfxKind kind, float scale = 1f)
        {
            if (volume <= 0f) return;
            if (sfxRigRoot == null) InitAudioSystem();

            switch (kind)
            {
                case SfxKind.BiteAlarm:
                    if (!AllowSfx(kind, 0.22f)) return;
                    duckUntil = Time.unscaledTime + 0.45f;
                    ShotP0(clipBiteAlarm, 1.05f * scale);
                    ShotSubtle(PickClip(clipsSplashLight), 0.80f);
                    break;

                case SfxKind.SurgeWarning:
                    if (!AllowSfx(kind, 0.28f)) return;
                    duckUntil = Time.unscaledTime + 0.40f;
                    ShotPitched(clipEscapeError, 1.05f * scale, 0.82f, false);
                    ShotPitched(PickClip(clipsWaterMed), 0.55f * scale, 0.78f, false);
                    break;

                case SfxKind.SurgeStart:
                    if (!AllowSfx(kind, 0.22f)) return;
                    ShotPitched(PickClip(clipsSplashLight), 1.05f * scale, 0.85f, false);
                    ShotPitched(PickClip(clipsWaterMed), 0.68f * scale, Random.Range(0.95f, 1.06f), false);
                    break;

                case SfxKind.StrikeHook:
                    if (!AllowSfx(kind, 0.10f)) return;
                    ShotP0(PickClip(clipsSpoolClose), 1.05f);
                    ShotPitched(PickClip(clipsStrikePull), 1.05f, 1.04f, false);
                    break;

                case SfxKind.PullOn:
                    if (!AllowSfx(kind, 0.07f)) return;
                    ShotP0(PickClip(clipsSpoolClose), 1.0f);
                    break;

                case SfxKind.ReleaseOn:
                    if (!AllowSfx(kind, 0.07f)) return;
                    ShotP0(PickClip(clipsSpoolOpen), 1.0f);
                    ShotPitched(PickClip(clipsShortSpin), 0.85f, 0.96f, false);
                    break;

                case SfxKind.RodDangerTick:
                    if (!AllowSfx(kind, 0.15f)) return;
                    ShotPitched(clipReelSingleTick, 1.05f, scale > 0.5f ? 1.38f : 0.78f, false);
                    break;

                case SfxKind.FishEscapeLineBreak:
                    if (!AllowSfx(kind, 0.25f)) return;
                    duckUntil = Time.unscaledTime + 0.38f;
                    ShotP0(clipLineBreak, 1.20f);
                    ShotPitched(clipEscapeError, 1.05f, 0.92f, false);
                    ShotSubtle(PickClip(clipsSplashLight), 0.75f);
                    break;

                case SfxKind.FishEscapeSlack:
                    if (!AllowSfx(kind, 0.25f)) return;
                    duckUntil = Time.unscaledTime + 0.38f;
                    ShotPitched(clipEscapeError, 1.05f, 0.96f, false);
                    ShotSubtle(PickClip(clipsSplashLight), 0.75f);
                    break;

                case SfxKind.SteadyLock:
                    if (!AllowSfx(kind, 0.16f)) return;
                    ShotP0(PickClip(clipsSpoolClose), 1.05f);
                    ShotPitched(clipRodLock, 0.95f, 1.08f, false);
                    break;

                case SfxKind.CastThrow:
                    if (!AllowSfx(kind, 0.32f)) return;
                    ShotSubtle(PickClip(clipsCast), 0.95f * scale);
                    break;

                case SfxKind.WaterLight:
                    if (!AllowSfx(kind, 0.09f)) return;
                    ShotSubtle(PickClip(clipsSplashLight), 0.82f * scale);
                    break;

                case SfxKind.WaterMedium:
                    if (!AllowSfx(kind, 0.12f)) return;
                    ShotGift(PickClip(clipsWaterMed), 0.65f * scale);
                    break;

                case SfxKind.WaterHeavy:
                    if (!AllowSfx(kind, 0.15f)) return;
                    ShotGift(PickClip(clipsWaterBig), 0.75f * scale);
                    break;

                case SfxKind.CatchNormal:
                    if (!AllowSfx(kind, 0.18f)) return;
                    ShotP0(clipCatchFish, 1.05f);
                    ShotSubtle(clipNetHandle, 0.65f);
                    break;

                case SfxKind.CatchBig:
                    if (!AllowSfx(kind, 0.18f)) return;
                    ShotP0(clipCatchFish, 1.12f);
                    ShotPitched(clipBigStinger, 0.98f, 1.0f, false);
                    break;

                case SfxKind.CatchBoot:
                    if (!AllowSfx(kind, 0.20f)) return;
                    ShotPitched(clipWaterBoot, 0.85f, 0.78f, false);
                    ShotPitched(clipEscapeError, 0.98f, 0.72f, false);
                    break;

                case SfxKind.RarePrizeReveal:
                    if (!AllowSfx(kind, 0.35f)) return;
                    ShotP0(clipPrizeShutter, 1.0f);
                    ShotPitched(clipRareUnlock, 1.05f, 1.0f, false);
                    break;

                case SfxKind.CheerTakeoff:
                    if (!AllowSfx(kind, 0.25f)) return;
                    ShotSubtle(PickClip(clipsWoodStep), 0.85f);
                    ShotPitched(LoadLocalSfx("ui_select"), 0.55f, scale > 1f ? 1.36f : 1.24f, true);
                    break;

                case SfxKind.CheerLand:
                    if (!AllowSfx(kind, 0.20f)) return;
                    ShotSubtle(PickClip(clipsWoodStep), 0.92f);
                    break;

                case SfxKind.LikeTap:
                    if (!AllowSfx(kind, 0.08f)) return;
                    ShotPitched(LoadLocalSfx("ui_tap_soft"), 0.68f, Random.Range(0.98f, 1.16f), true);
                    ShotPitched(clipReelSingleTick, 0.50f, 1.25f, true);
                    break;

                case SfxKind.WandHex:
                    if (!AllowSfx(kind, 0.14f)) return;
                    // 不用旧版 Cue1：用青蛙呱声 + 整蛊破风弹射声
                    ShotPitched(PickClip(clipsFrogs), 0.92f, Clamp(1.06f - 0.03f * scale, 0.82f, 1.12f), true);
                    ShotPitched(clipSlingshot, 0.75f, 0.88f, true);
                    break;

                case SfxKind.FrogSwarm:
                    if (!AllowSfx(kind, 0.24f)) return;
                    ShotPitched(PickClip(clipsFrogs), 0.95f, Random.Range(0.92f, 1.15f), true);
                    break;

                case SfxKind.ToadStomp:
                    if (!AllowSfx(kind, 0.16f)) return;
                    ShotGift(clipToadStomp, 0.88f);
                    ShotPitched(PickClip(clipsToad), 0.98f, Random.Range(0.88f, 1.04f), false);
                    break;

                case SfxKind.PowerPill:
                    if (!AllowSfx(kind, 0.16f)) return;
                    // 不用旧版 Cue2：用 PFS 成就奖励和弦 + 能量升腾 + 群鱼破水
                    ShotPitched(clipBigStinger, 0.92f, 1.08f, true);
                    ShotSubtle(clipAuraSwell, 0.65f);
                    break;

                case SfxKind.FishFlyWhoosh:
                    if (!AllowSfx(kind, 0.24f)) return;
                    ShotSubtle(PickClip(clipsFishFly), 0.78f);
                    ShotSubtle(PickClip(clipsSplashLight), 0.62f);
                    break;

                case SfxKind.MirrorActivate:
                    if (!AllowSfx(kind, 0.18f)) return;
                    // 不用旧版 Cue0/Cue6：晶莹高频微光 + 护竿锁扣音
                    ShotPitched(clipMirrorShimmer, 0.95f, 1.24f, true);
                    ShotPitched(clipRodLock, 0.85f, 1.28f, true);
                    break;

                case SfxKind.MirrorDeflect:
                    if (!AllowSfx(kind, 0.14f)) return;
                    ShotPitched(clipMirrorShimmer, 1.05f, 1.45f, false);
                    ShotPitched(PickClip(clipsSpoolClose), 0.95f, 1.38f, false);
                    break;

                case SfxKind.AnvilBoatCrash:
                    if (!AllowSfx(kind, 0.18f)) return;
                    ShotGift(PickClip(clipsHeavySpikes), 0.92f);
                    ShotGift(PickClip(clipsWaterMed), 0.82f);
                    break;

                case SfxKind.DonutTossSplash:
                    if (!AllowSfx(kind, 0.18f)) return;
                    // 不用旧版 Cue3：弹射入水 + 大水花 + 眩晕小鸭嘎嘎叫
                    ShotPitched(clipSlingshot, 0.85f, 0.84f, true);
                    ShotGift(PickClip(clipsWaterBig), 0.82f);
                    ShotPitched(PickClip(clipsDizzyDuck), 0.88f, 1.06f, true);
                    break;

                case SfxKind.DonutBoatBump:
                    if (!AllowSfx(kind, 0.20f)) return;
                    ShotGift(clipBoatCrashThud, 0.88f);
                    ShotSubtle(PickClip(clipsSplashLight), 0.85f);
                    break;

                case SfxKind.DonutReturnPier:
                    if (!AllowSfx(kind, 0.32f)) return;
                    ShotSubtle(clipWaterExit, 0.88f);
                    ShotSubtle(PickClip(clipsWoodStep), 0.88f);
                    break;

                case SfxKind.DizzyDuck:
                    if (!AllowSfx(kind, 0.80f)) return;
                    ShotPitched(PickClip(clipsDizzyDuck), 0.85f, Random.Range(0.96f, 1.16f), true);
                    break;

                case SfxKind.BatteryDrain:
                    if (!AllowSfx(kind, 0.18f)) return;
                    // 不用旧版 Cue4：高频电子脉冲双滴 + 强力旋风抽水浪涌
                    ShotPitched(clipBiteAlarm, 0.72f, 1.35f, true);
                    ShotGift(clipAuraSwell, 0.85f);
                    ShotGift(PickClip(clipsWaterBig), 0.78f);
                    break;

                case SfxKind.BombLaunch:
                    if (!AllowSfx(kind, 0.18f)) return;
                    // 不用旧版 Cue5：0.62s 投弹呼啸预警
                    ShotPitched(clipSlingshot, 0.95f, 0.72f, false);
                    ShotPitched(clipAuraSwell, 0.82f, 1.28f, false);
                    break;

                case SfxKind.BombDetonate:
                    if (!AllowSfx(kind, 0.16f)) return;
                    ShotGift(PickClip(clipsHeavySpikes), 1.05f * scale);
                    ShotGift(PickClip(clipsWaterBig), 0.92f * scale);
                    break;

                case SfxKind.SpaceReturnLand:
                    if (!AllowSfx(kind, 0.35f)) return;
                    ShotGift(clipSpaceLandWhoosh, 0.92f);
                    ShotGift(clipToadStomp, 0.85f);
                    ShotSubtle(PickClip(clipsWoodStep), 0.95f);
                    break;

                case SfxKind.ViewerJoinBoat:
                    if (!AllowSfx(kind, 0.32f)) return;
                    ShotSubtle(clipBoatEnter, 0.88f);
                    break;

                case SfxKind.BaitToss:
                    if (!AllowSfx(kind, 0.16f)) return;
                    ShotSubtle(clipSlingshot, 0.88f);
                    ShotSubtle(PickClip(clipsSplashLight), 0.78f);
                    break;

                case SfxKind.BaitFrenzy:
                    if (!AllowSfx(kind, 0.35f)) return;
                    ShotGift(PickClip(clipsWaterBig), 0.88f);
                    ShotPitched(clipBigStinger, 0.92f, 1.10f, false);
                    break;

                case SfxKind.StealFish:
                    if (!AllowSfx(kind, 0.24f)) return;
                    ShotPitched(clipSlingshot, 0.92f, 1.28f, false);
                    ShotSubtle(PickClip(clipsSplashLight), 0.72f);
                    break;

                case SfxKind.ViewSwitch:
                    if (!AllowSfx(kind, 0.10f)) return;
                    ShotP0(clipRodLock, 0.88f);
                    break;

                case SfxKind.UiClick:
                    if (!AllowSfx(kind, 0.06f)) return;
                    ShotSubtle(LoadLocalSfx("ui_select"), 0.72f);
                    break;

                case SfxKind.RoundVictory:
                    if (!AllowSfx(kind, 1.0f)) return;
                    ShotP0(clipRareUnlock, 1.15f);
                    break;

                case SfxKind.RoundOver:
                    if (!AllowSfx(kind, 1.0f)) return;
                    ShotPitched(LoadLocalSfx("ui_back"), 1.0f, 0.92f, false);
                    break;
            }
        }

        void StepAudioMix(float dt)
        {
            if (sfxRigRoot == null) InitAudioSystem();
            if (volume <= 0f || finished)
            {
                if (srcReelLoop.isPlaying) srcReelLoop.Stop();
                if (srcSwirlLoop.isPlaying) srcSwirlLoop.Stop();
                if (srcSpacePad.isPlaying) srcSpacePad.Stop();
                srcAmbWater.volume = 0f;
                srcAmbWind.volume = 0f;
                return;
            }

            // 1. 晨光湖水拍岸 + 清晨微风林鸟底噪（不用任何旧音效，纯 PFS PineLake 自然实录）
            bool inOuterSpace = orbit > 0.18f || (t < jet && shows[7] != null && shows[7].level >= 3);
            float ambTarget = inOuterSpace ? 0.02f : 1f;
            float duck = DuckMul;
            float mg = MasterGain;
            srcAmbWater.volume = MoveTowards(srcAmbWater.volume, mg * 0.28f * ambTarget * duck, dt * 0.5f);
            srcAmbWind.volume  = MoveTowards(srcAmbWind.volume,  mg * 0.18f * ambTarget * duck, dt * 0.5f);

            if (!inOuterSpace && Time.unscaledTime >= nextBirdAt)
            {
                nextBirdAt = Time.unscaledTime + Random.Range(9f, 16f);
                ShotSubtle(PickClip(clipsBirds), 0.36f);
            }

            if (inOuterSpace && clipSpaceLoop != null)
            {
                if (!srcSpacePad.isPlaying)
                {
                    srcSpacePad.clip = clipSpaceLoop;
                    srcSpacePad.volume = 0f;
                    srcSpacePad.pitch = 0.62f;
                    srcSpacePad.Play();
                }
                srcSpacePad.volume = MoveTowards(srcSpacePad.volume, mg * 0.28f * duck, dt * 0.8f);
            }
            else if (srcSpacePad.isPlaying)
            {
                srcSpacePad.volume = MoveTowards(srcSpacePad.volume, 0f, dt * 1.4f);
                if (srcSpacePad.volume <= 0.005f) srcSpacePad.Stop();
            }

            // 2. 甜甜圈河面陀螺旋转水涡循环 + 偶发眩晕绿头鸭叫声
            bool spinningInRiver = spin > t && (t - donutStart) >= 0.58f && (spin - t) >= 0.82f;
            if (spinningInRiver && clipSwirlLoop != null)
            {
                if (!srcSwirlLoop.isPlaying)
                {
                    srcSwirlLoop.clip = clipSwirlLoop;
                    srcSwirlLoop.volume = 0f;
                    srcSwirlLoop.Play();
                }
                srcSwirlLoop.pitch = 0.96f + Min(0.28f, Max(0, donutStacks - 1) * 0.055f);
                srcSwirlLoop.volume = MoveTowards(srcSwirlLoop.volume, mg * 0.32f * duck, dt * 1.8f);
                if (t >= nextDizzyDuckAt)
                {
                    nextDizzyDuckAt = t + Random.Range(1.8f, 2.8f);
                    PlaySfx(SfxKind.DizzyDuck);
                }
            }
            else if (srcSwirlLoop.isPlaying)
            {
                srcSwirlLoop.volume = MoveTowards(srcSwirlLoop.volume, 0f, dt * 2.4f);
                if (srcSwirlLoop.volume <= 0.005f) srcSwirlLoop.Stop();
            }

            // 3. 真实纺车轮收线 / 泄力棘轮循环（全景自动钓鱼咬钩拉鱼时 & 第一视角手动遛鱼时都能清晰听见！）
            bool manualReeling = Manual && PlayingFish && !Interrupted && (Pulling || Surging);
            bool autoFighting = (!Manual || Assisted) && !Interrupted && host != null && host.Age >= LakeActor.Cycle && host.progress >= host.BitePoint;

            if (autoFighting && !hostWasAutoFighting)
            {
                // 全景自动模式咬钩提竿瞬间：也能立刻听到 PFS 双连滴咬钩报警器 + 锁杯扬竿声！
                PlaySfx(SfxKind.BiteAlarm, 0.92f);
                PlaySfx(SfxKind.StrikeHook);
            }
            hostWasAutoFighting = autoFighting;

            if (manualReeling || autoFighting)
            {
                bool fastDrag = manualReeling ? Surging : fx.Fast;
                AudioClip targetLoop = fastDrag ? clipReelFastLoop : clipReelSlowLoop;
                if (targetLoop != null)
                {
                    if (srcReelLoop.clip != targetLoop || !srcReelLoop.isPlaying)
                    {
                        srcReelLoop.clip = targetLoop;
                        srcReelLoop.Play();
                    }
                    float progress01 = manualReeling
                        ? Clamp01(1f - fishLeft)
                        : Clamp01((host.progress - host.BitePoint) / Max(0.05f, 1f - host.BitePoint));
                    float targetPitch = manualReeling && Surging
                        ? (Pulling ? 1.20f : 0.98f)
                        : Lerp(0.96f, 1.14f, progress01);
                    float targetVol = manualReeling
                        ? (Surging ? (Pulling ? 0.68f : 0.55f) : 0.48f)
                        : 0.42f;
                    srcReelLoop.pitch = Lerp(srcReelLoop.pitch, targetPitch, 1f - Exp(-10f * dt));
                    srcReelLoop.volume = MoveTowards(srcReelLoop.volume, mg * targetVol, dt * 3.0f);
                }
            }
            else if (srcReelLoop.isPlaying)
            {
                srcReelLoop.volume = MoveTowards(srcReelLoop.volume, 0f, dt * 5.0f);
                if (srcReelLoop.volume <= 0.005f) srcReelLoop.Stop();
            }

            if (Manual && PlayingFish && !Interrupted && Time.unscaledTime >= nextDangerTickAt)
            {
                if (Pulling && endurance < 0.28f)
                {
                    nextDangerTickAt = Time.unscaledTime + Lerp(0.14f, 0.25f, Clamp01(endurance / 0.28f));
                    PlaySfx(SfxKind.RodDangerTick, 1f);
                }
                else if (!Pulling && SlackLeft < 1.25f)
                {
                    nextDangerTickAt = Time.unscaledTime + 0.22f;
                    PlaySfx(SfxKind.RodDangerTick, 0f);
                }
            }

            // 4. 主播挥竿破风声 & 起跳欢呼蹬木栈道落地声
            if (host != null && !Interrupted)
            {
                bool throwingNow = host.progress > 0.038f && host.progress < 0.11f && host.Age >= LakeActor.Cycle;
                if (throwingNow && !hostWasThrowing)
                    PlaySfx(SfxKind.CastThrow);
                hostWasThrowing = throwingNow;

                float cAge = host.Age;
                if (cAge < LakeActor.Cycle && !host.lastCatchWasBoot)
                {
                    float landAt = 0.32f + (host.lastCatchWasBig ? 0.72f : 0.62f);
                    if (lastHostCheerAge < 0.32f && cAge >= 0.32f)
                        PlaySfx(SfxKind.CheerTakeoff, host.lastCatchWasBig ? 1.2f : 1f);
                    if (lastHostCheerAge < landAt && cAge >= landAt)
                        PlaySfx(SfxKind.CheerLand);
                }
                lastHostCheerAge = cAge;
            }

            // 5. 仙女棒 ×5 群蛙爬身期间偶发蛙鸣点缀
            if (shows[1] != null && shows[1].level == 2 && shows[1].end > t && Random.value < dt * 2.2f)
            {
                PlaySfx(SfxKind.FrogSwarm);
            }

            // 6. 最后 45 秒冲刺提示 & 最后 5 秒倒计时提示音
            if (Rush && !wasRush)
            {
                wasRush = true;
                ShotPitched(clipBigStinger, 0.85f, 1.12f, true);
            }
            int remainSec = CeilToInt(Max(0f, duration - t));
            if (remainSec >= 1 && remainSec <= 5 && remainSec != lastCountdownSec)
            {
                lastCountdownSec = remainSec;
                ShotPitched(LoadLocalSfx("ui_select"), 0.70f, 1.05f + (5 - remainSec) * 0.05f, false);
            }
        }
    }
}
