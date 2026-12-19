using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace QingLan
{
    public class LakeEffects : MonoBehaviour
    {
        public struct GachaSpecies
        {
            public string key;
            public string title;
            public float weight;
            public float visualScale;
            public int trophyRank;
            public int rarity; // 1=绿(普通), 2=蓝(稀有), 3=紫(珍奇), 4=金(传说), 5=红(神话)
            public bool canPileOnGround;
            public bool isRare;
        }

        public struct FishPopup
        {
            public LakeActor actor;
            public Vector3 worldFoot;
            public string text;
            public Color color;
            public int rarity;
            public float spawnTime;
            public float duration;
            public bool isHost;
        }

        class PooledGiftModel
        {
            public int slotId;
            public GameObject root;
            public Transform model, carp;
            public List<LineRenderer> lines = new List<LineRenderer>();
        }

        class Shot
        {
            public int id, tier;
            public int salvoIndex;
            public float time, span, baseSpan;
            public bool impact, second, castVfxSpawned;
            public Vector3 skyOffset;
            public Vector3 landOffset;
            public LakeGift gift;
            public PooledGiftModel inst;
        }

        class CatchArc
        {
            public GameObject sourcePrefab;
            public Transform fish;
            public LakeActor actor;
            public string owner;
            public Vector3 startPos;
            public float spawnAt;
            public float flightDur;
            public float duration;
            public float scale;
            public int streakIndex;
            public int streakTotal;
            public float spinSeed;
            public string fishTitle;
            public int fishRarity;
            public int fishGain;
            public bool isBoot, isLarge, popped, flightDone;
        }

        class FlyingCreatureArc
        {
            public GameObject sourcePrefab;
            public Transform tr;
            public LakeActor targetActor;
            public Vector3 startPos;
            public Vector3 endPos;
            public Vector3 velocity;
            public float gravityY;
            public float startTime;
            public float duration;
            public float arcHeight;
            public float baseScale;
            public Vector3 spinVel;
            public Color trailColor;
            public string fishTitle;
            public int fishRarity;
            public int fishGain;
            public bool hasTrail;
            public bool usePhysicsParabola;
            public bool alignToVelocity;
            public bool offscreenBlast;
            public bool splashOnWaterLand;
        }

        class GroundPileItem
        {
            public GameObject sourcePrefab;
            public Transform tr;
            public Vector3 localOffset;
            public Quaternion localRot;
            public float baseScale;
            public int rank;
            public float spawnedAt;
            public float flopSeed;
        }

        static readonly GachaSpecies[] GachaTable =
        {
            // 不同鱼种之间拉开鲜明体型跨度（0.94 小巧鱼苗 ~ 2.42 巨无霸鱼王），并配备 5 阶稀有度颜色 (1绿/2蓝/3紫/4金/5红)！
            // Common & Freshwater Fish
            new GachaSpecies { key = "Perch",         title = "鲫鱼",       weight = 9.2f, visualScale = 1.16f, trophyRank = 1,  rarity = 1, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "__CARP__",      title = "鲤鱼",       weight = 8.8f, visualScale = 1.46f, trophyRank = 4,  rarity = 4, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "__KOI__",       title = "锦鲤",       weight = 7.6f, visualScale = 1.56f, trophyRank = 4,  rarity = 4, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "Goldfish",      title = "富贵金鱼",   weight = 7.4f, visualScale = 1.06f, trophyRank = 4,  rarity = 4, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "Bass",          title = "大口黑鲈",   weight = 7.8f, visualScale = 1.42f, trophyRank = 2,  rarity = 2, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "Perch",         title = "虎纹河鲈",   weight = 6.4f, visualScale = 1.20f, trophyRank = 1,  rarity = 1, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "RainbowTrout",  title = "七彩虹鳟",   weight = 7.2f, visualScale = 1.48f, trophyRank = 2,  rarity = 2, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "Salmon",        title = "帝王三文鱼", weight = 6.6f, visualScale = 1.72f, trophyRank = 3,  rarity = 3, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "Catfish",       title = "斑纹大鲶鱼", weight = 6.6f, visualScale = 1.78f, trophyRank = 2,  rarity = 2, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "Flounder",      title = "歪嘴比目鱼", weight = 6.4f, visualScale = 1.28f, trophyRank = 1,  rarity = 1, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "BlueTang",      title = "蓝吊神仙鱼", weight = 6.0f, visualScale = 1.10f, trophyRank = 2,  rarity = 2, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "TropFishA",     title = "彩纹热带鱼", weight = 6.0f, visualScale = 1.02f, trophyRank = 1,  rarity = 1, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "TropFishB",     title = "高鳍神仙鱼", weight = 5.5f, visualScale = 1.16f, trophyRank = 2,  rarity = 2, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "TropFishC",     title = "金斑神仙鱼", weight = 5.2f, visualScale = 1.04f, trophyRank = 3,  rarity = 3, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "Clownfish",     title = "小丑鱼",     weight = 6.2f, visualScale = 0.94f, trophyRank = 1,  rarity = 1, canPileOnGround = true,  isRare = false },

            // Uncommon / Exotic Creatures
            new GachaSpecies { key = "Tuna",          title = "蓝鳍金枪鱼", weight = 5.4f, visualScale = 1.86f, trophyRank = 5,  rarity = 4, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "Puffer",        title = "气鼓鼓河豚", weight = 5.8f, visualScale = 1.32f, trophyRank = 3,  rarity = 3, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "Lobster",       title = "霸王大龙虾", weight = 5.6f, visualScale = 1.66f, trophyRank = 6,  rarity = 4, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "SandCrab",      title = "沙洲横行蟹", weight = 5.0f, visualScale = 1.24f, trophyRank = 1,  rarity = 1, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "ChunkyCrab",    title = "铁钳大红蟹", weight = 4.6f, visualScale = 1.36f, trophyRank = 3,  rarity = 3, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "ReefSquid",     title = "珊瑚大乌贼", weight = 4.6f, visualScale = 1.52f, trophyRank = 3,  rarity = 3, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "Octopus",       title = "紫电八爪鱼", weight = 4.4f, visualScale = 1.48f, trophyRank = 5,  rarity = 3, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "Turtle",        title = "铁甲大海龟", weight = 4.2f, visualScale = 1.68f, trophyRank = 5,  rarity = 4, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "Lionfish",      title = "毒刺狮子鱼", weight = 4.4f, visualScale = 1.54f, trophyRank = 5,  rarity = 3, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "GreenFrog",     title = "绿皮大青蛙", weight = 4.5f, visualScale = 1.26f, trophyRank = 2,  rarity = 2, canPileOnGround = true,  isRare = false },
            new GachaSpecies { key = "TreeFrog",      title = "红眼花树蛙", weight = 4.0f, visualScale = 1.14f, trophyRank = 3,  rarity = 3, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "Mallard",       title = "绿头大水鸭", weight = 3.8f, visualScale = 1.42f, trophyRank = 2,  rarity = 2, canPileOnGround = false, isRare = false },
            new GachaSpecies { key = "Otter",         title = "摸鱼小水獭", weight = 3.5f, visualScale = 1.50f, trophyRank = 4,  rarity = 3, canPileOnGround = false, isRare = true  },
            new GachaSpecies { key = "WaterRat",      title = "偷饵水耗子", weight = 3.2f, visualScale = 1.12f, trophyRank = 2,  rarity = 2, canPileOnGround = false, isRare = false },

            // Rare / Mythic Jackpot Beasts
            new GachaSpecies { key = "Frog",          title = "癞皮蛤蟆王", weight = 3.8f, visualScale = 1.72f, trophyRank = 7,  rarity = 5, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "Scorpion",      title = "铁钳黑帝蝎", weight = 2.8f, visualScale = 1.38f, trophyRank = 6,  rarity = 4, canPileOnGround = false, isRare = true  },
            new GachaSpecies { key = "Axolotl",       title = "六角恐龙",   weight = 3.4f, visualScale = 1.46f, trophyRank = 6,  rarity = 3, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "Lizard",        title = "花斑大蝾螈", weight = 3.0f, visualScale = 1.64f, trophyRank = 6,  rarity = 3, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "Seal",          title = "呆萌斑海豹", weight = 2.8f, visualScale = 1.84f, trophyRank = 7,  rarity = 4, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "Walrus",        title = "长牙大海象", weight = 2.4f, visualScale = 2.08f, trophyRank = 8,  rarity = 5, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "Crocodile",     title = "沼泽大鳄鱼", weight = 2.6f, visualScale = 2.15f, trophyRank = 8,  rarity = 5, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "Dolphin",       title = "跃浪海豚",   weight = 2.8f, visualScale = 2.04f, trophyRank = 8,  rarity = 4, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "LanternWraith", title = "深渊灯笼鱼", weight = 3.4f, visualScale = 1.76f, trophyRank = 7,  rarity = 4, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "NebulaBetta",   title = "星云斗鱼",   weight = 3.4f, visualScale = 1.74f, trophyRank = 7,  rarity = 4, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "CrownKoi",      title = "皇冠锦鲤王", weight = 3.4f, visualScale = 1.98f, trophyRank = 9,  rarity = 5, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "Sailfish",      title = "破浪旗鱼",   weight = 3.2f, visualScale = 2.12f, trophyRank = 8,  rarity = 4, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "TideDragon",    title = "潮汐海龙王", weight = 2.6f, visualScale = 2.18f, trophyRank = 10, rarity = 5, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "MantaRay",      title = "巨翼魔鬼鱼", weight = 2.4f, visualScale = 2.14f, trophyRank = 8,  rarity = 5, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "PolyShark",     title = "大白鲨",     weight = 3.0f, visualScale = 2.26f, trophyRank = 9,  rarity = 5, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "ReefShark",     title = "礁石狂鲨",   weight = 2.4f, visualScale = 2.22f, trophyRank = 9,  rarity = 5, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "Hammerhead",    title = "双髻锤头鲨", weight = 2.2f, visualScale = 2.34f, trophyRank = 10, rarity = 5, canPileOnGround = true,  isRare = true  },
            new GachaSpecies { key = "BabyWhale",     title = "深海小蓝鲸", weight = 2.0f, visualScale = 2.42f, trophyRank = 10, rarity = 5, canPileOnGround = false, isRare = true  },
        };

        static readonly string[] SmallThunderFishKeys =
        {
            "__CARP__", "__KOI__", "Goldfish", "Clownfish", "BlueTang", "Perch",
            "RainbowTrout", "TropFishA", "TropFishB", "TropFishC", "Flounder", "Puffer"
        };

        static readonly string[] BounceDebrisPropKeys =
        {
            "HeavyAnvil", "FishBarrel", "LobsterTrap", "CrushedCan", "OldBottle",
            "MetalBucket", "WoodMallet"
        };

        static readonly string[] TrashPullKeys = { "__BOOT__", "CrushedCan", "OldBottle", "MetalBucket" };
        static readonly string[] TrashPullNames = { "破靴子", "扁易拉罐", "烂酒瓶", "破铁桶" };

        const int MaxGroundPileVisuals = 18;

        readonly Dictionary<string, GameObject> creatureCache = new Dictionary<string, GameObject>();
        readonly List<Shot> shots = new List<Shot>();
        readonly List<CatchArc> catches = new List<CatchArc>();
        readonly List<FlyingCreatureArc> flyingArcs = new List<FlyingCreatureArc>(64);
        readonly List<GroundPileItem> groundPile = new List<GroundPileItem>(MaxGroundPileVisuals + 4);
        public readonly List<FishPopup> fishPopups = new List<FishPopup>(24);

        public static Color RarityColor(int rarity)
        {
            switch (rarity)
            {
                case 0: return new Color(.75f, .80f, .86f); // 垃圾：灰银
                case 1: return new Color(.44f, .96f, .22f); // 普通：翠绿 (鲫鱼+1)
                case 2: return new Color(.28f, .82f, 1.00f); // 稀有：天蓝
                case 3: return new Color(.88f, .44f, 1.00f); // 珍奇：霓虹紫
                case 4: return new Color(1.00f, .80f, .12f); // 传说：金黄 (鲤鱼+1)
                default: return new Color(1.00f, .26f, .24f); // 神话：绯红 (大白鲨+1)
            }
        }

        public void EmitFishPopup(LakeActor actor, string title, int gain, int rarity)
        {
            if (actor == null || string.IsNullOrEmpty(title)) return;
            bool isHost = lake != null && lake.seats != null && lake.seats.Length > 0 && actor == lake.seats[0];
            // Retire older names before the next wave arrives. Scoring is independent of this list.
            int keep = isHost ? 3 : 1;
            for (int i = fishPopups.Count - 1; i >= 0; --i)
                if (fishPopups[i].actor == actor && --keep <= 0) fishPopups.RemoveAt(i);
            if (!isHost && fishPopups.Count >= 18) return;
            if (fishPopups.Count >= 28) fishPopups.RemoveAt(0);

            Vector3 foot = actor.rig != null ? actor.rig.position : actor.transform.position;
            string label = gain > 0 ? (title + "+" + gain) : title;
            fishPopups.Add(new FishPopup
            {
                actor = actor,
                worldFoot = foot,
                text = label,
                color = RarityColor(rarity),
                rarity = rarity,
                spawnTime = Time.time,
                duration = isHost ? .9f : .75f,
                isHost = isHost
            });
        }
        readonly Stack<PooledGiftModel>[] giftPools = new Stack<PooledGiftModel>[10];
        readonly Dictionary<GameObject, Stack<Transform>> catchPools = new Dictionary<GameObject, Stack<Transform>>();
        readonly AudioClip[] waterSounds = new AudioClip[3];

        ParticleSystem sparks;
        Light flash;
        Material fishTrailMat;
        LakeDirector lake;
        LakeVfxPool vfx;
        float nextStormBoltTime;
        int wandBurstCounter;

        public bool Fast;
        public float zoom;

        public static LineRenderer Ribbon(string name, Transform p, Material m, Color c, float width, int count)
        {
            var o = new GameObject(name);
            o.transform.SetParent(p, false);
            var l = o.AddComponent<LineRenderer>();
            l.useWorldSpace = true;
            l.positionCount = count;
            l.sharedMaterial = m;
            l.startWidth = l.endWidth = width;
            l.startColor = l.endColor = c;
            l.numCapVertices = 2;
            l.numCornerVertices = 2;
            return l;
        }

        public void Setup(LakeDirector d)
        {
            lake = d;
            for (int i = 0; i < giftPools.Length; i++)
                giftPools[i] = new Stack<PooledGiftModel>();

            var go = new GameObject("星屑与水花");
            go.transform.SetParent(transform, false);
            sparks = go.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = sparks.main;
            m.loop = true;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = 1800;
            m.gravityModifier = .29f;
            var e = sparks.emission; e.enabled = false;
            var shape = sparks.shape; shape.enabled = false;
            var fade = sparks.colorOverLifetime; fade.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            fade.color = grad;
            sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = lake.particleMaterial;
            sparks.Play();

            flash = new GameObject("礼物动态光").AddComponent<Light>();
            flash.transform.SetParent(transform, false);
            flash.type = LightType.Point;
            flash.range = 9.5f;
            flash.intensity = 0;

            vfx = new LakeVfxPool(transform, lake.GetComponent<AudioSource>(), lake.particleMaterial);

            // 纤细柔边半透明水光丝线材质（宽度严格小于鱼尾鳍的 1/5，彻底告别粗黄宽带！）
            Shader shSoftRibbon = Shader.Find("Holy Light/Ribbon");
            if (shSoftRibbon != null)
            {
                fishTrailMat = new Material(shSoftRibbon) { name = "Mat_SlenderFishTrail" };
                fishTrailMat.SetColor("_Tint", Color.white);
                fishTrailMat.SetColor("_Core", Color.white);
                fishTrailMat.SetFloat("_Intensity", 1.0f);
                fishTrailMat.SetFloat("_Fade", 0.75f);
                var noiseSoft = Resources.Load<Texture2D>("QingLanVFX/Textures/noise_soft");
                if (noiseSoft) fishTrailMat.SetTexture("_Noise", noiseSoft);
            }
            else
            {
                fishTrailMat = lake.lineMaterial;
            }

            PrewarmCreatureRegistry();
        }

        void PrewarmCreatureRegistry()
        {
            if (lake != null)
            {
                if (lake.carp) creatureCache["__CARP__"] = lake.carp;
                if (lake.koi) creatureCache["__KOI__"] = lake.koi;
                if (lake.boot) creatureCache["__BOOT__"] = lake.boot;
            }
            string[] allNames =
            {
                "CrownKoi", "LanternWraith", "Lionfish", "Puffer", "ReefSquid", "Sailfish",
                "SandCrab", "TideDragon", "NebulaBetta", "Flounder", "BlueTang", "Salmon",
                "Tuna", "Perch", "Goldfish", "RainbowTrout", "PolyShark", "TropFishA",
                "TropFishB", "TropFishC", "ReefShark", "Clownfish", "Bass", "Catfish",
                "Lizard", "Lobster", "Hammerhead", "MantaRay", "BabyWhale", "Dolphin",
                "Octopus", "Axolotl", "ChunkyCrab", "Frog", "GreenFrog", "TreeFrog",
                "Turtle", "Crocodile", "Walrus", "Seal", "Otter", "Mallard",
                "Scorpion", "Seagull", "WaterRat", "Anchor", "FishBarrel", "LobsterTrap",
                "LifeRing", "MagicLantern", "GoldStar", "MagicShield", "RuneShield",
                "HeavyAnvil", "WarHammer", "WoodMallet", "MetalBucket", "CrushedCan",
                "OldBottle", "LilyPad"
            };
            foreach (string key in allNames)
            {
                var pf = Resources.Load<GameObject>("Creatures/" + key);
                if (pf) creatureCache[key] = pf;
            }
        }

        public GameObject GetCreaturePrefab(string key)
        {
            if (string.IsNullOrEmpty(key)) return lake != null ? lake.carp : null;
            if (creatureCache.TryGetValue(key, out var pf) && pf != null) return pf;
            var loaded = Resources.Load<GameObject>("Creatures/" + key);
            if (loaded != null)
            {
                creatureCache[key] = loaded;
                return loaded;
            }
            return lake != null ? (lake.koi ? lake.koi : lake.carp) : null;
        }

        public GachaSpecies DrawWeightedGacha(bool boostRare, out GameObject prefab)
        {
            float totalW = 0f;
            for (int i = 0; i < GachaTable.Length; i++)
            {
                float w = GachaTable[i].weight * (boostRare && GachaTable[i].isRare ? 2.15f : 1f);
                totalW += w;
            }

            float roll = Random.Range(0f, totalW);
            float acc = 0f;
            int picked = 0;
            for (int i = 0; i < GachaTable.Length; i++)
            {
                float w = GachaTable[i].weight * (boostRare && GachaTable[i].isRare ? 2.15f : 1f);
                acc += w;
                if (roll <= acc) { picked = i; break; }
            }

            var sp = GachaTable[picked];
            prefab = GetCreaturePrefab(sp.key);
            return sp;
        }

        void ConfigureTrail(Transform tr, bool active, Color startCol, float worldWidth = 0.028f, float duration = 0.18f)
        {
            if (!tr) return;
            var trail = tr.GetComponent<TrailRenderer>();
            if (!active)
            {
                if (trail != null)
                {
                    trail.emitting = false;
                    trail.Clear();
                }
                return;
            }

            if (trail == null)
            {
                trail = tr.gameObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = fishTrailMat != null ? fishTrailMat : (lake != null ? lake.lineMaterial : null);
                trail.minVertexDistance = 0.07f;
                trail.numCapVertices = 2;
                trail.numCornerVertices = 2;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.widthCurve = new AnimationCurve(
                    new Keyframe(0f, 1f),
                    new Keyframe(0.35f, 0.45f),
                    new Keyframe(1f, 0f));
            }

            // 注意：绝不调用 startWidth/endWidth 覆盖 widthCurve！仅通过极窄 widthMultiplier (2.2cm~3.8cm) 呈现纤细水线！
            trail.time = duration;
            trail.widthMultiplier = Clamp(worldWidth, 0.018f, 0.042f);
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(startCol, 0f), new GradientColorKey(startCol, 1f) },
                new[] { new GradientAlphaKey(0.62f, 0f), new GradientAlphaKey(0.0f, 1f) });
            trail.colorGradient = grad;
            trail.Clear();
            trail.emitting = true;
        }

        PooledGiftModel AcquireGiftModel(int k, LakeGift g)
        {
            int slot = Clamp(k, 0, giftPools.Length - 1);
            var pool = giftPools[slot];
            while (pool.Count > 0)
            {
                var item = pool.Pop();
                if (item != null && item.root != null)
                {
                    foreach (var l in item.lines)
                    {
                        l.startColor = l.endColor = g.color;
                        l.enabled = false;
                    }
                    if (item.model && item.model != item.root.transform)
                        item.model.gameObject.SetActive(true);
                    return item;
                }
            }

            var inst = new PooledGiftModel
            {
                slotId = slot,
                root = new GameObject("演出池 · " + g.title)
            };
            inst.root.transform.SetParent(transform, false);
            inst.model = g.model ? Instantiate(g.model, inst.root.transform).transform : inst.root.transform;
            if (k == 2)
            {
                DrawWeightedGacha(true, out var fishPf);
                if (fishPf) inst.carp = Instantiate(fishPf, inst.root.transform).transform;
            }

            int n = k == 4 ? 1 : k == LakeDirector.Mirror ? 3 : 1;
            for (int j = 0; j < n; j++)
            {
                var l = Ribbon("流光", inst.root.transform, lake.lineMaterial, g.color, k == 4 ? .035f : .046f, k == 5 ? 120 : 36);
                l.endWidth = .009f;
                l.enabled = false;
                inst.lines.Add(l);
            }
            return inst;
        }

        void ReleaseGiftModel(PooledGiftModel inst)
        {
            if (inst == null || inst.root == null) return;
            foreach (var l in inst.lines) l.enabled = false;
            inst.root.SetActive(false);
            giftPools[inst.slotId].Push(inst);
        }

        Transform AcquireCatchModel(GameObject prefab)
        {
            if (!prefab) return null;
            if (!catchPools.TryGetValue(prefab, out var stack))
            {
                stack = new Stack<Transform>();
                catchPools[prefab] = stack;
            }
            while (stack.Count > 0)
            {
                var tr = stack.Pop();
                if (tr != null)
                {
                    ConfigureTrail(tr, false, Color.white);
                    return tr;
                }
            }
            var created = Instantiate(prefab, transform).transform;
            created.name = "渔获池 · " + prefab.name;
            created.gameObject.SetActive(false);
            return created;
        }

        void ReleaseCatchModel(GameObject prefab, Transform tr)
        {
            if (!tr) return;
            ConfigureTrail(tr, false, Color.white);
            tr.gameObject.SetActive(false);
            if (!prefab) { Destroy(tr.gameObject); return; }
            if (!catchPools.TryGetValue(prefab, out var stack))
            {
                stack = new Stack<Transform>();
                catchPools[prefab] = stack;
            }
            stack.Push(tr);
        }

        public void ClearAll()
        {
            for (int i = shots.Count - 1; i >= 0; i--)
                ReleaseGiftModel(shots[i].inst);
            shots.Clear();

            for (int i = catches.Count - 1; i >= 0; i--)
                ReleaseCatchModel(catches[i].sourcePrefab, catches[i].fish);
            catches.Clear();

            for (int i = flyingArcs.Count - 1; i >= 0; i--)
                ReleaseCatchModel(flyingArcs[i].sourcePrefab, flyingArcs[i].tr);
            flyingArcs.Clear();

            ClearGroundFishPile();
            fishPopups.Clear();

            if (sparks) sparks.Clear();
            if (vfx != null) vfx.ClearAll();
            if (flash) flash.intensity = 0;
            zoom = 0;
            nextStormBoltTime = 0;
            Shader.SetGlobalVector("_QLWave", Vector4.zero);
        }

        // ------------------------------------------------------------------
        // 3D Ground Fish Pile Behind Host (堆在主播身后的木栈桥地面上，非背在背上！)
        // ------------------------------------------------------------------
        public Vector3 GetGroundPileAnchor()
        {
            if (lake == null || lake.seats == null || lake.seats.Length == 0 || lake.seats[0] == null)
                return Vector3.zero;
            var h = lake.seats[0];
            Vector3 pierBase = h.transform.position;
            Vector3 toLake = Vector3.ProjectOnPlane(h.waterSpot - pierBase, Vector3.up);
            if (toLake.sqrMagnitude < 1e-4f) toLake = Vector3.forward;
            toLake.Normalize();
            Vector3 rightDir = Vector3.Cross(Vector3.up, toLake).normalized;

            // 主播脚跟正后方偏右开阔木栈桥地板：避开左侧钓箱，且在竖屏下清晰位于渔获榜面板上方！
            return pierBase
                 - toLake * (lake.Vertical ? 0.68f : 0.74f)
                 + rightDir * (lake.Vertical ? 0.24f : 0.16f)
                 + Vector3.up * 0.05f;
        }

        void ComputePileSlotPose(int slotIdx, out Vector3 localOff, out Quaternion localRot)
        {
            // 3 层金字塔式鱼堆：0..8 底层铺开，9..14 中层叠放，15..17 顶层大鱼镇场
            int layer = slotIdx < 9 ? 0 : (slotIdx < 15 ? 1 : 2);
            int idxInLayer = layer == 0 ? slotIdx : (layer == 1 ? slotIdx - 9 : slotIdx - 15);
            int layerCap = layer == 0 ? 9 : (layer == 1 ? 6 : 3);

            float ang = idxInLayer * (PI * 2f / layerCap) + layer * 0.85f;
            float rad = layer == 0 ? (0.14f + 0.36f * ((idxInLayer % 3) * 0.45f + 0.1f))
                      : layer == 1 ? (0.12f + 0.20f * (idxInLayer % 2))
                      : 0.08f * idxInLayer;
            float y = layer * 0.13f + (idxInLayer % 3) * 0.025f;

            localOff = new Vector3(Cos(ang) * rad, y, Sin(ang) * rad * 0.84f);
            float yaw = (slotIdx * 67f + layer * 35f) % 360f;
            // 鱼侧躺叠放在木栈桥地板上（局部 Z 旋转 ~84° 使侧扁鱼身自然平铺）
            localRot = Quaternion.Euler(8f * Sin(slotIdx * 2.1f), yaw, 84f + 8f * Cos(slotIdx * 1.7f));
        }

        void AddFishToGroundPile(GameObject pf, float speciesVisScale, int rank, float pillScaleBoost = 1f)
        {
            if (!pf || lake == null || lake.seats == null || lake.seats.Length == 0) return;

            // 身后地面鱼堆保留每条鱼的真实物种与个体大小差异，能力药丸钓上的大鱼在鱼堆里也格外壮观！
            float variedScale = Clamp(speciesVisScale * 0.36f * Random.Range(0.80f, 1.24f) * Lerp(1f, pillScaleBoost, 0.55f), 0.34f, 1.12f);
            if (groundPile.Count >= MaxGroundPileVisuals)
            {
                int lowestIdx = -1;
                int lowestRank = rank;
                for (int i = 0; i < groundPile.Count; i++)
                {
                    if (groundPile[i].rank < lowestRank)
                    {
                        lowestRank = groundPile[i].rank;
                        lowestIdx = i;
                    }
                }
                if (lowestIdx < 0) return;
                ReleaseCatchModel(groundPile[lowestIdx].sourcePrefab, groundPile[lowestIdx].tr);
                groundPile.RemoveAt(lowestIdx);
            }

            var tr = AcquireCatchModel(pf);
            if (!tr) return;
            int slot = groundPile.Count;
            ComputePileSlotPose(slot, out var off, out var rot);
            Vector3 anchor = GetGroundPileAnchor();
            tr.position = anchor + off + Vector3.up * 0.35f;
            tr.rotation = rot;
            tr.localScale = Vector3.one * variedScale;
            tr.gameObject.SetActive(true);

            groundPile.Add(new GroundPileItem
            {
                sourcePrefab = pf,
                tr = tr,
                localOffset = off,
                localRot = rot,
                baseScale = variedScale,
                rank = rank,
                spawnedAt = Time.time,
                flopSeed = Random.Range(0f, 10f)
            });
        }

        public void ClearGroundFishPile()
        {
            for (int i = groundPile.Count - 1; i >= 0; i--)
                ReleaseCatchModel(groundPile[i].sourcePrefab, groundPile[i].tr);
            groundPile.Clear();
        }

        void SyncAndStepGroundFishPile()
        {
            if (lake == null || lake.seats == null || lake.seats.Length == 0 || lake.seats[0] == null) return;
            var h = lake.seats[0];
            int targetCount = h.caught <= 0 ? 0 : Clamp(1 + h.caught / 16, 1, MaxGroundPileVisuals);

            while (groundPile.Count > targetCount)
            {
                int last = groundPile.Count - 1;
                ReleaseCatchModel(groundPile[last].sourcePrefab, groundPile[last].tr);
                groundPile.RemoveAt(last);
            }
            while (groundPile.Count < targetCount)
            {
                var sp = DrawWeightedGacha(false, out var pf);
                if (!pf) break;
                AddFishToGroundPile(pf, sp.visualScale, sp.trophyRank);
            }

            if (groundPile.Count == 0) return;

            Vector3 anchor = GetGroundPileAnchor();
            float now = Time.time;
            for (int i = 0; i < groundPile.Count; i++)
            {
                var item = groundPile[i];
                if (!item.tr) continue;
                ComputePileSlotPose(i, out item.localOffset, out item.localRot);

                float age = now - item.spawnedAt;
                float dropBounce = age < 0.28f ? Abs(Cos(age * 16f)) * 0.24f * (1f - age / 0.28f) : 0f;

                // 堆顶最新鲜的 2 条鱼偶尔在木板上扑腾一下尾巴，极具整蛊鲜活感
                float flop = 0f;
                if (i >= groundPile.Count - 2)
                {
                    float w = Sin(now * 3.6f + item.flopSeed);
                    if (w > 0.82f) flop = Sin(now * 34f + item.flopSeed) * 14f * ((w - 0.82f) / 0.18f);
                }

                item.tr.position = anchor + item.localOffset + Vector3.up * (dropBounce + Abs(flop) * 0.003f);
                item.tr.rotation = item.localRot * Quaternion.Euler(flop, 0f, 0f);
                item.tr.localScale = Vector3.one * item.baseScale;
            }
        }

        void Speck(Vector3 pos, Vector3 vel, Color c, float size, float life)
        {
            var e = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = vel,
                startColor = c,
                startSize = size,
                startLifetime = life
            };
            sparks.Emit(e, 1);
        }

        // ------------------------------------------------------------------
        // High-Impact Stage & Gameplay VFX Hooks
        // ------------------------------------------------------------------
        public void TriggerWardFlash(float boost = 1.45f)
        {
            if (vfx != null) vfx.TriggerWardImpactFlash(boost);
        }

        public void PlayBaitBarrage(Vector3 from, Vector3 to)
        {
            if (vfx == null) return;
            vfx.SpawnNatureSeedBarrage(from, to, 0.95f);
            vfx.SpawnNatureThornburst(to + Vector3.up * 0.08f, 0.55f, 0.9f);
            vfx.EmitCoinBurst(to + Vector3.up * 0.25f, 12);
        }

        public void PlaySteadyResolve(Vector3 hostFootPos)
        {
            if (vfx == null) return;
            vfx.SpawnHolyNova(hostFootPos, 2.6f, 0.92f);
            vfx.EmitStarExplosion(hostFootPos + Vector3.up * 1.1f, new Color(1f, 0.88f, 0.35f), 2.1f);
        }

        public void PlayFrogHexBurst(Vector3 hostFootPos, int level)
        {
            if (vfx == null) return;
            // 彻底替换刺眼遮挡模型的黑色大爆炸：改为通透漫画风冲击环与星芒，绝不挡住身上的青蛙蛤蟆！
            vfx.EmitSlapstickStompBurst(hostFootPos, level >= 3 ? 1.05f : 0.72f);
        }

        public void PlayPowerSurge(Vector3 hostPos, int level)
        {
            if (vfx == null) return;
            vfx.SpawnHolyNova(hostPos, 2.6f + level * 0.75f, 0.90f);
            vfx.EmitStarExplosion(hostPos + Vector3.up * 1.1f, new Color(1f, 0.85f, 0.28f), 2.1f);
        }

        public void PlayMirrorCounter(Vector3 hostPos, Vector3 targetPos, bool isBounce)
        {
            if (vfx == null) return;
            vfx.TriggerWardImpactFlash(1.6f);
            vfx.SpawnArcaneSurge(hostPos, 0.75f, 0.92f);
            if (isBounce)
                vfx.SpawnArcaneMissiles(hostPos + Vector3.up * 1.45f, targetPos, 0.98f);
        }

        public void PlayStormThunder(Vector3 hostPos, int level)
        {
            if (vfx == null) return;
            vfx.SpawnStormThunderclap(hostPos, 3.6f + level * 0.95f, 0.94f);
            vfx.EmitStarExplosion(hostPos + Vector3.up * 1.1f, new Color(0.45f, 0.96f, 1f), 2.3f);
        }

        public void PlayBombDetonation(Vector3 pos, float scale = 1f, bool majorEruption = false)
        {
            if (vfx == null) return;
            // 明亮通透的漫画礼花爆轰（无黑火、无浓烟贴地遮挡，地面抖落出来的道具一清二楚！）
            vfx.EmitMegaExplosion(pos, new Color(1f, 0.40f, 0.68f), 0.82f * scale);
            if (majorEruption)
                vfx.EmitComicImpactBurst(pos + Vector3.up * 0.15f, new Color(1f, 0.78f, 0.28f), 1.05f * scale);
        }

        public void PlayDonutBurst(Vector3 pos, bool boatCrash)
        {
            if (vfx == null) return;
            if (boatCrash)
            {
                vfx.SpawnWinterFrostNova(new Vector3(pos.x, 0.06f, pos.z), 3.2f, 0.92f);
                vfx.EmitStarExplosion(pos + Vector3.up * 0.9f, new Color(1f, 0.65f, 0.88f), 2.3f);
            }
            else
            {
                vfx.EmitS17Tornado(pos, false, 2.7f, 1.1f);
                vfx.EmitHeartPopBurst(pos + Vector3.up * 1.1f, new Color(1f, 0.52f, 0.78f), 1.9f);
            }
        }

        public void PlayAirdropImpact(Vector3 pos, bool floodWave)
        {
            if (vfx == null) return;
            if (floodWave)
            {
                vfx.EmitS17Tornado(new Vector3(pos.x, 0.12f, pos.z), false, 3.8f, 1.2f);
                vfx.SpawnWinterFrostNova(new Vector3(pos.x, 0.06f, pos.z), 4.8f, 0.92f);
            }
            else
            {
                vfx.SpawnHolySmite(pos, 1.65f, 0.92f);
                vfx.EmitS17Tornado(new Vector3(pos.x, 0.12f, pos.z), false, 3.2f, 1.15f);
                vfx.EmitCoinBurst(pos + Vector3.up * 0.75f, 18);
            }
        }

        public void PlayRocketLaunch(Vector3 padPos, int level)
        {
            if (vfx == null) return;
            if (level >= 3)
            {
                vfx.SpawnEmberFireNova(padPos, 4.4f, 0.94f);
                vfx.EmitS17GroundEruption(padPos, 3.6f, 1.2f);
                vfx.EmitS17RocketBarrage(padPos, 4.2f, 1.35f);
            }
            else
            {
                // 单刷 / 五连：高压水柱喷涌顶起玩家！
                vfx.SpawnWinterFrostNova(new Vector3(padPos.x, 0.08f, padPos.z), 3.2f + 0.6f * level, 0.92f);
                vfx.EmitS17Tornado(padPos, false, 2.8f + 0.4f * level, 1.15f);
            }
        }

        // ------------------------------------------------------------------
        // Trailed Compact Flying Fish, Parabolic Bomb Fish Fountain,Bounce Props & Lake Thunder Fish
        // ------------------------------------------------------------------
        public void SpawnFishJumpToActor(LakeActor targetActor, int count, Vector3? customOrigin = null, bool enableTrail = true, float pillScaleBoost = 1f)
        {
            if (targetActor == null || !targetActor.gameObject.activeSelf) return;
            float now = Time.time;
            bool isHost = lake != null && lake.seats != null && lake.seats.Length > 0 && targetActor == lake.seats[0];

            for (int i = 0; i < count; i++)
            {
                var sp = DrawWeightedGacha(true, out var pf);
                if (!pf) continue;
                var tr = AcquireCatchModel(pf);
                if (!tr) continue;

                Vector2 scatter = Random.insideUnitCircle * 1.6f;
                Vector3 origin = customOrigin ?? (targetActor.waterSpot + new Vector3(scatter.x, 0.06f, scatter.y));
                // 增大鱼体型 +28% 并叠加个体随机大小差异与能力药丸放大倍率！
                float indivScale = sp.visualScale * (isHost ? 0.44f : 0.35f) * Random.Range(0.78f, 1.26f) * pillScaleBoost;

                flyingArcs.Add(new FlyingCreatureArc
                {
                    sourcePrefab = pf,
                    tr = tr,
                    targetActor = targetActor,
                    startPos = origin,
                    endPos = targetActor.rig.position + Vector3.up * 1.05f,
                    startTime = now + i * 0.11f,
                    duration = Random.Range(0.62f, 0.78f),
                    arcHeight = Random.Range(2.05f, 3.15f),
                    baseScale = indivScale,
                    spinVel = Vector3.zero,
                    trailColor = sp.isRare ? new Color(1f, 0.88f, 0.38f) : new Color(0.55f, 0.96f, 1f),
                    fishTitle = sp.title,
                    fishRarity = sp.rarity,
                    fishGain = pillScaleBoost > 1.25f ? 2 : 1,
                    hasTrail = enableTrail,
                    usePhysicsParabola = false,
                    alignToVelocity = true,
                    offscreenBlast = false,
                    splashOnWaterLand = false
                });

                if (isHost && sp.canPileOnGround)
                    AddFishToGroundPile(pf, sp.visualScale, sp.trophyRank, pillScaleBoost);
            }
        }

        public void SpawnFishJumpToFleet(int perActorCount, Vector3 vortexOrigin, bool enableTrail = false)
        {
            if (lake == null || lake.seats == null || perActorCount <= 0) return;
            int maxVisualActors = 0;
            for (int i = 1; i < lake.seats.Length && maxVisualActors < 8; i++)
            {
                var seat = lake.seats[i];
                if (!seat || !seat.gameObject.activeSelf) continue;
                maxVisualActors++;
                // 空投抽干泥地上的鱼跳向玩家时不带水光拖尾 (enableTrail = false)！
                SpawnFishJumpToActor(seat, Clamp(perActorCount, 1, 3), vortexOrigin + Random.insideUnitSphere * 1.6f, enableTrail, 1f);
            }
        }

        /// <summary>
        /// 爱的爆炸：从主播身后地面的鱼堆里把大小各异的鱼沿慢速高抛物线喷泉式炸飞出屏幕外！
        /// </summary>
        public void SpawnBombFishEruption(int count)
        {
            if (lake == null || lake.main == null) return;
            float now = Time.time;
            Transform cam = lake.main.transform;
            Vector3 pileOrigin = GetGroundPileAnchor() + Vector3.up * 0.24f;

            for (int i = 0; i < count; i++)
            {
                GameObject pf = null;
                float fishScale = 0.56f;

                if (groundPile.Count > 0)
                {
                    int last = groundPile.Count - 1;
                    pf = groundPile[last].sourcePrefab;
                    fishScale = groundPile[last].baseScale * 1.18f;
                    ReleaseCatchModel(pf, groundPile[last].tr);
                    groundPile.RemoveAt(last);
                }
                else
                {
                    var sp = DrawWeightedGacha(true, out pf);
                    fishScale = sp.visualScale * 0.40f * Random.Range(0.76f, 1.30f);
                }

                if (!pf) continue;
                var tr = AcquireCatchModel(pf);
                if (!tr) continue;

                float sideSign = (i % 2 == 0) ? 1f : -1f;
                float horizSpeed = Random.Range(3.6f, 8.2f) * sideSign;
                float upSpeed = Random.Range(7.6f, 11.5f);
                float depthSpeed = Random.Range(-2.2f, 1.4f);
                Vector3 v0 = cam.right * horizSpeed + Vector3.up * upSpeed + cam.forward * depthSpeed;

                flyingArcs.Add(new FlyingCreatureArc
                {
                    sourcePrefab = pf,
                    tr = tr,
                    targetActor = null,
                    startPos = pileOrigin + new Vector3(Random.Range(-0.28f, 0.28f), Random.Range(0f, 0.18f), Random.Range(-0.28f, 0.28f)),
                    velocity = v0,
                    gravityY = -10.8f,
                    startTime = now + (i % 5) * 0.045f,
                    duration = Random.Range(1.75f, 2.35f),
                    baseScale = fishScale,
                    spinVel = new Vector3(Random.Range(160f, 320f), Random.Range(-240f, 240f), Random.Range(220f, 420f)),
                    trailColor = (i % 2 == 0) ? new Color(1f, 0.55f, 0.78f) : new Color(1f, 0.88f, 0.42f),
                    hasTrail = true,
                    usePhysicsParabola = true,
                    alignToVelocity = true,
                    offscreenBlast = true,
                    splashOnWaterLand = false
                });
            }
        }

        // Visual only. Reuse the same arc pool as the initial blast, without consuming the ground pile again.
        public void SpawnLandingBurst(Vector3 footWorldPos)
        {
            if (!lake || !lake.main) return;
            if (vfx != null) vfx.EmitSlapstickStompBurst(footWorldPos, 1.2f);
            float now = Time.time;
            Vector3 right = Vector3.ProjectOnPlane(lake.main.transform.right, Vector3.up).normalized;
            Vector3 forward = Vector3.Cross(right, Vector3.up);
            int firstProp = Random.Range(0, BounceDebrisPropKeys.Length);
            const int count = 12;
            for (int i = 0; i < count; i++)
            {
                bool fish = i % 2 == 0;
                GameObject pf;
                if (fish)
                    pf = GetCreaturePrefab(SmallThunderFishKeys[Random.Range(0, SmallThunderFishKeys.Length)]);
                else if (i == count - 1 && lake.boot)
                    pf = lake.boot;
                else
                    pf = GetCreaturePrefab(BounceDebrisPropKeys[(firstProp + i / 2) % BounceDebrisPropKeys.Length]);
                if (!pf) continue;
                var tr = AcquireCatchModel(pf);
                if (!tr) continue;
                float angle = (i + .5f) * 2f * PI / count + Random.Range(-.09f, .09f);
                Vector3 outward = right * Cos(angle) + forward * Sin(angle);
                float speed = Random.Range(2.2f, 4.4f);
                float jump = fish ? Random.Range(7.3f, 9.3f) : Random.Range(5.4f, 7.2f);
                flyingArcs.Add(new FlyingCreatureArc
                {
                    sourcePrefab = pf, tr = tr,
                    startPos = footWorldPos + Vector3.up * .16f + outward * .18f,
                    velocity = outward * speed + Vector3.up * jump,
                    gravityY = -15f,
                    startTime = now + (i % 3) * .025f,
                    duration = 1.55f,
                    baseScale = fish ? Random.Range(.65f, .92f) : Random.Range(.48f, .72f),
                    spinVel = new Vector3(Random.Range(240f, 480f), 320f, Cos(angle) * 480f),
                    usePhysicsParabola = true, alignToVelocity = fish,
                    offscreenBlast = true, splashOnWaterLand = true
                });
            }
        }

        /// <summary>
        /// 组刷电池：召唤天雷劈中湖面，把大小各异的 3D 鱼群高高炸飞上高空（峰值 6m~11m！）再抛物线落水！
        /// </summary>
        public void SpawnLakeThunderFishBurst(Vector3 skyFrom, Vector3 waterHitPos, int smallFishCount)
        {
            if (vfx != null)
                vfx.SpawnLakeThunderStrike(skyFrom, waterHitPos, 2.3f);
            Splash(waterHitPos, new Color(0.38f, 0.96f, 1f), 42);

            float now = Time.time;
            int cnt = Clamp(smallFishCount, 3, 8);
            for (int i = 0; i < cnt; i++)
            {
                string key = SmallThunderFishKeys[Random.Range(0, SmallThunderFishKeys.Length)];
                GameObject pf = GetCreaturePrefab(key);
                if (!pf) continue;
                var tr = AcquireCatchModel(pf);
                if (!tr) continue;

                float ang = (i / (float)cnt) * PI * 2f + Random.Range(-0.35f, 0.35f);
                float hSpd = Random.Range(2.2f, 5.2f);
                // 大幅提升垂直初速度至 11.8~16.8 m/s，使鱼被雷电高高炸上 6m~11m 半空，视觉冲击极强！
                Vector3 v0 = new Vector3(Cos(ang) * hSpd, Random.Range(11.8f, 16.8f), Sin(ang) * hSpd);

                flyingArcs.Add(new FlyingCreatureArc
                {
                    sourcePrefab = pf,
                    tr = tr,
                    targetActor = null,
                    startPos = waterHitPos + Vector3.up * 0.10f,
                    velocity = v0,
                    gravityY = -12.6f,
                    startTime = now + i * 0.03f,
                    duration = Random.Range(1.75f, 2.35f),
                    baseScale = Random.Range(0.38f, 0.78f),
                    spinVel = new Vector3(0f, 0f, Random.Range(-220f, 220f)),
                    trailColor = new Color(0.45f, 0.96f, 1f),
                    hasTrail = true,
                    usePhysicsParabola = true,
                    alignToVelocity = true,
                    offscreenBlast = true,
                    splashOnWaterLand = true
                });
            }
        }

        void OrientFishAlongVelocity(Transform tr, Vector3 vel, float bankDeg)
        {
            if (vel.sqrMagnitude < 1e-4f) return;
            // Mesh length is normalized along local X; rotating -90° Y aligns nose along velocity!
            tr.rotation = Quaternion.LookRotation(vel.normalized, Vector3.up) * Quaternion.Euler(bankDeg, -90f, 0f);
        }

        void StepFlyingCreatureArcs()
        {
            float now = Time.time;
            float dt = Time.deltaTime;
            for (int i = flyingArcs.Count - 1; i >= 0; i--)
            {
                var fa = flyingArcs[i];
                if (now < fa.startTime) continue;

                float elapsed = now - fa.startTime;
                float u = elapsed / Max(0.05f, fa.duration);
                if (u >= 1f)
                {
                    if (!fa.offscreenBlast && fa.targetActor != null)
                    {
                        if (!string.IsNullOrEmpty(fa.fishTitle))
                            EmitFishPopup(fa.targetActor, fa.fishTitle, fa.fishGain, fa.fishRarity);
                        if (vfx != null)
                        {
                            Vector3 hitPos = Vector3.Lerp(fa.targetActor.rig.position, fa.targetActor.HeadWorldPos, 0.58f);
                            vfx.EmitCoinBurst(hitPos, 4);
                            vfx.EmitStars(hitPos, new Color(1f, 0.9f, 0.35f), 5, 1.8f, 0.18f, 0.34f);
                        }
                    }
                    ReleaseCatchModel(fa.sourcePrefab, fa.tr);
                    flyingArcs.RemoveAt(i);
                    continue;
                }

                Vector3 pos;
                Vector3 instVel;
                if (fa.usePhysicsParabola)
                {
                    pos = fa.startPos + fa.velocity * elapsed + Vector3.up * (0.5f * fa.gravityY * elapsed * elapsed);
                    instVel = fa.velocity + Vector3.up * (fa.gravityY * elapsed);

                    if (fa.splashOnWaterLand && elapsed > 0.25f && pos.y <= 0.05f && instVel.y < 0f)
                    {
                        Water(new Vector3(pos.x, 0.04f, pos.z), false, 0);
                        ReleaseCatchModel(fa.sourcePrefab, fa.tr);
                        flyingArcs.RemoveAt(i);
                        continue;
                    }
                }
                else
                {
                    Vector3 dest = fa.targetActor != null
                        ? Vector3.Lerp(fa.targetActor.rig.position, fa.targetActor.HeadWorldPos, 0.58f)
                        : fa.endPos;
                    pos = Arc(fa.startPos, dest, u, fa.arcHeight);
                    Vector3 nextPos = Arc(fa.startPos, dest, Min(1f, u + 0.03f), fa.arcHeight);
                    instVel = (nextPos - pos) / Max(0.001f, fa.duration * 0.03f);
                }

                if (!fa.tr.gameObject.activeSelf)
                {
                    fa.tr.position = pos;
                    fa.tr.gameObject.SetActive(true);
                    if (fa.hasTrail)
                        ConfigureTrail(fa.tr, true, fa.trailColor, Clamp(fa.baseScale * 0.048f, 0.020f, 0.040f), fa.usePhysicsParabola ? 0.22f : 0.16f);
                    else
                        ConfigureTrail(fa.tr, false, Color.white);

                    if (fa.hasTrail && !fa.offscreenBlast && fa.startPos.y < 0.45f && vfx != null)
                        vfx.EmitWaterSplash(fa.startPos, new Color(0.65f, 0.96f, 1f), 16, 0f);
                }
                else
                {
                    fa.tr.position = pos;
                }

                if (fa.alignToVelocity)
                {
                    float wiggle = 14f * Sin(now * 16f + i * 1.9f);
                    OrientFishAlongVelocity(fa.tr, instVel, wiggle);
                }
                else
                {
                    fa.tr.Rotate(fa.spinVel * dt, Space.Self);
                }

                float pop = fa.offscreenBlast
                    ? SmoothStep(0f, 1f, Clamp01(u * 8f))
                    : SmoothStep(0f, 1f, Clamp01(u * 6f)) * SmoothStep(0f, 1f, Clamp01((1.08f - u) * 5f));
                fa.tr.localScale = Vector3.one * (fa.baseScale * pop);
            }
        }

        // ------------------------------------------------------------------
        // Persistent Full-Body Buff / Debuff Particle Auras & Dejection Storm
        // ------------------------------------------------------------------
        public void StepBuffAuras(int shoeCount, int strongCount, int pillStacks, int guardCount, float mirrorShowFade, bool isFast, bool suppressCurseAura = false)
        {
            if (vfx == null || lake == null || lake.seats == null || lake.seats.Length == 0) return;

            var h = lake.seats[0];
            if (h != null && h.gameObject.activeSelf && h.rig != null)
            {
                float worldHeight = Max(0.72f, h.HeadTopWorldPos.y - h.rig.position.y);

                // 1. 魔法镜 3D 球形全身护盾（保护玩家 10 秒）
                bool showShield = guardCount > 0 || mirrorShowFade > 0.01f;
                vfx.SetMirrorShieldDome(showShield, h.rig.position, h.HeadTopWorldPos, Max(1, guardCount), mirrorShowFade);

                // 2. 仙女棒霉运缠身：随层数叠加黑红霉运粒子（角色同步变黑变小）
                bool inDejection = h.lastCatchWasBoot && h.Age < LakeActor.Cycle;
                if (shoeCount > 0 && !inDejection && !suppressCurseAura)
                    vfx.EmitCurseBodyAura(h.rig.position, worldHeight, shoeCount);

                // 3. 能力药丸：变大 + 全身耀眼金光气焰
                if (strongCount > 0)
                    vfx.EmitPowerBodyAura(h.rig.position, h.CurrentBodyScale, Max(2, pillStacks + 1));
            }

            // 5. 能量电池加速状态：所有在场钓手全身雷电环绕 + 电弧跳跃！
            if (isFast)
            {
                for (int i = 0; i < lake.seats.Length; i++)
                {
                    var seat = lake.seats[i];
                    if (seat != null && seat.gameObject.activeSelf && seat.rig != null)
                        vfx.EmitElectricBodyAura(i, seat.rig.position, seat.CurrentBodyScale);
                }
            }
            else
            {
                vfx.HideBodyOverchargeBolts();
            }

            // 6. 垂头丧气（钓起破靴子/垃圾）：乌云显著抬高在垃圾正上方淋雨，垃圾再也不会藏进云里！
            for (int i = 0; i < lake.seats.Length; i++)
            {
                var seat = lake.seats[i];
                if (seat != null && seat.gameObject.activeSelf && seat.rig != null &&
                    seat.lastCatchWasBoot && seat.Age < LakeActor.Cycle)
                {
                    vfx.EmitDejectionStorm(seat.HeadTopWorldPos, seat.rig.position, seat.CurrentBodyScale, i == 0);
                }
            }
        }

        // ------------------------------------------------------------------
        // Core Water, Queued Catch Flight -> Overhead Orbit/Slow-Spin, & Gift Trajectories
        // ------------------------------------------------------------------
        public void JetFoam(Vector3 pos, bool blue)
        {
            if (vfx != null) vfx.EmitJetSpray(pos, blue);
            Speck(pos, new Vector3(Random.Range(-1.05f, 1.05f), Random.Range(4.8f, 8.6f), Random.Range(-1.05f, 1.05f)),
                blue ? Color.cyan : Color.white, .20f, .58f);
        }

        public void Splash(Vector3 p, Color c, int count)
        {
            bool isRocketExhaust = p.y > 0.85f && c.r > 0.85f && c.b < 0.25f;
            bool onWater = p.y < 0.78f;

            if (isRocketExhaust && vfx != null)
            {
                vfx.EmitS17Fireball(p, 1.75f, 0.45f);
                vfx.EmitStars(p, c, 3, 1.8f, 0.20f, 0.32f);
            }
            else if (onWater)
            {
                Shader.SetGlobalVector("_QLWave", new Vector4(p.x, p.z, Time.time, Clamp01(count / 40f)));
                Shader.SetGlobalColor("_QLColor", c);
                if (vfx != null)
                {
                    vfx.EmitWaterSplash(p, c, count, lake ? lake.volume : 0.5f);
                    if (count >= 120)
                        vfx.SpawnWinterFrostNova(new Vector3(p.x, 0.06f, p.z), 4.4f, 0.88f);
                }
            }
            else if (vfx != null)
            {
                vfx.EmitStars(p, c, Clamp(count / 3, 6, 20), 2.4f, 0.22f, 0.48f);
            }

            int dropletCount = Clamp(count / 2, 4, 32);
            for (int j = 0; j < dropletCount; j++)
            {
                var v = Random.insideUnitSphere * 2.6f;
                v.y = Abs(v.y) + .65f;
                Speck(p, v, j % 4 == 0 ? Color.white : c, Random.Range(.06f, .16f), Random.Range(.40f, 1.05f));
            }
        }

        public void Water(Vector3 p, bool host, int kind)
        {
            int idx = Clamp(kind, 0, waterSounds.Length - 1);
            if (host)
            {
                if (!waterSounds[idx])
                {
                    int length = idx == 1 ? 15435 : 5733;
                    float[] pcm = new float[length];
                    var rng = new System.Random(123 + idx);
                    float smooth = 0;
                    for (int i = 0; i < length; i++)
                    {
                        float sec = i / 22050f;
                        smooth = Lerp(smooth, (float)rng.NextDouble() * 2 - 1, .24f);
                        pcm[i] = Min(1, sec * 180) * Exp(-6 * sec) * (smooth * (idx == 1 ? 1.1f : .57f)
                           + .24f * Sin(2 * PI * sec * ((idx == 0 ? 510 : 155) + 740 * sec)) * Exp(-17 * sec));
                    }
                    var clip = AudioClip.Create("湖水" + idx, length, 1, 22050, false);
                    clip.SetData(pcm, 0);
                    waterSounds[idx] = clip;
                }
                lake.GetComponent<AudioSource>().PlayOneShot(waterSounds[idx], lake.volume);
            }

            if (vfx != null)
            {
                int intensity = idx == 1 ? (host ? 38 : 18) : (host ? 16 : 10);
                vfx.EmitWaterSplash(p, new Color(.72f, .98f, .96f, .92f), intensity, 0f);
            }

            int count = idx == 1 ? (host ? 24 : 10) : (host ? 10 : 5);
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * PI * 2;
                float speed = Random.Range(.42f, 2.0f) * (idx == 1 ? 1 : .55f);
                float vy = Random.Range(.65f, idx == 1 ? 2.75f : 1.38f);
                Speck(p, new Vector3(Cos(a) * speed, vy, Sin(a) * speed),
                    i % 3 == 0 ? Color.white : new Color(.55f, .92f, .95f, .88f), Random.Range(.04f, .12f), vy * .65f);
            }
        }

        void OnDestroy()
        {
            foreach (var clip in waterSounds) if (clip) Destroy(clip);
            if (fishTrailMat && (lake == null || fishTrailMat != lake.lineMaterial))
                Destroy(fishTrailMat);
        }

        /// <summary>
        /// 连钓独立抽奖：头顶鱼整体增大 +28%，钓得少时自动更大，不同品种与个体大小各异，且组刷能力药丸能显著钓出巨型大鱼！
        /// </summary>
        public string CatchGachaStreak(LakeActor a, int streakCount, bool bigBonus, float pillScaleBoost = 1f)
        {
            if (!a) return "";
            bool isHost = lake != null && lake.seats != null && lake.seats.Length > 0 && a == lake.seats[0];
            int count = Clamp(streakCount, 1, 5);
            float now = Time.time;
            float queueInterval = 0.21f;
            float flightDur = isHost ? 0.54f : 0.48f;
            float totalDur = Clamp(2.40f - 0.10f * kMax(0, count - 1), 1.88f, 2.40f);

            // 钓上来的条数越少，单条展示体型适当更大！
            float fewerCountBoost = count == 1 ? 1.38f : (count == 2 ? 1.24f : (count == 3 ? 1.12f : 1.00f));

            string bestTitle = "";
            int bestRank = -1;

            for (int k = 0; k < count; k++)
            {
                var sp = DrawWeightedGacha(bigBonus || pillScaleBoost > 1.2f, out var pf);
                if (!pf) continue;

                if (sp.trophyRank > bestRank)
                {
                    bestRank = sp.trophyRank;
                    bestTitle = sp.title;
                }

                if (isHost && sp.canPileOnGround)
                    AddFishToGroundPile(pf, sp.visualScale, sp.trophyRank + (bigBonus ? 1 : 0), pillScaleBoost);

                if (isHost && lake.CollectPrize(pf, sp.title, sp.rarity, sp.trophyRank)) continue;
                var f = AcquireCatchModel(pf);
                if (!f) continue;
                f.gameObject.SetActive(false);

                // 基础放大 +28% * 少条数补偿 * 物种差异 * 个体随机差异 (0.80~1.26) * 能力药丸巨鱼倍率！
                float indivVariance = Random.Range(0.80f, 1.26f);
                float fishScale = sp.visualScale
                                * (isHost ? 0.43f : 0.33f)
                                * fewerCountBoost
                                * indivVariance
                                * pillScaleBoost;

                catches.Add(new CatchArc
                {
                    sourcePrefab = pf,
                    fish = f,
                    actor = a,
                    owner = a.nickname,
                    startPos = a.waterSpot + Vector3.up * 0.05f,
                    spawnAt = now + 0.03f + k * queueInterval,
                    flightDur = flightDur,
                    duration = totalDur,
                    scale = fishScale,
                    streakIndex = k,
                    streakTotal = count,
                    spinSeed = k * 72f,
                    fishTitle = sp.title,
                    fishRarity = sp.rarity,
                    fishGain = pillScaleBoost > 1.25f ? 2 : 1,
                    isBoot = false,
                    isLarge = bigBonus || sp.isRare || pillScaleBoost > 1.2f,
                    popped = false,
                    flightDone = false
                });
            }
            return bestTitle;
        }

        static int kMax(int a, int b) => a > b ? a : b;

        public void Catch(LakeActor a, GameObject model, bool large)
        {
            if (!a) return;
            bool isBoot = (lake != null && model == lake.boot);
            bool isHost = (lake != null && lake.seats != null && lake.seats.Length > 0 && a == lake.seats[0]);

            if (!isBoot)
            {
                CatchGachaStreak(a, isHost ? (large ? 5 : 4) : (large ? 2 : 1), large, 1f);
                return;
            }

            Water(a.waterSpot, isHost, 1);

            int trashIdx = Random.Range(0, TrashPullKeys.Length);
            string trashKey = TrashPullKeys[trashIdx];
            string trashTitle = TrashPullNames[trashIdx];
            GameObject trashPrefab = trashKey == "__BOOT__" ? model : (GetCreaturePrefab(trashKey) ?? model);
            if (!trashPrefab) return;
            if (isHost && lake.CollectPrize(trashPrefab, trashTitle, 0, 0)) return;

            var f = AcquireCatchModel(trashPrefab);
            if (!f) return;
            f.gameObject.SetActive(false);

            catches.Add(new CatchArc
            {
                sourcePrefab = trashPrefab,
                fish = f,
                actor = a,
                owner = a.nickname,
                startPos = a.waterSpot + Vector3.up * 0.05f,
                spawnAt = Time.time + 0.03f,
                flightDur = isHost ? 0.50f : 0.44f,
                duration = LakeActor.LandingDuration - 0.10f,
                // 单件垃圾适当放大，悬停在高处乌云正下方淋雨旋转，一目了然！
                scale = isHost ? 0.82f : 0.60f,
                streakIndex = 0,
                streakTotal = 1,
                spinSeed = 0f,
                fishTitle = trashTitle,
                fishRarity = 0,
                fishGain = 0,
                isBoot = true,
                isLarge = false,
                popped = false,
                flightDone = false
            });
        }

        Vector3 ComputeOverheadShowcasePos(CatchArc k, float now, bool isHost, out Quaternion showcaseRot)
        {
            float showElapsed = Max(0f, now - (k.spawnAt + k.flightDur));

            if (k.isBoot)
            {
                // 破靴子/易拉罐/酒瓶展示高度严格定在 HeadTop + 0.40m，位于乌云（+1.52m）正下方 1.1m 的雨幕区，绝不藏进云里！
                Vector3 trashCenter = k.actor.HeadTopWorldPos + Vector3.up * (isHost ? 0.40f : 0.30f);
                float bobY = 0.04f * Sin(showElapsed * 3.5f);
                float slowYaw = 90f + showElapsed * 92f;
                showcaseRot = Quaternion.Euler(14f * Sin(showElapsed * 3.2f), slowYaw, 20f);
                return trashCenter + Vector3.up * bobY;
            }

            Vector3 center = k.actor.ShowcasePosition;
            if (k.streakTotal > 1)
            {
                // 多鱼卫星环绕：随鱼体型（尤其能力药丸巨鱼）自适应拓宽轨道半径，大气不拥挤！
                float baseOrbit = isHost ? 0.84f : 0.56f;
                float sizeExpand = Max(1f, k.scale / (isHost ? 0.65f : 0.48f));
                float orbitRadius = baseOrbit * Lerp(1f, sizeExpand, 0.55f);
                float liftExtra = Max(0f, (sizeExpand - 1f) * 0.24f);

                float omega = 2.15f;
                float theta = now * omega + k.streakIndex * (PI * 2f / k.streakTotal);
                float bobY = 0.07f * Sin(theta * 2f + k.streakIndex * 1.3f);

                Vector3 orbitPos = center + new Vector3(Cos(theta) * orbitRadius, liftExtra + bobY, Sin(theta) * orbitRadius);
                Vector3 tangent = new Vector3(-Sin(theta), 0.12f * Cos(theta * 2f + k.streakIndex * 1.3f), Cos(theta)).normalized;
                float swimWiggle = 13f * Sin(now * 12f + k.streakIndex * 1.9f);
                showcaseRot = Quaternion.LookRotation(tangent, Vector3.up) * Quaternion.Euler(0f, -90f + swimWiggle, 0f);
                return orbitPos;
            }
            else
            {
                float bobY = 0.05f * Sin(showElapsed * 3.8f + k.spinSeed);
                float slowYaw = 90f + showElapsed * 96f;
                showcaseRot = Quaternion.Euler(6f * Sin(showElapsed * 4.5f), slowYaw, 8f * Cos(showElapsed * 3.6f));
                return center + Vector3.up * bobY;
            }
        }

        public void FollowLines()
        {
            StepFlyingCreatureArcs();
            SyncAndStepGroundFishPile();

            float now = Time.time;
            for (int i = catches.Count - 1; i >= 0; i--)
            {
                var k = catches[i];
                var a = k.actor;
                if (!a || !a.gameObject.activeSelf || a.nickname != k.owner || now >= k.spawnAt + k.duration)
                {
                    if (a && a.gameObject.activeSelf && now >= k.spawnAt + k.duration && !k.isBoot && vfx != null)
                    {
                        Color starCol = k.isLarge ? new Color(1f, .88f, .35f) : new Color(.65f, .96f, 1f);
                        vfx.EmitStars(k.fish.position, starCol, k.isLarge ? 6 : 4, 1.5f, 0.16f, 0.32f);
                    }
                    ReleaseCatchModel(k.sourcePrefab, k.fish);
                    catches.RemoveAt(i);
                    continue;
                }

                if (now < k.spawnAt) continue;

                bool isHost = lake != null && lake.seats != null && lake.seats.Length > 0 && a == lake.seats[0];
                float elapsed = now - k.spawnAt;

                if (!k.popped)
                {
                    k.popped = true;
                    k.fish.position = k.startPos;
                    k.fish.gameObject.SetActive(true);
                    if (!k.isBoot)
                    {
                        Color trCol = k.isLarge ? new Color(1f, 0.88f, 0.40f) : new Color(0.58f, 0.96f, 1f);
                        ConfigureTrail(k.fish, true, trCol, Clamp(k.scale * 0.045f, 0.020f, 0.038f), 0.16f);
                    }
                    else
                    {
                        ConfigureTrail(k.fish, false, Color.white);
                    }
                    Water(k.startPos, isHost, 1);
                }

                Vector3 targetShowcase = ComputeOverheadShowcasePos(k, now, isHost, out Quaternion showcaseRot);

                if (elapsed < k.flightDur)
                {
                    // 阶段 1：从钓点 (waterSpot) 沿高挑弧线排队飞向玩家头顶！
                    float flyU = Clamp01(elapsed / Max(0.08f, k.flightDur));
                    float arcH = isHost ? 1.65f : 1.15f;
                    Vector3 curPos = Arc(k.startPos, targetShowcase, flyU, arcH);
                    Vector3 nextPos = Arc(k.startPos, targetShowcase, Min(1f, flyU + 0.04f), arcH);
                    k.fish.position = curPos;

                    if (k.isBoot)
                        k.fish.rotation = Quaternion.Euler(flyU * 360f, flyU * 240f, 35f);
                    else
                        OrientFishAlongVelocity(k.fish, nextPos - curPos, 12f * Sin(flyU * 18f + k.spinSeed));

                    float grow = SmoothStep(0.35f, 1f, Clamp01(flyU * 2.2f));
                    k.fish.localScale = Vector3.one * (k.scale * grow);
                }
                else
                {
                    // 阶段 2：抵达头顶展示位，关闭飞行拖尾，进入多鱼卫星环绕或单鱼慢速旋转展示！
                    if (!k.flightDone)
                    {
                        k.flightDone = true;
                        var trail = k.fish.GetComponent<TrailRenderer>();
                        if (trail != null) trail.emitting = false;

                        if (!string.IsNullOrEmpty(k.fishTitle))
                            EmitFishPopup(a, k.fishTitle, k.fishGain, k.fishRarity);

                        if (!k.isBoot && vfx != null)
                        {
                            if (k.isLarge)
                                vfx.EmitCoinBurst(targetShowcase, isHost ? 6 : 3);
                            else
                                vfx.EmitStars(targetShowcase, new Color(.58f, .96f, 1f), isHost ? 5 : 3, 1.4f, 0.16f, 0.30f);
                        }
                    }

                    float u = Clamp01(elapsed / Max(0.1f, k.duration));
                    float popOut = SmoothStep(0f, 1f, Clamp01((1f - u) / 0.14f));
                    k.fish.SetPositionAndRotation(targetShowcase, showcaseRot);
                    k.fish.localScale = Vector3.one * (k.scale * popOut);
                }
            }
        }

        static int Limit(int k) { return k == 3 || k == 4 ? 1 : k == 1 ? 18 : k == 7 ? 3 : k == 0 ? 10 : 8; }

        Vector3 ImpactPoint(int id)
        {
            var h = lake.seats[0];
            if (id == 1) return h.rig.position + Vector3.up * 0.06f; // 仙女棒落在脚下地面！
            Vector3 at = Vector3.Lerp(h.rig.position, h.HeadWorldPos, 0.62f);
            float mid = lake.Vertical ? -.95f : 0;
            if (id == 4) return new Vector3(mid, lake.Vertical ? 5.45f : 4.75f, 3.55f);
            if (id == 6) return new Vector3(mid, .41f, 1.82f);
            return at;
        }

        public void Cast(int k, LakeGift g) => Cast(k, g, 1);

        public void Cast(int k, LakeGift g, int tier)
        {
            if (!g.model && k != LakeDirector.Mirror) return;

            if (k == 1 && tier >= 2)
            {
                // 组刷仙女棒精简齐射数量并散布在栈桥外侧，避免黑红弹幕遮挡身上的蛤蟆蝎子！
                int salvoCount = tier == 3 ? 4 : 3;
                for (int sIdx = 0; sIdx < salvoCount; sIdx++)
                    EnqueueSingleShot(k, g, tier, sIdx, sIdx * 0.09f, sIdx == 0);
                return;
            }

            EnqueueSingleShot(k, g, tier, 0, 0f, true);
        }

        void EnqueueSingleShot(int k, LakeGift g, int tier, int salvoIdx, float extraDelay, bool triggerGameplayImpact)
        {
            float now = lake.Clock;
            float dur = Max(.1f,
                k == 4 ? Min(4.6f, Max(3.2f, g.seconds) * tier) :
                k == 2 ? Max(4.8f, g.seconds) :
                k == LakeDirector.Mirror ? Max(4.8f, g.seconds) :
                g.seconds);

            if (k == 3 || k == 4)
            {
                for (int i = shots.Count - 1; i >= 0; i--)
                {
                    if (shots[i].id != k) continue;
                    var cur = shots[i];
                    float remain = cur.time + cur.span - now;
                    if (remain > 0)
                    {
                        cur.tier = Max(cur.tier, tier);
                        cur.baseSpan = dur;
                        float fadeLen = dur / 7f, elapsed = now - cur.time;
                        if (remain < fadeLen && remain < elapsed) { cur.time = now - remain; cur.span = remain * 2f + dur; }
                        else cur.span += dur;
                        return;
                    }
                    ReleaseGiftModel(cur.inst);
                    shots.RemoveAt(i);
                }
            }
            else
            {
                int limit = Limit(k), active = 0;
                for (int i = 0; i < shots.Count; i++) if (shots[i].id == k) active++;
                while (active >= limit)
                {
                    int oldest = -1;
                    for (int i = 0; i < shots.Count; i++) if (shots[i].id == k) { oldest = i; break; }
                    if (oldest < 0) break;
                    var old = shots[oldest];
                    if (!old.impact)
                    {
                        old.impact = true;
                        TriggerGiftImpactVfx(old, ImpactPoint(old.id));
                        if (old.salvoIndex == 0)
                            lake.Impact(old.id, ImpactPoint(old.id), old.gift.color, old.tier);
                    }
                    ReleaseGiftModel(old.inst);
                    shots.RemoveAt(oldest);
                    active--;
                }
            }

            float startTime = now + extraDelay;
            if (k != 3 && k != 4 && salvoIdx == 0)
            {
                for (int i = shots.Count - 1; i >= 0; i--)
                {
                    if (shots[i].id == k)
                    {
                        if (shots[i].time + .07f > startTime) startTime = Min(now + .45f, shots[i].time + .07f);
                        break;
                    }
                }
            }

            var inst = AcquireGiftModel(k, g);
            inst.root.SetActive(startTime <= now);

            Vector3 skyOff;
            Vector3 landOff = Vector3.zero;
            if (k == 1)
            {
                // 仙女棒：从高空天降，精准落在主播脚下周围木栈桥地面（y 偏移为 0，不再爆在头上！）
                skyOff = new Vector3(Random.Range(-3.6f, 3.6f), Random.Range(10.5f, 13.5f), Random.Range(-2.0f, 2.4f));
                landOff = salvoIdx == 0
                    ? new Vector3(Random.Range(-0.26f, 0.26f), 0f, Random.Range(-0.26f, 0.26f))
                    : new Vector3(Random.Range(-0.92f, 0.92f), 0f, Random.Range(-0.82f, 0.92f));
            }
            else if (k == 5)
            {
                skyOff = new Vector3(Random.Range(-2.6f, 2.8f), Random.Range(9.2f, 11.4f), Random.Range(-2.2f, -0.8f));
            }
            else
            {
                skyOff = new Vector3(Random.Range(-3.0f, 3.0f), Random.Range(6.8f, 8.8f), Random.Range(-1.8f, 0.6f));
            }

            var s = new Shot
            {
                gift = g,
                id = k,
                tier = tier,
                salvoIndex = salvoIdx,
                time = startTime,
                span = dur,
                baseSpan = dur,
                impact = !triggerGameplayImpact && false,
                skyOffset = skyOff,
                landOffset = landOff,
                inst = inst
            };
            shots.Add(s);
        }

        Vector3 Arc(Vector3 a, Vector3 b, float f, float h)
        {
            return Vector3.Lerp(a, b, f) + Vector3.up * (Sin(PI * Clamp01(f)) * h);
        }

        public void Step(float t)
        {
            zoom = 0;
            flash.intensity = 0;
            bool hasBattery = false;

            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                if (t < s.time)
                {
                    if (s.inst.root.activeSelf) s.inst.root.SetActive(false);
                    continue;
                }
                if (!s.inst.root.activeSelf) s.inst.root.SetActive(true);
                if (s.id == 4) hasBattery = true;

                float u = Clamp01((t - s.time) / s.span);
                Act(s, u, t);
                if (u >= 1)
                {
                    ReleaseGiftModel(s.inst);
                    shots.RemoveAt(i);
                }
            }

            if (vfx != null)
            {
                if (!hasBattery) vfx.HideStormBolts();
                vfx.Step(t);
            }

            float realNow = Time.time;
            for (int i = fishPopups.Count - 1; i >= 0; i--)
            {
                if (realNow - fishPopups[i].spawnTime >= fishPopups[i].duration)
                    fishPopups.RemoveAt(i);
            }
        }

        void TriggerCastProjectileVfx(Shot s, Vector3 from, Vector3 to)
        {
            if (vfx == null) return;
            var h = lake.seats[0];
            if (s.id == 1 && s.tier == 1 && (wandBurstCounter % 3 == 0))
            {
                // 仅在单刷且间隔轮次时偶发咒弹，组刷仙女棒保持视野清爽不遮挡身上的青蛙蛤蟆！
                vfx.SpawnUnholyBolt(from, to, 0.78f);
            }
            else if (s.id == LakeDirector.Mirror)
            {
                vfx.SpawnArcaneSurge(h.rig.position, 0.72f + 0.14f * s.tier, 0.92f);
                vfx.TriggerWardImpactFlash(1.4f);
            }
        }

        void TriggerGiftImpactVfx(Shot s, Vector3 contact)
        {
            if (vfx == null) return;
            var h = lake.seats[0];
            Color c = s.gift.color;
            float worldH = Max(1.75f, h.HeadTopWorldPos.y - h.rig.position.y);

            switch (s.id)
            {
                case 0: // 点赞
                    vfx.EmitHeartPopBurst(contact, c, 1.65f + 0.15f * s.tier);
                    break;
                case 1: // 仙女棒 · 用多彩漫画风爆炸替换单调黑爆（组刷5绝不遮挡身上的蛤蟆！）
                    wandBurstCounter++;
                    if (s.tier == 1 && (wandBurstCounter % 4 == 0))
                    {
                        vfx.SpawnUnholyBurst(contact, 0.22f, 0.78f);
                    }
                    else
                    {
                        Color popCol = (wandBurstCounter % 2 == 0)
                            ? new Color(1f, 0.36f, 0.72f, 0.95f)
                            : new Color(0.72f, 0.38f, 1f, 0.95f);
                        vfx.EmitComicImpactBurst(contact, popCol, s.tier >= 2 ? 0.62f : 0.75f);
                    }
                    if (s.tier == 1)
                        vfx.EmitCurseBodyAura(h.rig.position, worldH, 2f);
                    break;
                case 2: // 能力药丸
                    vfx.SpawnHolySmite(h.transform.position, 1.25f + 0.22f * s.tier, 0.90f);
                    PlayPowerSurge(h.transform.position, s.tier);
                    vfx.EmitCoinBurst(Vector3.Lerp(h.rig.position, h.HeadWorldPos, 0.6f), 8 + 4 * s.tier);
                    break;
                case 4: // 能量电池
                    PlayStormThunder(h.transform.position, s.tier);
                    break;
                case 5: // 爱的爆炸
                    vfx.EmitHeartPopBurst(contact + Vector3.up * 0.55f, c, 2.4f);
                    PlayBombDetonation(h.transform.position, 0.88f + 0.16f * s.tier, true);
                    break;
            }
        }

        void Act(Shot s, float u, float t)
        {
            var h = lake.seats[0];
            int id = s.id;
            var inst = s.inst;
            float hostScale = h.CurrentBodyScale;
            float power = s.gift.power * (1 + .15f * (s.tier - 1));
            float size = s.gift.scale * (1 + .14f * (s.tier - 1));
            float elapsed = Max(0, t - s.time), remain = Max(0, s.time + s.span - t), baseSpan = Max(.1f, s.baseSpan);
            float fade = SmoothStep(0, 1, Min(elapsed, remain) * 7f / baseSpan), mid = lake.Vertical ? -.95f : 0;
            Color c = s.gift.color;

            Vector3 footPos = h.rig.position;
            Vector3 headTop = h.HeadTopWorldPos;
            float fullWorldH = Max(1.85f, headTop.y - footPos.y);
            Vector3 chestWorld = footPos + Vector3.up * (fullWorldH * 0.56f);

            Vector3 at = chestWorld, light = at, contact = at;
            Vector3 centre = new Vector3(mid, lake.Vertical ? 5.45f : 4.75f, 3.55f);
            float when = id == 6 ? .527f : id == 5 ? .24f : id == 7 ? .07f : id == 1 ? .36f : id == 0 ? .36f : id == 4 ? .16f : .1f;

            var m = inst.model;
            if (m != inst.root.transform)
                m.localScale = Vector3.one * (Max(.001f, fade) * size);
            foreach (var l in inst.lines) l.enabled = false;

            if (id == LakeDirector.Mirror)
            {
                if (!s.castVfxSpawned)
                {
                    s.castVfxSpawned = true;
                    TriggerCastProjectileVfx(s, at, at);
                }
                // 与 3D 球形全身护盾同心同半径包裹全身的 3 道奥术立体流光环！
                Vector3 domeCenter = footPos + Vector3.up * (fullWorldH * 0.50f);
                float domeRadXZ = fullWorldH * 0.46f * fade;
                float domeRadY = fullWorldH * 0.63f * fade;
                for (int k = 0; k < inst.lines.Count; k++)
                {
                    var line = inst.lines[k];
                    line.enabled = true;
                    line.startWidth = line.endWidth = .048f * fade;
                    var turn = Quaternion.Euler(32f * Sin(t * 1.8f + k * 2.1f), t * 135f + 120f * k, 40f - 40f * k);
                    for (int j = 0; j < line.positionCount; j++)
                    {
                        float a = j * PI * 2 / (line.positionCount - 1);
                        Vector3 localPt = turn * new Vector3(domeRadXZ * Cos(a), domeRadY * Sin(a), 0f);
                        line.SetPosition(j, domeCenter + localPt);
                    }
                }
            }
            else if (id == 0 || id == 1 || id == 5)
            {
                float v = Clamp01(u / when);
                // 仙女棒落点严格定在脚上地面！
                Vector3 baseTarget = (id == 1) ? (footPos + Vector3.up * 0.06f) : chestWorld;
                contact = baseTarget + s.landOffset;
                Vector3 from = contact + s.skyOffset;

                if (!s.castVfxSpawned)
                {
                    s.castVfxSpawned = true;
                    TriggerCastProjectileVfx(s, from, contact);
                }

                float arcLift = id == 1 ? 0.55f : (id == 5 ? 2.0f : 1.4f);
                m.gameObject.SetActive(v < 1f);
                Vector3 prevPos = Arc(from, contact, Max(0f, v - 0.03f), arcLift);
                light = m.position = Arc(from, contact, v, arcLift);

                Vector3 velDir = (m.position - prevPos);
                if (id == 1 && velDir.sqrMagnitude > 1e-5f)
                    m.rotation = Quaternion.LookRotation(Vector3.forward, -velDir.normalized) * Quaternion.Euler(0f, v * 540f, 0f);
                else if (id == 5)
                    m.rotation = Quaternion.Euler(v * 420f, v * 360f, 22f * Sin(v * 14f));
                else
                    m.rotation = Quaternion.Euler(0f, 45f * Sin(v * 6f), 14f * Cos(v * 8f));

                m.localScale *= id == 1 ? .74f : (id == 5 ? .80f : .62f);

                var l = inst.lines[0];
                l.enabled = true;
                if (v < 1f)
                {
                    for (int j = 0; j < l.positionCount; j++)
                        l.SetPosition(j, Arc(from, contact, Max(0f, v - j * .34f / l.positionCount), arcLift));

                    if (vfx != null)
                    {
                        if (id == 0 && Time.frameCount % 2 == 0)
                            vfx.EmitHeartTrail(m.position, c);
                        else if (id == 1)
                        {
                            if (s.tier == 1) vfx.EmitCurseWandTrail(m.position, c);
                            else if (Time.frameCount % 2 == 0) vfx.EmitStars(m.position, c, 1, 1.2f, 0.16f, 0.28f);
                        }
                        else if (id == 5)
                            vfx.EmitBombFuseTrail(m.position, c);
                    }
                }
                else
                {
                    float f = Clamp01((u - when) / (1 - when));
                    float radius = SmoothStep(0, 1, f * 3.2f) * size * (id == 1 ? 0.72f : hostScale);
                    for (int j = 0; j < l.positionCount; j++)
                    {
                        float a = 2 * PI * j / (l.positionCount - 1f);
                        Vector3 q;
                        if (id == 5)
                        {
                            Vector3 heartCenter = h.transform.position + Vector3.up * 2.6f;
                            q = heartCenter
                              + new Vector3(Pow(Abs(Sin(a)), 3) * Sign(Sin(a)),
                                            (13 * Cos(a) - 5 * Cos(2 * a) - 2 * Cos(3 * a) - Cos(4 * a)) * .053f, 0)
                              * (radius * (lake.Vertical ? 1.35f : 2.25f));
                            if (j % 12 == Time.frameCount % 12 && vfx != null)
                                vfx.EmitStars(q, c, 1, 1.1f, 0.18f, 0.34f);
                        }
                        else
                        {
                            q = contact + new Vector3(Cos(a + t * 7f) * radius, id == 1 ? a * .14f : f - .35f, Sin(a + t * 7f) * radius);
                        }
                        l.SetPosition(j, q);
                    }
                    l.startWidth = fade * (id == 5 ? .075f : .040f);
                }
            }
            else if (id == 2) // 能力药丸
            {
                float f = Clamp01((u - .03f) / .48f);
                Vector3 startWater = h.waterSpot + Vector3.up * 0.05f;
                Vector3 endBody = chestWorld;
                Vector3 p = Arc(startWater, endBody, f, 2.65f);

                m.position = headTop + Vector3.up * (0.48f + 0.16f * Sin(t * 4f));
                m.localScale *= .54f;
                m.Rotate(0, 165f * Time.deltaTime, 35f * Time.deltaTime);
                light = p;
                contact = endBody;

                if (inst.carp)
                {
                    inst.carp.gameObject.SetActive(f < 0.99f);
                    inst.carp.position = p;
                    // 组刷能力药丸跃出的展示鱼随等级显著放大（×1 -> ×5 -> ×10 变成巨无霸大鱼！）
                    float pillFishGrow = s.tier >= 3 ? 1.85f : (s.tier == 2 ? 1.38f : 0.92f);
                    inst.carp.localScale = Vector3.one * (pillFishGrow * size * fade * Clamp01(Sin(f * PI) * 1.65f));
                    Vector3 nextP = Arc(startWater, endBody, Min(1f, f + 0.03f), 2.65f);
                    OrientFishAlongVelocity(inst.carp, nextP - p, 12f * Sin(f * 14f));
                    if (vfx != null && f > 0.02f && f < 0.96f && Time.frameCount % 2 == 0)
                        vfx.EmitStars(p, new Color(1f, 0.88f, 0.32f), 2, 1.2f, 0.18f, 0.32f);
                }

                if (f >= 0.98f && !s.second)
                {
                    s.second = true;
                    if (vfx != null)
                    {
                        vfx.EmitCoinBurst(endBody, 10);
                        vfx.EmitStarExplosion(endBody, new Color(1f, 0.86f, 0.28f), 1.9f);
                    }
                }
            }
            else if (id == 4) // 能量电池：保持单刷优秀高空雷电连锁效果
            {
                light = contact = m.position = centre;
                m.localScale *= .88f;
                m.rotation = Quaternion.Euler(14f * Sin(t * 4f), 95f * Sin(t * 3.2f), 24f);

                bool zapping = (s.impact || elapsed > .14f * baseSpan) && remain > .08f * baseSpan;
                if (vfx != null)
                {
                    if (zapping)
                    {
                        float boltAge = 1f - fade;
                        vfx.SetLightningBolt(8, centre + new Vector3(1.5f, 6.8f, 0f), centre, 0.88f, boltAge, c);
                        vfx.SetLightningBolt(9, centre + new Vector3(-1.8f, 6.4f, 0.6f), centre, 0.68f, boltAge, new Color(0.55f, 0.98f, 1f));

                        int maxSeats = Min(8, lake.seats.Length);
                        for (int j = 0; j < maxSeats; j++)
                        {
                            var a = lake.seats[j];
                            bool activeArc = a.gameObject.activeSelf && (j == 0 || Sin(6f * t + j * 1.9f) > -.38f);
                            if (activeArc)
                            {
                                Vector3 targetPos = Vector3.Lerp(a.rig.position, a.HeadWorldPos, 0.6f);
                                vfx.SetLightningBolt(j, centre, targetPos, j == 0 ? 0.74f : 0.52f, boltAge, c);
                                if (Time.frameCount % 10 == (j * 3) % 10)
                                    vfx.EmitElectricShockOnSeat(targetPos, c);
                            }
                            else
                            {
                                vfx.SetLightningBolt(j, centre, centre, 0f, 1f, c);
                            }
                        }

                        if (t >= nextStormBoltTime)
                        {
                            nextStormBoltTime = t + 0.42f;
                            int pick = Random.Range(0, maxSeats);
                            var targetSeat = lake.seats[pick].gameObject.activeSelf ? lake.seats[pick] : h;
                            vfx.SpawnStormBolt(centre, targetSeat.transform.position, 0.94f);
                        }
                    }
                    else
                    {
                        vfx.HideStormBolts();
                    }
                }
            }

            if (!s.impact && elapsed >= when * baseSpan)
            {
                s.impact = true;
                TriggerGiftImpactVfx(s, contact);
                if (s.salvoIndex == 0)
                    lake.Impact(id, contact, c, s.tier);
            }

            float energy = fade * power * (id == 6 ? 4.4f : 6.8f);
            if (energy > flash.intensity)
            {
                flash.intensity = energy;
                flash.color = c;
                flash.transform.position = light + new Vector3(.25f, .6f, -.64f);
            }

            zoom = Max(zoom, fade * (id == 5 ? .115f : id >= 2 ? .075f : .038f));
        }
    }
}
