// ABYSSAL — Deep-Sea Atmosphere Shaders for Unity 6 URP
// One-click demo scene + presets. Menu: Tools > Abyssal
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Abyssal.Editor
{
    public static class AbyssalDemoBuilder
    {
        const string Root = "Assets/Abyssal/Demo";
        const string MatDir = Root + "/Materials";
        const string PresetDir = Root + "/Presets";

        // ------------------------------------------------------------------
        // Presets (also documented in README.md)
        // ------------------------------------------------------------------
        struct Preset
        {
            public string name;
            public Color absorption; public float density;
            public Color shallow, deep; public float depthRange;
            public Color sun; public float sunGlow;
            public Color shaft; public float shaftIntensity;
            public Vector3 sunDir;
        }

        static readonly Preset[] Presets =
        {
            new Preset { name = "Twilight Zone",  absorption = new Color(0.65f, 0.20f, 0.12f), density = 0.13f,
                shallow = new Color(0.02f, 0.14f, 0.25f), deep = new Color(0.002f, 0.012f, 0.035f), depthRange = 30f,
                sun = new Color(0.55f, 0.85f, 0.95f), sunGlow = 0.45f, shaft = new Color(0.30f, 0.62f, 0.72f), shaftIntensity = 0.6f,
                sunDir = new Vector3(0.15f, 1f, 0.55f) },
            new Preset { name = "Caustic Reef",   absorption = new Color(0.45f, 0.12f, 0.09f), density = 0.07f,
                shallow = new Color(0.03f, 0.22f, 0.30f), deep = new Color(0.004f, 0.04f, 0.08f), depthRange = 40f,
                sun = new Color(0.50f, 0.72f, 0.68f), sunGlow = 0.5f, shaft = new Color(0.35f, 0.70f, 0.75f), shaftIntensity = 0.55f,
                sunDir = new Vector3(0.35f, 1f, 0.3f) },
            new Preset { name = "Midnight Abyss", absorption = new Color(0.70f, 0.25f, 0.14f), density = 0.13f,
                shallow = new Color(0.002f, 0.016f, 0.04f), deep = new Color(0f, 0.002f, 0.008f), depthRange = 30f,
                sun = new Color(0.12f, 0.25f, 0.35f), sunGlow = 0.25f, shaft = new Color(0.05f, 0.14f, 0.20f), shaftIntensity = 0.35f,
                sunDir = new Vector3(0.15f, 1f, 0.55f) },
            new Preset { name = "Kelp Shallows",  absorption = new Color(0.50f, 0.13f, 0.16f), density = 0.085f,
                shallow = new Color(0.10f, 0.38f, 0.30f), deep = new Color(0.01f, 0.06f, 0.06f), depthRange = 30f,
                sun = new Color(0.85f, 1.0f, 0.70f), sunGlow = 0.6f, shaft = new Color(0.35f, 0.65f, 0.45f), shaftIntensity = 0.6f,
                sunDir = new Vector3(-0.3f, 1f, 0.6f) },
        };

        [MenuItem("Tools/Abyssal/Create Volume Presets", priority = 1)]
        public static void CreatePresets()
        {
            EnsureFolder(PresetDir);
            foreach (var p in Presets) CreatePresetProfile(p);
            AssetDatabase.SaveAssets();
            Debug.Log("[Abyssal] Presets written to " + PresetDir);
        }

        static VolumeProfile CreatePresetProfile(Preset p)
        {
            string path = $"{PresetDir}/Abyssal {p.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null) return existing;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var uw = profile.Add<AbyssalUnderwater>(true);
            uw.intensity.value = 1f;
            uw.absorption.value = p.absorption;
            uw.density.value = p.density;
            uw.shallowColor.value = p.shallow;
            uw.deepColor.value = p.deep;
            uw.depthRange.value = p.depthRange;
            uw.sunColor.value = p.sun;
            uw.sunGlow.value = p.sunGlow;
            uw.shaftColor.value = p.shaft;
            uw.shaftIntensity.value = p.shaftIntensity;
            uw.sunDirection.value = p.sunDir;
            AssetDatabase.AddObjectToAsset(uw, profile);

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 1.2f;
            bloom.threshold.value = 0.8f;
            bloom.scatter.value = 0.7f;
            AssetDatabase.AddObjectToAsset(bloom, profile);

            var tm = profile.Add<Tonemapping>(true);
            tm.mode.value = TonemappingMode.ACES;
            AssetDatabase.AddObjectToAsset(tm, profile);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        // ------------------------------------------------------------------
        // Renderer Feature installer
        // ------------------------------------------------------------------
        [MenuItem("Tools/Abyssal/Add Underwater Feature To Active Renderer", priority = 2)]
        public static void AddFeatureToActiveRenderer()
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null)
            {
                EditorUtility.DisplayDialog("Abyssal", "No URP asset is active. Assign a Universal Render Pipeline Asset in Project Settings > Graphics first.", "OK");
                return;
            }
            urp.supportsCameraDepthTexture = true;
            EditorUtility.SetDirty(urp);

            var so = new SerializedObject(urp);
            var list = so.FindProperty("m_RendererDataList");
            var defIndex = so.FindProperty("m_DefaultRendererIndex");
            if (list == null || list.arraySize == 0)
            {
                ManualFeatureHint();
                return;
            }
            int index = defIndex != null ? Mathf.Clamp(defIndex.intValue, 0, list.arraySize - 1) : 0;
            var data = list.GetArrayElementAtIndex(index).objectReferenceValue as ScriptableRendererData;
            if (data == null) { ManualFeatureHint(); return; }

            foreach (var f in data.rendererFeatures)
                if (f is AbyssalUnderwaterFeature)
                {
                    Debug.Log("[Abyssal] Underwater feature already present on " + data.name);
                    return;
                }

            var feature = ScriptableObject.CreateInstance<AbyssalUnderwaterFeature>();
            feature.name = "Abyssal Underwater";
            Undo.RegisterCreatedObjectUndo(feature, "Add Abyssal Underwater Feature");
            AssetDatabase.AddObjectToAsset(feature, data);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId);

            var dso = new SerializedObject(data);
            var features = dso.FindProperty("m_RendererFeatures");
            var map = dso.FindProperty("m_RendererFeatureMap");
            if (features == null || map == null) { ManualFeatureHint(); return; }
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            dso.ApplyModifiedProperties();
            feature.Create();
            data.SetDirty();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log("[Abyssal] Added 'Abyssal Underwater' renderer feature to " + data.name);
        }

        static void ManualFeatureHint()
        {
            EditorUtility.DisplayDialog("Abyssal",
                "Could not add the renderer feature automatically.\n\nSelect your Universal Renderer Data asset > Add Renderer Feature > Abyssal Underwater Feature.", "OK");
        }

        // ------------------------------------------------------------------
        // Demo scene
        // ------------------------------------------------------------------
        [MenuItem("Tools/Abyssal/Build Demo Scene", priority = 0)]
        public static void BuildDemoScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder(MatDir);
            CreatePresets();
            AddFeatureToActiveRenderer();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Materials --------------------------------------------------------
            var sand = CreateMat("Seabed Sand", "Abyssal/Seabed Caustics");
            var rock = CreateMat("Seabed Rock", "Abyssal/Seabed Caustics");
            rock.SetColor("_SandColorA", new Color(0.16f, 0.17f, 0.17f));
            rock.SetColor("_SandColorB", new Color(0.32f, 0.30f, 0.27f));
            rock.SetFloat("_SandNoiseScale", 1.3f);
            rock.SetFloat("_RippleStrength", 0f);
            var kelpMat = CreateMat("Kelp", "Abyssal/Kelp");
            var jellyCyan = CreateMat("Jelly Cyan", "Abyssal/Bioluminescent");
            var jellyViolet = CreateMat("Jelly Violet", "Abyssal/Bioluminescent");
            jellyViolet.SetColor("_CoreColor", new Color(0.85f, 0.35f, 1.0f));
            jellyViolet.SetColor("_RimColor", new Color(0.15f, 0.95f, 1.0f));
            var shaftMat = CreateMat("Light Shaft", "Abyssal/Light Shaft");
            var snowMat = CreateMat("Marine Snow", "Abyssal/Marine Snow");
            var skyMat = CreateMat("Abyss Skybox", "Abyssal/Abyss Skybox");
            if (sand == null || rock == null || kelpMat == null || jellyCyan == null || shaftMat == null || snowMat == null || skyMat == null)
            {
                EditorUtility.DisplayDialog("Abyssal", "One or more Abyssal shaders failed to load. Check the Console for shader compile errors.", "OK");
                return;
            }

            // Environment -------------------------------------------------------
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.05f, 0.22f, 0.32f);
            RenderSettings.ambientEquatorColor = new Color(0.02f, 0.09f, 0.14f);
            RenderSettings.ambientGroundColor = new Color(0.01f, 0.03f, 0.05f);
            RenderSettings.fog = false;

            Vector3 sunDir = new Vector3(0.15f, 1f, 0.55f).normalized;
            var sunGo = new GameObject("Sun (Directional Light)");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.6f, 0.85f, 0.95f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.LookRotation(-sunDir);
            RenderSettings.sun = sun;

            // Seabed ------------------------------------------------------------
            var seabed = new GameObject("Seabed");
            seabed.AddComponent<MeshFilter>().sharedMesh = SaveMesh(BuildSeabedMesh(90f, 120, 7), "Seabed Mesh");
            var sr = seabed.AddComponent<MeshRenderer>();
            sr.sharedMaterial = sand;
            seabed.AddComponent<MeshCollider>();

            var rng = new System.Random(42);
            var rocks = new GameObject("Rocks");
            for (int i = 0; i < 14; i++)
            {
                var r = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                r.name = "Rock " + i;
                r.transform.SetParent(rocks.transform);
                float x = Rand(rng, -25f, 25f), z = Rand(rng, 4f, 40f);
                float s = Rand(rng, 1.2f, 4f);
                r.transform.position = new Vector3(x, SeabedHeight(x, z) + s * 0.15f, z);
                r.transform.localScale = new Vector3(s * Rand(rng, 1f, 1.6f), s * Rand(rng, 0.5f, 0.8f), s);
                r.transform.rotation = Quaternion.Euler(0f, Rand(rng, 0f, 360f), Rand(rng, -10f, 10f));
                r.GetComponent<MeshRenderer>().sharedMaterial = rock;
            }

            // Kelp --------------------------------------------------------------
            var kelpRoot = new GameObject("Kelp");
            for (int i = 0; i < 22; i++)
            {
                var k = new GameObject("Kelp " + i);
                k.transform.SetParent(kelpRoot.transform);
                float x = Rand(rng, -22f, 22f), z = Rand(rng, 6f, 38f);
                if (Mathf.Abs(x) < 3f) x += Mathf.Sign(x == 0 ? 1 : x) * 4f;   // keep the camera lane clear
                k.transform.position = new Vector3(x, SeabedHeight(x, z) - 0.2f, z);
                k.AddComponent<MeshRenderer>().sharedMaterial = kelpMat;
                var km = k.AddComponent<AbyssalKelpMesh>();
                km.height = Rand(rng, 6f, 12f);
                km.seed = i * 13 + 1;
                km.Rebuild();
            }

            // Jellyfish ---------------------------------------------------------
            var jellies = new GameObject("Jellyfish");
            Vector3[] jp = { new Vector3(1.8f, -5.4f, 9f), new Vector3(-3.2f, -3.8f, 15f), new Vector3(4.6f, -2.6f, 21f) };
            for (int i = 0; i < jp.Length; i++)
            {
                var j = new GameObject("Jellyfish " + i);
                j.transform.SetParent(jellies.transform);
                j.transform.position = jp[i];
                var mat = i == 1 ? jellyViolet : jellyCyan;
                j.AddComponent<MeshRenderer>().sharedMaterial = mat;
                var jm = j.AddComponent<AbyssalJellyfishMesh>();
                jm.seed = i + 3;
                jm.Rebuild();
                j.AddComponent<AbyssalDrift>();

                var lgo = new GameObject("Glow Light");
                lgo.transform.SetParent(j.transform, false);
                lgo.transform.localPosition = new Vector3(0f, -0.3f, 0f);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 6f;
                l.intensity = 2.5f;
                l.color = mat.GetColor("_CoreColor");
                l.shadows = LightShadows.None;
            }

            // Light shafts ------------------------------------------------------
            var shafts = new GameObject("Light Shafts");
            for (int i = 0; i < 5; i++)
            {
                var s = new GameObject("Shaft " + i);
                s.transform.SetParent(shafts.transform);
                float x = Rand(rng, -14f, 14f), z = Rand(rng, 8f, 34f);
                s.transform.position = new Vector3(x, -4f, z);
                s.transform.up = sunDir;
                s.transform.localScale = new Vector3(Rand(rng, 0.8f, 1.6f), 9f, Rand(rng, 0.8f, 1.6f));
                s.AddComponent<MeshRenderer>().sharedMaterial = shaftMat;
                s.AddComponent<AbyssalShaftMesh>().Rebuild();
            }

            // Camera ------------------------------------------------------------
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            camGo.transform.position = new Vector3(0.6f, -7.5f, 0f);
            camGo.transform.LookAt(new Vector3(0.8f, -6.2f, 10f));
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.requiresDepthTexture = true;
            camGo.AddComponent<AudioListener>();

            // Marine snow (follows the camera) -----------------------------------
            var snowGo = new GameObject("Marine Snow");
            snowGo.transform.SetParent(camGo.transform, false);
            snowGo.transform.localPosition = new Vector3(0f, 0f, 8f);
            var ps = snowGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 14f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.07f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.1f), new Color(0.8f, 0.95f, 1f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1500;
            var emission = ps.emission;
            emission.rateOverTime = 90f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 14f, 18f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.15f, -0.05f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.3f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            col.color = g;  // keeps the random start alpha (twinkle phase) intact
            var psr = snowGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = snowMat;
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();

            // Volume ------------------------------------------------------------
            var volGo = new GameObject("Abyssal Volume (Global)");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{PresetDir}/Abyssal Twilight Zone.asset");

            string scenePath = Root + "/Abyssal Demo.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = volGo;
            Debug.Log("[Abyssal] Demo scene saved to " + scenePath + ". Swap presets on the Volume: " + PresetDir);
        }

        // ------------------------------------------------------------------
        static Material CreateMat(string name, string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogError("[Abyssal] Shader not found: " + shaderName); return null; }
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = shader;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static float SeabedHeight(float x, float z)
        {
            float h = -10f;
            h += (Mathf.PerlinNoise(x * 0.045f + 11.3f, z * 0.045f + 3.7f) - 0.5f) * 3.2f;
            h += (Mathf.PerlinNoise(x * 0.18f + 5.1f, z * 0.18f + 9.4f) - 0.5f) * 0.7f;
            return h;
        }

        static Mesh BuildSeabedMesh(float size, int res, int seed)
        {
            var mesh = new Mesh { name = "Abyssal Seabed" };
            mesh.indexFormat = IndexFormat.UInt32;
            int n = res + 1;
            var v = new Vector3[n * n];
            var uv = new Vector2[n * n];
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    float px = (x / (float)res - 0.5f) * size;
                    float pz = (z / (float)res - 0.5f) * size + size * 0.35f;
                    v[z * n + x] = new Vector3(px, SeabedHeight(px, pz), pz);
                    uv[z * n + x] = new Vector2(x / (float)res, z / (float)res);
                }
            var t = new int[res * res * 6];
            int k = 0;
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    int i0 = z * n + x, i1 = i0 + 1, i2 = i0 + n, i3 = i2 + 1;
                    t[k++] = i0; t[k++] = i2; t[k++] = i1;
                    t[k++] = i1; t[k++] = i2; t[k++] = i3;
                }
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.triangles = t;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = $"{Root}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static float Rand(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
