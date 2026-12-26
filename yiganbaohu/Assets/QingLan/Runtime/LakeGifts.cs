using System;
using System.Collections.Generic;
using UnityEngine;

namespace QingLan
{
    public partial class LakeDirector
    {
        public const int Mirror = 8;
        public const int GreenWand = 10;
        public const int ActiveGiftCount = 8;
        public LakeGift greenWand = new LakeGift {
            title="绿色仙女棒", caption="青蛙快餐", seconds=3.5f, color=new Color(.25f,1,.46f)
        };

        public const float FixedDonutSeconds = 10f;
        public const float BatteryDrainSeconds = 7.2f;
        public const float BombSpaceSeconds = 10f;

        public LakeGift mirror = new LakeGift
        {
            title = "魔法镜",
            caption = "电鳗烫头",
            seconds = 5.5f,
            color = new Color(.76f, .62f, 1f)
        };

        public LakeGift Gift(int id) => id == GreenWand ? greenWand : id == Mirror ? mirror : gifts[id];
        public static int GiftAt(int cell) => cell == 7 ? GreenWand : cell == 2 ? Mirror : cell < 2 ? cell + 1 : cell;
        public int GroupSize => 1;
        public bool ShieldActive => false;
        public float ShieldRemaining => 0;
        public int Shields => 0;
        public int LastGift { get; private set; }
        public long Combo { get; private set; }
        public float GiftTime { get; private set; }
        public string Sender { get; private set; }
        public const float Window = 3.2f;

        float drain, goldAuraEnd;
        float rainUntil;


        public struct GiftToast
        {
            public string sender;
            public int avatarId;
            public int giftId;
            public string giftTitle;
            public int iconCell;
            public long count;
            public float startTime;
            public float updateTime;
        }

        public readonly List<GiftToast> giftToasts = new List<GiftToast>(4);
        struct Chain { public long count; public float end; }

        readonly Dictionary<(string, int), Chain> chains = new Dictionary<(string, int), Chain>();


        public static int CellForGift(int id)
        {
            if (id <= 0) return -1;
            for (int c = 0; c < ActiveGiftCount; c++)
                if (GiftAt(c) == id) return c;
            return 0;
        }

        void PushGiftToast(string who, int id, string title, long totalCount)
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
                    gt.giftTitle=title;
                    gt.updateTime = now;
                    giftToasts.RemoveAt(i);
                    giftToasts.Add(gt);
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

        public const int LikesPerWave = 100, LikeTarget = 50, FollowTarget = 200;
        readonly HashSet<string> followers = new HashSet<string>();
        readonly Dictionary<string,int> likeCounts = new Dictionary<string,int>();
        readonly Dictionary<string,int> baitCounts = new Dictionary<string,int>();
        readonly List<int> waiting = new List<int>(7);
        static readonly int[] changes = {0,100,-800,6000,-10000,25000,75000,0,-1700,0,-100};
        static readonly int[] diamonds = {0,1,10,52,99,199,520,0,19,0,1};
        static readonly string[] acts = {"","妈妈的拖鞋","鲸鱼上钩","湖面碰碰车","抽水捞鱼","太空钓鱼佬","龙吸水","","电鳗烫头","","青蛙快餐"};
        static readonly string[] jokes = {"","还在钓？回家吃饭！","这鱼按吨算！","让一让，甜甜圈没刹车！","这电池，把湖都抽起来了！","这一竿，钓到外太空了！","龙王驾到，收水！","","免费烫了个头！","","呱！一口一个！"};
        long extraGoal;
        int performing;
        float curtain, blastAt, resumeAt;
        public int LikeProgress { get; private set; }
        public long CurrentGoal => goal + extraGoal;
        public string ShowLabel
        {
            get
            {
                if (performing==0) return "";
                float left=curtain-t;
                if (performing==3 && left<2f) return "别转了，岸怎么也在转！";
                if (performing==5 && left>8f) return "谁往我脚边丢的？！";
                if (performing==GreenWand && left<.85f) return "嗝！吃撑了！";
                if (performing==6 && left<1.4f) return "还你！下次带点饵！";
                if (performing==6 && left<3.4f) return "呸！这条扎嘴！";
                if (performing==6 && left<5.1f) return "没肉，全是骨头！";
                if (performing==6 && left<7f) return "稀有渔获：野生主播！";
                if (performing==6 && left<8.7f) return "哎？怎么连我也吸？";
                if (performing==4) return left>4 ? "水泵开足马力！" : left>1.5f ? "一网打尽！" : "装箱，收工！";
                if (performing==2 && left<.87f) return "钓箱容量严重不足！";
                return jokes[performing];
            }
        }
        public bool GiftPlaying => performing!=0;
        public bool BigScene => GiftPlaying && performing!=3;
        public float PhotoTime => 0f;
        public bool SlapText => performing==1 && curtain-t<=1.6f && curtain-t>1.08f;
        public string Effect(int id) => "目标" + changes[id].ToString("+0;-0;0");
        public string ComboEffect(int id) => acts[id]+"  +"+diamonds[id]*100+"分";
        void Shift(string source, long amount)
        {
            long delta = amount > 0 ? Math.Min(amount,long.MaxValue-CurrentGoal) :
                -Math.Min(-amount,Math.Max(0,CurrentGoal-host.caught-goal/20));
            extraGoal += delta;
            if(amount<delta)source+=" · 冲刺保护，积分照计";
            Hint(source + (delta == 0 ? (amount>0 ? " · 已达整数范围" : " · 最后冲刺靠收竿") : " · 目标"+delta.ToString("+0;-0;0")),1.6f);
        }
        public void Follow(string who)
        {
            if (Closing || !fx || host.caught >= CurrentGoal || string.IsNullOrWhiteSpace(who)) return;
            if (!followers.Add(who.Trim())) { Hint("本局已关注"); return; }
            Fleet.AddPoints(who,200);
            Shift("关注 +200分",FollowTarget);
        }
        void ResetGifts()
        {
            gifts[5].title = "爱的炸弹";
            for (int i=0;i<ActiveGiftCount;i++) Gift(GiftAt(i)).caption=acts[GiftAt(i)];
            resumeAt=0; extraGoal = LikeProgress = 0;
            followers.Clear(); likeCounts.Clear(); baitCounts.Clear();
            chains.Clear(); giftToasts.Clear();
            LastGift = -1; GiftTime = -10f; Combo = 0;
            ClearShows(); Sender = "";
        }

