using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan
{
    public partial class LakeDirector
    {
        static readonly string[] PowerTrophySpecies = { "CrownKoi", "TideDragon", "Sailfish", "Salmon", "Tuna", "Goldfish", "RainbowTrout", "Lobster" };
        // 魔法镜周围环绕 KayKit 3D 骑士魔法盾、符文重盾、护法金星与魔法提灯（彻底去掉甜甜圈！）
        static readonly string[] MirrorWardRelics = { "MagicShield", "GoldStar", "RuneShield", "MagicLantern", "MagicShield" };
        static readonly string[] BlastDebrisProps = { "HeavyAnvil", "FishBarrel", "LobsterTrap", "CrushedCan", "OldBottle", "MetalBucket", "WoodMallet", "WarHammer", "Anchor" };

        void BuildSpell(Act a)
        {
            a.Add(CreatureProp(a.root, "GreenFrog", 1f));
        }

        void Spell(Act a, float u, float fade)
        {
            if (hiddenHost == null)
            {
                hiddenHost = host.rig.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < hiddenHost.Length; i++)
                {
                    var part = hiddenHost[i];
                    if (part.forceRenderingOff) hiddenHost[i] = null;
                    else part.forceRenderingOff = true;
                }
                fx.PlayFrogHexBurst(host.transform.position, 2);
                PlaySfx(SfxKind.FrogSwarm);
            }

            var frog = a.parts[0];
            float hop = Max(0f, Sin(u * PI * 8f));
            float stretch = 1f + .12f * hop - .12f * (1f - fade);
            float size = 1.68f * (.72f + .28f * fade);
            frog.localScale = V(size / Sqrt(stretch), size * stretch, size / Sqrt(stretch));
            // GreenFrog is centred on its mesh, with a half-height of 0.259.
            frog.position = host.transform.position + Vector3.up * (.259f * size * stretch + .19f * hop);
            frog.rotation = Quaternion.Euler(0f, 38f + 9f * Sin(u * PI * 4f), 0f);
            if (!a.fired && a.end - t < .14f)
            {
                a.fired = true;
                fx.PlayFrogHexBurst(host.transform.position, 2);
            }
        }

        void BuildPower(Act a)
        {
            int fishCount = a.level == 3 ? 12 : a.level == 2 ? 7 : 3;
            for (int i = 0; i < fishCount; i++)
            {
                string key = PowerTrophySpecies[i % PowerTrophySpecies.Length];
                a.Add(CreatureProp(a.root, key, 0.75f));
            }
        }

        void Power(Act a, float u, float fade)
        {
            // 能力药丸：体型由 LakeActor.Pose 单调稳定放大；组刷能力药丸召唤与钓起的鱼随等级显著巨化且大小错落！
            Vector3 targetBody = Vector3.Lerp(host.rig.position, host.HeadWorldPos, 0.58f);
            float tierFishScale = a.level == 3 ? 1.48f : (a.level == 2 ? 1.08f : 0.72f);

            float speedMul = a.level == 3 ? 2.7f : a.level == 2 ? 2.1f : 1.6f;
            for (int i = 0; i < a.parts.Count; i++)
            {
                float f = Repeat(u * speedMul + i * (1f / Max(1, a.parts.Count)), 1f);
                var r = a.parts[i];

                Vector3 lakeStart = host.waterSpot + V(Sin(i * 2.3f) * 3.4f, 0.05f, (i % 4) * 1.25f);
                Vector3 arcPos = Vector3.Lerp(lakeStart, targetBody, f) + Vector3.up * (2.85f * Sin(f * PI));
                Vector3 nextPos = Vector3.Lerp(lakeStart, targetBody, Min(1f, f + 0.03f)) + Vector3.up * (2.85f * Sin(Min(1f, f + 0.03f) * PI));
                r.position = arcPos;

                float pop = Sin(f * PI);
                float indivVar = 0.76f + 0.16f * ((i * 3) % 5);
                r.localScale = Vector3.one * (tierFishScale * indivVar * fade * Clamp01(pop * 1.55f));
                Vector3 vel = nextPos - arcPos;
                if (vel.sqrMagnitude > 1e-5f)
                    r.rotation = Quaternion.LookRotation(vel.normalized, Vector3.up) * Quaternion.Euler(10f * Sin(t * 14f + i), -90f, 0f);
            }

            if (t > a.beat)
            {
                a.beat = t + (a.level == 3 ? 0.75f : 1.05f);
                PlaySfx(SfxKind.FishFlyWhoosh);
                fx.PlayPowerSurge(host.transform.position, a.level);
            }
        }

        void BuildMirror(Act a)
        {
            int wardOrbits = a.level == 3 ? 5 : a.level == 2 ? 4 : 3;
            for (int j = 0; j < wardOrbits; j++)
            {
                // 使用 KayKit 3D 骑士盾、符文重盾、护法金星与魔法提灯环绕护盾外壁（彻底绝迹甜甜圈！）
                string relicKey = MirrorWardRelics[j % MirrorWardRelics.Length];
                a.Add(CreatureProp(a.root, relicKey, 0.58f));
            }

            if (a.target != null)
            {
                // 反弹 3D 千斤大铁砧飞砸偷袭者船只！
                a.Add(CreatureProp(a.root, "HeavyAnvil", 1.15f));
            }
        }

        void Reflect(Act a, float u, float fade)
        {
            Vector3 footPos = host.rig.position;
            Vector3 headTop = host.HeadTopWorldPos;
            float fullWorldH = Max(1.85f, headTop.y - footPos.y);
            Vector3 domeCenter = footPos + Vector3.up * (fullWorldH * 0.50f);

            int wardOrbits = a.level == 3 ? 5 : a.level == 2 ? 4 : 3;
            // 轨道半径严格贴合包裹全身的 3D 球形护盾外壁 (radXZ = fullWorldH * 0.45f -> orbitRad = fullWorldH * 0.54f)
            float orbitRad = fullWorldH * 0.54f;

            for (int j = 0; j < wardOrbits && j < a.parts.Count; j++)
            {
                var r = a.parts[j];
                float ang = t * 2.6f + j * (PI * 2f / wardOrbits);
                float bobY = fullWorldH * 0.22f * Sin(t * 3.1f + j * 1.7f);
                Vector3 outward = V(Cos(ang), 0f, Sin(ang));
                r.position = domeCenter + outward * orbitRad + Vector3.up * bobY;
                // 盾牌正面朝外护卫全身！
                r.rotation = Quaternion.LookRotation(outward, Vector3.up) * Quaternion.Euler(12f * Sin(t * 4f + j), 0f, 10f * Cos(t * 3.5f + j));
                r.localScale = Vector3.one * (0.58f * fade * Sqrt(fullWorldH * 0.5f));
            }

            if (a.target == null || a.parts.Count <= wardOrbits)
                return;

            Vector3 q = domeCenter + V(2.5f, 0.8f, 5.5f);
            LakeActor targetSeat = null;
            foreach (var seat in seats)
            {
                if (seat != host && seat.gameObject.activeSelf && seat.nickname == a.target)
                {
                    targetSeat = seat;
                    q = seat.rig.position + Vector3.up * 0.95f;
                    break;
                }
            }

            float strikeU = Clamp01(u * 2.65f);
            var anvil = a.parts[wardOrbits];
            anvil.gameObject.SetActive(strikeU < 1f);
            if (strikeU < 1f)
            {
                anvil.position = Vector3.Lerp(domeCenter, q, strikeU) + Vector3.up * (2.6f * Sin(PI * strikeU));
                anvil.rotation = Quaternion.Euler(strikeU * 640f, strikeU * 360f, 35f);
                anvil.localScale = Vector3.one * (1.18f * fade);
            }
            else if (!a.fired)
            {
                a.fired = true;
                PlaySfx(SfxKind.AnvilBoatCrash);
                fx.Splash(q, mirror.color, 72);
                fx.PlayBombDetonation(q, 0.82f, false);
                if (targetSeat != null)
                    shock = Max(shock, 0.72f);
            }
        }

        void BuildStorm(Act a)
        {
            // 组刷电池通过 Storm() 召唤多道天雷劈湖炸出带拖尾的 3D 小鱼群！
        }

        void Storm(Act a, float u, float fade)
        {
            if (a.level >= 2 && u > 0.06f && u < 0.92f && t >= a.beat)
            {
                // 随组刷等级召唤密集天雷轰击湖面：×5 每 0.40s 一道天雷，×10 每 0.22s 双天雷齐劈！
                a.beat = t + (a.level >= 3 ? 0.22f : 0.40f);
                int strikes = a.level >= 3 ? 2 : 1;
                int smallFishPerStrike = a.level >= 3 ? 6 : 4;

                for (int s = 0; s < strikes; s++)
                {
                    float wx = Random.Range(Vertical ? -4.2f : -6.8f, Vertical ? 4.4f : 7.2f);
                    float wz = Random.Range(3.2f, 15.5f);
                    Vector3 lakeHit = V(wx, 0.05f, wz);
                    Vector3 skyFrom = lakeHit + V(Random.Range(-1.8f, 1.8f), 11.5f, Random.Range(-1.2f, 1.2f));
                    fx.SpawnLakeThunderFishBurst(skyFrom, lakeHit, smallFishPerStrike);
                }
                PlaySfx(SfxKind.WaterMedium, 0.75f);
                shock = Max(shock, a.level >= 3 ? 0.42f : 0.26f);
            }
        }

        void BuildBlast(Act a)
        {
            if (a.level == 1) return;
            int bombCount = a.level == 3 ? 7 : 4;
            for (int i = 0; i < bombCount; i++)
                a.Add(Prop(a.root, gifts[5].model, 0.78f));

            int propCount = a.level == 3 ? 9 : 5;
            for (int i = 0; i < propCount; i++)
            {
                string key = BlastDebrisProps[i % BlastDebrisProps.Length];
                a.Add(CreatureProp(a.root, key, 0.68f));
            }
        }

        void Blast(Act a, float u, float fade)
        {
            if (a.level == 1) return;
            Vector3 p = host.transform.position;
            int bombCount = a.level == 3 ? 7 : 4;

            for (int i = 0; i < bombCount && i < a.parts.Count; i++)
            {
                var b = a.parts[i];
                float v = Clamp01(u * 3.2f - i * 0.18f);
                Vector3 landSpot = p + V((i - bombCount * 0.5f) * 0.75f, 0.12f, 0.35f + (i % 3) * 0.45f);
                b.position = landSpot + Vector3.up * (9.5f * (1f - v * v));
                b.rotation = Quaternion.Euler(v * 520f, i * 75f + v * 360f, 0f);
                b.gameObject.SetActive(v < 1f);

                if (v >= 1f && i >= a.beat)
                {
                    PlaySfx(SfxKind.BombDetonate, 0.65f);
                    fx.Splash(landSpot, gifts[5].color, 58);
                    fx.PlayBombDetonation(landSpot, a.level == 3 ? 0.95f : 0.78f, true);
                    shock = Max(shock, 0.85f);
                    a.beat = i + 1;
                }
            }

            // 真实重力高抛物线飞散的 3D 铁砧、鱼桶、易拉罐、酒瓶与木槌
            float blastU = Clamp01((u - 0.14f) / 0.84f);
            for (int i = bombCount; i < a.parts.Count; i++)
            {
                var prop = a.parts[i];
                prop.gameObject.SetActive(u > 0.14f && blastU < 0.98f);
                if (!prop.gameObject.activeSelf) continue;

                int k = i - bombCount;
                float ang = k * 2.15f + 0.4f;
                float dist = (3.4f + (k % 3) * 2.1f) * blastU;
                float h = 4.6f * 4f * blastU * (1f - blastU) * (0.75f + 0.22f * (k % 3));
                prop.position = p + V(Cos(ang) * dist, 0.20f + h, Sin(ang) * dist + 0.8f);
                prop.rotation = Quaternion.Euler(blastU * 760f + k * 40f, blastU * 580f, blastU * 820f);
                prop.localScale = Vector3.one * (0.68f * Blend(1f, 0.82f, blastU));
            }
        }
    }
}
