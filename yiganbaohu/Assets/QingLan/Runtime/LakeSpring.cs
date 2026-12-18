using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan
{
    public partial class LakeDirector
    {
        Transform shallows;
        readonly Transform[] pads = new Transform[10], birds = new Transform[4];

        void BuildSpring()
        {
            shallows = Node(transform, "浅滩 · 荷塘");
            var padPrefab = Resources.Load<GameObject>("Creatures/LilyPad");
            var frogPrefab = Resources.Load<GameObject>("Creatures/GreenFrog");
            var treeFrogPrefab = Resources.Load<GameObject>("Creatures/TreeFrog");
            var birdPrefab = Resources.Load<GameObject>("Creatures/Seagull");

            for (int i = 0; i < pads.Length; i++)
            {
                var p = pads[i] = Node(shallows, "3D荷叶簇_" + i);
                if (padPrefab != null)
                {
                    var inst = Instantiate(padPrefab, p).transform;
                    float sc = 0.85f + 0.25f * Abs(Cos(i * 2.1f));
                    inst.localScale = Vector3.one * sc;
                    inst.localRotation = Quaternion.Euler(0f, i * 67f, 0f);
                }
                var fp = (i == 1) ? frogPrefab : (i == 6 ? (treeFrogPrefab ?? frogPrefab) : null);
                if (fp != null)
                {
                    var fg = Instantiate(fp, p).transform;
                    fg.localPosition = V(0.14f, 0.11f, 0f);
                    fg.localScale = Vector3.one * 0.36f;
                    fg.localRotation = Quaternion.Euler(0f, i == 1 ? 145f : -125f, 0f);
                }
            }

            for (int i = 0; i < birds.Length; i++)
            {
                var b = birds[i] = Node(transform, "3D飞鸥_" + i);
                if (birdPrefab != null)
                {
                    var inst = Instantiate(birdPrefab, b).transform;
                    inst.localScale = Vector3.one * (0.95f + 0.12f * (i % 2));
                }
            }
        }

        void SpringStep()
        {
            bool present = skyLift < 1f && boatDrop < .18f;
            if (shallows) shallows.gameObject.SetActive(present);

            for (int i = 0; i < birds.Length; i++)
            {
                var b = birds[i];
                if (!b) continue;
                b.gameObject.SetActive(skyLift < 1f);
                float x = Repeat(t * 3.1f + 14f - i * 3.2f, 54f) - 15f;
                float bob = Sin(t * 4.5f + i * 1.4f) * .28f;
                b.position = V(x, (Vertical ? 11.2f : 9.6f) + i * .52f + bob, 22f + i * 1.6f);
                b.rotation = Quaternion.Euler(10f * Sin(t * 3.2f + i), 90f, 8f * Cos(t * 4.5f + i));
            }

            if (!present) return;
            for (int i = 0; i < pads.Length; i++)
            {
                if (!pads[i]) continue;
                int j = i < 5 ? i : i - 5;
                float x = i < 5 ? (Vertical ? .55f : 3.6f) : (Vertical ? -4.8f : -6.3f);
                float z = i < 5 ? (Vertical ? -4.4f : -2.0f) : 1.6f;
                pads[i].position = V(x + Sin(j * 2.1f) * (0.55f + j * 0.42f), .042f + .018f * Sin(t * 1.4f + i), z + Cos(j * 2.1f) * (0.55f + j * 0.46f));
                pads[i].rotation = Quaternion.Euler(2.5f * Sin(t + i), i * 53f, 2f * Cos(t + i));
            }
        }
    }
}