        bool TryGift(string who, string s)
        {
            int split = s.LastIndexOfAny(new[] { 'x', 'X', '×', '*', ' ' });
            if (split > 0 && int.TryParse(s.Substring(split+1), out int count))
            {
                if(count!=1){Hint("仅支持单件送礼，请直接输入礼物名");return true;}
                s=s.Substring(0,split).TrimEnd();
            }
            if (s == "爱的爆炸") s = "爱的炸弹";
            if (s == "绿仙女棒") s=greenWand.title;
            if (s == "红仙女棒") s = gifts[1].title;
            for (int c = 0; c < ActiveGiftCount; c++)
            {
                int gid = GiftAt(c);
                if (s != Gift(gid).title) continue;
                PlayGift(gid, who);
                return true;
            }
            return false;
        }

        public void PlayGift(int id) => PlayGift(id, nickname);
        public void PlayGift(int id, string who, int quantity = 1)
        {
            if (Closing || !fx || host.caught >= CurrentGoal) return;
            playingTour = false;
            SendGift(who,id,quantity);
        }

        void SendGift(string who,int id,int quantity=1)
        {
            if (quantity<1 || id<0 || id>=diamonds.Length || (id==7 || id==9)) return;
            who=(who ?? "").Trim();
            if (id!=0 && who.Length==0) who="访客";
            if(id!=0 && quantity!=1){Hint("仅支持单件送礼");return;}
            LastGift=id; Sender=who; GiftTime=t;
            if (id==0)
            {
                long n=(long)LikeProgress+quantity;
                LikeProgress=(int)(n%LikesPerWave);
                if (who.Length>0)
                {
                    likeCounts.TryGetValue(who,out int before);
                    int after=(int)Math.Min(600L,(long)before+quantity);
                    likeCounts[who]=after;
                    Fleet.AddPoints(who,10*(after/20-before/20));
                }
                if (n>=LikesPerWave) Shift("全场点赞",n/LikesPerWave*LikeTarget);
                PlaySfx(SfxKind.LikeTap);
                fx.Cast(0,Gift(0),1);
                return;
            }

            var key=(who,id);
            chains.TryGetValue(key,out var chain);
            Combo=(chain.end>t ? chain.count : 0)+1;
            chains[key]=new Chain{count=Combo,end=t+Window};
            long points=(long)diamonds[id]*100;
            Fleet.AddPoints(who,points);
            Shift(Gift(id).title+" +"+points+"分",changes[id]);
            PushGiftToast(who,id,Gift(id).title,Combo);
            // 合并同类画面，目标和积分始终按实际件数结算。
            if (performing==id || waiting.Contains(id)) return;
            waiting.Add(id);
            if (performing==0) ResolveGifts();
        }

        void ResolveGifts()
        {
            if (blastAt>0 && t>=blastAt)
            {
                blastAt=0;
                KickCamera(.92f);
                PlaySfx(SfxKind.BombDetonate,1f);
                fx.PlayBombDetonation(BombSite,1.25f,true);

                jetStart=t; jetSpan=curtain-t; jet=curtain;
                StartShow(7,3,jetSpan);
            }
            if (performing!=0 && t<curtain) return;
            if (performing!=0)
            {
                if (performing==3) StopDonut();
                for(int i=0;i<shows.Length;i++) EndShow(i);
                RestoreLake();
                performing=0; resumeAt=t+3f;
            }
            if (waiting.Count==0 || t<resumeAt) return;
            int first=waiting.FindIndex(k=>k==6 || k==5);
            first=Math.Max(0,first);
            int id=performing=waiting[first];
            waiting.RemoveAt(first);
            float duration=ShowLength(id);
            curtain=t+duration;
            switch(id)
            {
                case 1:

                    PlaySfx(SfxKind.WaterMedium);
                    StartShow(1,2,duration); break;
                case 2:
                    PlaySfx(SfxKind.StrikeHook);
                    StartShow(2,2,duration); break;
                case GreenWand:
                    PlaySfx(SfxKind.DizzyDuck); StartShow(GreenWand,2,duration); break;
                case Mirror:
                    PlaySfx(SfxKind.MirrorActivate);
                    StartShow(Mirror,2,duration); break;
                case 3:
                    PlaySfx(SfxKind.DonutTossSplash);
                    donutStacks=1; donutStart=t; spin=donutEnd=curtain;
                    BeginDonut(3); break;
                case 4:
                    PlaySfx(SfxKind.BatteryDrain);
                    StartShow(4,2,duration); break;
                case 5:
                    PlaySfx(SfxKind.BombLaunch);
                    StartShow(5,3,2f); blastAt=t+2f; break;
                case 6:
                    PlaySfx(SfxKind.FishFlyWhoosh);
                    drain=curtain; StartShow(9,2,duration); break;
            }
        }

        public void Impact(int id, Vector3 point, Color c, int tier)
        {
            shock = Mathf.Max(shock, id == 5 ? 1.15f : .48f);
            fx.Splash(point, c, (id == 5 ? 120 : 54) + tier * 20);
        }
    }
}
