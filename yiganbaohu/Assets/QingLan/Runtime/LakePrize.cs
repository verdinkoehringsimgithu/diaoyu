using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan
{
    public partial class LakeDirector
    {
        public class Prize
        {
            public string title;
            public int rarity, rank;
            public Transform model;
            public Vector3 center;
            public float size, x, y, alpha, tilt;
        }
        public readonly List<Prize> prizes = new List<Prize>(5);
        public RenderTexture PrizeImage { get; private set; }
        public int PrizeGain { get; private set; }
        public bool KingPrize { get; private set; }
        public float PrizeAge => Time.time - prizeStart;
        float prizeStart;
        Camera studio;
        bool collecting, celebrated;

        void BeginPrize(int gain, bool king)
        {
            ClearPrize();
            collecting = true;
            celebrated = false;
            prizeStart = Time.time;
            PrizeGain = gain;
            KingPrize = king && gain > 0;
            fx.Water(host.waterSpot, false, 2);
            if (studio) return;
            // Render models separately so lake geometry cannot cover the catch.
            studio = new GameObject("渔获展示镜头").AddComponent<Camera>();
            studio.enabled = false;
            studio.transform.position = new Vector3(0, 1000, 0);
            studio.clearFlags = CameraClearFlags.SolidColor;
            studio.backgroundColor = Color.clear;
            studio.orthographic = true;
            studio.orthographicSize = 7.5f;
            studio.nearClipPlane = .1f;
            studio.farClipPlane = 20;
            studio.cullingMask = 1 << 31;
            studio.useOcclusionCulling = false;
            studio.allowHDR = false;
            PrizeImage = new RenderTexture(640, 960, 24, RenderTextureFormat.ARGB32);
            studio.targetTexture = PrizeImage;
            studio.aspect = 2f / 3f;
        }

        public bool CollectPrize(GameObject prefab, string title, int rarity, int rank)
        {
            if (!collecting) return false;
            var tr = Instantiate(prefab, studio.transform).transform;
            tr.localPosition = Vector3.forward * 10;
            tr.localRotation = Quaternion.identity;
            tr.localScale = Vector3.one;
            tr.gameObject.SetActive(true);
            foreach (var node in tr.GetComponentsInChildren<Transform>(true)) node.gameObject.layer = 31;
            Bounds bounds = default;
            bool any = false;
            foreach (var r in tr.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is TrailRenderer || r is ParticleSystemRenderer) continue;
                if (any) bounds.Encapsulate(r.bounds);
                else bounds = r.bounds;
                any = true;
            }
            var b = bounds.size;
            prizes.Add(new Prize { title = title, rarity = rarity, rank = rank, model = tr,
                center = bounds.center - tr.position, tilt = b.z > b.y * 1.65f ? 35 : 7,
                size = Max(.01f, Max(b.x, Max(b.z * 1.15f, b.y * 1.55f))) });
            prizes.Sort((a,b2) => a.rarity == b2.rarity ? b2.rank.CompareTo(a.rank) : b2.rarity.CompareTo(a.rarity));
            return true;
        }

        void RenderPrize()
        {
            collecting = false;
            if (!studio) return;
            float age = PrizeAge;
            if (prizes.Count == 0) return;
            if (!AnglerView || age > 2.58f)
            {
                ClearPrize();
                return;
            }
            for (int i = 0; i < prizes.Count; i++)
            {
                var p = prizes[i];
                bool hero = i == 0;
                float enter = SmoothStep(0, 1, (age - .075f * i) / .41f);
                float exit = Clamp01((age - 1.92f - .075f * i) / .35f);
                exit *= exit;
                float slot = .91f / Max(1, prizes.Count - 1);
                float x = hero ? 0 : -.455f + slot * (i - .5f);
                float y = hero ? (prizes.Count == 1 ? .49f : .365f) : .68f;
                p.x = .5f + x * enter * (1 - exit);
                p.y = Lerp(Lerp(.56f, y, enter) - .1f * Sin(PI * enter) + .009f * Sin(age * 4 + i), 1.64f, exit);
                p.alpha = enter * (1 - exit);
                float width = hero ? .49f : slot * .84f;
                float scale = 10 * width / p.size * enter * (1 + .09f * Sin(PI * enter)) * (1 - .85f * exit);
                var rot = Quaternion.Euler(p.tilt, 14 * Sin(age * 4 + i), 6 * Sin(age * 5 + i) - 24 * exit);
                p.model.localRotation = rot;
                p.model.localScale = Vector3.one * scale;
                p.model.localPosition = new Vector3(10 * (p.x - .5f), 10 * (.75f - p.y), 10) - rot * p.center * scale;
            }
            if (age < .35f && (prizes[0].rarity >= 4 || KingPrize) && !celebrated)
            {
                PlaySfx(SfxKind.RarePrizeReveal);
                celebrated = true;
            }
            studio.Render();
        }

        void ClearPrize()
        {
            collecting = false;
            foreach (var p in prizes) if (p.model) Destroy(p.model.gameObject);
            prizes.Clear();
        }

        void DisposeFishing()
        {
            if (studio) { studio.targetTexture = null; Destroy(studio.gameObject); }
            if (PrizeImage) { PrizeImage.Release(); Destroy(PrizeImage); }
            if (bell) Destroy(bell);
        }
    }
}
