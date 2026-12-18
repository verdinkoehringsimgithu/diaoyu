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
            public Viewer(string id) { this.id = id; }
        }

        readonly List<Viewer> people = new List<Viewer>();
        readonly Dictionary<string,int> indices = new Dictionary<string,int>(StringComparer.Ordinal);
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
        public Viewer Find(string id) => id!=null && indices.TryGetValue(id,out int i) ? people[i] : null;
        public string FocusId { get; private set; }
        public float FocusUntil { get; private set; }

        public LakeFleet(LakeActor[] actors)
        {
            seats = actors;
            visible = new Viewer[actors.Length];
            for (int i=1; i<seats.Length; i++)
                if (seats[i].gameObject.activeSelf) Add(seats[i].nickname);
        }

        int Add(string id)
        {
            if (indices.TryGetValue(id, out int index)) return index;
            indices.Add(id, Count);
            people.Add(new Viewer(id));
            return Count-1;
        }

        public void Reset()
        {
            foreach (var v in people) { v.caught = 0; v.progress = 0; }
            FocusId = null;
            nextRanking = 0;
            Show(0, 0);
            Rank();
        }

        public void Show(int page, float now)
        {
            Page = (page + Pages) % Pages;
            nextPage = now + 8;
            nextSlot = 1;
            int first = Mathf.Min(Page * Capacity, Mathf.Max(0, Count - Capacity));
            for (int i=1; i<seats.Length; i++) {
                if (visible[i]!=null) visible[i].slot = 0;
                visible[i] = null;
                seats[i].gameObject.SetActive(i <= Count);
            }
            for (int i=0; i<Mathf.Min(Count, Capacity); i++) Seat(people[first+i]);
        }

        LakeActor Seat(Viewer v)
        {
            if (v.slot != 0) return seats[v.slot];
            int slot = nextSlot;
            nextSlot = slot % Capacity + 1;
            if (visible[slot]!=null) visible[slot].slot = 0;
            visible[slot] = v;
            v.slot = slot;
            var a = seats[slot];
            a.Bind(v.id, v.caught, v.progress);
            a.gameObject.SetActive(true);
            return a;
        }

        public void Toggle(float now) { Auto = !Auto; nextPage = now + 8; }

        public LakeActor Join(string id, float now, out bool added)
        {
            int old = Count, index = Add(id);
            added = Count > old;
            FocusId = id;
            FocusUntil = now + 3;
            nextPage = now + 8;
            return Seat(people[index]);
        }

        public void Populate(float now)
        {
            int target = Count + 50;
            while (Count < target) {
                int old = Count;
                int index = Add("钓友" + (++sample).ToString("D3"));
                if (Count > old && Count <= Capacity) Seat(people[index]);
            }
            nextPage = now + 8;
        }

        public string Reel(string id, float now, LakeEffects fx, GameObject fish)
        {
            if (!indices.TryGetValue(id,out int index)) return "先发「加入」上船";
            var v = people[index];
            if (v.progress < .7f) return "等进度条变金再提竿  " + Mathf.FloorToInt(v.progress*100) + "%";
            v.progress = 0;
            v.caught += 2;
            if (v.slot != 0) {
                var a = seats[v.slot];
                a.progress = 0; a.caught = v.caught; a.Pull(); fx.Catch(a, fish, true);
            }
            FocusId = id; FocusUntil = now + 2;
            return id + "  精准提竿  +2 条";
        }

        public void Award(int n)
        {
            foreach (var v in people) v.caught += n;
            for (int i=1; i<seats.Length; i++)
                if (seats[i].gameObject.activeSelf) seats[i].caught += n;
        }

        public void Step(float t, float advance, LakeEffects fx, GameObject fish)
        {
            if (Auto && Pages > 1 && t >= nextPage) Show(Page + 1,t);
            for (int i=0; i<Count; i++) {
                var v = people[i];
                v.progress += advance;
                bool caught = v.progress >= 1;
                if (caught) {
                    int amount = Mathf.FloorToInt(v.progress);
                    v.progress -= amount; v.caught += amount;
                }
                if (v.slot == 0) continue;
                var a = seats[v.slot];
                a.progress = v.progress; a.caught = v.caught;
                if (caught) { a.Pull(); fx.Catch(a,fish,false); }
            }
            if (t >= nextRanking) { Rank(); nextRanking = t + .5f; }
        }

        public void Rank()
        {
            Array.Clear(leaders,0,leaders.Length);
            foreach (var v in people) {
                for (int i=0; i<leaders.Length; i++) {
                    if (leaders[i] != null && leaders[i].caught >= v.caught) continue;
                    for (int j=leaders.Length-1; j>i; j--) leaders[j] = leaders[j-1];
                    leaders[i] = v;
                    break;
                }
            }
        }
    }
}
