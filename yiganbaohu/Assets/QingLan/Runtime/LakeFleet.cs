using System;
using System.Collections.Generic;
using UnityEngine;

namespace QingLan
{
    // Viewers own their catch, points, streaks, and weekly/monthly leaderboard records.
    public sealed class LakeFleet
    {
        public struct RankEntry
        {
            public string id;
            public int avatar;
            public int value;
            public int winStreak;
            public int streakGain;
            public int weeklyRank;
        }

        public sealed class Viewer
        {
            public readonly string id;
            public readonly int avatar;
            public int caught;
            public int roundPoints;
            public int baseWeekCatch;
            public int baseMonthCatch;
            public int baseWeekPoints;
            public int baseMonthPoints;
            public int winStreak;
            public int lastStreakGain;

            internal int slot;
            public float progress;
            public float hookAt = 0.40f;
            public float pace = 1.0f;
            public bool pullingBack;
            internal float boutTimer;
            internal float boutTotal;
            internal float showcaseUntil = -10f;

            public int TotalWeekCatch => baseWeekCatch + caught;
            public int TotalMonthCatch => baseMonthCatch + caught;
            public int TotalWeekPoints => baseWeekPoints + roundPoints;
            public int TotalMonthPoints => baseMonthPoints + roundPoints;

            public Viewer(string id, int indexSeed)
            {
                this.id = id;
                avatar = AvatarFor(id);

                // Seed realistic baseline weekly/monthly history & streak so rankings feel alive immediately
                int h = StableHash(id);
                baseWeekCatch = 26 + (h % 95);
                baseMonthCatch = baseWeekCatch * 3 + 45 + ((h >> 4) % 180);
                baseWeekPoints = baseWeekCatch * 120 + 600 + ((h >> 3) % 4200);
                baseMonthPoints = baseMonthCatch * 120 + 2400 + ((h >> 5) % 14000);
                winStreak = 1 + (h % 5);
                RollNextCast(indexSeed);
            }

            public void RollNextCast(int seedOffset = 0)
            {
                hookAt = UnityEngine.Random.Range(0.30f, 0.50f);
                pace = UnityEngine.Random.Range(0.82f, 1.20f);
                pullingBack = false;
                boutTimer = 0f;
                boutTotal = 0f;
            }
        }

        sealed class RivalRecord
        {
            public string id;
            public int avatar;
            public int weekCatch, monthCatch;
            public int weekPoints, monthPoints;
            public int winStreak;
        }

        static int StableHash(string s)
        {
            if (string.IsNullOrEmpty(s)) return 7;
            int h = 23;
            for (int i = 0; i < s.Length; i++)
                h = (h * 31 + s[i]) & 0x7fffffff;
            return h;
        }

        public static int AvatarFor(string id) => StableHash(id) % 9;

        public static string FormatScore(int val)
        {
            if (val >= 10000)
                return (val / 10000f).ToString("0.0") + "万";
            return val.ToString();
        }

        readonly List<Viewer> people = new List<Viewer>();
        readonly Dictionary<string, int> indices = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly Dictionary<string, Viewer> offBoatContributors = new Dictionary<string, Viewer>(StringComparer.Ordinal);
        readonly List<RivalRecord> hallOfFame = new List<RivalRecord>();

        readonly LakeActor[] seats;
        readonly Viewer[] leaders = new Viewer[3];
        float nextPage, nextRanking;
        int nextSlot = 1;
        readonly Viewer[] visible;
        int sample;

        public int Page { get; private set; }
        public bool Auto { get; private set; }
        public int Count => people.Count;
        int Capacity => seats.Length - 1;
        public int Pages => Mathf.Max(1, (Count + Capacity - 1) / Capacity);
        public Viewer Leader(int place) => leaders[place];
        public Viewer Find(string id) => id != null && indices.TryGetValue(id, out int i) ? people[i] : null;
        public string FocusId { get; private set; }
        public float FocusUntil { get; private set; }

