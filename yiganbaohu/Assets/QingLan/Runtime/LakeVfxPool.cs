using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using OddJelly.ArcaneLight;
using OddJelly.EmberLight;
using OddJelly.HolyLight;
using OddJelly.NatureLight;
using OddJelly.StormLight;
using OddJelly.UnholyLight;
using OddJelly.WinterLight;

namespace QingLan
{
    // GD_StylizedParticle._Shape stores these values in materials.
    public enum LakeParticleShape
    {
        TextureFlipbook = 0,
        SoftDot = 1,
        FourPointStar = 2,
        CrossFlare = 3,
        Streak = 4,
        Ring = 5,
        NoisyPuff = 6,
        Twinkle = 7
    }

    /// <summary>
    /// High-craft pooled VFX manager combining:
    /// 1) 15 multi-emitter Built-in spell prefabs (OddJelly 7 Light Schools)
    /// 2) Stylized17 & Cozy straight-alpha/additive flipbooks (VFX_Flipbook.shader)
    /// 3) 3D Full-Body Spherical Arcane Ward Dome + Gyroscopic Rune Bands (GD_ArcaneWardSphere + GD_LootGlowTube)
    /// 4) Persistent Full-Body Buff/Debuff Auras (Black-Red Curse Flames, Golden Power Surge, Overcharge Lightning, Gloom Storm Cloud & Rain)
    /// 5) Godot-translated sunlit jade-white water ripples, popping foam, 3D water crowns, and forked lightning
    /// </summary>
    public class LakeVfxPool
    {
        class WaterBandSlot
        {
            public GameObject go;
            public Transform tr;
            public MeshRenderer mr;
            public float startTime, duration;
            public float rFrom, rTo, height, flare, fingers;
            public Color core, body, rim, shallow;
            public bool active;
        }

        class ActiveSpell
        {
            public string key;
            public GameObject go;
            public MonoBehaviour comp;
            public float recycleAt;
        }

        readonly Transform root;
        readonly AudioSource sfxSource;
        readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

        // Prefab pools for the 15 OddJelly multi-emitter Built-in VFX spells
        readonly Dictionary<string, GameObject> spellPrefabs = new Dictionary<string, GameObject>();
        readonly Dictionary<string, Stack<GameObject>> spellPools = new Dictionary<string, Stack<GameObject>>();
        readonly List<ActiveSpell> activeSpells = new List<ActiveSpell>(48);

        // Meshes & Shaders
        Mesh openCylinderMesh;
        Mesh quadMesh;
        Mesh sphereMesh;

        Shader shFlipbook;
        Shader shRippleSplash;
        Shader shWaterBand;
        Shader shFoamPuff;
        Shader shLightningBolt;
        Shader shStylizedParticle;
        Shader shLootGlowTube;
        Shader shArcaneWardSphere;

        AudioClip sfxWater1, sfxWater2, sfxTidal;
        // 旧版 VFX 轰水声时间戳字段已随 PlayWaterSfx 一并停用

        // Godot procedural emitters (Custom Vertex Streams: UV.xy, AgePercent.z, StableRandomX.w)
        ParticleSystem ripplePs;
        ParticleSystem sprayPs;
        ParticleSystem jetPs;
        ParticleSystem starSparkPs;

        // New Bold Character & Slapstick Procedural Emitters
        ParticleSystem curseBlackFlamePs;
        ParticleSystem curseRedFlamePs;
        ParticleSystem gloomCloudPs;
        ParticleSystem gloomRainPs;
        ParticleSystem auraStreakPs;
        ParticleSystem shockRingPs;

        // Flipbook emitters (Standard Shuriken default streams + TextureSheetAnimation)
        ParticleSystem heartPopPs;
        ParticleSystem plumpHeartPs;
        ParticleSystem coinFlashPs;
        ParticleSystem shootingStarPs;
        ParticleSystem electricRingPs;
        ParticleSystem explosionFlipPs;
        ParticleSystem starExplosionPs;
        ParticleSystem bigHitFlipPs;
        ParticleSystem fireRingFlipPs;
        ParticleSystem impactWhiteFlipPs;

        ParticleSystem s17FireballPs;
        ParticleSystem s17GroundEruptionPs;
        ParticleSystem s17RocketBarragePs;
        ParticleSystem s17TornadoPs;
        ParticleSystem s17TornadoPurplePs;
        ParticleSystem s17OrbitOrbsPs;

        // Pooled 3D Water Crowns & Forked Lightning Bolts (0..9 Storm Battery, 10..19 Body Overcharge Arcs)
        readonly List<WaterBandSlot> waterBands = new List<WaterBandSlot>(14);
        Material waterBandSharedMat;

        readonly List<Transform> lightningBolts = new List<Transform>(20);
        readonly List<MeshRenderer> lightningRenderers = new List<MeshRenderer>(20);
        Material lightningSharedMat;

        // 3D Full-Body Spherical Mirror Ward Dome + Gyroscopic Aura Rings
        GameObject wardRootGo;
        Transform wardSphereTr;
        MeshRenderer wardSphereMr;
        Transform wardBandATr, wardBandBTr, wardSigilTr;
        MeshRenderer wardBandAMr, wardBandBMr, wardSigilMr;
        float wardFlashDecay;

        static readonly List<ParticleSystemVertexStream> GodotStreams = new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position,
            ParticleSystemVertexStream.Normal,
            ParticleSystemVertexStream.Color,
            ParticleSystemVertexStream.UV,
            ParticleSystemVertexStream.AgePercent,
            ParticleSystemVertexStream.StableRandomX
        };

        const int MicroVfxLayer = 2;

        static readonly string[] SpellNames =
        {
            "ArcaneMissiles", "ArcaneSurge",
            "EmberFireball", "EmberFireNova",
            "HolyBolt", "HolyNova", "HolySmite",
            "NatureSeedBarrage", "NatureThornburst",
            "StormLightningBolt", "StormThunderclap",
            "UnholyBolt", "UnholyBurst",
            "WinterFrostNova", "WinterIceLance"
        };

        public LakeVfxPool(Transform parent, AudioSource audioOut, Material fallbackParticleMat)
        {
            root = new GameObject("QingLan_PooledVFX").transform;
            root.SetParent(parent, false);
            sfxSource = audioOut;

            LoadResources(fallbackParticleMat);
            BuildSharedMeshes();
            BuildProceduralEmitters();
            BuildFlipbookEmitters();
            BuildMeshPools();
            BuildWardDome();
        }

        static Shader FindOrLoadShader(string resName, string shaderName)
        {
            var s = Resources.Load<Shader>("QingLanVFX/Shaders/" + resName);
            if (!s) s = Shader.Find(shaderName);
            return s;
        }

        static Texture2D LoadTex(string name)
        {
            return Resources.Load<Texture2D>("QingLanVFX/Textures/" + name);
        }

        void LoadResources(Material fallbackMat)
        {
            Shader fb = fallbackMat ? fallbackMat.shader : Shader.Find("Particles/Standard Unlit");
            shFlipbook         = FindOrLoadShader("VFX_Flipbook", "QingLan/VFX_Flipbook") ?? fb;
            shRippleSplash     = FindOrLoadShader("GD_WaterRippleSplash", "QingLan/GD_WaterRippleSplash") ?? fb;
            shWaterBand        = FindOrLoadShader("GD_WaterBand", "QingLan/GD_WaterBand") ?? fb;
            shFoamPuff         = FindOrLoadShader("GD_FoamAndPuff", "QingLan/GD_FoamAndPuff") ?? fb;
            shLightningBolt    = FindOrLoadShader("GD_LightningBolt", "QingLan/GD_LightningBolt") ?? fb;
            shStylizedParticle = FindOrLoadShader("GD_StylizedParticle", "QingLan/GD_StylizedParticle") ?? fb;
            shLootGlowTube     = FindOrLoadShader("GD_LootGlowTube", "QingLan/GD_LootGlowTube") ?? fb;
            shArcaneWardSphere = FindOrLoadShader("GD_ArcaneWardSphere", "QingLan/GD_ArcaneWardSphere") ?? fb;

            sfxWater1 = Resources.Load<AudioClip>("QingLanVFX/SFX/water_impact_01");
            sfxWater2 = Resources.Load<AudioClip>("QingLanVFX/SFX/water_impact_02");
            sfxTidal  = Resources.Load<AudioClip>("QingLanVFX/SFX/tidal_nova_01");

            foreach (string sp in SpellNames)
            {
                var pf = Resources.Load<GameObject>("QingLanVFX/Spells/" + sp);
                if (pf)
                {
                    spellPrefabs[sp] = pf;
                    spellPools[sp] = new Stack<GameObject>();
                }
            }
        }

        void BuildSharedMeshes()
        {
            openCylinderMesh = CreateUnitOpenCylinder(32);
            quadMesh = CreateUnitQuad();
            sphereMesh = CreateUnitSphere(28, 18);
        }

