using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan
{
    public partial class LakeDirector
    {
        GameObject pastry;
        Transform[] rings, dizzyPets;
        Transform[] crashFlyingProps;
        Vector3[] crashPropOrigins;
        float[] crashPropTimes;
        LineRenderer[] stars;
        Light blush;
        float donutStart, donutEnd, nextSpray;
        int donutLevel;
        string quip;
        readonly string[] jokes =
        {
            "救命！A-Pose 人肉陀螺停不下来了！",
            "别再送甜甜圈了，越送转得越快越高啦！",
            "高速水上飞轮来袭 · 钓友们快闪开！",
            "高速旋转升空，隔夜饭都甩飞啦！"
        };

        struct Rock
        {
            public float at;
            public Vector3 rest;
            public Quaternion rotation;
            public bool moved;
        }

        Rock[] boats;
        static float Blend(float a, float b, float x) => SmoothStep(0, 1, InverseLerp(a, b, x));

        void StepDonutSpin(float dt)
        {
            if (spin <= t)
            {
                donutStacks = 0;
                donutSpinAngle = 0f;
                return;
            }
            // 越送转得越快！1层 1180°/s -> 叠满高达 3750°/s 超高频陀螺！
            float degPerSec = 1180f + Min(2570f, Max(0, donutStacks - 1) * 440f);
            donutSpinAngle = (donutSpinAngle + degPerSec * dt) % 36000f;
        }

        float DonutHoverHeight()
        {
            if (spin <= t) return 0f;
            float totalSpan = Max(0.2f, spin - donutStart);
            float u = Clamp01((t - donutStart) / totalSpan);
            float env = Blend(0f, 0.08f, u) * Blend(1f, 0.91f, u);
            // 真实世界米制离地高度（在 LakeActor.Pose 中已除以 lossyScale.y，竖屏不会再翻倍出画！）
            float targetH = 0.78f + Min(2.25f, Max(0, donutStacks - 1) * 0.38f);
            return env * targetH + 0.06f * Sin(t * 9f) * env;
        }

        void BeginDonut(int level)
        {
            if (!pastry)
            {
                pastry = new GameObject("甜蜜陷阱");
                pastry.SetActive(false);
                pastry.transform.SetParent(transform, false);

                rings = new Transform[4];
                for (int i = 0; i < rings.Length; i++)
                    rings[i] = Instantiate(gifts[3].model, pastry.transform).transform;

                blush = new GameObject("糖霜反光").AddComponent<Light>();
                blush.transform.SetParent(pastry.transform, false);
                blush.range = 6.5f;
                blush.color = new Color(1, .42f, .65f);

                stars = new LineRenderer[5];
                for (int i = 0; i < stars.Length; i++)
                    stars[i] = LakeEffects.Ribbon("眩晕星", pastry.transform, lineMaterial, new Color(1, .80f, .16f), .052f, 11);

                // 头顶眩晕环绕的小动物（使用新整理导入的 3D 绿青蛙、水鸭、水耗子与河豚）
                string[] dizzyKeys = { "Puffer", "GreenFrog", "Mallard", "WaterRat" };
                dizzyPets = new Transform[4];
                for (int i = 0; i < dizzyPets.Length; i++)
                {
                    var pf = fx.GetCreaturePrefab(dizzyKeys[i]);
                    dizzyPets[i] = Instantiate(pf, pastry.transform).transform;
                    dizzyPets[i].gameObject.SetActive(false);
                }

                // 水上飞轮撞船时被撞飞上天的 3D 鲨鱼/大铁砧/癞蛤蟆/易拉罐/鱼桶/鳄鱼物理整蛊道具池
                string[] crashKeys = { "PolyShark", "HeavyAnvil", "Frog", "Lobster", "CrushedCan", "FishBarrel", "Crocodile", "MetalBucket" };
                crashFlyingProps = new Transform[crashKeys.Length];
                crashPropOrigins = new Vector3[crashKeys.Length];
                crashPropTimes = new float[crashKeys.Length];
                for (int i = 0; i < crashKeys.Length; i++)
                {
                    var pf = fx.GetCreaturePrefab(crashKeys[i]);
                    crashFlyingProps[i] = Instantiate(pf, pastry.transform).transform;
                    crashFlyingProps[i].gameObject.SetActive(false);
                    crashPropTimes[i] = -10f;
                }

                boats = new Rock[seats.Length];
            }

            if (donutLevel == 0)
                donutStart = t;
            donutLevel = Max(donutLevel, level);
            donutEnd = spin;
            quip = jokes[Random.Range(0, jokes.Length)];
            nextSpray = t;
            fx.PlayDonutBurst(host.rig.position, false);
        }

        string DonutStatus()
        {
            if (donutLevel >= 3)
                return "超高速 A-Pose 水上飞轮冲撞中   ·   " + CeilToInt(spin - t) + " 秒";
            float rpm = (1180f + Min(2570f, Max(0, donutStacks - 1) * 440f)) / 360f;
            return "A-Pose 人肉陀螺 (" + rpm.ToString("0.0") + "转/秒 · 离地" + DonutHoverHeight().ToString("0.0") + "m)   ·   " + CeilToInt(spin - t) + " 秒";
        }

        void RestoreBoats()
        {
            if (boats == null) return;
            for (int i = 1; i < boats.Length; i++) if (boats[i].moved)
                {
                    seats[i].transform.SetPositionAndRotation(boats[i].rest, boats[i].rotation);
                    boats[i].moved = false;
                }
        }

        void StopDonut()
        {
            if (!pastry || donutLevel == 0) return;
            RestoreBoats();
            host.Stow(false);
            stowed = false;
            pastry.SetActive(false);
            donutLevel = 0;
            donutStacks = 0;
            for (int i = 1; i < boats.Length; i++) boats[i].at = 0;
            if (crashFlyingProps != null)
                for (int i = 0; i < crashFlyingProps.Length; i++)
                    if (crashFlyingProps[i]) crashFlyingProps[i].gameObject.SetActive(false);
        }

        void SpawnBoatCrashDebris(Vector3 crashPos)
        {
            if (crashFlyingProps == null) return;
            int spawned = 0;
            for (int i = 0; i < crashFlyingProps.Length && spawned < 3; i++)
            {
                if (t - crashPropTimes[i] > 1.15f)
                {
                    crashPropTimes[i] = t;
                    crashPropOrigins[i] = crashPos + Vector3.up * 0.45f;
                    crashFlyingProps[i].gameObject.SetActive(true);
                    spawned++;
                }
            }
        }

        void StepBoatCrashDebris()
        {
            if (crashFlyingProps == null) return;
            for (int i = 0; i < crashFlyingProps.Length; i++)
            {
                var tr = crashFlyingProps[i];
                if (!tr || !tr.gameObject.activeSelf) continue;
                float u = (t - crashPropTimes[i]) / 1.05f;
                if (u >= 1f)
                {
                    tr.gameObject.SetActive(false);
                    continue;
                }
                float ang = i * 1.95f + crashPropTimes[i];
                Vector3 pos = crashPropOrigins[i]
                            + new Vector3(Cos(ang) * 5.2f * u, 5.4f * 4f * u * (1f - u), Sin(ang) * 5.2f * u);
                tr.position = pos;
                tr.rotation = Quaternion.Euler(u * 820f, u * 580f + i * 45f, u * 880f);
                tr.localScale = Vector3.one * (0.95f * Blend(1f, 0.8f, u));
            }
        }

        void RockBoats(Vector3 centre, bool hit)
        {
            for (int i = 1; i < boats.Length; i++)
            {
                if (!seats[i].gameObject.activeSelf) continue;
                Transform p = seats[i].transform;
                ref Rock b = ref boats[i];
                Vector3 delta = p.position - centre; delta.y = 0;
                if (hit && delta.sqrMagnitude < 10.5f && (b.at == 0 || t - b.at > 1.25f))
                {
                    b.at = t;
                    fx.Splash(p.position, Color.cyan, 64);
                    fx.PlayDonutBurst(p.position, true);
                    SpawnBoatCrashDebris(p.position);
                    shock = Max(shock, .82f);
                }
                float u = (t - b.at) / 1.22f;
                if (b.at <= 0 || u >= 1) continue;
                b.rest = p.position; b.rotation = p.rotation; b.moved = true;
                float kick = Sin(PI * u) * (1 - u);
                p.position += (Vector3.up * 4.0f + Vector3.right * (i % 2 == 0 ? 3.2f : -3.2f)) * kick;
                p.rotation = Quaternion.Euler(14f * kick, 25f * Sin(2 * PI * u) * kick, 46f * Sin(3 * PI * u) * (1 - u)) * b.rotation;
            }
        }

        void Dizzy(bool active, float fade)
        {
            Vector3 head = host.HeadTopWorldPos + Vector3.up * 0.16f;
            for (int i = 0; i < dizzyPets.Length; i++)
            {
                var pet = dizzyPets[i];
                pet.gameObject.SetActive(active);
                if (!active) continue;
                float a = i * (PI * 0.5f) + t * 5.2f;
                pet.position = head + new Vector3(Cos(a) * 0.65f, 0.18f + 0.10f * Sin(a * 2f), Sin(a) * 0.65f);
                pet.rotation = Quaternion.Euler(16f * Sin(t * 9f + i), -a * Rad2Deg, 18f * Cos(t * 8f + i));
                pet.localScale = Vector3.one * (0.34f * fade);
            }
            for (int i = 0; i < stars.Length; i++)
            {
                var star = stars[i];
                star.enabled = active;
                if (!star.enabled) continue;
                float a = i * 2 * PI / stars.Length + t * 5.0f;
                var c = head + new Vector3(Cos(a) * .88f, .32f + .16f * Sin(a * 2), Sin(a) * .74f);
                for (int j = 0; j <= 10; j++)
                {
                    float v = PI * j / 5 + t * 3f;
                    star.SetPosition(j, c + new Vector3(Sin(v), Cos(v), 0) * (j % 2 == 0 ? .18f : .08f));
                }
            }
        }

        void UpdateDonut()
        {
            if (donutLevel == 0) return;
            if (t >= spin) { StopDonut(); return; }
            if (!pastry.activeSelf) pastry.SetActive(true);

            StepBoatCrashDebris();

            float totalSpan = Max(0.1f, spin - donutStart);
            float u = Clamp01((t - donutStart) / totalSpan);
            float fade = Blend(0f, .08f, u) * Blend(1f, .92f, u);
            bool bigWheel = donutLevel >= 3;
            host.Stow(true);

            var rig = host.rig;
            float fullWorldH = Max(1.85f, host.HeadTopWorldPos.y - rig.position.y);

            if (!bigWheel)
            {
                Vector3 waist = rig.position + Vector3.up * (fullWorldH * 0.52f);
                int visibleRings = Clamp(donutLevel == 2 ? Max(3, donutStacks) : Max(1, (donutStacks + 1) / 2), 1, rings.Length);
                float ringBaseSize = (fullWorldH * 0.56f + Min(0.42f, donutStacks * 0.05f)) * fade;

                for (int i = 0; i < rings.Length; i++)
                {
                    bool show = i < visibleRings;
                    var ring = rings[i];
                    ring.gameObject.SetActive(show);
                    if (!show) continue;

                    float yOff = (i - (visibleRings - 1) * 0.5f) * (fullWorldH * 0.16f);
                    Quaternion rTurn = Quaternion.Euler(
                        10f * Sin(t * 7f + i),
                        donutSpinAngle * (i % 2 == 0 ? 1f : -0.85f) + i * 45f,
                        10f * Cos(t * 6f + i));
                    ring.SetPositionAndRotation(waist + Vector3.up * yOff, rTurn);
                    ring.localScale = Vector3.one * Max(.001f, ringBaseSize * gifts[3].scale * (1f - i * 0.04f));
                }

                if (t >= nextSpray)
                {
                    nextSpray = t + 0.45f;
                    fx.PlayDonutBurst(rig.position, false);
                }

                blush.transform.position = waist + new Vector3(.4f, 1.2f, -1.5f);
                blush.intensity = fade * 3.8f * gifts[3].power;
                Dizzy(true, fade);
                return;
            }

            // 组刷 ×10：超高速 A-Pose 水上飞轮，在湖面多艘钓船之间高速弹射冲撞！
            Vector3 pierOrigin = host.transform.position;
            Vector3 pierWaist = pierOrigin + Vector3.up * (fullWorldH * 0.55f);
            Vector3 centre = pierWaist;

            float elapsed = t - donutStart;
            float remain = spin - t;

            Quaternion wheelTurn;
            float wheelScale = (fullWorldH * 0.72f + Min(0.45f, donutStacks * 0.04f)) * fade;
            bool onLakePinball = elapsed >= 0.75f && remain >= 1.15f;

            if (elapsed < 0.75f)
            {
                float dU = elapsed / 0.75f;
                centre = pierWaist + Vector3.up * (1.1f * dU);
                wheelTurn = Quaternion.Euler(0f, donutSpinAngle, 90f * SmoothStep(0.35f, 1f, dU));
            }
            else if (remain < 1.15f)
            {
                float rU = 1f - Clamp01(remain / 1.15f);
                Vector3 bank = new Vector3(Vertical ? -3.8f : -4.5f, 1.95f, 5.5f);
                centre = Vector3.Lerp(bank, pierWaist, rU) + Vector3.up * (3.8f * Sin(PI * rU));
                wheelTurn = Quaternion.Euler(0f, 0f, -1440f * (1f - rU));
            }
            else
            {
                Vector3[] waypoints =
                {
                    seats[1].transform.position + Vector3.up * 1.85f,
                    seats[2].transform.position + Vector3.up * 1.85f,
                    seats[3].transform.position + Vector3.up * 1.85f,
                    new Vector3(Vertical ? -3.8f : -4.5f, 1.92f, 6.2f)
                };
                float segTime = (elapsed - 0.75f) / 1.28f;
                int segIdx = FloorToInt(segTime);
                float segF = segTime - segIdx;

                Vector3 wpA = segIdx == 0 ? (pierWaist + Vector3.up * 1.1f) : waypoints[(segIdx - 1) % waypoints.Length];
                Vector3 wpB = waypoints[segIdx % waypoints.Length];
                centre = Vector3.Lerp(wpA, wpB, segF) + Vector3.up * (0.75f * Abs(Sin(segF * PI)));

                float fastRoll = -elapsed * 2240f;
                Vector3 travelDir = (wpB - wpA);
                travelDir.y = 0f;
                float faceYaw = travelDir.sqrMagnitude > 0.01f ? Atan2(travelDir.x, travelDir.z) * Rad2Deg - 90f : 0f;
                wheelTurn = Quaternion.Euler(0f, faceYaw, fastRoll);

                if (t >= nextSpray)
                {
                    nextSpray = t + .085f;
                    var water = centre; water.y = .06f;
                    fx.Water(water, false, 1);
                    fx.Splash(water, new Color(.38f, .88f, 1f), 22);
                }
            }

            rig.position = centre + wheelTurn * (Vector3.down * (fullWorldH * 0.50f));
            rig.rotation = wheelTurn;

            for (int i = 0; i < rings.Length; i++)
            {
                bool show = i == 0;
                var ring = rings[i];
                ring.gameObject.SetActive(show);
                if (!show) continue;
                ring.SetPositionAndRotation(centre, wheelTurn * Quaternion.Euler(90f, 0f, 0f));
                ring.localScale = Vector3.one * Max(.001f, wheelScale * gifts[3].scale);
            }

            blush.transform.position = centre + new Vector3(.4f, 1.45f, -1.5f);
            blush.intensity = fade * 4.0f * gifts[3].power;
            RockBoats(centre, onLakePinball);
            Dizzy(remain < 1.15f, fade);
        }
    }
}
