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
        float donutStart, donutEnd, nextSpray, nextDonutSpark;
        int donutLevel;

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
            returning=ashore=false;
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

                stars = new LineRenderer[3];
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
            nextSpray = t;
            nextDonutSpark = t;
            fx.PlayDonutLaunch(host.rig.position);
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
                    // Put the splash on the near gunwale, clear of the hull centre.
                    Vector3 normal = delta.sqrMagnitude > .001f ? delta.normalized : Vector3.forward;
                    Vector3 contact = p.position - normal * Min(.86f, delta.magnitude * .45f);
                    contact.y = .045f;
                    fx.PlayDonutCollision(contact, normal);
                    PlaySfx(SfxKind.DonutBoatBump);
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
                pet.gameObject.SetActive(active && !ashore);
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
                var c = head + new Vector3(Cos(a) * .59f, .16f + .13f * Sin(a * 2), Sin(a) * .48f)*(2-fade);
                for (int j = 0; j <= 10; j++)
                {
                    float v = PI * j / 5 + t * 3f;
                    star.SetPosition(j, c + new Vector3(Sin(v), Cos(v), 0) * (j % 2 == 0 ? .18f : .08f)*fade);
                }
            }
        }

        Vector3 returnFrom;
        Quaternion returnSpin;
        bool returning, ashore;
        void UpdateDonut()
        {
            if (donutLevel == 0) return;
            if (t >= spin) { StopDonut(); return; }
            if (!pastry.activeSelf) pastry.SetActive(true);

            StepBoatCrashDebris();

            float totalSpan = Max(0.1f, spin - donutStart);
            float u = Clamp01((t - donutStart) / totalSpan);
            float fade = Blend(0f, .06f, u) * Blend(1f, .94f, u);
            host.Stow(true);

            var rig = host.rig;
            float fullWorldH = Max(0.95f, host.HeadTopWorldPos.y - rig.position.y);

            // 甜甜圈：直接把主播从栈桥丢进河水里旋转，最后两秒上岸（不叠时长），在湖面冲撞钓船激起水浪！
            Vector3 pierOrigin = host.transform.position;
            Vector3 riverEntry = new Vector3(Vertical ? -0.6f : 1.2f, 0.16f, 6.2f);
            Vector3 centre;

            float elapsed = t - donutStart;
            float remain = spin - t - 2f;
            if(remain<=0){
                if(!ashore){
                    ashore=true;
                    RestoreBoats();
                    PlaySfx(SfxKind.DonutReturnPier);
                    foreach(var r in rings)r.gameObject.SetActive(false);
                    blush.intensity=0;
                }
                Dizzy(true,fade);
                return;
            }

            Quaternion spinTurn;
            float ringScale = Blend(0,.35f,remain)*(Max(1.35f, fullWorldH * 0.70f) + Min(0.35f, donutStacks * 0.05f)) * fade;
            bool inRiverSpin = elapsed >= 0.62f && remain >= 0.88f;

            if (elapsed < 0.62f)
            {
                // 0..0.62s：高抛弧线直接从栈桥被丢进河里！
                float dU = Clamp01(elapsed / 0.62f);
                centre = Vector3.Lerp(pierOrigin + Vector3.up * 0.9f, riverEntry + Vector3.up * 0.55f, dU)
                       + Vector3.up * (3.1f * Sin(PI * dU));
                spinTurn = Quaternion.Euler(22f * Sin(dU * PI), donutSpinAngle, 25f * Sin(dU * 10f));
                if (dU < .84f && t >= nextDonutSpark)
                {
                    nextDonutSpark = t + .045f;
                    float arc = dU * PI * 2.4f;
                    Vector3 offset = V(Cos(arc), .24f * Sin(arc), Sin(arc)) * (.38f + .62f * dU);
                    fx.DonutTrail(centre - Vector3.up * .2f, offset);
                }
                if (dU > 0.92f && t >= nextSpray)
                {
                    nextSpray = t + 0.12f;
                    fx.Splash(new Vector3(riverEntry.x, 0.05f, riverEntry.z), new Color(.35f, .92f, 1f), 85);
                }
            }
            else if (remain < 0.88f)
            {
                // 最后 0.88s：从河里狼狈弹回木栈桥
                float rU = 1f - Clamp01(remain / 0.88f);
                if(!returning){returnFrom=rings[0].position;returning=true;}
                centre = Vector3.Lerp(returnFrom,rig.position+Vector3.up*(fullWorldH*.48f),rU)
                       + Vector3.up * (2.25f * Sin(PI * rU));
                spinTurn = Quaternion.AngleAxis(360*rU,Vector3.up)*Quaternion.Slerp(returnSpin,rig.rotation,rU);
            }
            else
            {
                // 河中高速陀螺漂移冲撞（浸泡在河面 y≈0.48m 疯狂旋转溅水！）
                Vector3[] waypoints =
                {
                    riverEntry + Vector3.up * 0.42f,
                    seats[1].transform.position + Vector3.up * 0.58f,
                    new Vector3(Vertical ? 2.4f : 3.6f, 0.55f, 11.5f),
                    seats[2].transform.position + Vector3.up * 0.58f,
                    seats[3].transform.position + Vector3.up * 0.58f,
                    new Vector3(Vertical ? -2.2f : -2.6f, 0.55f, 7.0f)
                };
                float segTime = (elapsed - 0.62f) / 1.15f;
                int segIdx = FloorToInt(segTime);
                float segF = SmoothStep(0f, 1f, segTime - segIdx);

                Vector3 wpA = waypoints[segIdx % waypoints.Length];
                Vector3 wpB = waypoints[(segIdx + 1) % waypoints.Length];
                centre = Vector3.Lerp(wpA, wpB, segF) + Vector3.up * (0.14f * Sin(t * 11f));

                // 在河水里竖直略微歪斜高速陀螺狂转！
                spinTurn = Quaternion.Euler(14f * Sin(t * 8.5f), donutSpinAngle, 16f * Cos(t * 9.2f));

                if (t >= nextSpray)
                {
                    nextSpray = t + 0.08f;
                    var water = new Vector3(centre.x, 0.05f, centre.z);
                    fx.Splash(water, new Color(.38f, .90f, 1f), 24);
                }
            }

            rig.position = centre + Vector3.down * (fullWorldH * 0.48f);
            rig.rotation = spinTurn;
            if(!returning)returnSpin=spinTurn;

            for (int i = 0; i < rings.Length; i++)
            {
                bool show = i < 2;
                var ring = rings[i];
                ring.gameObject.SetActive(show);
                if (!show) continue;
                float yOff = i == 0 ? 0f : -0.22f;
                Quaternion rRot = Quaternion.Euler(12f * Sin(t * 7f + i), -donutSpinAngle * (i == 0 ? 1.1f : 0.8f), 12f * Cos(t * 6f));
                ring.SetPositionAndRotation(centre + Vector3.up * yOff, rRot);
                ring.localScale = Vector3.one * Max(.001f, ringScale * gifts[3].scale * (i == 0 ? 1f : 0.78f));
            }

            blush.transform.position = centre + new Vector3(.4f, 1.35f, -1.4f);
            blush.intensity = fade * 3.8f * gifts[3].power;
            RockBoats(centre, inRiverSpin);
            Dizzy(inRiverSpin || remain < 0.88f, fade);
        }
    }
}