        public LakeFleet(LakeActor[] actors)
        {
            seats = actors;
            visible = new Viewer[actors.Length];
            SeedHallOfFame();
            for (int i = 1; i < seats.Length; i++)
                if (seats[i].gameObject.activeSelf) Add(seats[i].nickname);
        }

        void SeedHallOfFame()
        {
            (string name, int wc, int mc, int wp, int mp, int st)[] seeds =
            {
                ("周芷若",   386, 1420, 58400, 218000, 9),
                ("广东钓帝", 342, 1265, 49200, 186500, 7),
                ("沧海一粟", 295, 1080, 41800, 154200, 6),
                ("夜钓狂魔", 258,  940, 35600, 132000, 5),
                ("锦鲤附体", 224,  815, 29800, 112400, 4),
                ("深海猎手", 196,  720, 24500,  94800, 4),
                ("一竿清塘", 168,  635, 19600,  78200, 3),
                ("海王阿强", 142,  540, 15400,  62500, 3),
                ("江南钓神", 118,  465, 12200,  49800, 2),
                ("浪里白条",  96,  380,  9400,  38600, 2),
            };
            for (int i = 0; i < seeds.Length; i++)
            {
                var s = seeds[i];
                hallOfFame.Add(new RivalRecord
                {
                    id = s.name,
                    avatar = AvatarFor(s.name),
                    weekCatch = s.wc,
                    monthCatch = s.mc,
                    weekPoints = s.wp,
                    monthPoints = s.mp,
                    winStreak = s.st
                });
            }
        }

        int Add(string id)
        {
            if (indices.TryGetValue(id, out int index)) return index;
            int idx = Count;
            indices.Add(id, idx);

            Viewer v;
            if (offBoatContributors.TryGetValue(id, out var existing))
            {
                v = existing;
                offBoatContributors.Remove(id);
            }
            else
            {
                v = new Viewer(id, idx);
            }
            v.progress = ((idx + 1) * 0.381966f) % 0.62f;
            people.Add(v);
            return idx;
        }

        public void AddPoints(string id, int pts)
        {
            if (pts <= 0 || string.IsNullOrWhiteSpace(id)) return;
            id = id.Trim();
            if (indices.TryGetValue(id, out int idx))
            {
                people[idx].roundPoints += pts;
                return;
            }
            if (!offBoatContributors.TryGetValue(id, out var v))
            {
                v = new Viewer(id, offBoatContributors.Count + 31);
                offBoatContributors[id] = v;
            }
            v.roundPoints += pts;
        }

        public void Reset()
        {
            for (int i = 0; i < people.Count; i++)
            {
                var v = people[i];
                // Bank prior round stats into weekly/monthly totals before clearing round counters
                v.baseWeekCatch += v.caught;
                v.baseMonthCatch += v.caught;
                v.baseWeekPoints += v.roundPoints;
                v.baseMonthPoints += v.roundPoints;
                v.caught = 0;
                v.roundPoints = 0;
                v.lastStreakGain = 0;
                v.showcaseUntil = -10f;
                v.RollNextCast(i);
                v.progress = ((i + 1) * 0.381966f) % 0.64f;
            }
            foreach (var kv in offBoatContributors)
            {
                var v = kv.Value;
                v.baseWeekPoints += v.roundPoints;
                v.baseMonthPoints += v.roundPoints;
                v.roundPoints = 0;
                v.lastStreakGain = 0;
            }
            FocusId = null;
            nextRanking = 0;
            Show(0, 0);
            for (int i = 1; i < seats.Length; i++)
            {
                var v = visible[i];
                if (v != null && seats[i].gameObject.activeSelf)
                {
                    seats[i].SyncViewerBout(v.hookAt, v.pullingBack, v.pace);
                    seats[i].ResetForNewRound(v.progress);
                }
            }
            Rank();
        }

