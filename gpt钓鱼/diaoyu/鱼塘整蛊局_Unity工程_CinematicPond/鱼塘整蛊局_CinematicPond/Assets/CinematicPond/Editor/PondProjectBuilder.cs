#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using GLTFast;

namespace CinematicPond.EditorTools
{
    /// <summary>
    /// 一键把「鱼塘整蛊局 · 暮色山塘」的 GLB 资产、PBR 贴图与着色器搭成可直接播放的 Unity 场景。
    /// 依赖：Package Manager 安装 glTFast（com.unity.cloud.gltfast，≥ 5.0）。
    /// 菜单：CinematicPond → 1 生成材质 / 2 搭建场景 / 3 全部执行
    /// </summary>
    public static class PondProjectBuilder
    {
        const string Root = "Assets/CinematicPond";
        const string ModelsDir = Root + "/Models";
        const string TexturesDir = Root + "/Textures";
        const string MaterialsDir = Root + "/Materials";
        const string DataDir = Root + "/Data";
        const string ScenesDir = Root + "/Scenes";
        const string ManifestPath = DataDir + "/scene_manifest.json";

        const int WaterLayer = 4;

        /* ====================== 清单数据结构 ====================== */
        [Serializable] public class Manifest
        {
            public string project;
            public RefData reference;
            public TexEntry[] textures;
            public FxEntry[] fx;
            public FileEntry[] files;
            public MatEntry[] materials;
            public Stats stats;
        }
        [Serializable] public class TexEntry { public string texKey; public string file; }
        [Serializable] public class FxEntry { public string id; public string[] nodes; public int meshes; public int tris; public float dur; }
        [Serializable] public class FileEntry { public string name; public int bytes; }
        [Serializable] public class Stats { public int meshes; public int triangles; public int materials; public int skipped; }
        [Serializable] public class MatEntry
        {
            public string name, kind, @base, color, emissive, side, blending;
            public float metalness, roughness, emissiveIntensity, opacity;
            public bool transparent, vertexColors;
            public MapEntry maps;
        }
        [Serializable] public class MapEntry { public string albedo, normal, roughness, emissive; }
        [Serializable] public class RefData
        {
            public float pondRadius, bankOuterRadius, waterY, dockY;
            public float[] streamerPos, bobberBase;
            public SpotEntry[] viewerSpots;
            public LightingData lighting;
            public SkyData skyDome;
            public WaterData water;
            public PostData post;
        }
        [Serializable] public class SpotEntry { public float angle, radius, y; }
        [Serializable] public class LightData { public string color; public float intensity; public float[] position; public bool shadow; }
        [Serializable] public class HemiData { public string sky, ground; public float intensity; }
        [Serializable] public class FogData { public string color; public float density; }
        [Serializable] public class LightingData { public HemiData hemi; public LightData sun, rim, fill; public FogData fog; }
        [Serializable] public class SkyData { public string texture; public float rotationY, intensity, vShift; public float[] tint; }
        [Serializable] public class WaterData { public string shader, deep, shallow, sunColor; public float opacity, distort; public float[] foamEdge; }
        [Serializable] public class PostData { public float bloomStrength, bloomRadius, bloomThreshold, exposure, contrast, saturation, vignette, grain, chromaticAberration; }

        static readonly Color TextColor = new Color(0.62f, 0.85f, 1f);

