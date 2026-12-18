using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan
{
    public partial class LakeDirector
    {
        // 使用新整理导入的精细 3D 癞蛤蟆、绿青蛙、红眼树蛙、帝王蝎、水耗子、小鳄鱼、大龙虾（彻底淘汰旧版带绿圆底盘的胶囊宠物！）
        static readonly string[] PrankLatchSpecies = { "GreenFrog", "TreeFrog", "Scorpion", "Lobster", "WaterRat", "Crocodile" };
        static readonly string[] ToadKingMinions = { "GreenFrog", "TreeFrog", "Scorpion", "WaterRat", "Crocodile", "Lobster" };
        static readonly string[] PowerTrophySpecies = { "CrownKoi", "TideDragon", "Sailfish", "Salmon", "Tuna", "Goldfish", "RainbowTrout", "Lobster" };
        // 魔法镜周围环绕 KayKit 3D 骑士魔法盾、符文重盾、护法金星与魔法提灯（彻底去掉甜甜圈！）
        static readonly string[] MirrorWardRelics = { "MagicShield", "GoldStar", "RuneShield", "MagicLantern", "MagicShield" };
        static readonly string[] BlastDebrisProps = { "HeavyAnvil", "FishBarrel", "LobsterTrap", "CrushedCan", "OldBottle", "MetalBucket", "WoodMallet", "WarHammer", "Anchor" };

        /// <summary>
        /// 组刷 10 仙女棒：实时计算主播被头顶巨型癞蛤蟆反复踩成薄饼 (Y -> 0.04) 再弹回变高的 5 轮循环曲线
        /// </summary>
        float EvaluateHostPancakeY()
        {
            var a = shows[1];
            if (a == null || a.level < 3 || spin > t || jet > t || t < bang)
                return 1f;

            float u = a.Phase(t);
            EvaluateToadPancakeCycle(u, out float squashY, out _, out _);
            return squashY;
        }

        static void EvaluateToadPancakeCycle(float u, out float squashY, out float toadHopWorld, out int completedStomps)
        {
            squashY = 1f;
            toadHopWorld = 0f;
            completedStomps = 0;

            if (u < 0.08f)
            {
                // 巨型癞蛤蟆从高空俯冲落向头顶
                float d = Clamp01(u / 0.08f);
                toadHopWorld = (1f - d * d) * 8.5f;
                squashY = 1f;
                return;
            }
            if (u > 0.92f)
            {
                // 演出收尾：癞蛤蟆高高跳走，老周恢复原状
                float outU = Clamp01((u - 0.92f) / 0.08f);
                toadHopWorld = outU * outU * 9.0f;
                squashY = Lerp(1.08f, 1f, outU);
                completedStomps = 5;
                return;
            }

            // 中段 5 次完整“压扁成饼 -> 弹起变高 -> 再压扁成饼”循环！
            const int totalCycles = 5;
            float cyc = ((u - 0.08f) / 0.84f) * totalCycles;
            int idx = Clamp(FloorToInt(cyc), 0, totalCycles - 1);
            float c = cyc - idx;

            if (c < 0.16f)
            {
                // 轰然下砸瞬间：从 1.0 急速压扁至 0.038 薄饼！
                float s = c / 0.16f;
                squashY = Lerp(1.05f, 0.038f, s * s);
                toadHopWorld = 0f;
                completedStomps = idx + 1;
            }
            else if (c < 0.48f)
            {
                // 压成薄饼贴地阶段：巨型大蛤蟆稳稳蹲在扁成一张饼的老周头上颠肚皮！
                float hold = (c - 0.16f) / 0.32f;
                squashY = 0.038f + 0.015f * Sin(hold * PI * 2f);
                toadHopWorld = 0f;
                completedStomps = idx + 1;
            }
            else if (c < 0.78f)
            {
                // 大蛤蟆高高起跳，老周像弹簧一样猛然拔高回弹至 1.20x！
                float up = (c - 0.48f) / 0.30f;
                squashY = Lerp(0.038f, 1.20f, SmoothStep(0f, 1f, up));
                toadHopWorld = Sin(up * PI * 0.5f) * 2.15f;
                completedStomps = idx + 1;
            }
            else
            {
                // 大蛤蟆在空中蓄力再次俯冲下压！
                float down = (c - 0.78f) / 0.22f;
                squashY = Lerp(1.20f, 1.05f, down);
                toadHopWorld = (1f - down * down) * 2.15f;
                completedStomps = idx + 1;
            }
        }

        void BuildSpell(Act a)
        {
            if (a.level == 1) return;

            if (a.level == 2)
            {
                // 组刷 ×5 仙女棒：绝不释放黑烟黑爆遮挡主播，让爬在帽子、双手、胸口的 3D 青蛙、树蛙、黑帝蝎、大龙虾与水耗子清晰抢眼！
                for (int i = 0; i < PrankLatchSpecies.Length; i++)
                {
                    float sc = i == 0 ? 0.88f : (i <= 3 ? 0.78f : 0.90f);
                    a.Add(CreatureProp(a.root, PrankLatchSpecies[i], sc));
                }
            }
            else
            {
                fx.PlayFrogHexBurst(host.rig.position, a.level);
                // 组刷 ×10 仙女棒：巨型 3D 癞皮蛤蟆王 (EverythingLibrary Toad) 在头顶反复把老周压扁成饼！
                a.Add(CreatureProp(a.root, "Frog", 2.35f));
                for (int i = 0; i < ToadKingMinions.Length; i++)
                    a.Add(CreatureProp(a.root, ToadKingMinions[i], 0.84f));
            }
        }

        void Spell(Act a, float u, float fade)
        {
            if (a.level == 1)
            {
                showText = "黑红厄运落脚 · 这竿怕是要钓垃圾！";
                return;
            }

            RevealHost();
            Vector3 footPos = host.rig.position;

            if (a.level == 2)
            {
                showText = "救命啊！青蛙蝎子水耗子全爬身上了！";
                float flyIn = Clamp01(u / 0.16f);
                float flingOut = Clamp01((u - 0.86f) / 0.14f);

                for (int i = 0; i < a.parts.Count; i++)
                {
                    var cr = a.parts[i];
                    Vector3 lakeOrigin = host.waterSpot + V(Cos(i * 1.15f) * 2.0f, 0.06f, Sin(i * 1.15f) * 1.6f);

                    Vector3 targetPos;
                    Quaternion targetRot;
                    if (i == 0)
                    {
                        // 绿青蛙趴在疯狂摇头的老周帽子顶上
                        targetPos = host.HeadTopWorldPos + Vector3.up * 0.06f;
                        targetRot = host.HeadBone.rotation * Quaternion.Euler(0f, 180f + 18f * Sin(t * 16f), 0f);
                    }
                    else if (i == 1)
                    {
                        // 红眼树蛙扒在挥舞的左手腕上
                        targetPos = host.LeftHandBone.position + Vector3.up * 0.06f;
                        targetRot = host.LeftHandBone.rotation * Quaternion.Euler(20f * Sin(t * 22f), 90f, 0f);
                    }
                    else if (i == 2)
                    {
                        // 铁钳黑帝蝎夹在疯狂甩动的右手上
                        targetPos = host.RightHandBone.position + Vector3.up * 0.06f;
                        targetRot = host.RightHandBone.rotation * Quaternion.Euler(-24f * Cos(t * 21f), -90f, 0f);
                    }
                    else if (i == 3)
                    {
                        // 霸王大龙虾挂在胸前衣服上晃荡
                        targetPos = host.ChestBone.position + host.rig.forward * 0.24f;
                        targetRot = host.rig.rotation * Quaternion.Euler(-55f + 16f * Sin(t * 18f), 90f, 0f);
                    }
                    else
                    {
                        // 水耗子与小鳄鱼绕着主播双脚窜跳追咬！
                        float orbitA = t * 5.0f + i * PI;
                        float hop = Abs(Sin(t * 12f + i * 1.7f));
                        targetPos = footPos + V(Cos(orbitA) * 0.85f, 0.12f + 0.55f * hop, Sin(orbitA) * 0.85f);
                        targetRot = Quaternion.Euler(14f * hop, -orbitA * Rad2Deg, 0f);
                    }

                    if (u < 0.16f)
                    {
                        cr.position = Vector3.Lerp(lakeOrigin, targetPos, flyIn) + Vector3.up * (2.2f * Sin(PI * flyIn));
                        cr.rotation = Quaternion.Slerp(Quaternion.Euler(0, i * 60f, 0), targetRot, flyIn);
                    }
                    else if (u > 0.86f)
                    {
                        cr.position = Vector3.Lerp(targetPos, lakeOrigin, flingOut) + Vector3.up * (2.0f * Sin(PI * flingOut));
                        cr.Rotate(520f * Time.deltaTime, 380f * Time.deltaTime, 340f * Time.deltaTime);
                    }
                    else
                    {
                        cr.SetPositionAndRotation(targetPos, targetRot);
                    }
                }
                return;
            }

            // 组刷 ×10 仙女棒：头顶巨型大癞蛤蟆反复下压，把老周压缩到近乎 0 变成薄饼再弹高重复 5 次！
            EvaluateToadPancakeCycle(u, out float curSquashY, out float toadHopWorld, out int completedStomps);
            hostPancakeY = curSquashY;

            var king = a.parts[0];
            Vector3 headRestOn = host.HeadTopWorldPos + Vector3.up * 0.08f;
            king.position = headRestOn + Vector3.up * toadHopWorld;

            // 蛤蟆落地压扁老周时自身也鼓肚子微扁，极具物理弹性整蛊感
            float toadBellyWide = curSquashY < 0.15f ? 1.16f : 0.96f;
            float toadBase = (Vertical ? 2.65f : 2.15f) * fade;
            king.localScale = V(toadBase * toadBellyWide, toadBase / Sqrt(toadBellyWide), toadBase * toadBellyWide);
            king.rotation = Quaternion.Euler(8f * Sin(t * 9f), 180f + 16f * Sin(t * 4.5f), 6f * Cos(t * 10f));

            if (completedStomps > RoundToInt(a.beat))
            {
                a.beat = completedStomps;
                shock = Max(shock, 0.85f);
                fx.PlayFrogHexBurst(footPos, 3);
            }

            for (int i = 1; i < a.parts.Count; i++)
            {
                var minion = a.parts[i];
                float ang = t * 3.4f + i * (PI * 2f / Max(1, a.parts.Count - 1));
                float rad = 1.25f + 0.35f * Sin(t * 4.2f + i);
                float mHop = Abs(Sin(t * 10.5f + i * 1.3f));
                minion.position = footPos + V(Cos(ang) * rad, 0.12f + 0.95f * mHop, Sin(ang) * rad + 0.25f);
                minion.rotation = Quaternion.Euler(18f * Sin(t * 11f + i), -ang * Rad2Deg + 90f, 12f * Cos(t * 9f + i));
                minion.localScale = Vector3.one * (0.76f * fade);
            }

            showText = curSquashY < 0.15f
                ? "呱！巨型大蛤蟆泰山压顶 · 老周被压成一张饼啦！"
                : "弹起来又被大蛤蟆踩扁 · 反复压饼整蛊中！";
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
            float hs = host.CurrentBodyScale;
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
                fx.PlayPowerSurge(host.transform.position, a.level);
            }

            showText = a.level == 3
                ? "十连巨人神力 · 巨无霸鱼王狂暴入怀 +50 条！"
                : (a.level == 2
                    ? "五连能力药丸 · 钓上大鱼体型暴涨 (" + PillFishScaleBoost.ToString("0.0") + "x)！"
                    : "能力药丸生效 (" + hs.ToString("0.00") + "x) · 钓出的鱼更大啦！");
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
                if (a.rocket && gifts[7].model != null)
                    a.Add(Prop(a.root, gifts[7].model, 0.55f));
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
            {
                if (a.level >= 2)
                    showText = a.level == 3 ? "3D 全身圣盾满层 · 符文重盾护体反弹一切！" : "3D 魔法镜全身护盾已完整包裹！";
                return;
            }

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
                fx.Splash(q, mirror.color, 72);
                fx.PlayBombDetonation(q, 0.82f, false);
                if (targetSeat != null)
                    shock = Max(shock, 0.72f);
            }

            if (a.rocket && a.parts.Count > wardOrbits + 1)
            {
                var rk = a.parts[wardOrbits + 1];
                rk.position = q + V(0f, Max(0f, (u - 0.35f) * 16f), 0f);
                rk.rotation = Quaternion.Euler(0f, t * 420f, 90f);
                rk.localScale = Vector3.one * (0.55f * fade);
            }

            showText = "3D 魔法镜护盾反击 · 千斤大铁砧反弹砸向 " + a.target + " ！";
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
                shock = Max(shock, a.level >= 3 ? 0.42f : 0.26f);
            }

            showText = a.level >= 3
                ? "十连九霄天雷轰湖 · 满湖小鱼被电飞 + 全员极速狂飙！"
                : (a.level == 2
                    ? "五连天雷劈湖炸出小鱼 · 全员高倍速收线中！"
                    : "能量电池激活 · 全场钓手雷电加速中！");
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

            showText = a.level >= 3
                ? "轰隆！十连爱心核爆 · 老周被炸得焦黑直冒黑烟！"
                : "五连弹跳轰炸 · 老周飞起摔落连抖满地家当！";
        }
    }
}