        public void SettleRound(bool hostWon)
        {
            Rank();
            for (int i = 0; i < people.Count; i++)
            {
                var v = people[i];
                bool participated = v.caught > 0 || v.roundPoints > 0;
                if (!participated) { v.lastStreakGain = 0; continue; }
                if (!hostWon || v.roundPoints >= 500)
                {
                    v.winStreak++;
                    v.lastStreakGain = 1;
                    v.roundPoints += 800;
                }
                else
                {
                    v.lastStreakGain = 0;
                }
            }
            foreach (var kv in offBoatContributors)
            {
                var v = kv.Value;
                if (v.roundPoints > 0)
                {
                    v.winStreak++;
                    v.lastStreakGain = 1;
                    v.roundPoints += 800;
                }
            }
        }

        struct MergedRecord
        {
            public string id;
            public int avatar;
            public int weekCatch, monthCatch;
            public int weekPoints, monthPoints;
            public int roundScore;
            public int winStreak, streakGain;
            public bool activeInRound;
        }

        List<MergedRecord> BuildMergedPool()
        {
            var map = new Dictionary<string, MergedRecord>(StringComparer.Ordinal);
            for (int i = 0; i < hallOfFame.Count; i++)
            {
                var r = hallOfFame[i];
                map[r.id] = new MergedRecord
                {
                    id = r.id,
                    avatar = r.avatar,
                    weekCatch = r.weekCatch,
                    monthCatch = r.monthCatch,
                    weekPoints = r.weekPoints,
                    monthPoints = r.monthPoints,
                    roundScore = 0,
                    winStreak = r.winStreak,
                    streakGain = 0,
                    activeInRound = false
                };
            }

            void UpsertViewer(Viewer v, bool onBoat)
            {
                int wc = v.TotalWeekCatch;
                int mc = v.TotalMonthCatch;
                int wp = v.TotalWeekPoints;
                int mp = v.TotalMonthPoints;
                int st = v.winStreak;
                if (map.TryGetValue(v.id, out var prev))
                {
                    wc = Mathf.Max(wc, prev.weekCatch + v.caught);
                    mc = Mathf.Max(mc, prev.monthCatch + v.caught);
                    wp = Mathf.Max(wp, prev.weekPoints + v.roundPoints);
                    mp = Mathf.Max(mp, prev.monthPoints + v.roundPoints);
                    st = Mathf.Max(st, prev.winStreak + v.lastStreakGain);
                }
                map[v.id] = new MergedRecord
                {
                    id = v.id,
                    avatar = v.avatar,
                    weekCatch = wc,
                    monthCatch = mc,
                    weekPoints = wp,
                    monthPoints = mp,
                    roundScore = v.roundPoints + v.caught * 150,
                    winStreak = st,
                    streakGain = v.lastStreakGain,
                    activeInRound = onBoat || v.roundPoints > 0 || v.caught > 0
                };
            }

            for (int i = 0; i < people.Count; i++) UpsertViewer(people[i], true);
            foreach (var kv in offBoatContributors) UpsertViewer(kv.Value, false);

            return new List<MergedRecord>(map.Values);
        }

        public List<RankEntry> GetLeaderboard(bool byPoints, bool monthly, int maxCount = 10)
        {
            var pool = BuildMergedPool();

            // Compute 1-based weekly rank for each player in the selected dimension
            var weekOrder = new List<MergedRecord>(pool);
            weekOrder.Sort((a, b) =>
            {
                int va = byPoints ? a.weekPoints : a.weekCatch;
                int vb = byPoints ? b.weekPoints : b.weekCatch;
                int cmp = vb.CompareTo(va);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.id, b.id);
            });
            var weekRankMap = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < weekOrder.Count; i++)
                weekRankMap[weekOrder[i].id] = i + 1;

