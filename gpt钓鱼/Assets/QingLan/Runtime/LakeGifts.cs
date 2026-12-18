using System;
using System.Collections.Generic;
using UnityEngine;

namespace QingLan
{
    public partial class LakeDirector
    {
        public const int Mirror = 8;
        public LakeGift mirror = new LakeGift
        {
            title = "魔法镜",
            caption = "镜湖护盾",
            seconds = 5.4f,
            color = new Color(.76f, .62f, 1f)
        };

        public LakeGift Gift(int id) => id == Mirror ? mirror : gifts[id];
        public static int GiftAt(int cell) => cell == 2 ? Mirror : cell < 2 ? cell + 1 : cell;
        public int GroupSize { get; private set; } = 1;
        public int Shields => guard;
        public int LastGift { get; private set; }
        public int Combo { get; private set; }
        public float GiftTime { get; private set; }
        public string Sender { get; private set; }
        public const float Window = 3.2f;

        float drain;
        int reflect;
        struct Control { public int id, tier, stacks; public float seconds; }
        readonly Queue<Control> controls = new Queue<Control>();
        struct Chain { public int count; public float end; }
        struct Hit { public int amount; public int tier; public float at; }
        readonly Dictionary<(string, int), Chain> chains = new Dictionary<(string, int), Chain>();
        readonly Queue<Hit> hits = new Queue<Hit>();

        public void SelectGroup(int n) { if (n == 1 || n == 5 || n == 10) GroupSize = n; }

        void ResetGifts()
        {
            chains.Clear(); hits.Clear(); LastGift = -1; GiftTime = -10; Combo = 0;
            drain = reflect = 0; controls.Clear(); ClearShows(); Sender = "";
        }

        static int Tier(int n) => n >= 10 ? 3 : n >= 5 ? 2 : n > 0 ? 1 : 0;
        static int Units(int count) => count + (count >= 10 ? 3 : count >= 5 ? 1 : 0);
        // 神秘空投单刷也产鱼跳向玩家（×1: +1，×5: +3，×10: +6）
        static int Drop(int count) => count >= 10 ? 6 : count >= 5 ? 3 : count >= 1 ? 1 : 0;

        float ControlDuration(int id, int quantity)
        {
            int tier = Tier(quantity);
            if (id == 3) // 甜甜圈：大幅延长演出时间，越送越久！
                return tier == 3 ? 13.5f : tier == 2 ? 8.5f : 4.2f * Mathf.Max(1, quantity);
            if (id == 4) // 能量电池：充足超频加速时长，电池劈完后全员持续雷电加速！
                return Mathf.Max(4.5f, gifts[4].seconds) * Units(quantity);
            if (id == 6) // 神秘空投：单刷也有充足强力抽水演出时长！
                return tier == 3 ? 10.2f : tier == 2 ? 7.2f : 4.4f * Mathf.Max(1, quantity);
            if (id == 7) // 超能喷射：把玩家高高顶起持续悬空更久！
                return tier == 3 ? 11.4f : tier == 2 ? 7.8f : 4.2f * Mathf.Max(1, quantity);
            return Mathf.Max(.1f, Gift(id).seconds) * Units(quantity);
        }

        float DonutTime(int n) => ControlDuration(3, n);

        public string Effect(int id, int quantity)
        {
            int n = Units(quantity);
            string time = (id == 3 || id == 4 || id == 6 || id == 7) ? ControlDuration(id, quantity).ToString("0.#") + "秒" : "";
            switch (id)
            {
                case 0: return "收线 +" + Mathf.RoundToInt(likeBoost * 100) + "%";
                case 1: return "空收 " + n + "竿";
                case 2: return n + "竿×" + bigFish + (quantity == 10 ? " +50" : "");
                case 3: return "陀螺 " + time;
                case 4: return "超频" + time + (quantity == 10 ? " +40" : "");
                case 5: return "炸鱼 -" + lostFish * n;
                case 6: return "抽水" + time + " +" + Drop(quantity) * Mathf.Max(1, bonus);
                case 7: return "喷飞" + time + (quantity == 10 ? " 清零" : "");
                default: return "护盾 " + n + (quantity == 10 ? " 反弹" : " 层");
            }
        }

