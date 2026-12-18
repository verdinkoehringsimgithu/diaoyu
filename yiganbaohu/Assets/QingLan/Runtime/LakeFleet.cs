using System;
using System.Collections.Generic;
using UnityEngine;

namespace QingLan
{
    // Viewers own their catch and line. Visible slots are independent of roster order.
    public sealed class LakeFleet
    {
        public sealed class Viewer
        {
            public readonly string id;
            public int caught;
            internal int slot;
            public float progress;
            public float hookAt = 0.40f;
            public float pace = 1.0f;
            public bool pullingBack;
            internal float boutTimer;
            internal float boutTotal;
            internal float showcaseUntil = -10f;

            public Viewer(string id, int indexSeed)
            {
                this.id = id;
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

        readonly List<Viewer> people = new List<Viewer>();
        readonly Dictionary<string, int> indices = new Dictionary<string, int>(StringComparer.Ordinal);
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
            for (int i = 1; i < seats.Length; i++)
                if (seats[i].gameObject.activeSelf) Add(seats[i].nickname);
        }

        int Add(string id)
        {
            if (indices.TryGetValue(id, out int index)) return index;
            int idx = Count;
            indices.Add(id, idx);
            var v = new Viewer(id, idx);
            v.progress = ((idx + 1) * 0.381966f) % 0.62f;
            people.Add(v);
            return idx;
        }

        public void Reset()
        {
            for (int i = 0; i < people.Count; i++)
            {
                var v = people[i];
                v.caught = 0;
                v.showcaseUntil = -10f;
                v.RollNextCast(i);
                v.progress = ((i + 1) * 0.381966f) % 0.64f;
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
                people[index].progress = 0f;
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
            if (!indices.TryGetValue(id, out int index)) return "先发「加入」上船";
            var v = people[index];
            if (v.progress < .7f) return "等进度条变金再提竿  " + Mathf.FloorToInt(v.progress * 100) + "%";
            v.progress = 0f;
            v.showcaseUntil = now + LakeActor.Cycle;
            v.RollNextCast();
            v.caught += 2;
            string spName = "";
            if (v.slot != 0)
            {
                var a = seats[v.slot];
                a.caught = v.caught;
                a.SyncViewerBout(v.hookAt, v.pullingBack, v.pace);
                a.PullWithResult(false, true);
                spName = fx.CatchGachaStreak(a, 2, true);
            }
            FocusId = id;
            FocusUntil = now + 2;
            return id + "  精准连钓 +2 条" + (string.IsNullOrEmpty(spName) ? "" : " · " + spName);
        }

        public void Award(int n)
        {
            if (n <= 0) return;
            foreach (var v in people) v.caught += n;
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
                    }
                    else
                    {
                        v.caught += 1;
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