        static Mesh CreateUnitQuad()
        {
            var m = new Mesh { name = "GD_UnitQuad" };
            m.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f)
            };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.RecalculateBounds();
            return m;
        }

        static Mesh CreateUnitOpenCylinder(int segments)
        {
            var m = new Mesh { name = "GD_OpenCylinder" };
            int vCount = (segments + 1) * 2;
            var verts = new Vector3[vCount];
            var norms = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            var cols = new Color[vCount];
            var tris = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float a = u * Mathf.PI * 2f;
                float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                int b = i * 2;
                verts[b]     = new Vector3(cx, -0.5f, cz);
                verts[b + 1] = new Vector3(cx,  0.5f, cz);
                norms[b] = norms[b + 1] = new Vector3(cx, 0f, cz);
                uvs[b]     = new Vector2(u, 0f);
                uvs[b + 1] = new Vector2(u, 1f);
                cols[b] = cols[b + 1] = Color.white;

                if (i < segments)
                {
                    int t = i * 6;
                    tris[t]     = b;     tris[t + 1] = b + 1; tris[t + 2] = b + 2;
                    tris[t + 3] = b + 2; tris[t + 4] = b + 1; tris[t + 5] = b + 3;
                }
            }
            m.vertices = verts; m.normals = norms; m.uv = uvs; m.colors = cols; m.triangles = tris;
            m.bounds = new Bounds(Vector3.zero, new Vector3(8f, 8f, 8f));
            return m;
        }

        static Mesh CreateUnitSphere(int lonSegs, int latSegs)
        {
            var m = new Mesh { name = "GD_WardSphere" };
            int vCount = (latSegs + 1) * (lonSegs + 1);
            var verts = new Vector3[vCount];
            var norms = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            var tris = new int[latSegs * lonSegs * 6];

            int vi = 0;
            for (int lat = 0; lat <= latSegs; lat++)
            {
                float v = lat / (float)latSegs;
                float phi = (v - 0.5f) * Mathf.PI;
                float cPhi = Mathf.Cos(phi), sPhi = Mathf.Sin(phi);
                for (int lon = 0; lon <= lonSegs; lon++)
                {
                    float u = lon / (float)lonSegs;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 n = new Vector3(cPhi * Mathf.Cos(theta), sPhi, cPhi * Mathf.Sin(theta));
                    verts[vi] = n;
                    norms[vi] = n;
                    uvs[vi] = new Vector2(u, v);
                    vi++;
                }
            }

            int ti = 0;
            int stride = lonSegs + 1;
            for (int lat = 0; lat < latSegs; lat++)
            {
                for (int lon = 0; lon < lonSegs; lon++)
                {
                    int i0 = lat * stride + lon;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                    tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                }
            }
            m.vertices = verts;
            m.normals = norms;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateBounds();
            return m;
        }

        ParticleSystem CreateProceduralEmitter(
            string name, Material mat, int maxParticles, float gravity,
            ParticleSystemRenderMode renderMode, int layer,
            float sizeStart = 1f, float sizeEnd = 1f, bool alphaFade = false, float stretchLen = 2.0f, float velScale = 0.08f)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(root, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.gravityModifier = gravity;

            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;

            if (Mathf.Abs(sizeStart - 1f) > 0.01f || Mathf.Abs(sizeEnd - 1f) > 0.01f)
            {
                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, sizeStart),
                    new Keyframe(0.35f, Mathf.Lerp(sizeStart, sizeEnd, 0.55f)),
                    new Keyframe(1f, sizeEnd)));
            }

            if (alphaFade)
            {
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(1f, 0.28f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
            }

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            psr.renderMode = renderMode;
            if (renderMode == ParticleSystemRenderMode.Stretch)
            {
                psr.lengthScale = stretchLen;
                psr.velocityScale = velScale;
            }
            psr.SetActiveVertexStreams(GodotStreams);
            ps.Play();
            return ps;
        }

        ParticleSystem CreateFlipbookEmitter(
            string name, Texture2D tex, int cols, int rows, bool additive, float gain,
            int maxParticles, float gravity, int layer, float sizeStart = 0.85f, float sizeEnd = 1.15f)
        {
            var mat = new Material(shFlipbook) { name = "Mat_" + name };
            if (tex) mat.mainTexture = tex;
            mat.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_Gain", gain);

            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(root, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.gravityModifier = gravity;

            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, sizeStart),
                new Keyframe(0.3f, Mathf.Lerp(sizeStart, sizeEnd, 0.65f)),
                new Keyframe(1f, sizeEnd)));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.78f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            if (cols > 1 || rows > 1)
            {
                var tsa = ps.textureSheetAnimation;
                tsa.enabled = true;
                tsa.mode = ParticleSystemAnimationMode.Grid;
                tsa.numTilesX = cols;
                tsa.numTilesY = rows;
                tsa.animation = ParticleSystemAnimationType.WholeSheet;
                tsa.cycleCount = 1;
            }

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
            return ps;
        }

        void BuildProceduralEmitters()
        {
            var wake = new Material(shRippleSplash) { name = "Lake_SurfaceWake" };
            wake.SetFloat("_Mode", 0f);
            ripplePs = CreateProceduralEmitter("PS_SurfaceWake", wake, 128, 0f, ParticleSystemRenderMode.HorizontalBillboard, 0);
            var drops = new Material(shRippleSplash) { name = "Lake_Spray" };
            drops.SetFloat("_Mode", 1f);
            sprayPs = CreateProceduralEmitter("PS_LakeSpray", drops, 384, 1f,
                ParticleSystemRenderMode.Stretch, 0, 1f, .68f, false, 1.12f, .014f);

            // Keep sustained jets from exhausting the fishing spray budget.
            jetPs = CreateProceduralEmitter("PS_JetSpray", drops, 360, 1f,
                ParticleSystemRenderMode.Stretch, 0, 1f, .55f, true, 1.2f, .015f);

            // 4. Crisp 4-point star sparkles
            var matStar = new Material(shStylizedParticle) { name = "GD_Mat_FourPointStar" };
            matStar.SetFloat("_Shape", 2f);
            matStar.SetFloat("_DstBlend", (float)BlendMode.One);
            matStar.SetFloat("_Emission", 1.85f);
            starSparkPs = CreateProceduralEmitter("PS_FourPointStars", matStar, 560, 0.12f, ParticleSystemRenderMode.Billboard, MicroVfxLayer, 1.05f, 0.2f, true);

            // 5. Pitch-Black + Dark-Blood Curse Flame Core (Straight-Alpha so true black renders boldly against sunlit water!)
            var matCurseBlack = new Material(shStylizedParticle) { name = "GD_Mat_CurseBlackFlame" };
            matCurseBlack.SetFloat("_Shape", 6f); // NoisyPuff
            matCurseBlack.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            matCurseBlack.SetColor("_Tint", new Color(0.04f, 0.01f, 0.02f, 0.96f));
            matCurseBlack.SetColor("_SecondaryTint", new Color(0.62f, 0.02f, 0.10f, 0.92f));
            matCurseBlack.SetFloat("_Emission", 1.15f);
            matCurseBlack.SetFloat("_Softness", 0.45f);
            matCurseBlack.SetFloat("_Erosion", 0.82f);
            curseBlackFlamePs = CreateProceduralEmitter("PS_CurseBlackFlame", matCurseBlack, 480, -0.35f, ParticleSystemRenderMode.Billboard, 0, 0.75f, 1.35f, true);

            // 6. Blazing Scarlet-Crimson Curse Tongues (Additive high-energy red aura & embers)
            var matCurseRed = new Material(shStylizedParticle) { name = "GD_Mat_CurseRedFlame" };
            matCurseRed.SetFloat("_Shape", 6f);
            matCurseRed.SetFloat("_DstBlend", (float)BlendMode.One);
            matCurseRed.SetColor("_Tint", new Color(1.0f, 0.16f, 0.22f, 1f));
            matCurseRed.SetColor("_SecondaryTint", new Color(0.85f, 0.02f, 0.18f, 1f));
            matCurseRed.SetFloat("_Emission", 2.4f);
            matCurseRed.SetFloat("_Softness", 0.55f);
            matCurseRed.SetFloat("_Erosion", 0.76f);
            curseRedFlamePs = CreateProceduralEmitter("PS_CurseRedFlame", matCurseRed, 480, -0.45f, ParticleSystemRenderMode.Stretch, 0, 0.65f, 1.2f, true, 1.75f, 0.08f);

            // 7. Dejection Dark Thunderhead Cloud (GD_FoamAndPuff Mode 1: 3-tone FBM cartoon storm cloud!)
            var matGloomCloud = new Material(shFoamPuff) { name = "GD_Mat_GloomStormCloud" };
            matGloomCloud.SetFloat("_Mode", 1f);
            matGloomCloud.SetColor("_Core", new Color(0.28f, 0.26f, 0.36f, 1f));
            matGloomCloud.SetColor("_Body", new Color(0.14f, 0.12f, 0.22f, 1f));
            matGloomCloud.SetColor("_Rim", new Color(0.05f, 0.04f, 0.09f, 1f));
            matGloomCloud.SetFloat("_Opacity", 0.92f);
            gloomCloudPs = CreateProceduralEmitter("PS_GloomStormCloud", matGloomCloud, 180, 0f, ParticleSystemRenderMode.Billboard, 0, 0.75f, 1.18f, true);

            // 8. Pouring Rain Streaks (GD_StylizedParticle Shape 4: Stretch rain & speed lines)
            var matRain = new Material(shStylizedParticle) { name = "GD_Mat_GloomRain" };
            matRain.SetFloat("_Shape", 4f);
            matRain.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            matRain.SetColor("_Tint", new Color(0.76f, 0.88f, 1.0f, 0.88f));
            matRain.SetColor("_SecondaryTint", new Color(0.42f, 0.58f, 0.82f, 0.75f));
            matRain.SetFloat("_Emission", 1.3f);
            matRain.SetFloat("_StreakTaper", 0.7f);
            gloomRainPs = CreateProceduralEmitter("PS_GloomRain", matRain, 420, 0.65f, ParticleSystemRenderMode.Stretch, 0, 1.0f, 0.85f, true, 2.4f, 0.09f);

            // 9. High-Speed Power / Overcharge Rising Aura Streaks
            var matStreak = new Material(shStylizedParticle) { name = "GD_Mat_AuraStreaks" };
            matStreak.SetFloat("_Shape", 4f);
            matStreak.SetFloat("_DstBlend", (float)BlendMode.One);
            matStreak.SetColor("_Tint", Color.white);
            matStreak.SetColor("_SecondaryTint", new Color(1f, 0.85f, 0.45f, 1f));
            matStreak.SetFloat("_Emission", 2.35f);
            matStreak.SetFloat("_StreakTaper", 0.85f);
            auraStreakPs = CreateProceduralEmitter("PS_AuraStreaks", matStreak, 520, -0.25f, ParticleSystemRenderMode.Stretch, 0, 0.9f, 0.4f, true, 2.1f, 0.08f);

            // 10. Expanding Ground / Air Shockwave Rings
            var matRing = new Material(shStylizedParticle) { name = "GD_Mat_ShockRing" };
            matRing.SetFloat("_Shape", 5f);
            matRing.SetFloat("_DstBlend", (float)BlendMode.One);
            matRing.SetFloat("_RingWidth", 0.18f);
            matRing.SetFloat("_Emission", 2.2f);
            shockRingPs = CreateProceduralEmitter("PS_ShockRings", matRing, 96, 0f, ParticleSystemRenderMode.HorizontalBillboard, 0, 0.25f, 1.45f, true);
        }

        void BuildFlipbookEmitters()
        {
            heartPopPs      = CreateFlipbookEmitter("PS_HeartPop_4x4", LoadTex("fb_13_heart_pop_burst"), 4, 4, false, 1.2f, 140, -0.05f, 0, 0.85f, 1.3f);
            plumpHeartPs    = CreateFlipbookEmitter("PS_PlumpHeart", LoadTex("sp_06_plump_heart"), 1, 1, false, 1.15f, 180, -0.22f, MicroVfxLayer, 0.95f, 0.35f);
            coinFlashPs     = CreateFlipbookEmitter("PS_CoinFlash_4x4", LoadTex("fb_26_coin_clink_flash"), 4, 4, false, 1.28f, 180, 0.35f, MicroVfxLayer, 0.9f, 0.68f);
            shootingStarPs  = CreateFlipbookEmitter("PS_ShootingStar_4x4", LoadTex("fb_53_shooting_star_streak"), 4, 4, false, 1.32f, 140, 0.08f, MicroVfxLayer, 0.9f, 0.5f);
            electricRingPs  = CreateFlipbookEmitter("PS_ElectricRing_6x5", LoadTex("electric_ring_6x5"), 6, 5, true, 1.85f, 160, 0f, 0, 0.8f, 1.35f);
            explosionFlipPs = CreateFlipbookEmitter("PS_Explosion_6x5", LoadTex("explosion_6x5"), 6, 5, false, 1.25f, 64, -0.04f, 0, 0.8f, 1.35f);
            starExplosionPs = CreateFlipbookEmitter("PS_StarExplosion_6x5", LoadTex("star_explosion_6x5"), 6, 5, true, 1.65f, 96, 0f, 0, 0.75f, 1.35f);
            bigHitFlipPs      = CreateFlipbookEmitter("PS_BigHit_6x5", LoadTex("big_hit_6x5"), 6, 5, true, 1.55f, 72, 0f, 0, 0.78f, 1.28f);
            fireRingFlipPs    = CreateFlipbookEmitter("PS_FireRing_6x5", LoadTex("fire_ring_6x5"), 6, 5, true, 1.65f, 72, 0f, 0, 0.82f, 1.32f);
            impactWhiteFlipPs = CreateFlipbookEmitter("PS_ImpactWhite_6x4", LoadTex("impact_white_6x4"), 6, 4, true, 1.60f, 72, 0f, 0, 0.82f, 1.25f);

            // Stylized17 512px Studio Flipbooks
            s17FireballPs       = CreateFlipbookEmitter("PS_S17_Fireball3D_6x6", LoadTex("s17_fireball_3d_6x6"), 6, 6, false, 1.22f, 96, -0.04f, 0, 0.75f, 1.28f);
            s17GroundEruptionPs = CreateFlipbookEmitter("PS_S17_GroundEruption_7x7", LoadTex("s17_ground_eruption_7x7"), 7, 7, false, 1.22f, 48, 0f, 0, 0.85f, 1.18f);
            s17RocketBarragePs  = CreateFlipbookEmitter("PS_S17_RocketBarrage_8x7", LoadTex("s17_rocket_barrage_8x7"), 8, 7, false, 1.22f, 36, 0f, 0, 0.9f, 1.2f);
            s17TornadoPs        = CreateFlipbookEmitter("PS_S17_Tornado3D_7x7", LoadTex("s17_tornado_3d_7x7"), 7, 7, false, 1.16f, 48, 0f, 0, 0.82f, 1.25f);
            s17TornadoPurplePs  = CreateFlipbookEmitter("PS_S17_TornadoPurple_7x7", LoadTex("s17_tornado_purple_7x7"), 7, 7, false, 1.22f, 48, 0f, 0, 0.82f, 1.25f);
            s17OrbitOrbsPs      = CreateFlipbookEmitter("PS_S17_OrbitOrbs_7x6", LoadTex("s17_orbit_orbs_7x6"), 7, 6, false, 1.28f, 48, 0f, 0, 0.95f, 1.12f);
        }

        void BuildMeshPools()
        {
            Texture2D noiseSoft = LoadTex("noise_soft");

            waterBandSharedMat = new Material(shWaterBand) { name = "GD_Mat_SunlitWaterBand" };
            waterBandSharedMat.SetFloat("_Opacity", 0.62f);
            for (int i = 0; i < 14; i++)
            {
                var go = new GameObject("Pool_WaterBand_" + i);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = openCylinderMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = waterBandSharedMat;
                mr.localBounds = new Bounds(Vector3.up * .6f, new Vector3(6f, 1.6f, 6f));
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);
                waterBands.Add(new WaterBandSlot { go = go, tr = go.transform, mr = mr });
            }

            lightningSharedMat = new Material(shLightningBolt) { name = "GD_Mat_LightningBolt" };
            lightningSharedMat.SetFloat("_Emission", 3.1f);
            if (noiseSoft)
            {
                lightningSharedMat.SetTexture("_NoiseTex", noiseSoft);
                lightningSharedMat.SetFloat("_UseTexNoise", 1f);
            }
            for (int i = 0; i < 20; i++)
            {
                var go = new GameObject("Pool_LightningBolt_" + i);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = quadMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = lightningSharedMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);
                lightningBolts.Add(go.transform);
                lightningRenderers.Add(mr);
            }
        }

        void BuildWardDome()
        {
            wardRootGo = new GameObject("ArcaneWard_3DSphereDome");
            wardRootGo.transform.SetParent(root, false);

            Texture2D cellsTex = LoadTex("noise_cells") ?? LoadTex("noise_soft");
            var domeMat = new Material(shArcaneWardSphere) { name = "Mat_ArcaneWardSphere3D" };
            if (cellsTex) domeMat.SetTexture("_NoiseTex", cellsTex);
            domeMat.SetColor("_RimColor", new Color(1.0f, 0.42f, 0.92f, 1f));
            domeMat.SetColor("_LatticeColor", new Color(0.55f, 0.95f, 1.0f, 1f));
            domeMat.SetColor("_CoreColor", new Color(0.35f, 0.14f, 0.65f, 1f));
            domeMat.SetFloat("_Cells", 3.6f);

            var sphereGo = new GameObject("WardSphereShell");
            sphereGo.transform.SetParent(wardRootGo.transform, false);
            sphereGo.AddComponent<MeshFilter>().sharedMesh = sphereMesh;
            wardSphereMr = sphereGo.AddComponent<MeshRenderer>();
            wardSphereMr.sharedMaterial = domeMat;
            wardSphereMr.shadowCastingMode = ShadowCastingMode.Off;
            wardSphereMr.receiveShadows = false;
            wardSphereTr = sphereGo.transform;

            var bandMat = new Material(shLootGlowTube) { name = "Mat_WardGyroBand" };
            bandMat.SetFloat("_Mode", 0f);
            bandMat.SetColor("_PrimaryColor", new Color(1f, 0.85f, 1f, 1f));
            bandMat.SetColor("_SecondaryColor", new Color(0.45f, 0.88f, 1f, 1f));
            bandMat.SetFloat("_Emission", 2.8f);
            bandMat.SetFloat("_Streaks", 12f);
            bandMat.SetFloat("_Scroll", 1.8f);

            var bAGo = new GameObject("WardGyroBandA");
            bAGo.transform.SetParent(wardRootGo.transform, false);
            bAGo.AddComponent<MeshFilter>().sharedMesh = openCylinderMesh;
            wardBandAMr = bAGo.AddComponent<MeshRenderer>();
            wardBandAMr.sharedMaterial = bandMat;
            wardBandAMr.shadowCastingMode = ShadowCastingMode.Off;
            wardBandAMr.receiveShadows = false;
            wardBandATr = bAGo.transform;

            var bBGo = new GameObject("WardGyroBandB");
            bBGo.transform.SetParent(wardRootGo.transform, false);
            bBGo.AddComponent<MeshFilter>().sharedMesh = openCylinderMesh;
            wardBandBMr = bBGo.AddComponent<MeshRenderer>();
            wardBandBMr.sharedMaterial = bandMat;
            wardBandBMr.shadowCastingMode = ShadowCastingMode.Off;
            wardBandBMr.receiveShadows = false;
            wardBandBTr = bBGo.transform;

            Texture2D runeCircle = LoadTex("ns_10_botanical_rune_circle");
            var sigilMat = new Material(shFlipbook) { name = "Mat_WardFootSigil" };
            if (runeCircle) sigilMat.mainTexture = runeCircle;
            sigilMat.SetFloat("_DstBlend", (float)BlendMode.One);
            sigilMat.SetFloat("_Gain", 1.55f);

            var sigilGo = new GameObject("WardFootSigil");
            sigilGo.transform.SetParent(wardRootGo.transform, false);
            sigilGo.AddComponent<MeshFilter>().sharedMesh = quadMesh;
            wardSigilMr = sigilGo.AddComponent<MeshRenderer>();
            wardSigilMr.sharedMaterial = sigilMat;
            wardSigilMr.shadowCastingMode = ShadowCastingMode.Off;
            wardSigilMr.receiveShadows = false;
            wardSigilTr = sigilGo.transform;

            wardRootGo.SetActive(false);
        }

        public void TriggerWardImpactFlash(float boost = 1.35f)
        {
            wardFlashDecay = Mathf.Max(wardFlashDecay, boost);
        }

        public void SetMirrorShieldDome(bool active, Vector3 footWorldPos, Vector3 headTopWorldPos, int guardLayers, float showFade)
        {
            if (!wardRootGo) return;
            if (!active)
            {
                if (wardRootGo.activeSelf) wardRootGo.SetActive(false);
                return;
            }
            if (!wardRootGo.activeSelf) wardRootGo.SetActive(true);

            float t = Time.time;
            wardFlashDecay = Mathf.MoveTowards(wardFlashDecay, 0f, Time.deltaTime * 2.8f);

            // 直接基于世界空间脚底到头顶帽尖真实高度计算球心与半径，兼容竖屏 2.16x 缩放与药丸巨化，100% 完整包裹全身！
            float fullWorldH = Mathf.Max(1.85f, headTopWorldPos.y - footWorldPos.y);
            float breath = 1f + 0.025f * Mathf.Sin(t * 4.2f) + 0.04f * showFade;
            float layerGrow = 1f + Mathf.Min(0.14f, guardLayers * 0.02f);

            float radY  = fullWorldH * 0.62f * breath * layerGrow;
            float radXZ = fullWorldH * 0.45f * breath * layerGrow;

            Vector3 center = new Vector3(footWorldPos.x, footWorldPos.y + fullWorldH * 0.50f, footWorldPos.z);
            wardRootGo.transform.position = center;

            wardSphereTr.localPosition = Vector3.zero;
            wardSphereTr.localRotation = Quaternion.Euler(0f, t * 28f, 0f);
            wardSphereTr.localScale = new Vector3(radXZ, radY, radXZ);

            float opacity = Mathf.Clamp01(0.58f + 0.34f * showFade + Mathf.Min(0.16f, guardLayers * 0.03f));
            wardSphereMr.GetPropertyBlock(mpb);
            mpb.SetFloat("_Opacity", opacity);
            mpb.SetFloat("_Flash", wardFlashDecay + showFade * 0.55f);
            mpb.SetFloat("_Pulse", guardLayers * 0.37f);
            wardSphereMr.SetPropertyBlock(mpb);

            float bandRad = radXZ * 1.06f;
            float bandH = fullWorldH * 0.16f * (0.75f + 0.45f * showFade);
            wardBandATr.localPosition = Vector3.zero;
            wardBandATr.localRotation = Quaternion.Euler(24f, t * 125f, 18f);
            wardBandATr.localScale = new Vector3(bandRad, bandH, bandRad);

            wardBandBTr.localPosition = Vector3.zero;
            wardBandBTr.localRotation = Quaternion.Euler(-26f, -t * 108f + 90f, -20f);
            wardBandBTr.localScale = new Vector3(bandRad * 1.03f, bandH * 0.85f, bandRad * 1.03f);

            mpb.Clear();
            mpb.SetFloat("_Fade", Mathf.Clamp01(0.45f + 0.55f * showFade));
            wardBandAMr.SetPropertyBlock(mpb);
            wardBandBMr.SetPropertyBlock(mpb);

            wardSigilTr.position = footWorldPos + Vector3.up * 0.05f;
            wardSigilTr.rotation = Quaternion.Euler(90f, t * 65f, 0f);
            float sigilSize = radXZ * 2.15f;
            wardSigilTr.localScale = new Vector3(sigilSize, sigilSize, 1f);
        }

        // ------------------------------------------------------------------
        // Persistent Character Buff / Debuff Body Auras & Slapstick Storm
        // ------------------------------------------------------------------
        public void RollCloud(Vector3 center, float size)
        {
            if (!gloomCloudPs) return;
            gloomCloudPs.Emit(new ParticleSystem.EmitParams {
                position=center, velocity=new Vector3(.24f,-.06f,0), startSize=size,
                startLifetime=.95f, startColor=Color.white
            },1);
        }

        public void EmitDejectionStorm(Vector3 headPos, Vector3 footPos, float scale = 1f, bool isHost = false)
        {
            float s = Mathf.Max(0.85f, scale);
            // 乌云显著抬高至头顶垃圾展示位（+0.44m）正上方（主播 +1.52m / 钓友 +1.12m），确保破靴子/易拉罐悬在乌云下方淋雨、绝不藏进云里！
            float cloudLift = isHost ? 1.52f : 1.12f;
            Vector3 cloudCenter = headPos + Vector3.up * cloudLift;

            if (gloomCloudPs && Time.frameCount % 3 == 0)
            {
                Vector2 disk = Random.insideUnitCircle * (0.36f * s);
                var ep = new ParticleSystem.EmitParams
                {
                    position = cloudCenter + new Vector3(disk.x, Random.Range(-0.06f, 0.12f), disk.y),
                    velocity = new Vector3(Random.Range(-0.16f, 0.16f), Random.Range(-0.03f, 0.06f), Random.Range(-0.16f, 0.16f)),
                    startSize = Random.Range(0.64f, 0.94f) * s,
                    startLifetime = Random.Range(0.55f, 0.82f),
                    startColor = new Color(1f, 1f, 1f, 0.90f)
                };
                gloomCloudPs.Emit(ep, 1);
            }

            // 雨丝从高处乌云底端一路浇淋经过下方旋转的垃圾与垂头钓手
            if (gloomRainPs)
            {
                for (int i = 0; i < 2; i++)
                {
                    Vector2 disk = Random.insideUnitCircle * (0.40f * s);
                    var ep = new ParticleSystem.EmitParams
                    {
                        position = cloudCenter + new Vector3(disk.x, -0.14f, disk.y),
                        velocity = new Vector3(Random.Range(-0.12f, 0.12f), -Random.Range(4.4f, 6.2f), Random.Range(-0.12f, 0.12f)),
                        startSize = Random.Range(0.07f, 0.11f) * s,
                        startLifetime = Random.Range(0.32f, 0.46f),
                        startColor = new Color(0.78f, 0.90f, 1f, 0.88f)
                    };
                    gloomRainPs.Emit(ep, 1);
                }
            }

            if (Time.frameCount % 12 == 0)
                EmitRipple(footPos, new Color(0.55f, 0.72f, 0.95f, 0.8f), 0.92f * s, 0.52f);
        }

        public void EmitCharredBodySmoke(Vector3 footWorldPos, Vector3 headWorldPos)
        {
            // 十连炸黑冒烟：仅在头顶上方飘出轻薄半透明灰烟（绝不喷黑火遮挡身体或地面掉落物！）
            if (gloomCloudPs && Time.frameCount % 5 == 0)
            {
                Vector3 smokePos = headWorldPos + new Vector3(Random.Range(-0.16f, 0.16f), 0.08f, Random.Range(-0.16f, 0.16f));
                var ep = new ParticleSystem.EmitParams
                {
                    position = smokePos,
                    velocity = new Vector3(Random.Range(-0.20f, 0.20f), Random.Range(1.05f, 1.85f), Random.Range(-0.20f, 0.20f)),
                    startSize = Random.Range(0.22f, 0.38f),
                    startLifetime = Random.Range(0.65f, 1.05f),
                    startColor = new Color(0.30f, 0.28f, 0.30f, 0.52f)
                };
                gloomCloudPs.Emit(ep, 1);
            }
        }

        public void EmitCurseBodyAura(Vector3 footPos, float worldHeight, float stacks = 1f)
        {
            float hSpan = Mathf.Max(1.6f, worldHeight);
            float radBase = hSpan * 0.18f;
            int count = stacks >= 4f ? 2 : 1;

            for (int i = 0; i < count; i++)
            {
                float h = Random.Range(0.08f, 0.92f) * hSpan;
                float rad = (h > 0.75f * hSpan ? 0.65f : 1.0f) * radBase;
                float ang = Random.value * Mathf.PI * 2f;
                Vector3 pos = footPos + new Vector3(Mathf.Cos(ang) * rad, h, Mathf.Sin(ang) * rad);

                if (curseBlackFlamePs)
                {
                    var epB = new ParticleSystem.EmitParams
                    {
                        position = pos,
                        velocity = new Vector3(Mathf.Cos(ang) * 0.22f, Random.Range(0.75f, 1.65f), Mathf.Sin(ang) * 0.22f),
                        startSize = Random.Range(0.24f, 0.44f) * Mathf.Sqrt(hSpan * 0.5f),
                        startLifetime = Random.Range(0.32f, 0.54f),
                        startColor = new Color(1f, 1f, 1f, 0.90f)
                    };
                    curseBlackFlamePs.Emit(epB, 1);
                }

                if (curseRedFlamePs)
                {
                    var epR = new ParticleSystem.EmitParams
                    {
                        position = pos + Random.insideUnitSphere * 0.06f,
                        velocity = new Vector3(-Mathf.Sin(ang) * 0.6f, Random.Range(1.2f, 2.5f), Mathf.Cos(ang) * 0.6f),
                        startSize = Random.Range(0.16f, 0.32f) * Mathf.Sqrt(hSpan * 0.5f),
                        startLifetime = Random.Range(0.24f, 0.44f),
                        startColor = (i % 2 == 0) ? new Color(1f, 0.10f, 0.18f, 0.92f) : new Color(0.92f, 0.14f, 0.38f, 0.88f)
                    };
                    curseRedFlamePs.Emit(epR, 1);
                }
            }
        }

        public void EmitCurseWandTrail(Vector3 pos, Color c)
        {
            if (curseBlackFlamePs)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.08f,
                    velocity = Random.insideUnitSphere * 0.45f + Vector3.up * 0.4f,
                    startSize = Random.Range(0.38f, 0.66f),
                    startLifetime = Random.Range(0.32f, 0.52f),
                    startColor = Color.white
                };
                curseBlackFlamePs.Emit(ep, 1);
            }
            if (curseRedFlamePs)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos,
                    velocity = Random.insideUnitSphere * 0.9f + Vector3.up * 0.8f,
                    startSize = Random.Range(0.26f, 0.46f),
                    startLifetime = Random.Range(0.25f, 0.42f),
                    startColor = new Color(1f, 0.12f, 0.22f, 1f)
                };
                curseRedFlamePs.Emit(ep, 1);
            }
            EmitShootingStarTrail(pos, c);
        }

        public void EmitPowerBodyAura(Vector3 footPos, float bodyScale, int pillStacks)
        {
            float s = Mathf.Max(1f, bodyScale);
            int count = pillStacks >= 4 ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                float ang = Random.value * Mathf.PI * 2f;
                float rad = Random.Range(0.26f, 0.52f) * s;
                float h = Random.Range(0.12f, 1.65f) * s;
                Vector3 pos = footPos + new Vector3(Mathf.Cos(ang) * rad, h, Mathf.Sin(ang) * rad);

                if (auraStreakPs)
                {
                    var ep = new ParticleSystem.EmitParams
                    {
                        position = pos,
                        velocity = new Vector3(Mathf.Cos(ang) * 0.35f, Random.Range(2.4f, 4.8f) * Mathf.Sqrt(s), Mathf.Sin(ang) * 0.35f),
                        startSize = Random.Range(0.14f, 0.28f) * s,
                        startLifetime = Random.Range(0.24f, 0.42f),
                        startColor = (i % 2 == 0) ? new Color(1f, 0.82f, 0.22f, 0.95f) : new Color(1f, 0.52f, 0.12f, 0.9f)
                    };
                    auraStreakPs.Emit(ep, 1);
                }
            }

            if (Time.frameCount % 5 == 0)
                EmitStars(footPos + Vector3.up * (1.05f * s), new Color(1f, 0.88f, 0.32f), 2, 1.8f * s, 0.24f * s, 0.42f);

            if (shockRingPs && Time.frameCount % 16 == 0)
                EmitOne(shockRingPs, footPos + Vector3.up * 0.08f, 1.45f * s, 0.48f, new Color(1f, 0.78f, 0.22f, 0.85f));
        }

        public void EmitElectricBodyAura(int seatIdx, Vector3 footPos, float bodyScale)
        {
            float s = Mathf.Max(0.9f, bodyScale);
            float ang = Random.value * Mathf.PI * 2f;
            float h = Random.Range(0.25f, 1.65f) * s;
            Vector3 pos = footPos + new Vector3(Mathf.Cos(ang) * 0.34f * s, h, Mathf.Sin(ang) * 0.34f * s);

            if (auraStreakPs)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos,
                    velocity = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(2.8f, 5.6f), Random.Range(-1.4f, 1.4f)),
                    startSize = Random.Range(0.10f, 0.20f) * s,
                    startLifetime = Random.Range(0.16f, 0.28f),
                    startColor = (seatIdx + Time.frameCount) % 2 == 0
                        ? new Color(0.35f, 0.96f, 1f, 0.95f)
                        : new Color(1f, 0.92f, 0.38f, 0.95f)
                };
                auraStreakPs.Emit(ep, 1);
            }

            if (Time.frameCount % 9 == (seatIdx * 3) % 9)
                EmitOne(electricRingPs, footPos + Vector3.up * (0.95f * s), Random.Range(0.9f, 1.35f) * s, 0.28f, new Color(0.48f, 0.96f, 1f, 1f));

            // Use pooled bolts 10..19 for live crackling body arcs across accelerated anglers!
            int boltSlot = 10 + (seatIdx % 10);
            if (boltSlot >= 10 && boltSlot < lightningBolts.Count)
            {
                if ((Time.frameCount + seatIdx * 5) % 6 < 4)
                {
                    Vector3 a = footPos + new Vector3(Mathf.Cos(Time.time * 19f + seatIdx) * 0.32f, 0.32f, Mathf.Sin(Time.time * 17f + seatIdx) * 0.32f) * s;
                    Vector3 b = footPos + new Vector3(Mathf.Cos(Time.time * 23f + seatIdx + 2.1f) * 0.36f, 1.58f, Mathf.Sin(Time.time * 21f + seatIdx + 2.1f) * 0.36f) * s;
                    SetLightningBolt(boltSlot, a, b, 0.26f * s, 0.25f, new Color(0.42f, 0.95f, 1f, 1f));
                }
                else
                {
                    SetLightningBolt(boltSlot, footPos, footPos, 0f, 1f, Color.cyan);
                }
            }
        }

        public void HideBodyOverchargeBolts()
        {
            for (int i = 10; i < lightningBolts.Count; i++)
                if (lightningBolts[i] && lightningBolts[i].gameObject.activeSelf)
                    lightningBolts[i].gameObject.SetActive(false);
        }

        public void EmitBombFuseTrail(Vector3 pos, Color c)
        {
            // 纯净明亮的引信火花与爱心轨迹（去除黑色火焰，绝不遮挡掉落道具！）
            EmitHeartTrail(pos, c);
            if (Time.frameCount % 2 == 0)
                EmitOne(impactWhiteFlipPs, pos + Random.insideUnitSphere * 0.05f, Random.Range(0.42f, 0.68f), 0.22f, new Color(1f, 0.75f, 0.35f, 0.9f));
            EmitStars(pos, new Color(1f, 0.68f, 0.86f), 2, 1.9f, 0.18f, 0.30f);
        }

        public void EmitComicImpactBurst(Vector3 pos, Color tint, float scale = 1f)
        {
            // 多彩漫画风爆炸冲击（替换重复单调的黑色爆炸，透亮不遮挡模型！）
            EmitOne(bigHitFlipPs, pos + Vector3.up * (0.25f * scale), 1.95f * scale, 0.38f, tint);
            EmitOne(impactWhiteFlipPs, pos + Vector3.up * (0.28f * scale), 1.65f * scale, 0.30f, Color.Lerp(Color.white, tint, 0.45f));
            EmitOne(fireRingFlipPs, pos + Vector3.up * 0.12f, 2.25f * scale, 0.42f, tint);
            if (shockRingPs)
                EmitOne(shockRingPs, pos + Vector3.up * 0.08f, 2.6f * scale, 0.40f, tint);
            EmitStars(pos + Vector3.up * 0.2f, tint, 7, 2.2f * scale, 0.18f, 0.34f);
        }

        public void EmitSlapstickStompBurst(Vector3 footPos, float scale = 1f)
        {
            // 巨型蛤蟆踩扁成饼专用：金绿漫画冲击环 + 地面星芒扩散（零黑烟遮挡！）
            Color stompCol = new Color(0.55f, 1f, 0.42f, 0.95f);
            EmitOne(fireRingFlipPs, footPos + Vector3.up * 0.10f, 2.5f * scale, 0.38f, stompCol);
            EmitOne(impactWhiteFlipPs, footPos + Vector3.up * 0.18f, 1.85f * scale, 0.28f, new Color(1f, 0.92f, 0.38f, 0.95f));
            if (shockRingPs)
                EmitOne(shockRingPs, footPos + Vector3.up * 0.06f, 3.1f * scale, 0.42f, new Color(1f, 0.86f, 0.28f, 0.9f));
            EmitStars(footPos + Vector3.up * 0.15f, new Color(1f, 0.90f, 0.32f), 8, 2.8f, 0.18f, 0.32f);
        }

        public void EmitMegaExplosion(Vector3 pos, Color tint, float scale = 1f)
        {
            // 明亮通透的炸弹漫画礼花爆轰（抬高爆心、短寿命、零黑火，让地面掉落道具一目了然！）
            EmitOne(explosionFlipPs, pos + Vector3.up * (0.95f * scale), 2.6f * scale, 0.52f, Color.white);
            EmitOne(bigHitFlipPs, pos + Vector3.up * (0.85f * scale), 2.9f * scale, 0.42f, tint);
            EmitOne(fireRingFlipPs, pos + Vector3.up * 0.18f, 3.2f * scale, 0.46f, Color.Lerp(tint, new Color(1f, 0.82f, 0.28f), 0.45f));
            EmitOne(starExplosionPs, pos + Vector3.up * (1.05f * scale), 3.1f * scale, 0.50f, Color.Lerp(Color.white, tint, 0.35f));
            if (shockRingPs)
                EmitOne(shockRingPs, pos + Vector3.up * 0.10f, 4.2f * scale, 0.48f, tint);
        }

        public void EmitStarExplosion(Vector3 pos, Color tint, float size = 2.2f)
        {
            EmitOne(starExplosionPs, pos, size, 0.52f, tint);
            EmitStars(pos, tint, 10, 2.6f, 0.26f, 0.48f);
        }

        // ------------------------------------------------------------------
        // Pooled Spawner for the 15 OddJelly Multi-Emitter Spell Prefabs
        // ------------------------------------------------------------------
        GameObject AcquireSpellGo(string spellName, Vector3 pos, float uniformScale = 1f)
        {
            if (!spellPrefabs.TryGetValue(spellName, out var prefab)) return null;
            var stack = spellPools[spellName];
            GameObject go = null;
            while (stack.Count > 0 && go == null)
                go = stack.Pop();

            if (go == null)
            {
                go = Object.Instantiate(prefab, root);
                go.name = "PoolSpell_" + spellName;
            }
            go.transform.SetPositionAndRotation(pos, Quaternion.identity);
            go.transform.localScale = Vector3.one * uniformScale;
            go.SetActive(true);
            return go;
        }

        void TrackSpell(string key, GameObject go, MonoBehaviour comp, float duration)
        {
            activeSpells.Add(new ActiveSpell
            {
                key = key,
                go = go,
                comp = comp,
                recycleAt = Time.time + Mathf.Clamp(duration, 1.2f, 8.0f)
            });
        }

        public void SpawnStormBolt(Vector3 from, Vector3 to, float brightness = 0.92f)
        {
            var go = AcquireSpellGo("StormLightningBolt", to);
            if (!go) return;
            var fx = go.GetComponent<StormLightningBolt>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.brightness = brightness;
                fx.windUp = 0.05f;
                fx.Aim(from, to);
                fx.Play();
                TrackSpell("StormLightningBolt", go, fx, 2.2f);
            }
        }

        public void SpawnStormThunderclap(Vector3 pos, float radius = 4.2f, float brightness = 0.9f)
        {
            var go = AcquireSpellGo("StormThunderclap", pos);
            if (!go) return;
            var fx = go.GetComponent<StormThunderclap>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.brightness = brightness;
                fx.radius = radius;
                fx.Play();
                TrackSpell("StormThunderclap", go, fx, 3.0f);
            }
        }

        public void SpawnLakeThunderStrike(Vector3 skyFrom, Vector3 waterHitPos, float radius = 2.4f)
        {
            // The stage draws the cloud-to-water bolt and its branches.
            SpawnStormThunderclap(waterHitPos, radius, 0.92f);
            EmitOne(electricRingPs, waterHitPos + Vector3.up * 0.15f, radius * 0.85f, 0.36f, new Color(0.45f, 0.98f, 1f, 1f));
        }

        public void SpawnEmberFireball(Vector3 from, Vector3 to, float brightness = 0.92f)
        {
            var go = AcquireSpellGo("EmberFireball", to);
            if (!go) return;
            var fx = go.GetComponent<EmberFireball>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.brightness = brightness;
                fx.Aim(from, to);
                fx.Play();
                TrackSpell("EmberFireball", go, fx, 2.6f);
            }
        }

        public void SpawnEmberFireNova(Vector3 pos, float radius = 4.5f, float brightness = 0.92f)
        {
            var go = AcquireSpellGo("EmberFireNova", pos);
            if (!go) return;
            var fx = go.GetComponent<EmberFireNova>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.windUp = 0.06f;
                fx.radius = radius;
                fx.brightness = brightness;
                fx.Play();
                TrackSpell("EmberFireNova", go, fx, 2.8f);
            }
        }

        public void SpawnHolyNova(Vector3 pos, float radius = 3.2f, float brightness = 0.9f)
        {
            var go = AcquireSpellGo("HolyNova", pos);
            if (!go) return;
            var fx = go.GetComponent<HolyNova>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.radius = radius;
                fx.brightness = brightness;
                fx.Play();
                TrackSpell("HolyNova", go, fx, 2.8f);
            }
        }

        public void SpawnHolySmite(Vector3 pos, float radius = 1.2f, float brightness = 0.92f)
        {
            var go = AcquireSpellGo("HolySmite", pos);
            if (!go) return;
            var fx = go.GetComponent<HolySmite>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.radius = radius;
                fx.brightness = brightness;
                fx.Play();
                TrackSpell("HolySmite", go, fx, 2.6f);
            }
        }

        public void SpawnUnholyBolt(Vector3 from, Vector3 to, float brightness = 0.95f)
        {
            var go = AcquireSpellGo("UnholyBolt", to);
            if (!go) return;
            var fx = go.GetComponent<UnholyBolt>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.brightness = brightness;
                fx.Aim(from, to);
                fx.Play();
                TrackSpell("UnholyBolt", go, fx, 2.6f);
            }
        }

        public void SpawnUnholyBurst(Vector3 pos, float scale = 1.0f, float brightness = 0.95f)
        {
            var go = AcquireSpellGo("UnholyBurst", pos, 1f);
            if (!go) return;
            var fx = go.GetComponent<UnholyBurst>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.radius = Mathf.Max(0.45f, 3.2f * scale);
                fx.brightness = brightness;
                fx.Play();
                TrackSpell("UnholyBurst", go, fx, 2.8f);
            }
        }

        public void SpawnArcaneSurge(Vector3 pos, float scale = 1.0f, float brightness = 0.92f)
        {
            var go = AcquireSpellGo("ArcaneSurge", pos, 1f);
            if (!go) return;
            var fx = go.GetComponent<ArcaneSurge>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.radius = Mathf.Max(1.0f, 3.6f * scale);
                fx.brightness = brightness;
                fx.Play();
                TrackSpell("ArcaneSurge", go, fx, 2.8f);
            }
        }

        public void SpawnArcaneMissiles(Vector3 from, Vector3 to, float brightness = 0.95f)
        {
            var go = AcquireSpellGo("ArcaneMissiles", to);
            if (!go) return;
            var fx = go.GetComponent<ArcaneMissiles>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.brightness = brightness;
                fx.Aim(from, to);
                fx.Play();
                TrackSpell("ArcaneMissiles", go, fx, 2.8f);
            }
        }

        public void SpawnNatureSeedBarrage(Vector3 from, Vector3 to, float brightness = 0.92f)
        {
            var go = AcquireSpellGo("NatureSeedBarrage", to);
            if (!go) return;
            var fx = go.GetComponent<NatureSeedBarrage>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.brightness = brightness;
                fx.Aim(from, to);
                fx.Play();
                TrackSpell("NatureSeedBarrage", go, fx, 3.0f);
            }
        }

        public void SpawnNatureThornburst(Vector3 pos, float scale = 1.0f, float brightness = 0.92f)
        {
            var go = AcquireSpellGo("NatureThornburst", pos, 1f);
            if (!go) return;
            var fx = go.GetComponent<NatureThornburst>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.radius = Mathf.Max(0.8f, 3.2f * scale);
                fx.brightness = brightness;
                fx.Play();
                TrackSpell("NatureThornburst", go, fx, 2.8f);
            }
        }

        public void SpawnWinterFrostNova(Vector3 pos, float radius = 3.6f, float brightness = 0.9f)
        {
            var go = AcquireSpellGo("WinterFrostNova", pos);
            if (!go) return;
            var fx = go.GetComponent<WinterFrostNova>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.radius = radius;
                fx.brightness = brightness;
                fx.Play();
                TrackSpell("WinterFrostNova", go, fx, 2.8f);
            }
        }

        // ------------------------------------------------------------------
        // Stylized17 & Cozy Flipbook Helpers
        // ------------------------------------------------------------------
        static void EmitOne(ParticleSystem ps, Vector3 pos, float size, float life, Color tint)
        {
            if (!ps) return;
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                velocity = Vector3.zero,
                startSize = size,
                startLifetime = life,
                startColor = tint
            };
            ps.Emit(ep, 1);
        }

        public void EmitS17Fireball(Vector3 pos, float size = 2.6f, float life = 0.85f)
            => EmitOne(s17FireballPs, pos, size, life, Color.white);

        public void EmitS17GroundEruption(Vector3 pos, float size = 4.2f, float life = 1.25f)
            => EmitOne(s17GroundEruptionPs, pos + Vector3.up * (size * 0.32f), size, life, Color.white);

        public void EmitS17RocketBarrage(Vector3 pos, float size = 4.6f, float life = 1.4f)
            => EmitOne(s17RocketBarragePs, pos + Vector3.up * (size * 0.35f), size, life, Color.white);

        public void EmitS17Tornado(Vector3 pos, bool purple, float size = 2.9f, float life = 1.15f)
            => EmitOne(purple ? s17TornadoPurplePs : s17TornadoPs, pos + Vector3.up * (size * 0.35f), size, life, Color.white);

        public void EmitS17OrbitOrbs(Vector3 pos, float size = 2.6f, float life = 1.3f)
            => EmitOne(s17OrbitOrbsPs, pos + Vector3.up * 1.1f, size, life, Color.white);

        // ------------------------------------------------------------------
        // Water, Ripples, Foam, Lightning & Gift Particles
        // ------------------------------------------------------------------
        public void PlayWaterSfx(bool large, float volume)
        {
            // 旧版 VFX 自动轰水声已停用，统一由 LakeAudio 驱动真实 Pro Fishing Simulator 与本地分层音效。
        }

        public void EmitRipple(Vector3 pos, Color tint, float size, float lifetime)
        {
            if (!ripplePs) return;
            Color natural = Color.Lerp(new Color(0.88f, 1f, 0.98f, 0.88f), tint, 0.32f);
            var ep = new ParticleSystem.EmitParams
            {
                position = new Vector3(pos.x, 0.045f, pos.z),
                velocity = Vector3.zero,
                startSize = size,
                startLifetime = lifetime,
                startColor = natural
            };
            ripplePs.Emit(ep, 1);
        }

        public void EmitJetSpray(Vector3 pos, bool blue)
        {
            Color foamCol = blue ? new Color(0.55f, 0.96f, 1f, 0.92f) : new Color(0.98f, 1f, 1f, 0.90f);
            if (jetPs)
            {
                for (int i = 0; i < 2; i++)
                {
                    var ep = new ParticleSystem.EmitParams
                    {
                        position = pos + Random.insideUnitSphere * 0.22f,
                        velocity = new Vector3(Random.Range(-1.1f, 1.1f), Random.Range(4.2f, 8.2f), Random.Range(-1.1f, 1.1f)),
                        startColor = foamCol,
                        startSize = Random.Range(0.065f, 0.16f),
                        startLifetime = Random.Range(0.42f, 0.72f)
                    };
                    jetPs.Emit(ep, 1);
                }
            }
            if (Time.frameCount % 5 == 0)
                EmitRipple(pos, foamCol, 1.85f, 0.6f);
        }

        // A fast, tall splash breaks into two fans along the hull. The lower
        // sheet spreads more slowly and stays visible after the boat lifts.
        public void EmitBoatImpact(Vector3 pos, Vector3 normal)
        {
            Vector3 along = Vector3.Cross(Vector3.up, normal);
            Color foam = new Color(.92f, .99f, 1f);
            Color water = new Color(.49f, .87f, .98f);
            SpawnWaterCrown(pos, .32f, 1.55f, 2.35f, .64f, 10f, .58f, foam);
            SpawnWaterCrown(pos - normal * .32f, .55f, 2.48f, .95f, .42f, 13f, .89f, water);
            EmitRipple(pos, foam, 6.8f, 1.55f);
            EmitRipple(pos, water, 4.9f, .96f);

            if (!sprayPs) return;
            float gravity = Mathf.Max(.1f, -Physics.gravity.y);
            for (int i = 0; i < 56; i++)
            {
                Vector3 side = (i % 2 == 0) ? along : -along;
                float spread = Random.value;
                float up = Mathf.Lerp(6.65f, 2.65f, spread) * Random.Range(.82f, 1.07f);
                Vector3 outward = side * Mathf.Lerp(1.25f, 5.1f, spread)
                    - normal * Random.Range(-.5f, 2.2f);
                sprayPs.Emit(new ParticleSystem.EmitParams {
                    position = pos + side * Random.Range(.14f, .86f),
                    velocity = outward + Vector3.up * up,
                    startLifetime = 2f * up / gravity,
                    startSize = Random.Range(.07f, .17f),
                    startColor = Color.Lerp(foam, water, Random.value * .55f)
                }, 1);
            }
        }

        public void EmitWaterSplash(Vector3 pos, Color tint, int intensity, float volume)
        {
            Vector3 waterPos = new Vector3(pos.x, 0.045f, pos.z);
            bool isBig = intensity >= 52;
            bool isMedium = intensity >= 18;

            float scale = isBig ? Mathf.Clamp(intensity / 80f, 1f, 1.45f) : isMedium ? .55f : .31f;
            Color water = Color.Lerp(new Color(.76f, .92f, .95f), tint, .09f);
            EmitRipple(waterPos, water, 4.4f * scale, isBig ? 1.35f : .86f);
            if (isMedium)
                SpawnWaterCrown(waterPos, .18f * scale, 1.14f * scale, .74f * scale,
                    .52f, 7f, isBig ? .55f : .36f, water);

            // End each ballistic flight as the drop returns to the lake.
            int count = isBig ? 32 : isMedium ? 12 : 6;
            float phase = Random.value * 6.283185f;
            float speed = Mathf.Sqrt(scale);
            float gravity = Mathf.Max(.1f, -Physics.gravity.y);
            for (int i = 0; i < count; ++i)
            {
                float angle = phase + i * 2.39996f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                float up = Random.Range(1.3f, 4.1f) * speed;
                sprayPs.Emit(new ParticleSystem.EmitParams {
                    position = waterPos + dir * (.19f * scale),
                    velocity = dir * (Random.Range(.8f, 2.85f) * speed) + Vector3.up * up,
                    startLifetime = 2f * up / gravity,
                    startSize = Random.Range(.036f, .105f) * speed,
                    startColor = water
                }, 1);
            }
            if (isMedium) PlayWaterSfx(isBig, volume);
        }

        void ApplyWaterBand(WaterBandSlot wb, float age)
        {
            wb.mr.GetPropertyBlock(mpb);
            mpb.SetFloat("_ManualAge", age);
            mpb.SetFloat("_RadiusFrom", wb.rFrom);
            mpb.SetFloat("_RadiusTo", wb.rTo);
            mpb.SetFloat("_Height", wb.height);
            mpb.SetFloat("_Flare", wb.flare);
            mpb.SetFloat("_Fingers", wb.fingers);
            mpb.SetColor("_Core", wb.core);
            mpb.SetColor("_Body", wb.body);
            mpb.SetColor("_Rim", wb.rim);
            mpb.SetColor("_Shallow", wb.shallow);
            wb.mr.SetPropertyBlock(mpb);
        }

        public void SpawnWaterCrown(Vector3 pos, float rFrom, float rTo, float height, float flare, float fingers, float duration, Color tint)
        {
            WaterBandSlot slot = null;
            for (int i = 0; i < waterBands.Count; i++)
                if (!waterBands[i].active) { slot = waterBands[i]; break; }
            if (slot == null) slot = waterBands[0];

            slot.active = true;
            slot.startTime = Time.time;
            slot.duration = Mathf.Max(0.15f, duration);
            slot.rFrom = rFrom;
            slot.rTo = rTo;
            slot.height = height;
            slot.flare = flare;
            slot.fingers = fingers;
            slot.core = new Color(0.98f, 1f, 1f, 1f);
            slot.body = Color.Lerp(new Color(0.45f, 0.88f, 0.88f, 1f), tint, 0.28f);
            slot.rim = new Color(0.12f, 0.56f, 0.60f, 1f);
            slot.shallow = new Color(0.75f, 0.98f, 0.96f, 1f);

            slot.tr.position = new Vector3(pos.x, 0.03f, pos.z);
            slot.tr.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            slot.tr.localScale = Vector3.one;
            // Reset stale material properties before the first rendered frame.
            ApplyWaterBand(slot, 0f);
            if (!slot.go.activeSelf) slot.go.SetActive(true);
        }

        public void EmitStars(Vector3 pos, Color c, int count, float speed, float size, float life)
        {
            if (!starSparkPs) return;
            for (int i = 0; i < count; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.18f,
                    velocity = Random.insideUnitSphere * speed + Vector3.up * (speed * 0.38f),
                    startColor = c,
                    startSize = size * Random.Range(0.75f, 1.35f),
                    startLifetime = life * Random.Range(0.75f, 1.18f)
                };
                starSparkPs.Emit(ep, 1);
            }
        }

        public void EmitHeartTrail(Vector3 pos, Color c)
        {
            if (!plumpHeartPs) return;
            var ep = new ParticleSystem.EmitParams
            {
                position = pos + Random.insideUnitSphere * 0.12f,
                velocity = Vector3.up * Random.Range(0.45f, 1.05f) + Random.insideUnitSphere * 0.38f,
                startColor = Color.white,
                startSize = Random.Range(0.28f, 0.48f),
                startLifetime = Random.Range(0.45f, 0.75f)
            };
            plumpHeartPs.Emit(ep, 1);
        }

        public void EmitHeartPopBurst(Vector3 pos, Color c, float size = 1.85f)
        {
            EmitOne(heartPopPs, pos, size, 0.58f, Color.white);
            EmitOne(starExplosionPs, pos, size * 0.9f, 0.48f, c);
            EmitStars(pos, c, 12, 2.4f, 0.28f, 0.52f);
        }

        public void EmitShootingStarTrail(Vector3 pos, Color c)
        {
            EmitOne(shootingStarPs, pos + Random.insideUnitSphere * 0.08f, Random.Range(0.48f, 0.78f), 0.38f, Color.white);
        }

        public void EmitCoinBurst(Vector3 pos, int count)
        {
            if (!coinFlashPs) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 vel = Random.insideUnitSphere * 2.2f;
                vel.y = Mathf.Abs(vel.y) + 1.45f;
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.20f,
                    velocity = vel,
                    startColor = Color.white,
                    startSize = Random.Range(0.38f, 0.64f),
                    startLifetime = Random.Range(0.52f, 0.88f)
                };
                coinFlashPs.Emit(ep, 1);
            }
            EmitStars(pos, new Color(1f, 0.88f, 0.32f), Mathf.Max(3, count / 2), 2.2f, 0.24f, 0.45f);
        }

        public void EmitElectricShockOnSeat(Vector3 pos, Color c)
        {
            EmitOne(electricRingPs, pos, Random.Range(1.1f, 1.55f), 0.34f, c);
            EmitStars(pos, new Color(0.5f, 0.98f, 1f), 4, 2.4f, 0.22f, 0.35f);
        }

        public void SetLightningBolt(int index, Vector3 from, Vector3 to, float width, float age, Color glowCol)
        {
            if (index < 0 || index >= lightningBolts.Count) return;
            Vector3 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 0.05f)
            {
                if (lightningBolts[index].gameObject.activeSelf) lightningBolts[index].gameObject.SetActive(false);
                return;
            }
            var tr = lightningBolts[index];
            if (!tr.gameObject.activeSelf) tr.gameObject.SetActive(true);
            tr.position = (from + to) * 0.5f;
            tr.up = delta / dist;
            tr.localScale = new Vector3(width, dist, 1f);

            var mr = lightningRenderers[index];
            mr.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", glowCol);
            mpb.SetFloat("_Seed", index * 3.71f + Mathf.Floor(Time.time * 18f) * 0.73f);
            mpb.SetFloat("_Age", Mathf.Clamp01(age));
            mr.SetPropertyBlock(mpb);
        }

        public void HideStormBolts()
        {
            for (int i = 0; i < 10 && i < lightningBolts.Count; i++)
                if (lightningBolts[i] && lightningBolts[i].gameObject.activeSelf)
                    lightningBolts[i].gameObject.SetActive(false);
        }

        public void HideAllBolts()
        {
            for (int i = 0; i < lightningBolts.Count; i++)
                if (lightningBolts[i] && lightningBolts[i].gameObject.activeSelf)
                    lightningBolts[i].gameObject.SetActive(false);
        }

        public void ClearAll()
        {
            foreach (var ps in new[]
            {
                ripplePs, sprayPs, jetPs, starSparkPs,
                curseBlackFlamePs, curseRedFlamePs, gloomCloudPs, gloomRainPs, auraStreakPs, shockRingPs,
                heartPopPs, plumpHeartPs, coinFlashPs, shootingStarPs, electricRingPs,
                explosionFlipPs, starExplosionPs,
                bigHitFlipPs, fireRingFlipPs, impactWhiteFlipPs,
                s17FireballPs, s17GroundEruptionPs, s17RocketBarragePs,
                s17TornadoPs, s17TornadoPurplePs, s17OrbitOrbsPs
            })
            {
                if (ps) ps.Clear();
            }

            foreach (var wb in waterBands)
            {
                wb.active = false;
                if (wb.go && wb.go.activeSelf) wb.go.SetActive(false);
            }
            HideAllBolts();
            if (wardRootGo) wardRootGo.SetActive(false);

            for (int i = activeSpells.Count - 1; i >= 0; i--)
            {
                var a = activeSpells[i];
                if (a.go)
                {
                    a.go.SetActive(false);
                    if (spellPools.TryGetValue(a.key, out var st)) st.Push(a.go);
                }
            }
            activeSpells.Clear();
        }

        public void Step(float now)
        {
            float uTime = Time.time;
            for (int i = activeSpells.Count - 1; i >= 0; i--)
            {
                var a = activeSpells[i];
                if (!a.go)
                {
                    activeSpells.RemoveAt(i);
                    continue;
                }
                if (uTime >= a.recycleAt)
                {
                    a.go.SetActive(false);
                    if (spellPools.TryGetValue(a.key, out var st)) st.Push(a.go);
                    activeSpells.RemoveAt(i);
                }
            }

            for (int i = 0; i < waterBands.Count; i++)
            {
                var wb = waterBands[i];
                if (!wb.active) continue;
                float age = (uTime - wb.startTime) / wb.duration;
                if (age >= 1f)
                {
                    wb.active = false;
                    wb.go.SetActive(false);
                    continue;
                }
                ApplyWaterBand(wb, age);
            }
        }
    }
}
