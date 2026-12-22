using System;
using System.Collections.Generic;
using UnityEngine;

namespace QingLan
{
    public partial class LakeDirector
    {
        public const int Mirror = 8;
        public const int ActiveGiftCount = 6;
        public const float MirrorShieldSeconds = 10f;
        public const float FixedDonutSeconds = 10f;
        public const float BatteryDrainSeconds = 7.2f;
        public const float BombSpaceSeconds = 6.8f;

        public LakeGift mirror = new LakeGift
        {
            title = "魔法镜",
            caption = "10秒护盾",
            seconds = 10f,
            color = new Color(.76f, .62f, 1f)
        };

        // 固定精简为 6 种核心礼物（0:仙女棒, 1:能力药丸, 2:魔法镜, 3:甜甜圈, 4:能量电池, 5:爱的爆炸）
        public LakeGift Gift(int id) => id == Mirror ? mirror : gifts[id];
        public static int GiftAt(int cell) => cell == 2 ? Mirror : cell < 2 ? cell + 1 : cell;
        public int GroupSize => 1;
        public bool ShieldActive => mirrorEnd > t;

        // 礼物档位按礼物栏从左到右排列。魔法镜的内部 ID 为 8，不能直接用 ID 比较。
        bool MirrorBlocks(int id)
        {
            if (!ShieldActive || (id != 1 && id != 3 && id != 5)) return false;
            for (int i = 0; i < ActiveGiftCount; i++)
            {
                int gift = GiftAt(i);
                if (gift == Mirror) break;
                if (gift == id) return true;
            }
            return false;
        }
        public float ShieldRemaining => Mathf.Max(0f, mirrorEnd - t);
        public int Shields => ShieldActive ? Mathf.CeilToInt(ShieldRemaining) : 0;
        public int LastGift { get; private set; }
        public int Combo { get; private set; }
        public float GiftTime { get; private set; }
        public string Sender { get; private set; }
        public const float Window = 3.2f;

        float drain, mirrorEnd, goldAuraEnd;
        float rainUntil, rainHit;
        int pendingRain;

        public struct GiftToast
        {
            public string sender;
            public int avatarId;
            public int giftId;
            public string giftTitle;
            public int iconCell;
            public int count;
            public float startTime;
            public float updateTime;
        }

        public readonly List<GiftToast> giftToasts = new List<GiftToast>(4);
        struct Chain { public int count; public float end; }
        struct Hit { public float at; }
        readonly Dictionary<(string, int), Chain> chains = new Dictionary<(string, int), Chain>();
        readonly Queue<Hit> hits = new Queue<Hit>();

        public static int CellForGift(int id)
        {
            if (id <= 0) return -1;
            for (int c = 0; c < ActiveGiftCount; c++)
                if (GiftAt(c) == id) return c;
            return 0;
        }

        void PushGiftToast(string who, int id, string title, int totalCount)
        {
            float now = Time.unscaledTime;
            for (int i = giftToasts.Count - 1; i >= 0; i--)
                if (now - giftToasts[i].updateTime > 2.6f)
                    giftToasts.RemoveAt(i);

            for (int i = 0; i < giftToasts.Count; i++)
            {
                var gt = giftToasts[i];
                if (gt.sender == who && gt.giftId == id)
                {
                    gt.count = totalCount;
                    gt.updateTime = now;
                    giftToasts[i] = gt;
                    return;
                }
            }

            if (giftToasts.Count >= 3)
                giftToasts.RemoveAt(0);

            giftToasts.Add(new GiftToast
            {
                sender = who,
                avatarId = LakeFleet.AvatarFor(who),
                giftId = id,
                giftTitle = id == 0 ? "点赞" : title,
                iconCell = CellForGift(id),
                count = totalCount,
                startTime = now,
                updateTime = now
            });
        }

        void ResetGifts()
        {
            rainUntil = rainHit = pendingRain = 0;
            chains.Clear(); hits.Clear(); giftToasts.Clear();
            LastGift = -1; GiftTime = -10f; Combo = 0;
            drain = mirrorEnd = goldAuraEnd = 0f;
            ClearShows(); Sender = "";
        }

        public string Effect(int id)
        {
            switch (id)
            {
                case 0: return "助力拉线";
                case 1: return "雨淋缩小·5连变蛙";
                case 2: return "金光变大飞鱼";
                case Mirror: return "挡仙女棒10秒";
                case 3: return "丢河转10秒";
                case 4: return "抽水狂飞鱼";
                case 5: return "炸鱼飞太空";
                default: return "";
            }
        }