        /* ====================== 菜单入口 ====================== */
        // Play 模式下 EditorSceneManager.NewScene 会抛 InvalidOperationException，菜单直接置灰并在入口二次拦截
        static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;
        static bool BlockedByPlayMode()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) return false;
            EditorUtility.DisplayDialog("请先退出 Play 模式",
                "当前正在 Play（播放）模式中，Unity 不允许新建/搭建场景。\n\n" +
                "请先点击编辑器顶部中央的蓝色播放按钮 ■ 退出 Play，\n再点击菜单 CinematicPond → 3. 全部执行。", "知道了");
            return true;
        }

        [MenuItem("CinematicPond/0. 打开暮色山塘场景 (Open Scene)", priority = -10)]
        public static void OpenPondScene()
        {
            string scenePath = ScenesDir + "/Pond_Dusk.unity";
            if (!File.Exists(scenePath)) { EditorUtility.DisplayDialog("场景还不存在", "找不到 " + scenePath + "\n请先退出 Play 模式，再执行 CinematicPond → 3. 全部执行。", "知道了"); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }

        [MenuItem("CinematicPond/3. 全部执行 (Build Materials + Scene)", priority = 0)]
        public static void BuildAll()
        {
            if (BlockedByPlayMode()) return;
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
            {
                PlayerSettings.colorSpace = ColorSpace.Linear;
                AssetDatabase.Refresh();
            }
            BuildMaterials();
            BuildScene();
        }

        [MenuItem("CinematicPond/1. 生成 PBR 材质库 (Materials)", priority = 20)]
        public static void BuildMaterials()
        {
            if (!File.Exists(ManifestPath)) { Debug.LogError("[CinematicPond] 找不到清单：" + ManifestPath); return; }
            Manifest m = LoadManifest();
            EnsureDir(MaterialsDir);
            AssetDatabase.Refresh();
            var lib = CreateMaterials(m);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CinematicPond] 材质库生成完毕：{lib.Count} 个材质 → {MaterialsDir}");
        }

        [MenuItem("CinematicPond/2. 一键搭建暮色山塘场景 (Scene)", priority = 21)]
        public static void BuildScene()
        {
            if (BlockedByPlayMode()) return;
            if (!File.Exists(ManifestPath)) { Debug.LogError("[CinematicPond] 找不到清单：" + ManifestPath); return; }
            Manifest m = LoadManifest();
            EnsureDir(ScenesDir);
            AssetDatabase.Refresh();
            var lib = CreateMaterials(m);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ApplyRenderSettings(m);

            // ---------- 灯光 ----------
            var lightsRoot = new GameObject("Lights").transform;
            CreateDirectional(lightsRoot, "Sun_Dusk", m.reference.lighting.sun, true);
            CreateDirectional(lightsRoot, "Rim_Cool", m.reference.lighting.rim, false);
            CreateDirectional(lightsRoot, "Fill_Warm", m.reference.lighting.fill, false);

            // ---------- 天空穹顶 ----------
            BuildSkyDome(m, lightsRoot);

            // ---------- 世界 ----------
            var world = LoadModel(ModelsDir + "/World_DuskPond.glb", "World_DuskPond", null);
            if (world != null)
            {
                RemapMaterials(world, lib);
                PrepareAccessories(world);
                AdjustDockAndStreamer(world);   // 主播往栈桥后方挪 + 栈桥缩短（v7）
            }

            // ---------- 相机（先建，水面反射要引用） ----------
            Camera cam = BuildCamera(m);

            // ---------- 鱼塘水面 ----------
            var waterGo = BuildWater(m, cam);

            // ---------- 主播 ----------
            StreamerController streamer = null;
            Transform fisherT = null;
            if (world != null)
            {
                Transform fisher = FindDeep(world.transform, "SM_Fisherman");
                fisherT = fisher;
                if (fisher != null)
                {
                    streamer = fisher.gameObject.AddComponent<StreamerController>();
                    streamer.basePos = fisher.position;
                    streamer.head = FindDeep(fisher, "Head");
                    streamer.body = FindDeep(fisher, "Body");
                    streamer.crownT = FindDeep(fisher, "Acc_Crown");
                    streamer.afroT = FindDeep(fisher, "Acc_Afro");
                    streamer.noseT = FindDeep(fisher, "Acc_Nose");
                    streamer.donutHeadT = FindDeep(fisher, "Acc_DonutHead");
                    streamer.jetpackT = FindDeep(fisher, "Acc_Jetpack");
                    // 导出时配件是隐藏的，进场景先关掉
                    foreach (var tr in new[] { streamer.crownT, streamer.afroT, streamer.noseT, streamer.donutHeadT, streamer.jetpackT })
                        if (tr != null) tr.gameObject.SetActive(false);
                }
                // 荷叶 / 莲花 / 漂流莲花灯：挂上漂浮动画
                foreach (string nm in new[] { "SM_LotusGarden", "SM_FloatingLantern" })
                    foreach (Transform t in FindAllDeep(world.transform, nm))
                    {
                        var bob = t.gameObject.AddComponent<PondBobber>();
                        bob.bobAmplitude = nm == "SM_FloatingLantern" ? 0.02f : 0.014f;
                        bob.swayAmplitude = 0.035f;
                        bob.bobSpeed = 1.5f;
                        if (nm == "SM_FloatingLantern") { bob.orbitRadius = 0.22f; bob.orbitSpeed = 0.05f; bob.spinSpeed = 8f; }
                    }
                // 纸灯笼 / 石灯笼点位 → 补点光源与发光氛围
                AddLanternLights(world.transform);
            }

            // ---------- 远景背板（山坡 / 山脊 / 树林 / 村落 / 宝塔 / 渔舟 / 孔明灯 / 萤火虫 / 雾带） ----------
            BackdropBuilder.Build();

            // ---------- 第一人称道具（双手 + 鱼竿 + 鱼线，挂相机下） ----------
            BuildFpRig(cam, fisherT, cam.GetComponent<PondCamera>(), lib);

            // ---------- 观众（水灵小钓客） ----------
            var viewers = BuildViewers(m, lib, cam, out ViewerActor[] viewerTemplates);

            // ---------- 池底锦鲤 ----------
            BuildFish();

            // ---------- 礼物特效库 ----------
            Transform fxRuntime = new GameObject("FX_Runtime").transform;
            var giftDefs = BuildGiftLibrary(m, lib, fxRuntime);

            // ---------- 礼物总导演 ----------
            var directorGo = new GameObject("GiftDirector");
            var director = directorGo.AddComponent<GiftDirector>();
            director.gifts = giftDefs;
            director.streamer = streamer;
            director.viewers = viewers;
            director.fxRoot = fxRuntime;
            var pondCam = cam.GetComponent<PondCamera>();
            director.pondCamera = pondCam;
            director.targetRandomViewer = false;
            if (pondCam != null)
            {
                // 直播机位围绕主播：绑定主播锚点，第三人称默认构图按 16:9 存盘（运行时 Awake 会按实际画幅重选竖屏/横屏）
                pondCam.streamerRoot = streamer != null ? streamer.transform : null;
                pondCam.streamerBase = streamer != null ? streamer.basePos : new Vector3(0f, 0.62f, -5.6f);
                pondCam.tpAnchor = new Vector3(0f, 0.62f, -4f);   // 第三人称仍以鱼塘中央构图为准（主播后移不改变取景）
                pondCam.firstPerson = false;
                pondCam.ApplyAspectPreset(16f / 9f);
            }

            // ---------- 弹幕「加入」观众管理器（岸上 59 个站位 + 头顶 ID 名牌） ----------
            var joinMgr = BuildJoinManager(viewers, viewerTemplates, cam, director);
            director.joinManager = joinMgr;

            // ---------- 天空环境反射（给金属 / 外湖等 PBR 材质用） ----------
            var waterRenderer = waterGo.GetComponent<Renderer>();
            if (waterRenderer != null) waterRenderer.enabled = false;
            Cubemap cube = RenderReflectionCubemap(cam);
            if (waterRenderer != null) waterRenderer.enabled = true;
            if (cube != null)
            {
                string cubePath = DataDir + "/SkyReflection.cubemap";
                var existing = AssetDatabase.LoadAssetAtPath<Cubemap>(cubePath);
                if (existing != null) { EditorUtility.CopySerialized(cube, existing); UnityEngine.Object.DestroyImmediate(cube); cube = existing; }
                else { AssetDatabase.CreateAsset(cube, cubePath); }
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                RenderSettings.customReflection = cube;
                RenderSettings.reflectionIntensity = 0.46f;
                EditorUtility.SetDirty(cube);
            }

            // ---------- 完成 ----------
            string scenePath = ScenesDir + "/Pond_Dusk.unity";
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            Selection.activeGameObject = directorGo;
            Debug.Log($"[CinematicPond] 场景搭建完成 → {scenePath}。点击 Play 后按 1-9 或点左上按钮触发 9 款计费 3D 礼物。");
        }

        static Cubemap RenderReflectionCubemap(Camera mainCam)
        {
            try
            {
                var cube = new Cubemap(128, TextureFormat.RGBAHalf, true);
                var go = new GameObject("TempReflCam");
                var cam = go.AddComponent<Camera>();
                cam.CopyFrom(mainCam);
                cam.transform.position = new Vector3(0f, 3.2f, 0f);
                cam.transform.rotation = Quaternion.Euler(12f, 0f, 0f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.03f, 0.04f, 0.08f, 1f);
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 420f;
                bool ok = cam.RenderToCubemap(cube);
                UnityEngine.Object.DestroyImmediate(go);
                if (!ok) { Debug.LogWarning("[CinematicPond] 反射立方体贴图渲染失败，跳过"); return null; }
                return cube;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CinematicPond] 反射立方体贴图异常：" + e.Message);
                return null;
            }
        }

        /* ====================== 渲染设置 / 灯光 / 天空 ====================== */
        static void ApplyRenderSettings(Manifest m)
        {
            var L = m.reference.lighting;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = ParseHex(L.fog.color);
            RenderSettings.fogDensity = L.fog.density;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            Color sky = ParseHex(L.hemi.sky) * L.hemi.intensity;
            Color ground = ParseHex(L.hemi.ground) * L.hemi.intensity;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = Color.Lerp(sky, ground, 0.55f);
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.skybox = null;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.55f;
        }

        static void CreateDirectional(Transform parent, string name, LightData data, bool shadow)
        {
            if (data == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Vector3 pos = ToVec(data.position, new Vector3(0, 10, -10));
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(-pos.normalized, Vector3.up);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = ParseHex(data.color);
            l.intensity = data.intensity;
            l.shadows = shadow ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.82f;
            l.shadowBias = 0.05f;
            l.shadowNormalBias = 0.4f;
        }

        static Material BuildSkyDome(Manifest m, Transform parent)
        {
            var sky = m.reference.skyDome;
            Texture2D tex = EnsureTexture(sky.texture, TextureWrapMode.Clamp, false, false);
            Shader sh = Shader.Find("CinematicPond/SkyDuskDome");
            Material mat = CreateOrLoadMaterial(MaterialsDir + "/SkyDuskDome.mat", sh);
            mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_Rotation", sky.rotationY);
            mat.SetFloat("_Intensity", sky.intensity);
            mat.SetFloat("_VShift", sky.vShift);
            mat.SetColor("_Tint", ToColor(sky.tint, new Color(0.84f, 0.92f, 1.06f, 1f)).linear);
            EditorUtility.SetDirty(mat);

            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "SM_SkyDome";
            dome.transform.SetParent(parent, false);
            dome.transform.localScale = Vector3.one * 340f;
            var col = dome.GetComponent<Collider>(); if (col != null) UnityEngine.Object.DestroyImmediate(col);
            var r = dome.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return mat;
        }

        /* ====================== 相机 / 水面 ====================== */
        static Camera BuildCamera(Manifest m)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.025f, 0.05f, 1f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 420f;
            cam.fieldOfView = 40f;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            go.AddComponent<AudioListener>();

            var pondCam = go.AddComponent<PondCamera>();
            pondCam.ApplyAspectPreset(16f / 9f);

            var post = go.AddComponent<CinemaPostFX>();
            post.gradeShader = Shader.Find("Hidden/CinematicPond/CinemaGrade");
            var P = m.reference.post;
            post.exposure = P.exposure; post.contrast = P.contrast; post.saturation = P.saturation;
            post.vignette = P.vignette; post.filmGrain = P.grain; post.chromaticAberration = P.chromaticAberration;
            return cam;
        }

        static GameObject BuildWater(Manifest m, Camera cam)
        {
            var Wd = m.reference.water;
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "SM_PondWater";
            go.layer = WaterLayer;
            var col = go.GetComponent<Collider>(); if (col != null) UnityEngine.Object.DestroyImmediate(col);
            go.transform.position = Vector3.zero;
            go.transform.localScale = new Vector3(1.92f, 1f, 1.92f); // Unity Plane 10m → 19.2m 见方

            Shader sh = Shader.Find("CinematicPond/PondWater");
            Material mat = CreateOrLoadMaterial(MaterialsDir + "/Water_Pond.mat", sh);
            mat.SetTexture("_NormalA", EnsureTexture("water_normal_a.png", TextureWrapMode.Repeat, true, false));
            mat.SetTexture("_NormalB", EnsureTexture("water_normal_b.png", TextureWrapMode.Repeat, true, false));
            mat.SetTexture("_Caustics", EnsureTexture("caustics.png", TextureWrapMode.Repeat, false, false));
            mat.SetColor("_DeepColor", ParseHex(Wd.deep).linear);
            mat.SetColor("_ShallowColor", ParseHex(Wd.shallow).linear);
            mat.SetColor("_SunColor", ParseHex(Wd.sunColor).linear);
            mat.SetFloat("_Opacity", Wd.opacity);
            mat.SetFloat("_Distort", Wd.distort);
            mat.SetFloat("_PondRadius", m.reference.pondRadius);
            mat.SetVector("_FoamEdge", ToVec(Wd.foamEdge, new Vector4(8.95f, 9.42f, 0.42f, 0f)));
            Vector3 sunDir = m.reference.lighting.sun != null ? ToVec(m.reference.lighting.sun.position, new Vector3(12, 7.5f, -18)).normalized : new Vector3(0.52f, 0.31f, -0.79f);
            mat.SetVector("_SunDir", sunDir);
            EditorUtility.SetDirty(mat);

            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            var pw = go.AddComponent<PondWater>();
            pw.mainCamera = cam;
            pw.waterY = m.reference.waterY;
            pw.pondRadius = m.reference.pondRadius;
            pw.reflectionMask = ~(1 << WaterLayer);
            pw.deepColor = ParseHex(Wd.deep);
            pw.shallowColor = ParseHex(Wd.shallow);
            pw.reflTint = new Color(0.77f, 0.84f, 0.95f, 1f);
            pw.opacity = Wd.opacity;
            pw.distortion = Wd.distort;
            pw.sunColor = ParseHex(Wd.sunColor);
            pw.sunDirection = sunDir;
            return go;
        }

        /* ====================== 灯笼灯光 ====================== */
        static void AddLanternLights(Transform world)
        {
            foreach (Transform t in FindAllDeep(world, "SM_PaperLantern"))
                AddPoint(t, new Vector3(0, -0.05f, 0.1f), new Color(1f, 0.66f, 0.35f), 2.6f, 9f, 0.16f);
            foreach (Transform t in FindAllDeep(world, "SM_StoneLantern"))
                AddPoint(t, new Vector3(0, 1.0f, 0.05f), new Color(1f, 0.64f, 0.33f), 1.9f, 8f, 0.1f);
            foreach (Transform t in FindAllDeep(world, "SM_FloatingLantern"))
                AddPoint(t, new Vector3(0, 0.45f, 0), new Color(1f, 0.67f, 0.37f), 0.9f, 4.5f, 0.08f);
        }

        static void AddPoint(Transform parent, Vector3 localPos, Color color, float intensity, float range, float glowScale)
        {
            var go = new GameObject("Light_" + parent.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            // 柔和光晕（加法混合球）
            if (glowScale > 0f)
            {
                var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                glow.name = "Glow";
                var gc = glow.GetComponent<Collider>(); if (gc != null) UnityEngine.Object.DestroyImmediate(gc);
                glow.transform.SetParent(go.transform, false);
                glow.transform.localScale = Vector3.one * glowScale * 2.2f;
                Shader sh = Shader.Find("CinematicPond/AdditiveGlow");
                if (sh != null)
                {
                    // 必须存成资产：运行时 new Material 保存场景后会丢引用，留下白色/洋红球
                    Material gm = CreateOrLoadMaterial(MaterialsDir + "/Glow_" + parent.name + ".mat", sh);
                    gm.SetColor("_Color", new Color(color.r, color.g, color.b, 0.22f).linear);
                    gm.SetFloat("_Intensity", 1.1f);
                    EditorUtility.SetDirty(gm);
                    var gr = glow.GetComponent<MeshRenderer>();
                    gr.sharedMaterial = gm;
                    gr.shadowCastingMode = ShadowCastingMode.Off;
                    gr.receiveShadows = false;
                }
            }
        }

        /* ====================== 角色 ====================== */
        static void PrepareAccessories(GameObject world)
        {
            // 导出的挂件默认可见，进场景统一隐藏（由 StreamerController 控制显隐）
            foreach (string nm in new[] { "Acc_Crown", "Acc_Afro", "Acc_Nose", "Acc_DonutHead", "Acc_Jetpack" })
                foreach (Transform t in FindAllDeep(world.transform, nm))
                    t.gameObject.SetActive(false);
        }

        /* ====================== 观众外观（v7：更大、更亮、衣色多样、多模板） ====================== */
        const float ViewerScale = 1.30f;
        const float ViewerTagHeight = 2.36f;
        const float ViewerTagScale = 0.94f;

        // 每个 style：长衫 / 披肩 / 腰带点缀（sRGB 十六进制）
        static readonly string[][] ViewerStyles =
        {
            new[] { "#2f8f8a", "#ffe2b8" },   // 0 青碧 + 米白披肩
            new[] { "#b8434f", "#ffd9a0" },   // 1 绯红 + 杏色
            new[] { "#3a5fb0", "#b9e0ff" },   // 2 靛蓝 + 月白
            new[] { "#d98a2b", "#4a3a5a" },   // 3 杏黄 + 紫棠
            new[] { "#d77fa1", "#fff0d0" },   // 4 藕粉 + 奶白
            new[] { "#3f8a5a", "#e8d8a8" },   // 5 松绿 + 米黄
            new[] { "#7a4fa0", "#ffd08a" },   // 6 紫棠 + 金
            new[] { "#4b8fb0", "#ffb890" },   // 7 湖蓝 + 蜜桃
            new[] { "#d9a441", "#fff2c8" },   // 8 主角金 + 月白
        };

        static Material ViewerMat(string name, Material baseMat, string hex)
        {
            if (baseMat == null) return null;
            string path = MaterialsDir + "/" + name + ".mat";
            Material mat = CreateOrLoadMaterial(path, baseMat.shader);
            mat.CopyPropertiesFromMaterial(baseMat);
            // 原布料 albedo 是深藏青噪声图，乘法叠色后所有配色都会发黑；这里去掉 albedo、减弱法线，
            // 让 9 套亮色真正显出来，近看也不像麻袋。
            mat.SetTexture("_MainTex", null);
            mat.SetTexture("_BumpMap", null);
            mat.SetFloat("_Glossiness", 0.12f);
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.white;
            mat.SetColor("_Color", c.linear);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>按 style 号给观众换上配色更亮的长衫 / 披肩（材质存成 .mat 资产，场景只引用）</summary>
        static void ApplyViewerLook(GameObject go, int style, bool hero)
        {
            style = ((style % ViewerStyles.Length) + ViewerStyles.Length) % ViewerStyles.Length;
            var robe = FindDeep(go.transform, "RobeBody");
            if (robe != null)
            {
                var r = robe.GetComponent<Renderer>();
                if (r != null)
                {
                    Material bm = r.sharedMaterial;
                    Material m = ViewerMat("VR_Robe_" + style, bm, ViewerStyles[style][0]);
                    if (m != null) r.sharedMaterial = m;
                }
            }
            var shawl = FindDeep(go.transform, "Shawl");
            if (shawl != null)
            {
                var r = shawl.GetComponent<Renderer>();
                if (r != null)
                {
                    Material bm = r.sharedMaterial;
                    Material m = ViewerMat("VR_Shawl_" + style, bm, ViewerStyles[style][1]);
                    if (m != null) r.sharedMaterial = m;
                }
            }
            // 面部：沿用原脸部贴图（有眉眼），但提亮肤色、减弱法线与油光，暮色补光下不发橘发脏
            var skull = FindDeep(go.transform, "Skull");
            if (skull != null)
            {
                var r = skull.GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != null)
                {
                    Material bm = r.sharedMaterial;
                    Material m = CreateOrLoadMaterial(MaterialsDir + "/VR_Face_" + style + ".mat", bm.shader);
                    m.CopyPropertiesFromMaterial(bm);
                    m.SetColor("_Color", new Color(0.90f, 0.86f, 0.82f, 1f).linear);
                    m.SetFloat("_BumpScale", 0.25f);
                    m.SetFloat("_Glossiness", 0.20f);
                    EditorUtility.SetDirty(m);
                    r.sharedMaterial = m;
                }
            }
            // 袖口 / 腰带类小件若引用了同款长衫材质也一并替换（保持整身统一）
            if (robe != null)
            {
                var baseRobe = robe.GetComponent<Renderer>();
                // 无额外处理：GLB 中腰带等为独立深色材质，保留对比
            }
        }

        static float ViewerSize(int idx)
        {
            // 体型微差：0.94 ~ 1.08，避免一排人像复制粘贴
            float[] f = { 1.00f, 0.95f, 1.06f, 0.98f, 1.03f, 0.94f, 1.08f, 1.00f, 1.02f };
            return ViewerScale * f[((idx % f.Length) + f.Length) % f.Length];
        }

        static ViewerActor[] BuildViewers(Manifest m, Dictionary<string, Material> lib, Camera cam, out ViewerActor[] templates)
        {
            templates = new ViewerActor[0];
            var root = new GameObject("Viewers").transform;
            GameObject chars = LoadModel(ModelsDir + "/Characters_Viewers.glb", "Characters_Templates", root);
            var viewers = new List<ViewerActor>();
            if (chars == null) { Debug.LogWarning("[CinematicPond] Characters_Viewers.glb 加载失败，跳过观众"); return viewers.ToArray(); }
            RemapMaterials(chars, lib);

            var variants = new List<Transform>();
            Transform hero = null;
            foreach (Transform ch in chars.transform)
            {
                if (ch.name.StartsWith("SM_ViewerHero") || ch.name.Contains("Hero")) { hero = ch; ch.gameObject.SetActive(false); }
                else if (ch.name.StartsWith("SM_Viewer")) { variants.Add(ch); ch.gameObject.SetActive(false); }
            }
            if (variants.Count == 0) variants.Add(chars.transform.GetChild(0));

            string[] names = { "不空军", "塘主夫人", "翘嘴爱好者", "电子木鱼", "一根杆走天下", "打鱼执法队", "打窝仙人", "今天必爆护", "路亚小王子" };
            int count = Mathf.Min(9, m.reference.viewerSpots != null ? m.reference.viewerSpots.Length : 0);
            for (int i = 0; i < count; i++)
            {
                SpotEntry s = m.reference.viewerSpots[i];
                bool isHero = (i == 4 && hero != null);
                Transform tpl = isHero ? hero : variants[i % variants.Count];
                GameObject go = UnityEngine.Object.Instantiate(tpl.gameObject, root);
                go.name = "SM_Viewer_" + names[i];
                go.SetActive(true);
                float sy = s.y > 0.01f ? s.y : 0.17f;   // 岸面高度
                Vector3 pos = new Vector3(Mathf.Sin(s.angle) * s.radius, sy, Mathf.Cos(s.angle) * s.radius);
                go.transform.position = pos;
                // 面向塘心，再随机偏一点点头，站姿不那么整齐划一
                Quaternion face = Quaternion.LookRotation(new Vector3(0f, sy, 0f) - pos, Vector3.up);
                float yawJit = (i % 2 == 0 ? 1f : -1f) * (6f + (i * 7) % 9);
                go.transform.rotation = face * Quaternion.Euler(0f, yawJit, 0f);

                var va = go.AddComponent<ViewerActor>();
                va.Configure(names[i], isHero);
                Transform head = FindDeep(go.transform, "Head");
                Transform halo = FindDeep(go.transform, "HaloRing");
                Transform ring = FindDeep(go.transform, "WaterRing");
                va.head = head;
                va.halo = halo;
                va.waterRing = null;
                if (ring != null) ring.gameObject.SetActive(false);   // 观众已站岸上，不再显示脚下水环
                if (halo != null) halo.gameObject.SetActive(isHero);
                ApplyViewerLook(go, i % 8, isHero);
                go.transform.localScale = Vector3.one * ViewerSize(i) * (isHero ? 1.04f : 1f);
                viewers.Add(va);
            }

            // 头顶 ID 名牌（9 位初始观众；4 层高度错开，相邻两位必不在同一层，避免长 ID 互压）
            var tagsRoot = new GameObject("NameTags").transform;
            tagsRoot.SetParent(root, false);
            for (int i = 0; i < viewers.Count; i++)
                NameTag.Create(tagsRoot, viewers[i].transform, viewers[i].viewerName, cam, ViewerTagHeight + (i % 4) * 0.46f, ViewerTagScale);

            // 观众模板（未激活 ×8）：供 ViewerJoinManager 在弹幕「加入」时轮流实例化
            var tplList = new List<ViewerActor>();
            for (int t = 0; t < 8; t++)
            {
                Transform tplSrc = variants[t % variants.Count];
                GameObject tplGo = UnityEngine.Object.Instantiate(tplSrc.gameObject, root);
                tplGo.name = "ViewerTemplate_" + t;
                tplGo.transform.position = new Vector3(t * 1.4f, -60f, 0f);
                var tva = tplGo.AddComponent<ViewerActor>();
                tva.Configure("观众", false);
                Transform th = FindDeep(tplGo.transform, "Head");
                Transform thalo = FindDeep(tplGo.transform, "HaloRing");
                Transform tring = FindDeep(tplGo.transform, "WaterRing");
                tva.head = th; tva.halo = thalo; tva.waterRing = null;
                if (tring != null) tring.gameObject.SetActive(false);
                if (thalo != null) thalo.gameObject.SetActive(false);
                ApplyViewerLook(tplGo, t, false);
                tplGo.transform.localScale = Vector3.one * ViewerSize(t);
                tplGo.SetActive(false);
                tplList.Add(tva);
            }
            templates = tplList.ToArray();
            return viewers.ToArray();
        }

        /* ====================== 栈桥缩短 + 主播后移（v7） ====================== */

        /// <summary>
        /// 用户反馈：栈桥太长、主播坐得太靠塘心，把桥面截短 1.5m 左右，主播与坐凳/道具整体往岸侧（-Z）挪 1.6m。
        /// 做法：在已实例化的 World_DuskPond 上按节点局部坐标精确裁剪（木板 / 纵梁 / 立柱 / 横梁 / 灯笼柱 / 鱼篓木桶托盘），
        /// 原前端 z≈-3.33 → 新前端 z≈-5.10。
        /// </summary>
        static void AdjustDockAndStreamer(GameObject world)
        {
            // 1) 主播后移 1.6m（SM_Fisherman 世界坐标 z: -4.0 → -5.6）
            Transform fisher = FindDeep(world.transform, "SM_Fisherman");
            if (fisher != null) fisher.position += new Vector3(0f, 0f, -1.6f);

            Transform dock = FindDeep(world.transform, "SM_DockPier");
            if (dock == null) { Debug.LogWarning("[CinematicPond] 未找到 SM_DockPier，跳过栈桥缩短"); return; }

            const float newFrontZ = -5.12f;      // 新前端立柱 z（原 -3.48，后移 1.64）
            const float oldFrontPostZ = -3.48f;
            float postDz = newFrontZ - oldFrontPostZ;   // -1.64
            int trimmed = 0, moved = 0;

            // 先收集直接子节点（避免边遍历边改）
            var kids = new List<Transform>();
            for (int i = 0; i < dock.childCount; i++) kids.Add(dock.GetChild(i));

            foreach (Transform c in kids)
            {
                Vector3 lp = c.localPosition;
                string nm = c.name;
                // 灯笼柱 / 纸灯笼 / 渔具道具：随主播一起后移
                if (nm == "PierLanternPost") { c.localPosition = new Vector3(lp.x, lp.y, lp.z - 1.64f); moved++; continue; }
                if (nm == "SM_PaperLantern") { c.localPosition = new Vector3(lp.x, lp.y, -5.26f); moved++; continue; }
                if (nm == "SM_FishBasket") { c.localPosition = new Vector3(lp.x, lp.y, -5.88f); moved++; continue; }
                if (nm == "SM_WoodBucket") { c.localPosition = new Vector3(lp.x, lp.y, -5.36f); moved++; continue; }

                // 纵梁（3 根，原 z∈[-9.58,-2.92]）：缩短到 z∈[-9.58,-4.95]
                if (Mathf.Abs(lp.z + 6.25f) < 0.06f && lp.y > 0.30f && lp.y < 0.52f && Mathf.Abs(lp.x) < 1.3f)
                {
                    const float oldLen = 6.66f, newLen = 4.63f;
                    Vector3 sc = c.localScale; sc.z *= newLen / oldLen; c.localScale = sc;
                    c.localPosition = new Vector3(lp.x, lp.y, -9.58f + newLen * 0.5f);   // 中心 -7.265
                    moved++; continue;
                }

                // 只为「原前端区域 z∈[-5.05,-3.2]」的直接子节点做裁剪
                if (lp.z < -5.05f || lp.z > -3.2f) continue;
                float ax = Mathf.Abs(lp.x);

                // 木板（原 z=-3.8 / -4.3 / -4.8）：去掉前端 3 块
                if (ax < 0.2f && lp.y > 0.50f) { c.gameObject.SetActive(false); trimmed++; continue; }
                // 横梁（y≈0.28）：最前一根去掉；z=-4.55 那根挪到新前端
                if (ax < 0.2f && lp.y <= 0.50f)
                {
                    if (lp.z > -3.9f) { c.gameObject.SetActive(false); trimmed++; }
                    else { c.localPosition = new Vector3(lp.x, lp.y, -5.14f); moved++; }
                    continue;
                }
                // 两侧立柱 / 柱帽 / 绳圈（x≈±1.06）
                if (ax > 0.9f && ax < 1.3f)
                {
                    if (lp.z > -3.9f) { c.localPosition = new Vector3(lp.x, lp.y, lp.z + postDz); moved++; }   // 前排立柱 → 新前端
                    else { c.gameObject.SetActive(false); trimmed++; }                                        // 原 z=-4.55 那组立柱去掉
                    continue;
                }
                // 托盘三层（x≈-0.66, y 0.66~0.81）：挪到新前端放稳
                if (ax > 0.5f && ax < 0.82f && lp.y > 0.60f && lp.y < 0.90f)
                {
                    c.localPosition = new Vector3(lp.x, lp.y, -5.28f); moved++; continue;
                }
            }
            Debug.Log($"[CinematicPond] 栈桥缩短完成：隐藏前端部件 {trimmed} 个、后移/缩短 {moved} 个；主播位置 → {(fisher != null ? fisher.position.ToString("F2") : "-")}");
        }

        /* ====================== 第一人称道具（双手 + 鱼竿 + 鱼线） ====================== */

        /// <summary>
        /// 把主播的「右手 + 鱼竿」克隆一份挂到 Main Camera 下做成 FP_Rig（仅第一人称显示）：
        ///  · 位置换算：让右手落在相机局部坐标 anchor（画面右下角），鱼竿斜向画面中上方；
        ///  · 克隆体放 Water 层（=4），不参与水面平面反射，也不会投影；
        ///  · 附带一条 LineRenderer 鱼线：竿梢 → 浮漂落水点（PondCamera 每帧更新）。
        /// </summary>
        static void BuildFpRig(Camera cam, Transform fisher, PondCamera pondCam, Dictionary<string, Material> lib)
        {
            if (cam == null || fisher == null || pondCam == null) return;

            Transform rodT = FindDeep(fisher, "FishingRod");
            Transform rodGroup = rodT != null ? rodT.parent : null;
            // 注意：glTF→Unity 会镜像 X 轴，握竿的右手在 Unity 里位于 x≈-0.46；
            // 所以不按左右猜，直接取「离鱼竿 Group 最近的那只 Hand」
            // glTFast 会把重名节点改成 Hand_0 / Hand_1…，所以按前缀收集
            var hands = new List<Transform>();
            foreach (Transform t in fisher.GetComponentsInChildren<Transform>(true))
                if (t.name == "Hand" || t.name.StartsWith("Hand_")) hands.Add(t);

            Transform handR = null;
            if (rodGroup != null)
            {
                float best = float.MaxValue;
                foreach (var h in hands)
                {
                    float d = (h.localPosition - rodGroup.localPosition).sqrMagnitude;
                    if (d < best) { best = d; handR = h; }
                }
            }
            if (handR == null)
                foreach (var h in hands)
                    if (h.localPosition.x < -0.1f) { handR = h; break; }

            var rigGo = new GameObject("FP_Rig");
            rigGo.transform.SetParent(cam.transform, false);
            rigGo.layer = WaterLayer;   // 排除在水面反射之外

            var asm = new GameObject("FP_Assembly").transform;
            asm.SetParent(rigGo.transform, false);
            asm.gameObject.layer = WaterLayer;

            // 1) 克隆右手 + 鱼竿组件（保持它们在渔翁模型里的相对位置）
            foreach (Transform src in new[] { handR, rodGroup })
            {
                if (src == null) continue;
                GameObject c = UnityEngine.Object.Instantiate(src.gameObject, asm, false);
                c.name = src == handR ? "FP_HandR" : "FP_Rod";
                c.transform.localPosition = src.localPosition;
                c.transform.localRotation = src.localRotation;
                c.transform.localScale = src.localScale;
                c.SetActive(true);
                foreach (var r in c.GetComponentsInChildren<Renderer>(true))
                {
                    r.gameObject.layer = WaterLayer;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }

            // 2) 摆位：右手落到相机局部 anchor（画面右下），鱼竿略向右倾，竿梢指向画面中上方
            Vector3 handAsm = handR != null ? handR.localPosition : new Vector3(-0.46f, 0.98f, 0.49f);
            Vector3 anchor = new Vector3(0.22f, -0.40f, 1.00f);
            Quaternion rot = Quaternion.Euler(0f, 16f, 0f);
            asm.localRotation = rot;
            asm.localPosition = anchor - rot * handAsm;

            // 2.5) 右手微调：沿鱼竿前移 0.05m 并朝镜头方向挪 0.075m，让手掌/五指包在粗竿柄的正面（不被竿柄遮住）
            if (handR != null && rodGroup != null)
            {
                Vector3 up = rodGroup.localRotation * new Vector3(0f, 1f, 0f);
                Vector3 towardCam = Quaternion.Inverse(rot) * new Vector3(0f, 0f, -0.075f);
                Transform handClone = asm.Find("FP_HandR");
                if (handClone != null) handClone.localPosition = handR.localPosition + up * 0.05f + towardCam;
            }

            // 2.6) 袖管：从手掌处斜向画面右下角外延伸（补全前臂，避免手腕悬空）
            {
                Material cloth = null;
                if (lib != null) { lib.TryGetValue("M_cloth_6e6a66", out cloth); if (cloth == null) lib.TryGetValue("M_cloth_6f6b64", out cloth); }
                var sleeve = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                sleeve.name = "FP_Sleeve";
                var sc = sleeve.GetComponent<Collider>(); if (sc != null) UnityEngine.Object.DestroyImmediate(sc);
                sleeve.transform.SetParent(rigGo.transform, false);
                sleeve.layer = WaterLayer;
                Vector3 p0 = new Vector3(0.275f, -0.37f, 1.04f), p1 = new Vector3(0.64f, -0.56f, 0.26f);
                Vector3 d = p1 - p0;
                sleeve.transform.localPosition = (p0 + p1) * 0.5f;
                sleeve.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
                sleeve.transform.localScale = new Vector3(0.115f, d.magnitude * 0.5f, 0.115f);
                var sr = sleeve.GetComponent<Renderer>();
                if (sr != null)
                {
                    if (cloth != null) sr.sharedMaterial = cloth;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;
                }
            }

            // 3) 竿梢标记：鱼竿 Group 局部 (0, 3.8, 0)
            var tip = new GameObject("FP_RodTip").transform;
            tip.SetParent(asm, false);
            tip.localPosition = (rodGroup != null ? rodGroup.localPosition + rodGroup.localRotation * new Vector3(0f, 3.8f, 0f) : handAsm + new Vector3(-0.56f, 2.26f, 3.0f));

            // 4) 鱼线
            Shader unlit = Shader.Find("CinematicPond/Unlit");
            Material lineMat = CreateOrLoadMaterial(MaterialsDir + "/FP_Line.mat", unlit);
            lineMat.SetColor("_Color", new Color(0.93f, 0.91f, 0.82f, 0.85f).linear);
            lineMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            lineMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            lineMat.SetFloat("_ZWrite", 0f);
            lineMat.SetFloat("_Cull", (float)CullMode.Off);
            lineMat.renderQueue = 3150;   // 排在水面（Transparent 3000）之后绘制，否则鱼线会被半透明水面盖掉
            EditorUtility.SetDirty(lineMat);

            var lineGo = new GameObject("FP_Line");
            lineGo.transform.SetParent(rigGo.transform, false);
            lineGo.layer = WaterLayer;
            var lr = lineGo.AddComponent<LineRenderer>();
            lr.sharedMaterial = lineMat;
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.widthMultiplier = 0.018f;
            lr.numCapVertices = 2;
            lr.alignment = LineAlignment.View;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.textureMode = LineTextureMode.Stretch;

            pondCam.fpRigRoot = rigGo.transform;
            pondCam.fpRodTip = tip;
            pondCam.fpLine = lr;
            rigGo.SetActive(false);
        }

        /* ====================== 弹幕「加入」观众管理器 ====================== */

        static readonly Vector3[] JoinSlots =
        {
                new Vector3(-7.85f, 0.17f, 8.13f),
                new Vector3(-6.81f, 0.17f, 10.48f),
                new Vector3(-4.23f, 0.17f, 10.48f),
                new Vector3(-2.16f, 0.17f, 11.09f),
                new Vector3(0.00f, 0.17f, 11.30f),
                new Vector3(2.16f, 0.17f, 11.09f),
                new Vector3(4.23f, 0.17f, 10.48f),
                new Vector3(6.74f, 0.17f, 10.38f),
                new Vector3(7.85f, 0.17f, 8.13f),
                new Vector3(-11.16f, 0.17f, -1.77f),
                new Vector3(-11.16f, 0.17f, 1.77f),
                new Vector3(-10.75f, 0.17f, 3.49f),
                new Vector3(-10.07f, 0.17f, 5.13f),
                new Vector3(-9.53f, 0.17f, 6.92f),
                new Vector3(9.14f, 0.17f, 6.64f),
                new Vector3(10.07f, 0.17f, 5.13f),
                new Vector3(10.75f, 0.17f, 3.49f),
                new Vector3(11.16f, 0.17f, 1.77f),
                new Vector3(12.14f, 0.17f, 0.00f),
                new Vector3(11.28f, 0.17f, -1.79f),
                new Vector3(-12.76f, 0.17f, -1.00f),
                new Vector3(-13.84f, 0.17f, 1.09f),
                new Vector3(-12.45f, 0.17f, 2.99f),
                new Vector3(-11.83f, 0.17f, 4.90f),
                new Vector3(-10.91f, 0.17f, 6.69f),
                new Vector3(10.91f, 0.17f, 6.69f),
                new Vector3(11.83f, 0.17f, 4.90f),
                new Vector3(12.45f, 0.17f, 2.99f),
                new Vector3(12.76f, 0.17f, 1.00f),
                new Vector3(12.76f, 0.17f, -1.00f),
                new Vector3(5.65f, 0.17f, -9.79f),
                new Vector3(3.86f, 0.17f, -10.62f),
                new Vector3(1.96f, 0.17f, -11.13f),
                new Vector3(-1.96f, 0.17f, -11.13f),
                new Vector3(-4.11f, 0.17f, -11.30f),
                new Vector3(-5.65f, 0.17f, -9.79f),
                new Vector3(5.41f, 0.17f, -11.60f),
                new Vector3(2.77f, 0.17f, -12.50f),
                new Vector3(0.00f, 0.17f, -13.76f),
                new Vector3(-2.77f, 0.17f, -12.50f),
                new Vector3(-5.41f, 0.17f, -11.60f)
        };

        static ViewerJoinManager BuildJoinManager(ViewerActor[] initialViewers, ViewerActor[] templates, Camera cam, GiftDirector director)
        {
            var go = new GameObject("ViewerJoin");
            var mgr = go.AddComponent<ViewerJoinManager>();
            mgr.templates = templates;
            mgr.template = (templates != null && templates.Length > 0) ? templates[0] : null;
            mgr.viewersRoot = GameObject.Find("Viewers") != null ? GameObject.Find("Viewers").transform : null;
            mgr.cam = cam;
            mgr.giftDirector = director;
            mgr.initialViewers = initialViewers;
            mgr.slots = JoinSlots;
            mgr.lookCenter = new Vector3(0f, 0.6f, 0f);
            mgr.viewerScale = ViewerScale;
            mgr.tagHeight = ViewerTagHeight;
            mgr.tagScale = ViewerTagScale;
            mgr.tagTierStep = 0.50f;
            mgr.backRowRadius = 12.6f;
            mgr.backRowLift = 1.10f;
            mgr.simulateKey = true;
            return mgr;
        }

        static void BuildFish()
        {
            var root = new GameObject("FishSchool").transform;
            // 2026-12-18 全新程序化建模鱼（tools/gen_fish.py）：红白锦鲤 koi / 黄金鲤鱼 liyu / 银鲫 jiyu / 白条 baitiao
            // 体长归一化 1.0，这里按真实体长（米）缩放；yBase 压到水面下 0.85~1.0m，隐约可见即可
            var defs = new (string file, string key, float len)[]
            {
                ("Fish_koi.glb", "koi", 0.80f), ("Fish_liyu.glb", "liyu", 0.74f), ("Fish_jiyu.glb", "jiyu", 0.52f),
                ("Fish_baitiao.glb", "baitiao", 0.30f), ("Fish_koi.glb", "koi", 0.64f), ("Fish_liyu.glb", "liyu", 0.70f),
                ("Fish_jiyu.glb", "jiyu", 0.48f), ("Fish_koi.glb", "koi", 0.72f), ("Fish_baitiao.glb", "baitiao", 0.34f),
                ("Fish_liyu.glb", "liyu", 0.68f), ("Fish_jiyu.glb", "jiyu", 0.50f), ("Fish_koi.glb", "koi", 0.60f),
                ("Fish_baitiao.glb", "baitiao", 0.28f),
            };
            var templates = new Dictionary<string, GameObject>();
            var lib = new Dictionary<string, Material>(); // 鱼用 glTF 自带材质与贴图
            for (int i = 0; i < defs.Length; i++)
            {
                string file = defs[i].file;
                if (!templates.TryGetValue(file, out GameObject tpl) || tpl == null)
                {
                    string tmpName = "Tpl_" + defs[i].key;
                    var holder = LoadModel(ModelsDir + "/" + file, tmpName, null);
                    if (holder == null) continue;
                    holder.SetActive(false);
                    holder.transform.position = new Vector3(0f, -50f, 0f);
                    templates[file] = holder;
                    tpl = holder;
                }
                GameObject f = UnityEngine.Object.Instantiate(tpl, root);
                f.name = "Fish_" + defs[i].key + "_" + i;
                f.SetActive(true);
                f.transform.position = Vector3.zero;
                var sw = f.AddComponent<FishSwimmer>();
                sw.length = defs[i].len;
                sw.center = new Vector3(Mathf.Sin(i * 2.1f) * 3.0f + (i % 2 == 0 ? 1.5f : -1.5f), 0f, 0.2f + Mathf.Cos(i * 1.7f) * 1.8f);
                sw.radiusX = 1.5f + (i % 4) * 0.7f;
                sw.radiusZ = 1.2f + ((i + 2) % 3) * 0.78f;
                sw.speed = (0.26f + (i % 5) * 0.07f) * (i % 2 == 0 ? 1f : -1f);
                sw.yBase = -1.02f - (i % 3) * 0.04f;     // 水面下 1.02 ~ 1.10m，贴近池底（-1.18）
                sw.phase = i * 0.9f;
                sw.wiggle = 4.2f + (i % 3);
                // 默认潜在水底不渲染（场景里也关掉，编辑器和实机都看不到）；礼物触发时由 FishSwimmer.Surprise 亮出来
                foreach (var rr in f.GetComponentsInChildren<Renderer>(true)) rr.enabled = false;
            }
        }

        /* ====================== 礼物库 ====================== */
        static GiftDirector.GiftDef[] BuildGiftLibrary(Manifest m, Dictionary<string, Material> lib, Transform fxRuntime)
        {
            var library = new GameObject("FX_Library").transform;
            library.position = new Vector3(0f, -100f, 0f);

            var meta = new (string id, string name, string title, string desc, int price, float dur)[]
            {
                ("wand", "仙女棒", "星辉糊脸", "3D 星辉仙女棒绕头撒星屑，强制戴上仙辉金冠 4 秒。", 1, 4.4f),
                ("pill", "能力药丸", "药效上头", "巨型双色胶囊从天而降砸头，头变大 4 秒。", 10, 4.7f),
                ("mirror", "魔法镜", "魔镜照妖", "鎏金魔镜贴脸开大，爆炸头 + 小丑鼻 5 秒。", 19, 5.2f),
                ("donut", "甜甜圈", "甜甜圈雨", "巨型糖霜甜甜圈雨砸进鱼塘，主播被套头。", 52, 4.9f),
                ("battery", "能量电池", "十万伏特", "高压电瓶插塘，连锁闪电电翻主播与观众。", 99, 4.6f),
                ("heart", "爱的爆炸", "爱心核爆", "爱心炸弹空降塘心，冲击波把全员炸上天。", 199, 5.4f),
                ("mic", "派对话筒", "主播开嗓", "金色话筒怼到嘴边，音浪炸开全员摇摆。", 299, 6.1f),
                ("airdrop", "神秘空投", "黄金锦鲤出逃", "空投箱带降落伞砸进鱼塘，黄金锦鲤绕场狂飙。", 520, 6.6f),
                ("jet", "超能喷射", "主播原地起飞", "喷气背包点火，主播绕塘飞行，全场欢呼。", 1200, 7.6f),
            };

            var defs = new List<GiftDirector.GiftDef>();
            foreach (var g in meta)
            {
                var fx = LoadModel(ModelsDir + "/FX_" + g.id + ".glb", "FX_Tpl_" + g.id, library);
                if (fx != null)
                {
                    RemapMaterials(fx, lib);
                    fx.transform.localPosition = Vector3.zero;
                    fx.SetActive(false); // 取消激活，实际触发时由 GiftDirector 复制并激活
                }
                defs.Add(new GiftDirector.GiftDef { id = g.id, displayName = g.name, title = g.title, desc = g.desc, price = g.price, duration = g.dur, fxTemplate = fx });
            }
            return defs.ToArray();
        }

        /* ====================== 材质库 ====================== */
        static Dictionary<string, Material> CreateMaterials(Manifest m)
        {
            var lib = new Dictionary<string, Material>();
            var texCache = new Dictionary<string, Texture2D>();
            Shader std = Shader.Find("Standard");
            Shader unlit = Shader.Find("CinematicPond/Unlit");
            Shader glow = Shader.Find("CinematicPond/AdditiveGlow");
            Shader vcol = Shader.Find("CinematicPond/PondVertexColor");

            Texture2D Tex(string file, bool normal, bool linear)
            {
                if (string.IsNullOrEmpty(file)) return null;
                if (texCache.TryGetValue(file, out var t) && t != null) return t;
                t = EnsureTexture(file, TextureWrapMode.Repeat, normal, linear);
                texCache[file] = t;
                return t;
            }

            foreach (var rec in m.materials)
            {
                if (rec == null || string.IsNullOrEmpty(rec.name)) continue;
                string matPath = MaterialsDir + "/" + rec.name + ".mat";
                Color col = ParseHex(rec.color ?? "#ffffff");
                Color em = ParseHex(rec.emissive ?? "#000000");
                em.a = 1f;
                bool emissiveOn = rec.emissiveIntensity > 0f && em.maxColorComponent > 0.001f;
                Material mat;

                if (rec.@base == "Reed" || rec.vertexColors)
                {
                    mat = CreateOrLoadMaterial(matPath, vcol);
                    mat.SetColor("_Color", new Color(col.r * 0.8f, col.g * 0.76f, col.b * 0.62f, 1f).linear);
                    mat.SetFloat("_Ambient", 0.38f);
                }
                else if (rec.kind == "basic" || rec.@base == "Glow" || rec.@base == "Unlit")
                {
                    bool additive = rec.blending == "additive" || rec.@base == "Glow";
                    mat = CreateOrLoadMaterial(matPath, additive ? glow : unlit);
                    if (additive)
                    {
                        mat.SetColor("_Color", new Color(col.r, col.g, col.b, Mathf.Clamp01(rec.opacity <= 0f ? 1f : rec.opacity)).linear);
                        mat.SetFloat("_Intensity", 1.15f);
                        mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                        mat.SetFloat("_DstBlend", (float)BlendMode.One);
                    }
                    else
                    {
                        mat.SetColor("_Color", new Color(col.r, col.g, col.b, rec.opacity <= 0f ? 1f : rec.opacity).linear);
                        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                        mat.SetFloat("_ZWrite", rec.transparent ? 0f : 1f);
                        mat.SetFloat("_Cull", (float)CullMode.Off);
                    }
                }
                else
                {
                    mat = CreateOrLoadMaterial(matPath, std);
                    // Linear 色彩空间：Standard 材质的颜色按线性值使用，sRGB 色值要 .linear 转换
                    mat.SetColor("_Color", col.linear);
                    mat.SetFloat("_Metallic", Mathf.Clamp01(rec.metalness));
                    mat.SetFloat("_Glossiness", Mathf.Clamp01(1f - rec.roughness * 0.86f));
                    // 外湖：大面积低粗糙度金属水面在低角度阳光下会整片反白，压低金属度与光滑度，改成深蓝镜面
                    if (rec.name == "M_Flat_0d1e30")
                    {
                        mat.SetColor("_Color", ParseHex("#071522").linear);
                        mat.SetFloat("_Metallic", 0.05f);
                        mat.SetFloat("_Glossiness", 0.16f);
                    }
                    if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", rec.side == "double" ? (float)CullMode.Off : (float)CullMode.Back);

                    Texture2D albedo = Tex(rec.maps?.albedo, false, false);
                    Texture2D normal = Tex(rec.maps?.normal, true, true);
                    Texture2D emTex = Tex(rec.maps?.emissive, false, false);

                    mat.SetTexture("_MainTex", albedo);
                    if (normal != null)
                    {
                        mat.SetTexture("_BumpMap", normal);
                        mat.SetFloat("_BumpScale", 1f);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                    else mat.DisableKeyword("_NORMALMAP");

                    if (emissiveOn)
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", (em * rec.emissiveIntensity).linear);
                        if (emTex != null) mat.SetTexture("_EmissionMap", emTex);
                        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    }
                    else
                    {
                        mat.DisableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", Color.black);
                        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                    }

                    if (rec.transparent || rec.@base == "Glass")
                    {
                        mat.SetFloat("_Mode", 3f);
                        mat.SetOverrideTag("RenderType", "Transparent");
                        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                        mat.SetFloat("_ZWrite", 0f);
                        mat.EnableKeyword("_ALPHABLEND_ON");
                        mat.renderQueue = (int)RenderQueue.Transparent;
                    }
                    else
                    {
                        mat.SetFloat("_Mode", 0f);
                        mat.SetOverrideTag("RenderType", "Opaque");
                        mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                        mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                        mat.SetFloat("_ZWrite", 1f);
                        mat.DisableKeyword("_ALPHABLEND_ON");
                        mat.renderQueue = (int)RenderQueue.Geometry;
                    }
                }
                EditorUtility.SetDirty(mat);
                lib[rec.name] = mat;
            }
            return lib;
        }

        static Material CreateOrLoadMaterial(string path, Shader shader)
        {
            if (shader == null) { Debug.LogError("[CinematicPond] 找不到着色器，请确认 Shaders 目录已导入"); shader = Shader.Find("Standard"); }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                EnsureDir(Path.GetDirectoryName(path).Replace('\\', '/'));
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader) mat.shader = shader;
            return mat;
        }

        static Texture2D EnsureTexture(string file, TextureWrapMode wrap, bool isNormal, bool linear)
        {
            string path = TexturesDir + "/" + file;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) { Debug.LogWarning("[CinematicPond] 贴图缺失：" + path); return null; }
            bool dirty = false;
            TextureImporterType wantType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != wantType) { imp.textureType = wantType; dirty = true; }
            if (imp.wrapMode != wrap) { imp.wrapMode = wrap; dirty = true; }
            if (imp.anisoLevel < 4) { imp.anisoLevel = 4; dirty = true; }
            if (imp.mipmapEnabled == false && wrap == TextureWrapMode.Repeat) { imp.mipmapEnabled = true; dirty = true; }
            if (!isNormal && imp.sRGBTexture == linear) { imp.sRGBTexture = !linear; dirty = true; }
            if (dirty) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void RemapMaterials(GameObject root, Dictionary<string, Material> lib)
        {
            if (root == null) return;
            int hit = 0, miss = 0;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material src = mats[i];
                    if (src == null) continue;
                    string n = src.name;
                    int dot = n.IndexOf(" (Instance)", StringComparison.Ordinal);
                    if (dot > 0) n = n.Substring(0, dot);
                    if (lib.TryGetValue(n, out Material dst) && dst != null) { mats[i] = dst; hit++; }
                    else miss++;
                }
                r.sharedMaterials = mats;
            }
            Debug.Log($"[CinematicPond] 材质重映射 {root.name}：命中 {hit}，未命中（保留 glTF 自带材质）{miss}");
        }

        /* ====================== 模型加载（glTFast ScriptedImporter 预制体） ====================== */
        // GLB 位于 Assets/ 下时由 glTFast 的 GltfImporter 自动导入为预制体（主对象=glTF 场景根节点）。
        // 编辑器里直接实例化预制体，避免运行时 GltfImport 在编辑模式触发 DontDestroyOnLoad 报错。
        static GameObject LoadModel(string assetPath, string name, Transform parent)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) { Debug.LogError("[CinematicPond] 模型不存在或未被 glTFast 导入：" + assetPath); return null; }
            GameObject go = parent != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)
                : (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            return go;
        }

        /* ====================== 小工具 ====================== */
        static Manifest LoadManifest()
        {
            return JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath, System.Text.Encoding.UTF8));
        }

        static void EnsureDir(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return;
            dir = dir.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(dir)) return;
            string parent = Path.GetDirectoryName(dir).Replace('\\', '/');
            string leaf = Path.GetFileName(dir);
            EnsureDir(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        public static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform r = FindDeep(root.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        public static List<Transform> FindAllDeep(Transform root, string name)
        {
            var list = new List<Transform>();
            if (root == null) return list;
            if (root.name == name) list.Add(root);
            for (int i = 0; i < root.childCount; i++) list.AddRange(FindAllDeep(root.GetChild(i), name));
            return list;
        }

        static Color ParseHex(string hex)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out Color c)) return c;
            return Color.white;
        }

        static Vector3 ToVec(float[] a, Vector3 fallback)
        {
            if (a == null || a.Length < 3) return fallback;
            return new Vector3(a[0], a[1], a[2]);
        }

        static Vector4 ToVec(float[] a, Vector4 fallback)
        {
            if (a == null || a.Length < 3) return fallback;
            return new Vector4(a[0], a[1], a[2], a.Length > 3 ? a[3] : 0f);
        }

        static Color ToColor(float[] a, Color fallback)
        {
            if (a == null || a.Length < 3) return fallback;
            return new Color(a[0], a[1], a[2], 1f);
        }
    }
}
#endif