        bool TryGift(string who, string s)
        {
            int n = 1;
            int split = s.LastIndexOfAny(new[] { 'x', 'X', '×', '*', ' ' });
            if (split > 0 && int.TryParse(s.Substring(split + 1), out int count))
            {
                n = count; s = s.Substring(0, split).TrimEnd();
            }
            if (s == "红仙女棒") s = gifts[1].title;
            for (int i = 0; i <= Mirror; i++)
            {
                if (s != Gift(i).title) continue;
                PlayGift(i, who, n); return true;
            }
            return false;
        }

        public void PlayGift(int id) => PlayGift(id, nickname, GroupSize);
        public void PlayGift(int id, string who, int quantity)
        {
            playingTour = false;
            SendGift(who, id, id == 0 ? 1 : quantity);
        }

        void SendGift(string who, int id, int quantity)
        {
            if (Closing || !fx || id < 0 || id > Mirror) return;
            if (quantity < 1 || quantity > 10) { Hint("每次模拟可送 1 到 10 件"); return; }
            who = string.IsNullOrWhiteSpace(who) ? "访客" : who.Trim();
            var key = (who, id);
            chains.TryGetValue(key, out var chain);
            int previous = id == 0 || chain.end <= t ? 0 : chain.count;
            while (quantity > 0)
            {
                int take = Math.Min(quantity, 10 - previous);
                int total = previous + take;
                if (id != 0) chains[key] = new Chain { count = total % 10, end = t + Window };
                LastGift = id; Sender = who; Combo = total; GiftTime = t;
                Activate(id, previous, total);
                quantity -= take; previous = 0;
            }
        }

        void StartControl(Control c)
        {
            if (c.id == 3)
            {
                bool wasSpinning = spin > t;
                donutStacks = (wasSpinning ? donutStacks : 0) + Mathf.Max(1, c.stacks);
                spin = Mathf.Max(t, spin) + c.seconds;
                BeginDonut(c.tier);
            }
            else if (c.id == 6)
            {
                drain = Mathf.Max(t, drain) + c.seconds;
                StartShow(6, c.tier, drain - t);
            }
            else
            {
                bool wasJetting = jet > t;
                if (!wasJetting) jetStart = t;
                jet = Mathf.Max(t, jet) + c.seconds;
                jetSpan = jet - jetStart;
                StartShow(7, c.tier, jet - t);
            }
        }

        bool Busy(int id) => (id != 3 && spin > t) || (id != 6 && drain > t) || (id != 7 && jet > t);