        bool TryGift(string who, string s)
        {
            int n = 1;
            int split = s.LastIndexOfAny(new[] { 'x', 'X', '×', '*', ' ' });
            if (split > 0 && int.TryParse(s.Substring(split + 1), out int count))
            {
                n = Mathf.Clamp(count, 1, 10);
                s = s.Substring(0, split).TrimEnd();
            }
            if (s == "红仙女棒") s = gifts[1].title;
            for (int c = 0; c < ActiveGiftCount; c++)
            {
                int gid = GiftAt(c);
                if (s != Gift(gid).title) continue;
                PlayGift(gid, who, n);
                return true;
            }
            return false;
        }

        public void PlayGift(int id) => PlayGift(id, nickname);
        public void PlayGift(int id, string who, int quantity = 1)
        {
            playingTour = false;
            int count = Mathf.Clamp(quantity, 1, 10);
            for (int k = 0; k < count; k++)
                SendGift(who, id, k > 0);
        }

        void SendGift(string who, int id, bool muteBatchSfx = false)
        {
            if (Closing || !fx) return;
            bool valid = id == 0 || id == 1 || id == 2 || id == 3 || id == 4 || id == 5 || id == Mirror;
            if (!valid) return;

            who = string.IsNullOrWhiteSpace(who) ? "访客" : who.Trim();
            var key = (who, id);
            chains.TryGetValue(key, out var chain);
            int total = (id == 0 || chain.end <= t) ? 1 : (chain.count + 1);
            if (id != 0)
                chains[key] = new Chain { count = total, end = t + Window };

            LastGift = id; Sender = who; Combo = total; GiftTime = t;
            Activate(id, total, muteBatchSfx);
        }

        void Activate(int id, int comboCount, bool muteBatchSfx = false)
        {
            var g = Gift(id);
            Fleet?.AddPoints(Sender, id == 0 ? 80 : 680);
            if (id != 0)
                PushGiftToast(Sender, id, g.title, comboCount);

            if (MirrorBlocks(id))
            {
                Hint("魔法镜反弹仙女棒！", 1.2f);
                if (!muteBatchSfx) PlaySfx(SfxKind.MirrorDeflect);
                fx.TriggerWardFlash(1.6f);
                Vector3 targetPos = host.rig.position + new Vector3(2f, 3.8f, 5f);
                foreach (var seat in seats)
                    if (seat != host && seat.gameObject.activeSelf && seat.nickname == Sender)
                        targetPos = seat.rig.position + Vector3.up * 1.1f;
                fx.PlayMirrorCounter(host.transform.position, targetPos, true);
                StartShow(Mirror, 2, Mathf.Max(1.35f, ShieldRemaining), Sender);
                return;
            }

            if (!muteBatchSfx)
            {
                switch (id)
                {
                    case 0: PlaySfx(SfxKind.LikeTap); break;
                    case 1: if (!FrogActive && comboCount < 5) PlaySfx(SfxKind.WandHex, comboCount); break;
                    case 2: PlaySfx(SfxKind.PowerPill); PlaySfx(SfxKind.FishFlyWhoosh); break;
                    case Mirror: PlaySfx(SfxKind.MirrorActivate); break;
                    case 3: PlaySfx(SfxKind.DonutTossSplash); break;
                    case 4: PlaySfx(SfxKind.BatteryDrain); PlaySfx(SfxKind.FishFlyWhoosh); break;
                    case 5:
                        PlaySfx(SfxKind.BombLaunch);
                        break;
                }
            }

            switch (id)
            {
                case 0: // 点赞助力
                    fx.Cast(0, g, 1);
                    if (FrogActive) break;
                    if (PlayingFish) fishLeft = Mathf.Max(.001f, fishLeft - likeBoost * .5f);
                    else if (!WaitingStrike) host.progress = Mathf.Clamp01(host.progress + likeBoost);
                    break;

                case 1:
                    if (FrogActive) break;
                    if (comboCount >= 5)
                    {
                        pendingRain = 0;
                        rainUntil = 0f;
                        ClearPrize();
                        StartShow(1, 2, 3.2f);
                        Hint("变成青蛙了！暂停钓鱼 3.2 秒", 3.2f);
                        break;
                    }
                    if (pendingRain == 0) rainHit = t + .28f;
                    pendingRain = Mathf.Min(8, pendingRain + 1);
                    rainUntil = t + 2.2f;
                    break;

                case 2: // 能力药丸：净化霉运，人变大 + 浑身耀眼金光 + 湖鱼飞扑入怀！
                    fx.Cast(2, g, 2);
                    pendingRain = 0;
                    rainUntil = 0f;
                    shoe = 0;
                    strong++;
                    pillStacks = Mathf.Min(5, pillStacks + 1);
                    goldAuraEnd = Mathf.Max(goldAuraEnd, t + 9f);
                    StartShow(2, comboCount >= 10 ? 3 : 2, 5.2f);
                    fx.SpawnFishJumpToActor(host, 7, null, true, PillFishScaleBoost);
                    host.caught += 15;
                    break;

                case Mirror: // 魔法镜：保护玩家 10 秒！
                    mirrorEnd = t + MirrorShieldSeconds;
                    fx.Cast(Mirror, mirror, 2);
                    StartShow(Mirror, 2, MirrorShieldSeconds);
                    break;

                case 3: // 甜甜圈：直接把主播丢进河里去高速狂转固定 10 秒（绝不叠加延长时间！）
                    if (spin <= t)
                    {
                        donutStacks = 1;
                        donutStart = t;
                        spin = t + FixedDonutSeconds;
                        donutEnd = spin;
                        BeginDonut(3);
                    }
                    else
                    {
                        // 已在河里旋转时不叠加延长秒数，仅激起水花加速旋转冲击
                        donutStacks = Mathf.Min(6, donutStacks + 1);
                        if (t - donutStart >= .62f && spin - t >= .88f)
                            fx.Splash(new Vector3(host.rig.position.x, .045f, host.rig.position.z), Color.white, 80);
                    }
                    break;

                case 4: // 能量电池：高压电直接抽干湖水 + 大量鲜鱼源源不断飞向主播！
                    fx.Cast(4, g, 2);
                    fast = Mathf.Max(fast, t) + BatteryDrainSeconds;
                    drain = t + BatteryDrainSeconds;
                    StartShow(6, 2, BatteryDrainSeconds);
                    if (comboCount >= 5)
                        StartShow(4, comboCount >= 10 ? 3 : 2, BatteryDrainSeconds);
                    Vector3 lakeCenter = new Vector3(Vertical ? -0.5f : 1.5f, 0.12f, 7.2f);
                    fx.SpawnFishJumpToActor(host, 10, lakeCenter, true, 1.15f);
                    host.caught += 35;
                    break;

                case 5: // 爱的爆炸：炸飞鱼群扣鱼 + 直接把主播炸飞到外太空星空背景！
                    fx.Cast(5, g, 3);
                    if (comboCount >= 5)
                        StartShow(5, comboCount >= 10 ? 3 : 2, BombSpaceSeconds);
                    if (!muteBatchSfx)
                        hits.Enqueue(new Hit { at = t + 0.62f });
                    break;
            }
        }

