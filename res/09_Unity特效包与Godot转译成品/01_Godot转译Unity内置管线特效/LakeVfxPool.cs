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
    /// <summary>
    /// High-craft pooled VFX manager combining:
    /// 1) 15 multi-emitter Built-in spell prefabs (OddJelly 7 Light Schools)
    /// 2) Stylized17 & Cozy straight-alpha flipbooks on standard Shuriken vertex streams (VFX_Flipbook.shader)
    /// 3) Godot-translated sunlit jade-white water ripples, popping foam, 3D water crowns, and forked lightning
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
        readonly List<ActiveSpell> activeSpells = new List<ActiveSpell>(32);

        // Meshes & Shaders
        Mesh openCylinderMesh;
        Mesh quadMesh;

        Shader shFlipbook;
        Shader shRippleSplash;
        Shader shWaterBand;
        Shader shFoamPuff;
        Shader shLightningBolt;
        Shader shStylizedParticle;

        AudioClip sfxWater1, sfxWater2, sfxTidal;
        float lastWaterSfxTime = -10f;

        // Godot procedural emitters (Custom Vertex Streams: UV.xy, AgePercent.z, StableRandomX.w, NO TextureSheetAnimation)
        ParticleSystem ripplePs;
        ParticleSystem splashSheetPs;
        ParticleSystem foamPs;
        ParticleSystem starSparkPs;

        // Flipbook emitters (Standard Shuriken default streams + TextureSheetAnimation, Straight-Alpha or Additive)
        ParticleSystem heartPopPs;
        ParticleSystem plumpHeartPs;
        ParticleSystem coinFlashPs;
        ParticleSystem shootingStarPs;
        ParticleSystem electricRingPs;

        ParticleSystem s17FireballPs;
        ParticleSystem s17GroundEruptionPs;
        ParticleSystem s17RocketBarragePs;
        ParticleSystem s17TornadoPs;
        ParticleSystem s17TornadoPurplePs;
        ParticleSystem s17OrbitOrbsPs;

        // Pooled 3D Water Crowns & Forked Lightning Bolts
        readonly List<WaterBandSlot> waterBands = new List<WaterBandSlot>(10);
        Material waterBandSharedMat;

        readonly List<Transform> lightningBolts = new List<Transform>(10);
        readonly List<MeshRenderer> lightningRenderers = new List<MeshRenderer>(10);
        Material lightningSharedMat;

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

        ParticleSystem CreateProceduralEmitter(
            string name, Material mat, int maxParticles, float gravity,
            bool horizontal, int layer, float sizeStart = 1f, float sizeEnd = 1f, bool alphaFade = false)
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
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
            }

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            psr.renderMode = horizontal ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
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
            // Keep default Unity Shuriken vertex streams so TextureSheetAnimation UV works 100% natively!
            ps.Play();
            return ps;
        }

        void BuildProceduralEmitters()
        {
            // 1. Delicate sunlit jade-white water ripple rings (zero inner cyan disc!)
            var matRipple = new Material(shRippleSplash) { name = "GD_Mat_SunlitRipple" };
            matRipple.SetFloat("_Mode", 0f);
            matRipple.SetFloat("_Ticks", 6f);
            matRipple.SetFloat("_Thickness", 0.13f);
            matRipple.SetFloat("_Pop", 0.2f);
            matRipple.SetColor("_Shallow", new Color(0.35f, 0.86f, 0.86f, 0f));
            ripplePs = CreateProceduralEmitter("PS_SunlitRipples", matRipple, 256, 0f, true, 0);

            // 2. Upright translucent sunlit water splash burst
            var matSplash = new Material(shRippleSplash) { name = "GD_Mat_SunlitSplash" };
            matSplash.SetFloat("_Mode", 1f);
            matSplash.SetFloat("_Fingers", 8f);
            matSplash.SetColor("_Core", new Color(1f, 1f, 1f, 0.85f));
            splashSheetPs = CreateProceduralEmitter("PS_SunlitSplashSheet", matSplash, 96, 0f, false, 0, 0.65f, 1.1f);

            // 3. Translucent popping 7-bubble water foam
            var matFoam = new Material(shFoamPuff) { name = "GD_Mat_SunlitFoam" };
            matFoam.SetFloat("_Mode", 0f);
            matFoam.SetFloat("_Opacity", 0.58f);
            foamPs = CreateProceduralEmitter("PS_SunlitFoam", matFoam, 220, 0.12f, false, MicroVfxLayer, 0.5f, 1.0f);

            // 4. Crisp 4-point star sparkles
            var matStar = new Material(shStylizedParticle) { name = "GD_Mat_FourPointStar" };
            matStar.SetFloat("_Shape", 2f);
            matStar.SetFloat("_DstBlend", (float)BlendMode.One);
            matStar.SetFloat("_Emission", 1.55f);
            starSparkPs = CreateProceduralEmitter("PS_FourPointStars", matStar, 320, 0.15f, false, MicroVfxLayer, 1.0f, 0.2f, true);
        }

        void BuildFlipbookEmitters()
        {
            // Cozy & Brackeys flipbooks (Straight-Alpha except electric_ring)
            heartPopPs     = CreateFlipbookEmitter("PS_HeartPop_4x4", LoadTex("fb_13_heart_pop_burst"), 4, 4, false, 1.12f, 96, -0.05f, 0, 0.85f, 1.2f);
            plumpHeartPs   = CreateFlipbookEmitter("PS_PlumpHeart", LoadTex("sp_06_plump_heart"), 1, 1, false, 1.08f, 128, -0.18f, MicroVfxLayer, 0.9f, 0.35f);
            coinFlashPs    = CreateFlipbookEmitter("PS_CoinFlash_4x4", LoadTex("fb_26_coin_clink_flash"), 4, 4, false, 1.2f, 128, 0.35f, MicroVfxLayer, 0.85f, 0.65f);
            shootingStarPs = CreateFlipbookEmitter("PS_ShootingStar_4x4", LoadTex("fb_53_shooting_star_streak"), 4, 4, false, 1.25f, 96, 0.08f, MicroVfxLayer, 0.85f, 0.5f);
            electricRingPs = CreateFlipbookEmitter("PS_ElectricRing_6x5", LoadTex("electric_ring_6x5"), 6, 5, true, 1.6f, 64, 0f, 0, 0.75f, 1.25f);

            // Stylized17 512px Studio Flipbooks (Straight-Alpha -> rich fire/smoke/purple/vortex in daylight!)
            s17FireballPs       = CreateFlipbookEmitter("PS_S17_Fireball3D_6x6", LoadTex("s17_fireball_3d_6x6"), 6, 6, false, 1.15f, 64, -0.04f, 0, 0.75f, 1.2f);
            s17GroundEruptionPs = CreateFlipbookEmitter("PS_S17_GroundEruption_7x7", LoadTex("s17_ground_eruption_7x7"), 7, 7, false, 1.15f, 32, 0f, 0, 0.85f, 1.1f);
            s17RocketBarragePs  = CreateFlipbookEmitter("PS_S17_RocketBarrage_8x7", LoadTex("s17_rocket_barrage_8x7"), 8, 7, false, 1.15f, 24, 0f, 0, 0.9f, 1.15f);
            s17TornadoPs        = CreateFlipbookEmitter("PS_S17_Tornado3D_7x7", LoadTex("s17_tornado_3d_7x7"), 7, 7, false, 1.1f, 32, 0f, 0, 0.8f, 1.2f);
            s17TornadoPurplePs  = CreateFlipbookEmitter("PS_S17_TornadoPurple_7x7", LoadTex("s17_tornado_purple_7x7"), 7, 7, false, 1.15f, 32, 0f, 0, 0.8f, 1.2f);
            s17OrbitOrbsPs      = CreateFlipbookEmitter("PS_S17_OrbitOrbs_7x6", LoadTex("s17_orbit_orbs_7x6"), 7, 6, false, 1.2f, 32, 0f, 0, 0.95f, 1.05f);
        }

        void BuildMeshPools()
        {
            Texture2D noiseSoft = LoadTex("noise_soft");

            waterBandSharedMat = new Material(shWaterBand) { name = "GD_Mat_SunlitWaterBand" };
            waterBandSharedMat.SetFloat("_Opacity", 0.54f);
            for (int i = 0; i < 10; i++)
            {
                var go = new GameObject("Pool_WaterBand_" + i);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = openCylinderMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = waterBandSharedMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);
                waterBands.Add(new WaterBandSlot { go = go, tr = go.transform, mr = mr });
            }

            lightningSharedMat = new Material(shLightningBolt) { name = "GD_Mat_LightningBolt" };
            lightningSharedMat.SetFloat("_Emission", 2.8f);
            if (noiseSoft)
            {
                lightningSharedMat.SetTexture("_NoiseTex", noiseSoft);
                lightningSharedMat.SetFloat("_UseTexNoise", 1f);
            }
            for (int i = 0; i < 10; i++)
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

        public void SpawnStormBolt(Vector3 from, Vector3 to, float brightness = 0.9f)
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
                fx.windUp = 0.06f;
                fx.Aim(from, to);
                fx.Play();
                TrackSpell("StormLightningBolt", go, fx, 2.2f);
            }
        }

        public void SpawnStormThunderclap(Vector3 pos, float radius = 4.2f, float brightness = 0.85f)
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

        public void SpawnEmberFireball(Vector3 from, Vector3 to, float brightness = 0.9f)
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

        public void SpawnEmberFireNova(Vector3 pos, float radius = 4.5f, float brightness = 0.88f)
        {
            var go = AcquireSpellGo("EmberFireNova", pos);
            if (!go) return;
            var fx = go.GetComponent<EmberFireNova>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.windUp = 0.08f;
                fx.radius = radius;
                fx.brightness = brightness;
                fx.Play();
                TrackSpell("EmberFireNova", go, fx, 2.8f);
            }
        }

        public void SpawnHolyNova(Vector3 pos, float radius = 3.2f, float brightness = 0.85f)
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

        public void SpawnHolySmite(Vector3 pos, float radius = 1.2f, float brightness = 0.88f)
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

        public void SpawnUnholyBolt(Vector3 from, Vector3 to, float brightness = 0.9f)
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

        public void SpawnUnholyBurst(Vector3 pos, float scale = 1.0f, float brightness = 0.9f)
        {
            var go = AcquireSpellGo("UnholyBurst", pos, scale);
            if (!go) return;
            var fx = go.GetComponent<UnholyBurst>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.brightness = brightness;
                fx.Play();
                TrackSpell("UnholyBurst", go, fx, 2.8f);
            }
        }

        public void SpawnArcaneSurge(Vector3 pos, float scale = 1.0f, float brightness = 0.88f)
        {
            var go = AcquireSpellGo("ArcaneSurge", pos, scale);
            if (!go) return;
            var fx = go.GetComponent<ArcaneSurge>();
            if (fx)
            {
                fx.destroyWhenDone = false;
                fx.autoplay = false;
                fx.looping = false;
                fx.brightness = brightness;
                fx.Play();
                TrackSpell("ArcaneSurge", go, fx, 2.8f);
            }
        }

        public void SpawnArcaneMissiles(Vector3 from, Vector3 to, float brightness = 0.92f)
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

        public void SpawnNatureSeedBarrage(Vector3 from, Vector3 to, float brightness = 0.9f)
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

        public void SpawnWinterFrostNova(Vector3 pos, float radius = 3.6f, float brightness = 0.85f)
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

        public void EmitS17Fireball(Vector3 pos, float size = 2.4f, float life = 0.85f)
            => EmitOne(s17FireballPs, pos, size, life, Color.white);

        public void EmitS17GroundEruption(Vector3 pos, float size = 3.8f, float life = 1.25f)
            => EmitOne(s17GroundEruptionPs, pos + Vector3.up * (size * 0.32f), size, life, Color.white);

        public void EmitS17RocketBarrage(Vector3 pos, float size = 4.2f, float life = 1.4f)
            => EmitOne(s17RocketBarragePs, pos + Vector3.up * (size * 0.35f), size, life, Color.white);

        public void EmitS17Tornado(Vector3 pos, bool purple, float size = 2.6f, float life = 1.15f)
            => EmitOne(purple ? s17TornadoPurplePs : s17TornadoPs, pos + Vector3.up * (size * 0.35f), size, life, Color.white);

        public void EmitS17OrbitOrbs(Vector3 pos, float size = 2.4f, float life = 1.3f)
            => EmitOne(s17OrbitOrbsPs, pos + Vector3.up * 1.1f, size, life, Color.white);

        // ------------------------------------------------------------------
        // Water, Ripples, Foam, Lightning & Gift Particles
        // ------------------------------------------------------------------
        public void PlayWaterSfx(bool large, float volume)
        {
            if (!sfxSource || volume <= 0.01f || Time.time - lastWaterSfxTime < 0.16f) return;
            AudioClip clip = large ? (sfxTidal ?? sfxWater1) : (Random.value > 0.5f ? sfxWater1 : sfxWater2);
            if (clip)
            {
                lastWaterSfxTime = Time.time;
                sfxSource.PlayOneShot(clip, volume * (large ? 0.45f : 0.22f));
            }
        }

        public void EmitRipple(Vector3 pos, Color tint, float size, float lifetime)
        {
            if (!ripplePs) return;
            Color natural = Color.Lerp(new Color(0.88f, 1f, 0.98f, 0.85f), tint, 0.28f);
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
            Color foamCol = blue ? new Color(0.65f, 0.96f, 1f, 0.85f) : new Color(0.96f, 1f, 1f, 0.82f);
            if (foamPs)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.16f,
                    velocity = new Vector3(Random.Range(-0.85f, 0.85f), Random.Range(3.4f, 6.2f), Random.Range(-0.85f, 0.85f)),
                    startColor = foamCol,
                    startSize = Random.Range(0.28f, 0.54f),
                    startLifetime = Random.Range(0.38f, 0.65f)
                };
                foamPs.Emit(ep, 1);
            }
            if (Time.frameCount % 6 == 0)
                EmitRipple(pos, foamCol, 1.35f, 0.55f);
        }

        public void EmitWaterSplash(Vector3 pos, Color tint, int intensity, float volume)
        {
            Vector3 waterPos = new Vector3(pos.x, 0.045f, pos.z);
            bool isBig = intensity >= 60;
            bool isMedium = intensity >= 24;

            float ringSize = isBig ? 3.2f : isMedium ? 1.75f : (intensity <= 10 ? 0.82f : 1.18f);
            EmitRipple(waterPos, tint, ringSize, isBig ? 1.05f : 0.78f);
            if (isMedium)
                EmitRipple(waterPos, Color.white, ringSize * 0.58f, 0.48f);

            int foamCount = isBig ? 8 : isMedium ? 4 : 1;
            for (int i = 0; i < foamCount; i++)
            {
                Vector2 rnd = Random.insideUnitCircle * (isBig ? 0.75f : 0.25f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = waterPos + new Vector3(rnd.x, 0.05f, rnd.y),
                    velocity = new Vector3(rnd.x * 1.2f, Random.Range(0.25f, 0.8f), rnd.y * 1.2f),
                    startSize = Random.Range(0.24f, isBig ? 0.58f : 0.38f),
                    startLifetime = Random.Range(0.38f, 0.72f),
                    startColor = new Color(1f, 1f, 1f, 0.8f)
                };
                foamPs.Emit(ep, 1);
            }

            if (isMedium)
            {
                EmitOne(splashSheetPs, waterPos + Vector3.up * 0.2f, isBig ? 2.1f : 1.15f, isBig ? 0.45f : 0.34f,
                    new Color(1f, 1f, 1f, 0.82f));

                SpawnWaterCrown(
                    waterPos,
                    isBig ? 0.28f : 0.14f,
                    isBig ? 1.35f : 0.52f,
                    isBig ? 1.05f : 0.48f,
                    isBig ? 0.55f : 0.42f,
                    isBig ? 9f : 7f,
                    isBig ? 0.52f : 0.38f,
                    tint);

                PlayWaterSfx(isBig, volume);
            }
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
            slot.body = Color.Lerp(new Color(0.45f, 0.88f, 0.88f, 1f), tint, 0.25f);
            slot.rim = new Color(0.12f, 0.56f, 0.60f, 1f);
            slot.shallow = new Color(0.75f, 0.98f, 0.96f, 1f);

            slot.tr.position = new Vector3(pos.x, 0.03f, pos.z);
            slot.tr.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            slot.tr.localScale = Vector3.one;
            if (!slot.go.activeSelf) slot.go.SetActive(true);
        }

        public void EmitStars(Vector3 pos, Color c, int count, float speed, float size, float life)
        {
            if (!starSparkPs) return;
            for (int i = 0; i < count; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.16f,
                    velocity = Random.insideUnitSphere * speed + Vector3.up * (speed * 0.35f),
                    startColor = c,
                    startSize = size * Random.Range(0.7f, 1.25f),
                    startLifetime = life * Random.Range(0.75f, 1.15f)
                };
                starSparkPs.Emit(ep, 1);
            }
        }

        public void EmitHeartTrail(Vector3 pos, Color c)
        {
            if (!plumpHeartPs) return;
            var ep = new ParticleSystem.EmitParams
            {
                position = pos + Random.insideUnitSphere * 0.1f,
                velocity = Vector3.up * Random.Range(0.35f, 0.85f) + Random.insideUnitSphere * 0.3f,
                startColor = Color.white,
                startSize = Random.Range(0.22f, 0.38f),
                startLifetime = Random.Range(0.42f, 0.7f)
            };
            plumpHeartPs.Emit(ep, 1);
        }

        public void EmitHeartPopBurst(Vector3 pos, Color c, float size = 1.55f)
        {
            EmitOne(heartPopPs, pos, size, 0.55f, Color.white);
            EmitStars(pos, c, 8, 2.0f, 0.24f, 0.48f);
        }

        public void EmitShootingStarTrail(Vector3 pos, Color c)
        {
            EmitOne(shootingStarPs, pos + Random.insideUnitSphere * 0.08f, Random.Range(0.42f, 0.68f), 0.36f, Color.white);
        }

        public void EmitCoinBurst(Vector3 pos, int count)
        {
            if (!coinFlashPs) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 vel = Random.insideUnitSphere * 1.9f;
                vel.y = Mathf.Abs(vel.y) + 1.2f;
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.18f,
                    velocity = vel,
                    startColor = Color.white,
                    startSize = Random.Range(0.34f, 0.56f),
                    startLifetime = Random.Range(0.5f, 0.85f)
                };
                coinFlashPs.Emit(ep, 1);
            }
        }

        public void EmitElectricShockOnSeat(Vector3 pos, Color c)
        {
            EmitOne(electricRingPs, pos, Random.Range(0.95f, 1.35f), 0.32f, c);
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
            mpb.SetFloat("_Seed", index * 3.71f);
            mpb.SetFloat("_Age", Mathf.Clamp01(age));
            mr.SetPropertyBlock(mpb);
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
                ripplePs, splashSheetPs, foamPs, starSparkPs,
                heartPopPs, plumpHeartPs, coinFlashPs, shootingStarPs, electricRingPs,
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
            // 1. Recycle finished OddJelly multi-emitter spell instances back to pool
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

            // 2. Advance pooled 3D water crowns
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
        }
    }
}
