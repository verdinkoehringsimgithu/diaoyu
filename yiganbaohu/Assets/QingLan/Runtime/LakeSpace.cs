using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan
{
    public partial class LakeDirector
    {
        static readonly Color IceColor = new Color(.35f, .79f, 1f);

        // 不同级别空投对应湖底鱼群稀有度与分布广度递进（覆盖前景右下泥滩 z=-4.5..+2.8、左侧远近泥滩 x=-14..-3 与右侧远近泥滩 x=+3..+14！）
        static readonly string[] AirdropTier1Common =
        {
            "Goldfish", "Bass", "Perch", "RainbowTrout", "Flounder",
            "Clownfish", "Catfish", "BlueTang", "TropFishA", "TropFishB",
            "Goldfish", "Bass", "Perch", "RainbowTrout", "Flounder", "TropFishC"
        };
        static readonly string[] AirdropTier2Exotic =
        {
            "Lobster", "Puffer", "Octopus", "Turtle", "Lionfish", "GreenFrog",
            "TreeFrog", "Salmon", "Tuna", "ReefSquid", "SandCrab", "Crocodile",
            "Seal", "Otter", "Mallard", "ChunkyCrab",
            "Lobster", "Turtle", "Salmon", "Tuna", "Octopus", "Crocodile",
            "Puffer", "GreenFrog", "Lionfish", "ReefSquid", "Seal", "SandCrab",
            "TreeFrog", "Otter", "Mallard", "ChunkyCrab"
        };
        static readonly string[] AirdropTier3Mythic =
        {
            "BabyWhale", "Hammerhead", "PolyShark", "ReefShark", "MantaRay", "TideDragon",
            "CrownKoi", "Sailfish", "Dolphin", "Walrus", "Crocodile", "LanternWraith",
            "NebulaBetta", "Frog", "Lobster", "Axolotl", "Seal", "Lizard",
            "BabyWhale", "Hammerhead", "MantaRay", "PolyShark", "TideDragon", "CrownKoi",
            "Dolphin", "Walrus", "Sailfish", "LanternWraith", "ReefShark", "Crocodile",
            "BabyWhale", "Hammerhead", "PolyShark", "MantaRay", "Dolphin", "TideDragon",
            "Walrus", "Sailfish", "CrownKoi", "ReefShark", "Frog", "Seal",
            "Lobster", "NebulaBetta", "LanternWraith", "Crocodile"
        };

        static readonly string[] DrainedLakebedProps =
        {
            "Anchor", "FishBarrel", "LobsterTrap", "HeavyAnvil",
            "CrushedCan", "OldBottle", "MetalBucket", "LifeRing"
        };

        // 单刷/五连喷射时从天而降的各种鲜鱼与奇异水产
        static readonly string[] SkyRainFishSpecies =
        {
            "Goldfish", "CrownKoi", "Salmon", "Tuna", "BlueTang", "RainbowTrout",
            "Puffer", "Lionfish", "Clownfish", "Sailfish", "Perch", "Lobster",
            "Flounder", "TropFishA", "GreenFrog", "Octopus"
        };

        // 十连太空喷射时在深空背景慢速灵动游弋的巨鲸、鲨鱼、海豚、魔鬼鱼与潮汐海龙
        static readonly string[] CosmicBackgroundBeasts =
        {
            "BabyWhale", "MantaRay", "PolyShark", "Hammerhead",
            "Dolphin", "TideDragon", "ReefShark", "CrownKoi"
        };

        Transform cachedDragonHead;
        readonly Transform[] cachedDragonSegs = new Transform[52];

        void CacheDragonSegments(Transform dragonRoot)
        {
            cachedDragonHead = null;
            for (int i = 0; i < cachedDragonSegs.Length; i++) cachedDragonSegs[i] = null;
            if (!dragonRoot) return;

            foreach (var tr in dragonRoot.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name == "dragon_head")
                    cachedDragonHead = tr;
                else if (tr.name.StartsWith("segment_"))
                {
                    if (int.TryParse(tr.name.Substring(8), out int idx) && idx >= 1 && idx <= 52)
                        cachedDragonSegs[idx - 1] = tr;
                }
            }
        }

        static Vector3 EvaluateSkyCircleDragonPos(Vector3 skyCenter, float rx, float rz, float timeSec)
        {
            float a = timeSec * 1.05f; // 优雅从容的天空盘旋角速度
            return skyCenter + new Vector3(
                Cos(a) * rx,
                0.62f * Sin(timeSec * 2.1f) + 0.25f * Cos(a * 2f),
                Sin(a) * rz);
        }

        static Vector3 EvaluateSpaceBackgroundDragonPos(Vector3 bgCenter, float timeSec)
        {
            // 深空背景缓慢灵动的横8字S型蜿蜒轨迹
            float a = timeSec * 0.42f;
            return bgCenter + new Vector3(
                Sin(a) * 8.2f,
                Sin(a * 2f) * 2.6f + 0.55f * Cos(timeSec * 1.3f),
                Cos(a) * 3.4f);
        }

        void AnimateArticulatedDragon(Transform dragonRoot, bool outerSpace, Vector3 pathCenter, float scale)
        {
            if (!dragonRoot) return;
            dragonRoot.position = Vector3.zero;
            dragonRoot.rotation = Quaternion.identity;
            dragonRoot.localScale = Vector3.one;

            float rx = Vertical ? 3.8f : 6.4f;
            float rz = Vertical ? 3.2f : 4.8f;
            float lagPerSeg = outerSpace ? 0.055f : 0.032f;

            if (cachedDragonHead != null)
            {
                Vector3 p0 = outerSpace
                    ? EvaluateSpaceBackgroundDragonPos(pathCenter, t)
                    : EvaluateSkyCircleDragonPos(pathCenter, rx, rz, t);
                Vector3 pAhead = outerSpace
                    ? EvaluateSpaceBackgroundDragonPos(pathCenter, t + 0.05f)
                    : EvaluateSkyCircleDragonPos(pathCenter, rx, rz, t + 0.05f);
                Vector3 fwd = pAhead - p0;
                cachedDragonHead.position = p0;
                if (fwd.sqrMagnitude > 1e-6f)
                    cachedDragonHead.rotation = Quaternion.LookRotation(fwd.normalized, Vector3.up) * Quaternion.Euler(0f, -90f, 0f);
                cachedDragonHead.localScale = Vector3.one * scale;
            }

            for (int i = 0; i < cachedDragonSegs.Length; i++)
            {
                var seg = cachedDragonSegs[i];
                if (!seg) continue;
                float st = t - (i + 1) * lagPerSeg;
                Vector3 sp = outerSpace
                    ? EvaluateSpaceBackgroundDragonPos(pathCenter, st)
                    : EvaluateSkyCircleDragonPos(pathCenter, rx, rz, st);
                Vector3 sAhead = outerSpace
                    ? EvaluateSpaceBackgroundDragonPos(pathCenter, st + 0.04f)
                    : EvaluateSkyCircleDragonPos(pathCenter, rx, rz, st + 0.04f);
                Vector3 dir = sAhead - sp;
                seg.position = sp;
                if (dir.sqrMagnitude > 1e-6f)
                    seg.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0f, -90f, 0f);
                float taper = Lerp(1.0f, 0.52f, i / 51f);
                seg.localScale = Vector3.one * (scale * taper);
            }
        }

        void BuildPump(Act a)
        {
            // 0: 能量电池高压涡轮抽水核心（使用电池 3D 模型放大在湖心高速旋转放电抽水！）
            GameObject pumpModel = (gifts != null && gifts.Length > 4 && gifts[4].model != null) ? gifts[4].model : gifts[6].model;
            float coreScale = a.level == 3 ? 2.45f : a.level == 2 ? 2.05f : 1.75f;
            a.Add(Prop(a.root, pumpModel, coreScale));

            // 1: 湖底沉没的 3D 渔具、铁砧、易拉罐、酒瓶（随空投等级覆盖前景右下泥地与左右远滩！）
            var sunkenRoot = a.Add(Node(a.root, "湖底3D沉物"));
            int propCnt = a.level == 3 ? 14 : (a.level == 2 ? 10 : 5);
            for (int i = 0; i < propCnt; i++)
            {
                float indivPropSc = 0.82f + 0.24f * ((i * 3) % 4);
                var tr = CreatureProp(sunkenRoot, DrainedLakebedProps[i % DrainedLakebedProps.Length], indivPropSc);
                Vector3 lp = ComputeDrainedLakebedSpot(a.level, i, propCnt, true);
                tr.localPosition = V(lp.x, 0.16f, lp.z);
                tr.localRotation = Quaternion.Euler(18f * Sin(i * 3f), i * 52f, 24f * Cos(i * 2f));
            }

            // 2..(2+fishCnt-1): 随空投级别递进稀有度与广阔泥滩分布，且每条鱼大小错落有致！
            string[] speciesPool = a.level == 3 ? AirdropTier3Mythic : (a.level == 2 ? AirdropTier2Exotic : AirdropTier1Common);
            float baseFishScale = a.level == 3 ? 1.18f : (a.level == 2 ? 0.86f : 0.62f);
            for (int i = 0; i < speciesPool.Length; i++)
            {
                Vector3 previewSpot = ComputeDrainedLakebedSpot(a.level, i, speciesPool.Length, false);
                // 远处鱼适当做透视补偿，并赋予每条鱼 0.72x ~ 1.36x 的鲜明个体体型差异！
                float distComp = 1f + Max(0f, previewSpot.z) * 0.015f;
                float indivVar = 0.72f + 0.16f * ((i * 7 + 3) % 5);
                float sc = baseFishScale * indivVar * distComp;
                a.Add(CreatureProp(a.root, speciesPool[i], sc));
            }

            // 最后 3 个节点：高速向内收缩吸水漩涡光环
            for (int i = 0; i < 3; i++)
                a.Add(Loop(a.root, 1f, Ice, .072f).transform);
        }

        void Pump(Act a, float u, float fade)
        {
            float peakDrain = a.level == 3 ? 1.05f : a.level == 2 ? 0.88f : 0.62f;
            float level = peakDrain * Blend(.11f, .38f, u) * Blend(.96f, .82f, u);
            Shader.SetGlobalFloat("_QLDrain", level);
            boatDrop = level;
            for (int j = 1; j < seats.Length; j++) seats[j].transform.position -= Vector3.up * boatDrop;

            Vector3 p = V(Vertical ? -.5f : 1.5f, -level * 0.85f, 7f);

            var chest = a.parts[0];
            float dropU = Clamp01(u / .13f);
            if (u < .13f)
            {
                chest.position = p + Vector3.up * (10.5f * (1f - dropU * dropU));
                chest.rotation = Quaternion.Euler(0f, dropU * 360f, 12f * Sin(dropU * 14f));
            }
            else
            {
                if (!a.landed)
                {
                    a.landed = true;
                    KickCamera(.55f);
                    fx.PlayAirdropImpact(p, false);
                    fx.Splash(p, gifts[6].color, 90);
                    shock = Max(shock, 0.75f);
                }
                chest.position = p + Vector3.up * (0.10f * Sin(t * 22f));
                chest.rotation = Quaternion.Euler(5f * Sin(t * 24f), t * 95f, 6f * Cos(t * 29f));
            }
            float baseChestScale = a.level == 3 ? 2.65f : a.level == 2 ? 2.15f : 1.75f;
            chest.localScale = Vector3.one * (baseChestScale * Blend(0f, .08f, u) * Blend(.97f, .86f, u));

            var sunken = a.parts[1];
            sunken.position = Vector3.down * 0.96f;
            sunken.gameObject.SetActive(level > .15f);

            int fishCount = a.level == 3 ? AirdropTier3Mythic.Length : (a.level == 2 ? AirdropTier2Exotic.Length : AirdropTier1Common.Length);
            int flopEnd = 2 + fishCount;

            for (int i = 2; i < flopEnd && i < a.parts.Count; i++)
            {
                var fish = a.parts[i];
                fish.gameObject.SetActive(level > .22f);
                if (!fish.gameObject.activeSelf) continue;
                int k = i - 2;
                float hop = Abs(Sin(t * 8.2f + k * 1.17f));

                Vector3 spot = ComputeDrainedLakebedSpot(a.level, k, fishCount, false);
                float hopAmp = a.level == 3 ? 0.92f : (a.level == 2 ? 0.72f : 0.56f);
                fish.position = V(spot.x, -0.88f + hopAmp * hop, spot.z);
                fish.rotation = Quaternion.Euler(58f * Sin(t * 10.5f + k), 47f * k + t * 35f, 75f + 18f * Sin(t * 16f + k));
            }

            float ringMaxSpan = a.level == 3 ? 8.8f : (a.level == 2 ? 6.4f : 4.2f);
            for (int i = flopEnd; i < a.parts.Count; i++)
            {
                var r = a.parts[i];
                r.position = p + Vector3.up * .14f;
                r.rotation = Quaternion.Euler(90f, 0f, 0f);
                float inward = 1f - Repeat((i - flopEnd) / 3f + t * 1.45f, 1f);
                r.localScale = Vector3.one * ((0.7f + ringMaxSpan * inward) * fade);
                r.gameObject.SetActive(u < .86f);
            }

            // 电池抽水期间：大量鲜鱼从干涸湖床接连不断地飞扑向女主播身上，并伴随湖面电弧激射！
            if (t > a.beat)
            {
                a.beat = t + 0.22f;
                if (u > 0.12f && u < 0.86f)
                {
                    Vector3 mudSpot = ComputeDrainedLakebedSpot(a.level, Random.Range(0, fishCount), fishCount, false);
                    mudSpot.y = -0.68f;
                    fx.SpawnFishJumpToActor(host, 2, mudSpot, false, 1.12f);
                    if (Random.value < 0.45f)
                        fx.SpawnLakeThunderFishBurst(mudSpot + Vector3.up * 10.5f, new Vector3(mudSpot.x, 0.05f, mudSpot.z), 3);
                }
            }

            if (u > .81f && !a.fired)
            {
                a.fired = true;
                fx.Splash(p, IceColor, 155);
                fx.PlayAirdropImpact(p, true);
                shock = .92f;
            }

            if (shows[5] != null || shows[4] != null)
            {
                bool shorted = shows[4] != null;
                Vector3 vent = shorted ? host.transform.position : p;
                if (shorted && spin <= t) host.rig.position += Vector3.up * (1.5f * fade);
                for (int k = 0; k < 5; k++) fx.JetFoam(vent, shorted);
            }
        }

        void BuildRocket(Act a)
        {
            fx.PlayRocketLaunch(host.transform.position, a.level);

            // 0: 52 节蜿蜒苍龙（×1/×5 在高空盘旋环绕，×10 在深空背景慢速灵动游弋，绝不再垫在玩家脚底下！）
            var dragonTr = a.Add(Prop(a.root, gifts[7].model, 1f));
            CacheDragonSegments(dragonTr);

            if (a.level <= 2)
            {
                // 1..N: 单刷/五连喷射时从天而降的各种 3D 鱼雨（整体增大 +32%，且每条鱼大小各异！）
                int rainCount = a.level == 2 ? 18 : 13;
                for (int i = 0; i < rainCount; i++)
                {
                    string key = SkyRainFishSpecies[i % SkyRainFishSpecies.Length];
                    a.Add(CreatureProp(a.root, key, 0.64f));
                }
            }
            else
            {
                // 1..8: 十连飞入外太空时，在深空背景里慢速灵动游弋的鲸鱼、鲨鱼、海豚、魔鬼鱼与海龙！
                for (int i = 0; i < CosmicBackgroundBeasts.Length; i++)
                {
                    float sc = i == 0 ? 1.85f : (i <= 3 ? 1.48f : 1.28f);
                    a.Add(CreatureProp(a.root, CosmicBackgroundBeasts[i], sc));
                }
            }

            // 倒数第 3 个：联动甜甜圈护航环
            a.Add(Prop(a.root, gifts[3].model, 1.35f));

            // 最后 2 个：落地追砸整蛊的 3D 千斤大铁砧与破靴子
            a.Add(CreatureProp(a.root, "HeavyAnvil", 0.95f));
            a.Add(Prop(a.root, boot, 1.15f));
        }

        void Rocket(Act a, float u, float fade)
        {
            bool space = a.level >= 3;
            float plateau = Blend(0f, 0.14f, u) * Blend(1f, 0.86f, u);

            if (!space)
            {
                // === 单刷 / 五连超能喷射（Item 8）：脚下无龙！适度高度被高压水柱顶起左右摇晃 + 天上苍龙盘旋环绕 + 各种鱼从天而降！ ===
                skyLift = 0f;
                orbit = 0f;
                Shader.SetGlobalFloat("_QLSpace", 0f);

                Vector3 pierBase = host.transform.position;
                float targetJetH = (a.level == 2 ? 2.25f : 1.72f) + 0.18f * Sin(t * 6.8f);
                float swayX = 0.28f * Sin(t * 5.4f) + 0.12f * Cos(t * 9.1f);
                float swayZ = 0.18f * Cos(t * 4.7f);

                host.rig.position = pierBase + V(swayX * plateau, targetJetH * plateau, swayZ * plateau);
                host.rig.rotation = Quaternion.Slerp(
                    host.rig.rotation,
                    host.transform.rotation * Quaternion.Euler(14f * Sin(t * 7.2f), 18f * Sin(t * 3.6f), 20f * Cos(t * 6.4f)),
                    plateau);

                // 脚下从栈桥地面直顶玩家脚底的滚滚白色与青色高压水柱（无龙模型！）
                if (u > 0.03f && u < 0.87f)
                {
                    for (int k = 0; k < 5; k++)
                    {
                        Vector3 colPos = Vector3.Lerp(pierBase + Vector3.up * 0.08f, host.rig.position, k / 4f);
                        fx.JetFoam(colPos, k % 2 == 0);
                    }
                    if (t > a.beat)
                    {
                        a.beat = t + 0.14f;
                        fx.Water(pierBase + Vector3.up * 0.08f, false, 1);
                    }
                }

                // 天上 52 节苍龙优雅盘旋环绕！
                var skyDragon = a.parts[0];
                bool showDragon = u > 0.05f && u < 0.90f;
                skyDragon.gameObject.SetActive(showDragon);
                if (showDragon)
                {
                    Vector3 skyCenter = V(Vertical ? -0.4f : 0.5f, Vertical ? 6.4f : 5.6f, 8.8f);
                    AnimateArticulatedDragon(skyDragon, false, skyCenter, (a.level == 2 ? 0.56f : 0.48f) * fade);
                }

                // 各种 3D 鲜鱼从天而降落入湖面与栈桥激起水花！
                int rainEnd = a.parts.Count - 3;
                for (int i = 1; i < rainEnd; i++)
                {
                    var rf = a.parts[i];
                    bool activeRain = u > 0.08f && u < 0.88f;
                    rf.gameObject.SetActive(activeRain);
                    if (!activeRain) continue;

                    int k = i - 1;
                    float fallSpeed = a.level == 2 ? 1.55f : 1.28f;
                    float fallF = Repeat((t - a.start) * fallSpeed + k * 0.23f, 1f);
                    float rx = Sin(k * 2.7f + 0.5f) * (Vertical ? 3.8f : 6.2f);
                    float rz = 1.2f + ((k * 37) % 100) * 0.11f;
                    float ry = Lerp(10.8f, 0.02f, fallF * fallF);

                    rf.position = V(rx, ry, rz);
                    // 鱼头朝下摇摆坠落，且大鱼小鱼错落有致（0.45 ~ 0.96），整体比之前放大 30%+
                    rf.rotation = Quaternion.Euler(14f * Sin(t * 14f + k), k * 48f + t * 90f, -90f + 16f * Cos(t * 12f + k));
                    float rainFishScale = (0.45f + 0.13f * ((k * 3 + 1) % 5)) * fade;
                    rf.localScale = Vector3.one * rainFishScale;

                    if (fallF > 0.94f && Time.frameCount % 5 == (k % 5))
                        fx.Water(V(rx, 0.05f, rz), false, 0);
                }
            }
            else
            {
                // === 组刷 10 超能喷射（Item 14）：飞到外太空 + 苍龙、蓝鲸、大白鲨、双髻鲨、海豚、魔鬼鱼在背景慢速灵动游弋！ ===
                skyLift = plateau * 58f;
                orbit = plateau;
                Shader.SetGlobalFloat("_QLSpace", orbit);

                Vector3 pierPos = host.rig.position;
                float spaceHoverY = (1.15f + 0.35f * Sin(t * 2.6f)) * plateau;
                Vector3 drift = V(0.55f * Sin(t * 1.9f), 0f, 0.65f * plateau);
                host.rig.position = pierPos + drift * plateau + Vector3.up * (skyLift + spaceHoverY);
                host.rig.rotation = Quaternion.Slerp(
                    host.rig.rotation,
                    host.transform.rotation * Quaternion.Euler(10f * Sin(t * 2.4f), 22f * Sin(t * 1.4f), 14f * Cos(t * 2.1f)),
                    plateau);

                if (u > 0.03f && u < 0.87f)
                {
                    for (int k = 0; k < 3; k++)
                        fx.JetFoam(host.rig.position - Vector3.up * (0.15f + k * 0.42f), k % 2 == 0);
                }

                // 52 节苍龙在主角身后的深空星空背景里缓慢蜿蜒游弋！
                var spaceDragon = a.parts[0];
                bool showCosmic = u > 0.16f && u < 0.86f;
                spaceDragon.gameObject.SetActive(showCosmic);
                Vector3 bgAnchor = V(Vertical ? -0.5f : 0f, host.rig.position.y + 1.8f, host.transform.position.z + 15.5f);
                if (showCosmic)
                    AnimateArticulatedDragon(spaceDragon, true, bgAnchor, 0.68f * fade);

                // 蓝鲸、魔鬼鱼、大白鲨、锤头鲨、海豚、潮汐海龙在深空背景 (z = +10..+23m) 沿柔和 S 曲线慢速灵动巡游！
                int beastEnd = a.parts.Count - 3;
                for (int i = 1; i < beastEnd; i++)
                {
                    var cr = a.parts[i];
                    cr.gameObject.SetActive(showCosmic);
                    if (!showCosmic) continue;

                    int k = i - 1;
                    Vector3 posNow = EvaluateCosmicBeastSwimPos(bgAnchor, k, t);
                    Vector3 posNext = EvaluateCosmicBeastSwimPos(bgAnchor, k, t + 0.08f);
                    cr.position = posNow;

                    Vector3 vel = posNext - posNow;
                    if (vel.sqrMagnitude > 1e-6f)
                    {
                        float tailGrace = 9f * Sin(t * 2.4f + k * 1.3f);
                        float bank = 14f * Sin(t * 0.85f + k);
                        cr.rotation = Quaternion.LookRotation(vel.normalized, Vector3.up) * Quaternion.Euler(bank, -90f + tailGrace, 0f);
                    }
                    float baseSc = k == 0 ? 1.85f : (k <= 3 ? 1.48f : 1.25f);
                    cr.localScale = Vector3.one * (baseSc * Blend(0.16f, 0.28f, u) * Blend(0.86f, 0.76f, u));
                }
            }

            int donutIdx = a.parts.Count - 3;
            var donut = a.parts[donutIdx];
            donut.gameObject.SetActive(donutFlight);
            donut.position = host.rig.position + Vector3.up * 0.95f;
            donut.rotation = Quaternion.Euler(0f, t * 360f, 0f);

            Vector3 landBase = host.transform.position;
            if (space)
            {
                // The falling character drives this impact. Do not award or deduct another catch.
                a.parts[donutIdx + 1].gameObject.SetActive(false);
                a.parts[donutIdx + 2].gameObject.SetActive(false);
                if (!a.landed && u >= 1f)
                {
                    a.landed = true;
                    PlaySfx(SfxKind.SpaceReturnLand);
                    shock = Max(shock, 1.12f);
                    KickCamera(1.15f);
                    fx.SpawnLandingBurst(landBase);
                }
                return;
            }

            // 低空喷射保留原来的追砸演出。
            for (int offset = 2; offset >= 1; offset--)
            {
                var dropProp = a.parts[a.parts.Count - offset];
                dropProp.gameObject.SetActive(u > .89f);
                if (!dropProp.gameObject.activeSelf) continue;
                float d = Blend(.89f, .99f, u);
                dropProp.position = landBase + V((offset == 2 ? -0.68f : 0.68f), 6.8f * (1f - d) + 0.2f, 0.35f);
                dropProp.rotation = Quaternion.Euler(t * 480f, offset * 90f, t * 580f);
            }

            if (!a.fired && u > .90f)
            {
                a.fired = true;
                shock = .88f;
                fx.Splash(landBase, IceColor, 145);
            }
        }

        Vector3 ComputeDrainedLakebedSpot(int tier, int idx, int total, bool isProp)
        {
            // 分区均匀覆盖可见干涸湖床（含栈桥右侧近景泥地 z=-4.4..+2.8、左侧中远景泥滩 x=-14..-3 与右侧中远景泥滩 x=+3..+14！）
            float seed = idx * 2.39996f + (isProp ? 1.15f : 0f);
            int zone = idx % 5;

            if (tier == 1)
            {
                // ×1 单刷：覆盖近景右侧泥地 + 宝箱周围 + 左右中近景 (-6.5..+6.5m, z=-3.2..+16.5m)
                if (zone == 0)
                    return V(Lerp(-0.4f, 4.6f, Frac01(seed * 1.3f)), 0f, Lerp(-3.2f, 2.6f, Frac01(seed * 2.1f)));
                float x = Lerp(-6.5f, 6.5f, Frac01(seed * 1.73f));
                float z = Lerp(2.2f, 16.5f, (idx / (float)Max(1, total - 1)));
                return V(x, 0f, z);
            }
            if (tier == 2)
            {
                // ×5 组刷：完整填满前景右下泥滩、左侧远近泥滩与右侧江上清风后方泥滩 (-12.8..+12.8m, z=-4.4..+29.5m)！
                if (zone == 0) // 前景右下开阔泥滩（栈桥右侧，镜头正前方）
                    return V(Lerp(-0.6f, 5.8f, Frac01(seed * 1.37f)), 0f, Lerp(-4.4f, 2.8f, Frac01(seed * 2.19f)));
                if (zone == 1) // 左侧中远泥滩（老周左后上方至山野阿远左侧）
                    return V(Lerp(-12.5f, -3.4f, Frac01(seed * 1.61f)), 0f, Lerp(5.5f, 28.5f, Frac01(seed * 2.47f)));
                if (zone == 2) // 右侧中远泥滩（江上清风周围及右后方）
                    return V(Lerp(3.4f, 12.8f, Frac01(seed * 1.83f)), 0f, Lerp(5.5f, 28.5f, Frac01(seed * 2.71f)));
                // 中景与远景湖心
                return V(Lerp(-9.5f, 9.5f, Frac01(seed * 1.49f)), 0f, Lerp(3.2f, 29.5f, (idx / (float)Max(1, total - 1))));
            }

            // ×10 组刷：史诗级全湖床覆盖！从镜头最前景泥地 (z=-4.8m) 一路铺满到远岸天际线前 (z=+37.5m, x=-16.5..+16.5m)！
            if (zone == 0)
                return V(Lerp(-0.8f, 6.8f, Frac01(seed * 1.31f)), 0f, Lerp(-4.8f, 3.0f, Frac01(seed * 2.13f)));
            if (zone == 1)
                return V(Lerp(-16.2f, -3.5f, Frac01(seed * 1.57f)), 0f, Lerp(4.5f, 36.5f, Frac01(seed * 2.41f)));
            if (zone == 2)
                return V(Lerp(3.5f, 16.2f, Frac01(seed * 1.79f)), 0f, Lerp(4.5f, 36.5f, Frac01(seed * 2.63f)));
            return V(Lerp(-13.5f, 13.5f, Frac01(seed * 1.43f)), 0f, Lerp(2.5f, 37.5f, (idx / (float)Max(1, total - 1))));
        }

        static float Frac01(float x) => x - Floor(x);

        Vector3 EvaluateCosmicBeastSwimPos(Vector3 bgCenter, int k, float timeSec)
        {
            // 低频慢速 (0.26~0.38 rad/s) + 多层景深 (z = bgCenter.z - 4.5m .. +8.5m) 柔和 S 曲线灵动游弋！
            float dirSign = (k % 2 == 0) ? 1f : -1f;
            float speed = 0.26f + 0.03f * (k % 4);
            float phase = timeSec * speed * dirSign + k * 1.55f;

            float spanX = Vertical ? 6.8f : 11.2f;
            float x = Sin(phase) * spanX * (0.72f + 0.08f * (k % 4));
            float y = (k - 3.5f) * 1.05f + 1.35f * Sin(phase * 1.7f + k);
            float z = -3.8f + (k % 4) * 3.2f + 2.2f * Cos(phase * 0.9f + k * 0.7f);
            return bgCenter + V(x, y, z);
        }

        bool donutFlight;
    }
}