        void ResolveGifts()
        {
            if (pendingRain > 0 && t >= rainHit)
            {
                strong = pillStacks = 0;
                goldAuraEnd = 0f;
                shoe = Mathf.Min(8, shoe + pendingRain);
                pendingRain = 0;
            }
            int n = hits.Count;
            while (n-- > 0)
            {
                var hit = hits.Dequeue();
                if (t < hit.at) { hits.Enqueue(hit); continue; }
                // 延迟命中的炸弹高于魔法镜，即使飞行途中开盾也会生效。
                if (MirrorBlocks(5)) continue;

                // 1. 炸鱼：扣除渔获并将身后地面鱼堆沿高抛物线全部炸飞出屏！
                int deduct = Mathf.Max(20, lostFish);
                host.caught = Mathf.Max(0, host.caught - deduct);
                if (!Manual) host.progress = 0f;
                shock = Mathf.Max(shock, 1.35f);
                KickCamera(.92f);
                PlaySfx(SfxKind.BombDetonate, 1f);
                fx.PlayBombDetonation(host.transform.position, 1.25f, true);
                fx.SpawnBombFishEruption(22);

                // 2. 飞到外太空背景：若处于甜甜圈河转中先中断河转，把主播一路炸上深空星海（苍龙鲸鲨漫游背景）！
                if (spin > t)
                {
                    spin = 0f;
                    StopDonut();
                }
                jetStart = t;
                jetSpan = BombSpaceSeconds;
                jet = t + BombSpaceSeconds;
                StartShow(7, 3, BombSpaceSeconds);
            }
        }

        public void Impact(int id, Vector3 point, Color c, int tier)
        {
            shock = Mathf.Max(shock, id == 5 ? 1.15f : .48f);
            fx.Splash(point, c, (id == 5 ? 120 : 54) + tier * 20);
        }
    }
}