            pool.Sort((a, b) =>
            {
                int va = byPoints ? (monthly ? a.monthPoints : a.weekPoints) : (monthly ? a.monthCatch : a.weekCatch);
                int vb = byPoints ? (monthly ? b.monthPoints : b.weekPoints) : (monthly ? b.monthCatch : b.weekCatch);
                int cmp = vb.CompareTo(va);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.id, b.id);
            });

            int n = Mathf.Min(maxCount, pool.Count);
            var res = new List<RankEntry>(n);
            for (int i = 0; i < n; i++)
            {
                var m = pool[i];
                int val = byPoints ? (monthly ? m.monthPoints : m.weekPoints) : (monthly ? m.monthCatch : m.weekCatch);
                res.Add(new RankEntry
                {
                    id = m.id,
                    avatar = m.avatar,
                    value = val,
                    winStreak = m.winStreak,
                    streakGain = m.streakGain,
                    weeklyRank = weekRankMap[m.id]
                });
            }
            return res;
        }

        public List<RankEntry> GetRoundSettlement(int maxCount = 6)
        {
            var pool = BuildMergedPool();

            var weekOrder = new List<MergedRecord>(pool);
            weekOrder.Sort((a, b) =>
            {
                int cmp = b.weekPoints.CompareTo(a.weekPoints);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.id, b.id);
            });
            var weekRankMap = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < weekOrder.Count; i++)
                weekRankMap[weekOrder[i].id] = i + 1;

            // Active participants first sorted by roundScore + weekPoints tie-break, padded by top rivals if < maxCount
            pool.Sort((a, b) =>
            {
                int act = b.activeInRound.CompareTo(a.activeInRound);
                if (act != 0) return act;
                int rs = b.roundScore.CompareTo(a.roundScore);
                if (rs != 0) return rs;
                return b.weekPoints.CompareTo(a.weekPoints);
            });

            int n = Mathf.Min(maxCount, pool.Count);
            var res = new List<RankEntry>(n);
            for (int i = 0; i < n; i++)
            {
                var m = pool[i];
                res.Add(new RankEntry
                {
                    id = m.id,
                    avatar = m.avatar,
                    value = Mathf.Max(m.roundScore, m.weekPoints),
                    winStreak = m.winStreak,
                    streakGain = m.streakGain,
                    weeklyRank = weekRankMap[m.id]
                });
            }
            return res;
        }

        public void Show(int page, float now)
        {
            Page = (page + Pages) % Pages;
            nextPage = now + 8;
            nextSlot = 1;
            int first = Mathf.Min(Page * Capacity, Mathf.Max(0, Count - Capacity));
            for (int i = 1; i < seats.Length; i++)
            {
                if (visible[i] != null) visible[i].slot = 0;
                visible[i] = null;
                seats[i].gameObject.SetActive(i <= Count);
            }
            for (int i = 0; i < Mathf.Min(Count, Capacity); i++) Seat(people[first + i]);
        }

        LakeActor Seat(Viewer v)
        {
            if (v.slot != 0) return seats[v.slot];
            int slot = nextSlot;
            nextSlot = slot % Capacity + 1;
            if (visible[slot] != null) visible[slot].slot = 0;
            visible[slot] = v;
            v.slot = slot;
            var a = seats[slot];
            a.SyncViewerBout(v.hookAt, v.pullingBack, v.pace);
            a.Bind(v.id, v.caught, v.progress);
            a.gameObject.SetActive(true);
            return a;
        }

        public void Toggle(float now) { Auto = !Auto; nextPage = now + 8; }

        public LakeActor Join(string id, float now, out bool added)
        {
            int old = Count, index = Add(id);
            added = Count > old;
            if (added)
            {
                people[index].progress = 0f;
                people[index].roundPoints += 100;
            }
            FocusId = id;
            FocusUntil = now + 3;
            nextPage = now + 8;
            var a = Seat(people[index]);
            if (added) a.ResetForNewRound(0f);
            return a;
        }

        public void Populate(float now)
        {
            int target = Count + 50;
            while (Count < target)
            {
                int old = Count;
                int index = Add("钓友" + (++sample).ToString("D3"));
                if (Count > old && Count <= Capacity)
                {
                    var v = people[index];
                    var a = Seat(v);
                    a.ResetForNewRound(v.progress);
                }
            }
            nextPage = now + 8;
        }

        public string Reel(string id, float now, LakeEffects fx, GameObject fish)
        {
            if (!indices.TryGetValue(id, out int index)) return "先发「加入」上船！";
            var v = people[index];
            if (v.progress < .7f) return "差一点！金条亮起再提竿";
            v.progress = 0f;
            v.showcaseUntil = now + LakeActor.Cycle;
            v.RollNextCast();
            v.caught += 2;
            v.roundPoints += 420;
            if (v.slot != 0)
            {
                var a = seats[v.slot];
                a.caught = v.caught;
                a.SyncViewerBout(v.hookAt, v.pullingBack, v.pace);
                a.PullWithResult(false, true);
                fx.CatchGachaStreak(a, 2, true);
            }
            FocusId = id;
            FocusUntil = now + 2;
            return id + "  抢鱼 +2！";
        }

        public void Award(int n)
        {
            if (n <= 0) return;
            foreach (var v in people)
            {
                v.caught += n;
                v.roundPoints += n * 150;
            }
            for (int i = 1; i < seats.Length; i++)
                if (seats[i].gameObject.activeSelf) seats[i].caught += n;
        }

        public void Step(float t, float advance, float dt, LakeEffects fx, GameObject fish, GameObject boot)
        {
            if (Auto && Pages > 1 && t >= nextPage) Show(Page + 1, t);
            for (int i = 0; i < Count; i++)
            {
                var v = people[i];
                if (t < v.showcaseUntil)
                {
                    v.progress = 0f;
                    if (v.slot != 0)
                    {
                        var sa = seats[v.slot];
                        sa.progress = 0f;
                        sa.caught = v.caught;
                    }
                    continue;
                }

                LakeActor.StepProgressWithTug(
                    ref v.progress, ref v.hookAt, ref v.pace,
                    ref v.pullingBack, ref v.boutTimer, ref v.boutTotal,
                    advance, dt, fx.Fast);

                bool finishedCast = v.progress >= 1f;
                bool isBoot = false;
                bool isBig = false;
                int streak = 1;
                if (finishedCast)
                {
                    v.progress = 0f;
                    v.showcaseUntil = t + LakeActor.Cycle;
                    v.RollNextCast(i);

                    float roll = UnityEngine.Random.value;
                    if (boot != null && roll < 0.16f)
                    {
                        isBoot = true;
                    }
                    else if (roll > 0.72f)
                    {
                        isBig = true;
                        streak = roll > 0.90f ? 3 : 2;
                        v.caught += streak;
                        v.roundPoints += streak * 150;
                    }
                    else
                    {
                        v.caught += 1;
                        v.roundPoints += 150;
                    }
                }

                if (v.slot == 0) continue;
                var a = seats[v.slot];
                a.caught = v.caught;
                a.SyncViewerBout(v.hookAt, v.pullingBack, v.pace);
                if (finishedCast)
                {
                    a.PullWithResult(isBoot, isBig);
                    if (isBoot)
                        fx.Catch(a, boot, false);
                    else
                        fx.CatchGachaStreak(a, streak, isBig);
                }
                else
                {
                    a.progress = v.progress;
                }
            }
            if (t >= nextRanking) { Rank(); nextRanking = t + .5f; }
        }

        public void Rank()
        {
            Array.Clear(leaders, 0, leaders.Length);
            foreach (var v in people)
            {
                for (int i = 0; i < leaders.Length; i++)
                {
                    if (leaders[i] != null && leaders[i].caught >= v.caught) continue;
                    for (int j = leaders.Length - 1; j > i; j--) leaders[j] = leaders[j - 1];
                    leaders[i] = v;
                    break;
                }
            }
        }
    }
}