        void Activate(int id, int previous, int total)
        {
            var g = Gift(id);
            int tier = Tier(total), gain = Units(total) - Units(previous);
            int deltaCount = Mathf.Max(1, total - previous);
            bool final = total == 10;
            Hint(Sender + "  " + g.title + (id == 0 ? "" : " ×" + total) + "  " + Effect(id, total));

            if (guard > 0 && (id == 1 || id == 3 || id == 5 || id == 6 || id == 7))
            {
                int blocked = Math.Min(guard, gain);
                guard -= blocked; gain -= blocked;
                bool bounce = reflect > 0;
                reflect = Math.Min(guard, Math.Max(0, reflect - blocked));
                Hint("3D 魔法镜护盾抵消 " + blocked + " 层 · 剩 " + guard + " 层");
                fx.TriggerWardFlash(1.6f);
                fx.Cast(Mirror, mirror, bounce ? 3 : 1);
                StartShow(Mirror, bounce ? 3 : 1, 4.2f, bounce ? Sender : null);
                if (bounce)
                {
                    Vector3 targetPos = host.rig.position + new Vector3(2, 3.8f, 5);
                    foreach (var seat in seats)
                        if (seat != host && seat.gameObject.activeSelf && seat.nickname == Sender)
                            targetPos = seat.rig.position + Vector3.up * 1.1f;
                    fx.PlayMirrorCounter(host.transform.position, targetPos, true);
                }
                if (bounce && id == 7 && shows[Mirror] != null)
                {
                    shows[Mirror].rocket = true;
                }
                if (gain == 0) return;
            }

            var sound = id == Mirror && !g.sound ? gifts[0].sound : g.sound;
            if (sound && volume > 0) audioOut.PlayOneShot(sound, volume);

            if (id == 3 || id == 6 || id == 7)
            {
                if (id == 6)
                {
                    int awardDelta = Mathf.Max(1, bonus) * Mathf.Max(1, Drop(total) - Drop(previous));
                    Fleet.Award(awardDelta);
                    Vector3 vortexCenter = new Vector3(Vertical ? -.5f : 1.5f, 0.1f, 7f);
                    // 干涸泥地上的鱼跳向钓友时不带拖尾 (enableTrail: false)！
                    fx.SpawnFishJumpToFleet(Mathf.Clamp(awardDelta, 1, 3), vortexCenter, false);
                }
                if (id == 7 && final) host.progress = 0;

                float addSec = previous == 0
                    ? ControlDuration(id, total)
                    : Mathf.Max(1.6f, ControlDuration(id, total) - ControlDuration(id, previous));
                int addStacks = tier == 3 ? 5 : tier == 2 ? 3 : deltaCount;
                var c = new Control { id = id, tier = tier, stacks = addStacks, seconds = addSec };

                if ((id == 7 && spin > t) || (id == 3 && jet > t)) donutFlight = true;
                if (Busy(id)) controls.Enqueue(c); else StartControl(c);
                if (id == 7 && shows[7] != null && strong > 0) shows[7].meteor = true;
                return;
            }

            fx.Cast(id, g, tier);
            if (id != 0) StartShow(id, tier, Length(id, tier));

            switch (id)
            {
                case 0:
                    host.progress = Mathf.Clamp01(host.progress + likeBoost);
                    break;
                case 1:
                    shoe += gain;
                    break;
                case 2:
                    if (shows[7] != null) shows[7].meteor = true;
                    strong += gain;
                    pillStacks += (tier == 3 ? 4 : tier == 2 ? 2 : Mathf.Max(1, deltaCount));
                    fx.SpawnFishJumpToActor(host, tier == 3 ? 5 : tier == 2 ? 3 : 1, null, true, PillFishScaleBoost);
                    if (final) host.caught += 50;
                    break;
                case 4:
                    float unitSec = Mathf.Max(4.5f, g.seconds);
                    fast = Mathf.Max(fast, t) + unitSec * gain;
                    fastTier = Mathf.Max(fastTier, tier);
                    if (final)
                    {
                        host.caught += 40;
                        fx.SpawnFishJumpToActor(host, 5);
                    }
                    break;
                case 5:
                    float bombDelay = Mathf.Max(3.2f, g.seconds) * .24f;
                    hits.Enqueue(new Hit { amount = gain, tier = tier, at = t + bombDelay });
                    break;
                case Mirror:
                    guard += gain;
                    if (final) reflect += gain;
                    break;
            }
        }

        void ResolveGifts()
        {
            if (controls.Count > 0 && t >= jet && t >= spin && t >= drain)
                StartControl(controls.Dequeue());

            int n = hits.Count;
            while (n-- > 0)
            {
                var hit = hits.Dequeue();
                if (t < hit.at) { hits.Enqueue(hit); continue; }

                host.caught = Mathf.Max(0, host.caught - lostFish * hit.amount);

                bangTier = Mathf.Clamp(hit.tier, 1, 3);
                bangStart = t;
                bangSpan = bangTier == 2 ? 3.85f : (bangTier == 3 ? 2.65f : 1.95f);
                bang = t + bangSpan;
                lastBombBounceIdx = 0;
                shock = Mathf.Max(shock, 1.05f + 0.18f * bangTier);

                if (bangTier >= 3)
                    host.TriggerCharredSoot(7.8f);

                // 从主播身后地面的鱼堆里沿慢速高抛物线喷泉式把鱼全部炸飞出屏幕外！
                int fishBlastCount = 14 + 5 * bangTier;
                fx.SpawnBombFishEruption(fishBlastCount);

                Hint(bangTier >= 3
                    ? ("十连核爆！老周被炸得焦黑冒烟 · 鱼飞出屏！剩 " + host.caught + " 条")
                    : (bangTier == 2
                        ? ("五连弹跳轰炸！老周连摔三下抖出满地道具 · 剩 " + host.caught + " 条")
                        : ("轰隆！老周被炸飞上天 · 鱼抛物线飞出屏！剩 " + host.caught + " 条")), 2.3f);
            }
        }

        public void Impact(int id, Vector3 point, Color c, int tier)
        {
            shock = Mathf.Max(shock, id >= 5 && id < Mirror ? 1.05f : .48f);
            fx.Splash(point, c, (id >= 5 ? 115 : 54) + tier * 22);
        }
    }
}
