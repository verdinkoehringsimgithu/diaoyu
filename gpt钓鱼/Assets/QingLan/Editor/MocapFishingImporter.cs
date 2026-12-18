using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using QingLan.Mocap;

namespace QingLan.EditorTools
{
    /// <summary>
    /// 将从 Pro Fishing Simulator 拆包的二进制骨骼/蒙皮/贴图与 164 条 Humanoid 动捕钓鱼动作
    /// 原生构建为 Unity 2022.3 可编辑资源：
    /// - Avatars/*.asset（55 骨骼完整 Humanoid Avatar）
    /// - Animations/01..05/*.anim（164 条标准 Humanoid AnimationClip，可在 Animation 窗口直接预览编辑，支持任意人形模型复用）
    /// - Controllers/FishingAngler.controller（含上半身左手摇轮叠加层 AvatarMask 的完整钓鱼状态机）
    /// - Prefabs/Male_Angler, Female_Angler, Rod_Spinning, Reel_Spinning, Rod_Pole 及装配好鱼竿/鱼线的即用预制体
    /// </summary>
    public static class MocapFishingImporter
    {
        public const string MocapRoot = "Assets/QingLan/MocapFishing";
        public const string SourceDir = MocapRoot + "/Editor/Source";
        public const string TexDir = MocapRoot + "/Textures";
        public const string MatDir = MocapRoot + "/Materials";
        public const string MeshDir = MocapRoot + "/Meshes";
        public const string AvatarDir = MocapRoot + "/Avatars";
        public const string AnimDir = MocapRoot + "/Animations";
        public const string CtrlDir = MocapRoot + "/Controllers";
        public const string PrefabDir = MocapRoot + "/Prefabs";
        public const string ShowcaseScenePath = "Assets/QingLan/Scenes/FishingMocapShowcase.unity";
        const string MarkerPrefab = PrefabDir + "/Male_Angler_Equipped_Spinning.prefab";

        [InitializeOnLoadMethod]
        static void AutoImportIfMissing()
        {
            if (Application.isBatchMode) return;
            if (!File.Exists(SourceDir + "/FishingClips.animbytes")) return;
            if (File.Exists(MarkerPrefab)) return;
            EditorApplication.delayCall += RunDelayedAutoImport;
        }

        static void RunDelayedAutoImport()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += RunDelayedAutoImport;
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(MarkerPrefab))
                return;
            BuildAllAssets();
        }

        [MenuItem("Tools/青岚湖/生成或刷新拆包钓鱼动作库与预制体", false, 20)]
        public static void BuildAllAssets()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("请先退出播放模式再生成拆包钓鱼资源。");
                return;
            }
            if (!File.Exists(SourceDir + "/FishingClips.animbytes"))
            {
                Debug.LogError("未找到拆包源文件: " + SourceDir + "/FishingClips.animbytes");
                return;
            }

            try
            {
                EnsureFolders();
                ConfigureNormalMaps();

                EditorUtility.DisplayProgressBar("拆包钓鱼动作库", "正在生成 164 条 Humanoid 钓鱼动作 (.anim)...", 0.15f);
                var clipDict = ImportAllAnimationClips(SourceDir + "/FishingClips.animbytes");

                EditorUtility.DisplayProgressBar("拆包钓鱼动作库", "正在配置钓鱼 AnimatorController 与摇轮遮罩层...", 0.55f);
                var controller = BuildFishingController(clipDict);

                EditorUtility.DisplayProgressBar("拆包钓鱼动作库", "正在构建鱼竿与纺车轮骨骼预制体...", 0.70f);
                var reelPrefab = ImportRigPrefab("Reel_Spinning", SourceDir + "/Reel_Spinning.rigbytes", null);
                var spinRodPrefab = ImportRigPrefab("Rod_Spinning", SourceDir + "/Rod_Spinning.rigbytes", null, go =>
                {
                    // 将纺车轮挂载到鱼竿轮座挂点 TerminalRest
                    Transform seat = LakeActor.Find(go.transform, "TerminalRest");
                    if (seat != null && reelPrefab != null)
                    {
                        var reelInst = (GameObject)PrefabUtility.InstantiatePrefab(reelPrefab, seat);
                        reelInst.name = "Reel_Spinning";
                        reelInst.transform.localPosition = Vector3.zero;
                        reelInst.transform.localRotation = Quaternion.identity;
                        reelInst.transform.localScale = Vector3.one;
                    }
                    var bender = go.AddComponent<MocapRodBender>();
                    bender.AutoDiscoverHierarchy();
                });

                var poleRodPrefab = ImportRigPrefab("Rod_Pole", SourceDir + "/Rod_Pole.rigbytes", null, go =>
                {
                    var bender = go.AddComponent<MocapRodBender>();
                    bender.maxPerJointAngle = 4.2f;
                    bender.AutoDiscoverHierarchy();
                });

                EditorUtility.DisplayProgressBar("拆包钓鱼动作库", "正在构建写实男女钓手与 55 骨骼 Humanoid Avatar...", 0.85f);
                var malePrefab = ImportRigPrefab("Male_Angler", SourceDir + "/Male_Angler.rigbytes", controller, go =>
                {
                    var outfit = go.AddComponent<MocapOutfitPreset>();
                    outfit.gender = MocapOutfitPreset.GenderType.Male;
                    outfit.presetIndex = 0;
                });

                var femalePrefab = ImportRigPrefab("Female_Angler", SourceDir + "/Female_Angler.rigbytes", controller, go =>
                {
                    var outfit = go.AddComponent<MocapOutfitPreset>();
                    outfit.gender = MocapOutfitPreset.GenderType.Female;
                    outfit.presetIndex = 0;
                });

                EditorUtility.DisplayProgressBar("拆包钓鱼动作库", "正在装配完整持竿即用预制体与动作校准...", 0.95f);
                AnimationClip refWaitClip = null;
                clipDict.TryGetValue("spinning_waiting_loop", out refWaitClip);

                BuildEquippedAnglerPrefab(
                    "Male_Angler_Equipped_Spinning",
                    malePrefab, spinRodPrefab, poleRodPrefab,
                    MocapFishingDriver.RodStyle.SpinningLure,
                    refWaitClip);

                BuildEquippedAnglerPrefab(
                    "Female_Angler_Equipped_Pole",
                    femalePrefab, spinRodPrefab, poleRodPrefab,
                    MocapFishingDriver.RodStyle.PoleFloat,
                    refWaitClip);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                var maleAv = AssetDatabase.LoadAssetAtPath<Avatar>(AvatarDir + "/Male_Angler_Avatar.asset");
                var femaleAv = AssetDatabase.LoadAssetAtPath<Avatar>(AvatarDir + "/Female_Angler_Avatar.asset");
                string report =
                    $"SUCCESS\nClips={clipDict.Count}\n" +
                    $"MaleAvatarValid={maleAv != null && maleAv.isValid} MaleAvatarHuman={maleAv != null && maleAv.isHuman}\n" +
                    $"FemaleAvatarValid={femaleAv != null && femaleAv.isValid} FemaleAvatarHuman={femaleAv != null && femaleAv.isHuman}\n" +
                    $"MaleEquipped={File.Exists(PrefabDir + "/Male_Angler_Equipped_Spinning.prefab")}\n" +
                    $"FemaleEquipped={File.Exists(PrefabDir + "/Female_Angler_Equipped_Pole.prefab")}\n";
                File.WriteAllText("Temp/MocapBuildReport.txt", report, Encoding.UTF8);

                Debug.Log($"[青岚湖·拆包钓鱼动作库] 构建完成！共生成 {clipDict.Count} 条 Humanoid .anim 钓鱼动作、男女钓手与柔性路亚竿/手竿/纺车轮预制体。位置：{MocapRoot}");
            }
            catch (Exception ex)
            {
                File.WriteAllText("Temp/MocapBuildReport.txt", "ERROR\n" + ex, Encoding.UTF8);
                Debug.LogException(ex);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static void EnsureFolders()
        {
            EnsureFolder("Assets/QingLan", "MocapFishing");
            foreach (var sub in new[] { "Materials", "Meshes", "Avatars", "Animations", "Controllers", "Prefabs" })
                EnsureFolder(MocapRoot, sub);
            foreach (var cat in new[] { "01_Idle_Locomotion", "02_Spinning_Lure", "03_Pole_Float", "04_Baitcasting_Fly", "05_Catch_Showcase_Bait" })
                EnsureFolder(AnimDir, cat);
        }

        static void EnsureFolder(string parent, string child)
        {
            string full = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, child);
        }

        static void ConfigureNormalMaps()
        {
            if (!Directory.Exists(TexDir)) return;
            foreach (var file in Directory.GetFiles(TexDir, "*.png"))
            {
                string fname = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                if (!fname.Contains("normal") && !fname.EndsWith("_n")) continue;
                string assetPath = file.Replace('\\', '/');
                var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    ti.SaveAndReimport();
                }
            }
        }

        static string ReadStr(BinaryReader r)
        {
            int len = (int)r.ReadUInt32();
            if (len <= 0) return string.Empty;
            return Encoding.UTF8.GetString(r.ReadBytes(len));
        }

        static string SanitizeName(string s)
        {
            if (string.IsNullOrEmpty(s)) return "Unnamed";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
                sb.Append((char.IsLetterOrDigit(c) || c == '_' || c == '-') ? c : '_');
            return sb.ToString();
        }

        static Dictionary<string, AnimationClip> ImportAllAnimationClips(string animBytesPath)
        {
            var result = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            string[] muscleNames = HumanTrait.MuscleName;

            AssetDatabase.StartAssetEditing();
            try
            {
                using (var r = new BinaryReader(File.OpenRead(animBytesPath)))
                {
                    uint magic = r.ReadUInt32();
                    uint ver = r.ReadUInt32();
                    if (magic != 0x4D43414E || ver != 1)
                        throw new InvalidDataException("FishingClips.animbytes 头格式不匹配");

                    int clipCount = (int)r.ReadUInt32();
                    for (int ci = 0; ci < clipCount; ci++)
                    {
                        string category = ReadStr(r);
                        string clipName = ReadStr(r);
                        float sampleRate = r.ReadSingle();
                        float startTime = r.ReadSingle();
                        float stopTime = r.ReadSingle();

                        bool loopTime = r.ReadByte() != 0;
                        bool loopBlend = r.ReadByte() != 0;
                        bool loopBlendOri = r.ReadByte() != 0;
                        bool loopBlendPosY = r.ReadByte() != 0;
                        bool loopBlendPosXZ = r.ReadByte() != 0;
                        bool keepOri = r.ReadByte() != 0;
                        bool keepPosY = r.ReadByte() != 0;
                        bool keepPosXZ = r.ReadByte() != 0;
                        bool heightFromFeet = r.ReadByte() != 0;
                        bool mirror = r.ReadByte() != 0;

                        float oriOffsetY = r.ReadSingle();
                        float level = r.ReadSingle();
                        float cycleOffset = r.ReadSingle();

                        int curveCount = (int)r.ReadUInt32();
                        string safeClipName = SanitizeName(clipName);
                        string assetPath = $"{AnimDir}/{category}/{safeClipName}.anim";

                        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
                        AnimationClip clip = existing != null ? existing : new AnimationClip();
                        if (existing != null) clip.ClearCurves();

                        clip.name = safeClipName;
                        clip.frameRate = sampleRate > 1f ? sampleRate : 30f;

                        for (int k = 0; k < curveCount; k++)
                        {
                            int attr = r.ReadInt32();
                            int keyCount = (int)r.ReadUInt32();
                            var keys = new Keyframe[keyCount];
                            for (int ki = 0; ki < keyCount; ki++)
                            {
                                float t = r.ReadSingle();
                                float v = r.ReadSingle();
                                float inT = r.ReadSingle();
                                float outT = r.ReadSingle();
                                keys[ki] = new Keyframe(t, v, inT, outT);
                            }

                            string propName = GetHumanoidAnimatorProperty(attr, muscleNames);
                            if (string.IsNullOrEmpty(propName)) continue;

                            var curve = new AnimationCurve(keys);
                            var binding = EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), propName);
                            AnimationUtility.SetEditorCurve(clip, binding, curve);
                        }

                        var settings = AnimationUtility.GetAnimationClipSettings(clip);
                        settings.startTime = startTime;
                        settings.stopTime = Mathf.Max(startTime + 0.0333f, stopTime);
                        settings.loopTime = loopTime || clipName.IndexOf("loop", StringComparison.OrdinalIgnoreCase) >= 0 || clipName.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0 || clipName.IndexOf("waiting", StringComparison.OrdinalIgnoreCase) >= 0 || clipName == "hand_reel_crank";
                        settings.loopBlend = loopBlend || settings.loopTime;
                        settings.loopBlendOrientation = true;
                        settings.loopBlendPositionY = true;
                        settings.loopBlendPositionXZ = true;
                        settings.keepOriginalOrientation = keepOri;
                        settings.keepOriginalPositionY = true;
                        settings.keepOriginalPositionXZ = keepPosXZ;
                        settings.heightFromFeet = heightFromFeet;
                        settings.mirror = mirror;
                        settings.orientationOffsetY = oriOffsetY;
                        settings.level = level;
                        settings.cycleOffset = cycleOffset;
                        AnimationUtility.SetAnimationClipSettings(clip, settings);

                        if (existing == null)
                            AssetDatabase.CreateAsset(clip, assetPath);
                        else
                            EditorUtility.SetDirty(clip);

                        result[clipName] = clip;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            // 重新加载一次确保持久化引用稳定
            var keysList = new List<string>(result.Keys);
            foreach (string k in keysList)
            {
                var c = result[k];
                string p = AssetDatabase.GetAssetPath(c);
                if (!string.IsNullOrEmpty(p))
                    result[k] = AssetDatabase.LoadAssetAtPath<AnimationClip>(p);
            }
            return result;
        }

        static string GetHumanoidAnimatorProperty(int attr, string[] muscleNames)
        {
            switch (attr)
            {
                case 7: return "RootT.x";
                case 8: return "RootT.y";
                case 9: return "RootT.z";
                case 10: return "RootQ.x";
                case 11: return "RootQ.y";
                case 12: return "RootQ.z";
                case 13: return "RootQ.w";
                default:
                    int mIdx = attr - 42;
                    if (mIdx >= 0 && mIdx < muscleNames.Length)
                        return muscleNames[mIdx];
                    return null;
            }
        }

        static AnimatorController BuildFishingController(Dictionary<string, AnimationClip> clips)
        {
            string maskPath = CtrlDir + "/LeftArm_ReelMask.mask";
            AvatarMask reelMask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
            if (reelMask == null)
            {
                reelMask = new AvatarMask();
                for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                {
                    var part = (AvatarMaskBodyPart)i;
                    bool enable = (part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.LeftFingers);
                    reelMask.SetHumanoidBodyPartActive(part, enable);
                }
                AssetDatabase.CreateAsset(reelMask, maskPath);
            }

            string ctrlPath = CtrlDir + "/FishingAngler.controller";
            if (File.Exists(ctrlPath))
                AssetDatabase.DeleteAsset(ctrlPath);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var baseSm = ctrl.layers[0].stateMachine;

            AnimationClip GetClip(string key, string fallback = "stand_idle")
            {
                if (clips.TryGetValue(key, out var c) && c != null) return c;
                if (clips.TryGetValue(fallback, out var fb) && fb != null) return fb;
                return null;
            }

            void AddState(AnimatorStateMachine sm, string stateName, string clipKey, Vector3 pos, bool isDefault = false)
            {
                var st = sm.AddState(stateName, pos);
                st.motion = GetClip(clipKey);
                if (isDefault) sm.defaultState = st;
            }

            // 1. 基础待机与移动
            AddState(baseSm, "Stand_Idle", "stand_idle", new Vector3(260, 0, 0), true);
            AddState(baseSm, "Stand_Idle_Freehand", "stand_idle_freehand", new Vector3(260, 60, 0));
            AddState(baseSm, "Stand_Female_Idle", "stand_female_idle_free", new Vector3(260, 120, 0));
            AddState(baseSm, "Walk_Forward", "walk_forward", new Vector3(260, 180, 0));
            AddState(baseSm, "Run_Forward", "run_forward", new Vector3(260, 240, 0));
            AddState(baseSm, "Boat_Drive_Idle", "small_boat_drive_idle", new Vector3(260, 300, 0));

            // 2. 路亚纺车竿全套状态（Spinning / Lure）
            AddState(baseSm, "Spin_EquipReady", "idle_to_spinning_ready_step03", new Vector3(540, 0, 0));
            AddState(baseSm, "Spin_CastUp_Windup", "spinning_cast_up_step01", new Vector3(540, 60, 0));
            AddState(baseSm, "Spin_CastUp_Throw", "spinning_cast_up_bigmove_step02", new Vector3(540, 120, 0));
            AddState(baseSm, "Spin_CastUp_ToWait", "cast_up_step02_big_move_to_waiting", new Vector3(540, 180, 0));

            AddState(baseSm, "Spin_CastSide_Windup", "spinning_cast_side_step01", new Vector3(780, 60, 0));
            AddState(baseSm, "Spin_CastSide_Throw", "spinning_cast_side_step02", new Vector3(780, 120, 0));
            AddState(baseSm, "Spin_CastSide_ToWait", "spinning_cast_side_step02_to_waiting", new Vector3(780, 180, 0));

            AddState(baseSm, "Spin_CastOneHand_Windup", "spinning_cast_onehand_step01", new Vector3(1020, 60, 0));
            AddState(baseSm, "Spin_CastOneHand_Throw", "spinning_cast_onehand_step02", new Vector3(1020, 120, 0));
            AddState(baseSm, "Spin_CastOneHand_ToWait", "spinning_cast_onehand_step02_to_waiting", new Vector3(1020, 180, 0));

            AddState(baseSm, "Spin_CastSkip_Windup", "spinning_cast_skipping_step01", new Vector3(1260, 60, 0));
            AddState(baseSm, "Spin_CastSkip_Throw", "spinning_cast_skipping_step02", new Vector3(1260, 120, 0));
            AddState(baseSm, "Spin_CastSkip_ToWait", "spinning_cast_skipping_step02_to_waiting", new Vector3(1260, 180, 0));

            AddState(baseSm, "Spin_Waiting_Loop", "spinning_waiting_loop", new Vector3(540, 260, 0));
            AddState(baseSm, "Spin_Waiting_Up", "spinning_waiting_up_loop", new Vector3(540, 320, 0));
            AddState(baseSm, "Spin_Waiting_Down", "spinning_waiting_dw_loop", new Vector3(540, 380, 0));
            AddState(baseSm, "Waiting_Fidget01", "waiting_random01", new Vector3(780, 260, 0));
            AddState(baseSm, "Waiting_Fidget02", "waiting_random02", new Vector3(780, 320, 0));

            AddState(baseSm, "Spin_Twitch_Up", "Twitch_Up", new Vector3(1020, 260, 0));
            AddState(baseSm, "Spin_Twitch_Side", "Twitch_Side", new Vector3(1020, 320, 0));
            AddState(baseSm, "Spin_Twitch_Down", "Twitch_Down", new Vector3(1020, 380, 0));

            AddState(baseSm, "Spin_Strike", "spinning_strike", new Vector3(540, 450, 0));
            AddState(baseSm, "Spin_LandingNet", "spinning_waiting_to_landing_net", new Vector3(540, 510, 0));

            // 3. 台钓手竿全套状态（Pole / Float）
            AddState(baseSm, "Pole_EquipReady", "idle_to_pole_ready", new Vector3(540, 600, 0));
            AddState(baseSm, "Pole_ReadyIdle", "pole_ready_idle", new Vector3(540, 660, 0));
            AddState(baseSm, "Pole_CastRelease", "pole_ready_to_release", new Vector3(540, 720, 0));
            AddState(baseSm, "Pole_Waiting_Mid", "pole_waiting_mid_loop", new Vector3(540, 780, 0));
            AddState(baseSm, "Pole_Waiting_Up", "pole_waiting_up_loop", new Vector3(780, 780, 0));
            AddState(baseSm, "Pole_Retrieve", "pole_retrieve", new Vector3(540, 840, 0));
            AddState(baseSm, "Pole_Strike", "pole_strike", new Vector3(540, 900, 0));
            AddState(baseSm, "Pole_PutDownRod", "pole_put_down_rod", new Vector3(540, 960, 0));

            // 4. 飞蝇钓与手抛打窝 & 渔获抱鱼展示
            AddState(baseSm, "Fly_CastLoop", "flyfishing_step02_loop", new Vector3(1020, 600, 0));
            AddState(baseSm, "Fly_Reel", "flyfishing_reel", new Vector3(1020, 660, 0));
            AddState(baseSm, "Fly_Strike", "flyfishing_strike", new Vector3(1020, 720, 0));
            AddState(baseSm, "Bait_ThrowByHand", "BaitByHandThrow", new Vector3(1020, 780, 0));

            AddState(baseSm, "Catch_BigFish_Hold", "getfish_big_idle", new Vector3(1020, 860, 0));
            AddState(baseSm, "Catch_Pike_Hold", "getfish_pike", new Vector3(1020, 920, 0));
            AddState(baseSm, "Catch_Trout_Photo", "trout_photography", new Vector3(1260, 860, 0));
            AddState(baseSm, "Catch_SmallFish_Photo", "small_fish_photography", new Vector3(1260, 920, 0));
            AddState(baseSm, "Catch_Shark_Photo", "shark_photography", new Vector3(1260, 980, 0));

            // 添加第 2 层：左手摇轮收线叠加遮罩层（UpperBody LeftArm Mask）
            var reelLayerSm = new AnimatorStateMachine { name = "LeftHand_Reel_Layer", hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(reelLayerSm, ctrl);
            var crankState = reelLayerSm.AddState("Hand_Reel_Crank", new Vector3(280, 80, 0));
            crankState.motion = GetClip("hand_reel_crank", "spinning_waiting_loop");
            reelLayerSm.defaultState = crankState;

            var layers = ctrl.layers;
            var newLayers = new AnimatorControllerLayer[2];
            newLayers[0] = layers[0];
            newLayers[1] = new AnimatorControllerLayer
            {
                name = "LeftHand_Reel",
                stateMachine = reelLayerSm,
                avatarMask = reelMask,
                blendingMode = AnimatorLayerBlendingMode.Override,
                defaultWeight = 0f
            };
            ctrl.layers = newLayers;

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        class NodeSpec
        {
            public string name;
            public int parent;
            public bool active;
            public Vector3 pos;
            public Quaternion rot;
            public Vector3 scl;
            public byte rtype;
            public int meshIdx;
            public int[] matIndices;
            public int rootBone;
            public int[] boneIndices;
        }

        static GameObject ImportRigPrefab(
            string rigKey,
            string rigBytesPath,
            RuntimeAnimatorController controller,
            Action<GameObject> postConfigure = null)
        {
            using (var r = new BinaryReader(File.OpenRead(rigBytesPath)))
            {
                uint magic = r.ReadUInt32();
                uint ver = r.ReadUInt32();
                if (magic != 0x4D435247 || ver != 1)
                    throw new InvalidDataException(rigBytesPath + " 头格式错误");

                // 1. Materials
                int matCount = (int)r.ReadUInt32();
                var mats = new Material[matCount];
                for (int i = 0; i < matCount; i++)
                {
                    string mName = SanitizeName(ReadStr(r));
                    int mode = r.ReadInt32();
                    string albedoTex = ReadStr(r);
                    Color col = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    string normalTex = ReadStr(r);
                    string metalTex = ReadStr(r);
                    float metallic = r.ReadSingle();
                    float smoothness = r.ReadSingle();

                    string matPath = $"{MatDir}/{rigKey}_{mName}.mat";
                    Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (mat == null)
                    {
                        mat = new Material(Shader.Find("Standard")) { name = mName };
                        AssetDatabase.CreateAsset(mat, matPath);
                    }
                    mat.color = col;
                    mat.SetFloat("_Metallic", metallic);
                    mat.SetFloat("_Glossiness", Mathf.Clamp(smoothness, 0.1f, 0.85f));

                    if (!string.IsNullOrEmpty(albedoTex))
                    {
                        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{albedoTex}.png");
                        if (tex != null) mat.mainTexture = tex;
                    }
                    if (!string.IsNullOrEmpty(normalTex))
                    {
                        var ntex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{normalTex}.png");
                        if (ntex != null)
                        {
                            mat.EnableKeyword("_NORMALMAP");
                            mat.SetTexture("_BumpMap", ntex);
                        }
                    }
                    if (!string.IsNullOrEmpty(metalTex))
                    {
                        var mtex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{metalTex}.png");
                        if (mtex != null)
                        {
                            mat.EnableKeyword("_METALLICGLOSSMAP");
                            mat.SetTexture("_MetallicGlossMap", mtex);
                        }
                    }

                    if (mode == 1) // Cutout (Hair / Eyelash)
                    {
                        mat.SetFloat("_Mode", 1f);
                        mat.SetFloat("_Cutoff", 0.35f);
                        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                        mat.SetInt("_ZWrite", 1);
                        mat.EnableKeyword("_ALPHATEST_ON");
                        mat.DisableKeyword("_ALPHABLEND_ON");
                        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                    }
                    EditorUtility.SetDirty(mat);
                    mats[i] = mat;
                }

                // 2. Meshes
                int meshCount = (int)r.ReadUInt32();
                var meshes = new Mesh[meshCount];
                AssetDatabase.StartAssetEditing();
                try
                {
                    for (int mi = 0; mi < meshCount; mi++)
                    {
                        string rawMeshName = SanitizeName(ReadStr(r));
                        int vc = (int)r.ReadUInt32();
                        uint flags = r.ReadUInt32();

                        var verts = new Vector3[vc];
                        for (int v = 0; v < vc; v++)
                            verts[v] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

                        Vector3[] norms = null;
                        if ((flags & 1) != 0)
                        {
                            norms = new Vector3[vc];
                            for (int v = 0; v < vc; v++)
                                norms[v] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        }

                        Vector4[] tans = null;
                        if ((flags & 2) != 0)
                        {
                            tans = new Vector4[vc];
                            for (int v = 0; v < vc; v++)
                                tans[v] = new Vector4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        }

                        Color32[] cols = null;
                        if ((flags & 4) != 0)
                        {
                            cols = new Color32[vc];
                            for (int v = 0; v < vc; v++)
                                cols[v] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                        }

                        Vector2[] uv0 = null;
                        if ((flags & 8) != 0)
                        {
                            uv0 = new Vector2[vc];
                            for (int v = 0; v < vc; v++)
                                uv0[v] = new Vector2(r.ReadSingle(), r.ReadSingle());
                        }

                        Vector2[] uv1 = null;
                        if ((flags & 16) != 0)
                        {
                            uv1 = new Vector2[vc];
                            for (int v = 0; v < vc; v++)
                                uv1[v] = new Vector2(r.ReadSingle(), r.ReadSingle());
                        }

                        BoneWeight[] bws = null;
                        Matrix4x4[] bindPoses = null;
                        if ((flags & 32) != 0)
                        {
                            var wRaw = new Vector4[vc];
                            for (int v = 0; v < vc; v++)
                                wRaw[v] = new Vector4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                            var iRaw = new int[vc * 4];
                            for (int k = 0; k < vc * 4; k++)
                                iRaw[k] = r.ReadInt32();

                            int bpc = (int)r.ReadUInt32();
                            bindPoses = new Matrix4x4[bpc];
                            for (int b = 0; b < bpc; b++)
                            {
                                var m = new Matrix4x4();
                                m.m00 = r.ReadSingle(); m.m01 = r.ReadSingle(); m.m02 = r.ReadSingle(); m.m03 = r.ReadSingle();
                                m.m10 = r.ReadSingle(); m.m11 = r.ReadSingle(); m.m12 = r.ReadSingle(); m.m13 = r.ReadSingle();
                                m.m20 = r.ReadSingle(); m.m21 = r.ReadSingle(); m.m22 = r.ReadSingle(); m.m23 = r.ReadSingle();
                                m.m30 = r.ReadSingle(); m.m31 = r.ReadSingle(); m.m32 = r.ReadSingle(); m.m33 = r.ReadSingle();
                                bindPoses[b] = m;
                            }

                            int maxBone = Mathf.Max(0, bpc - 1);
                            bws = new BoneWeight[vc];
                            for (int v = 0; v < vc; v++)
                            {
                                Vector4 w = wRaw[v];
                                float sum = w.x + w.y + w.z + w.w;
                                if (sum > 0.0001f) w /= sum;
                                else w = new Vector4(1f, 0f, 0f, 0f);

                                bws[v] = new BoneWeight
                                {
                                    weight0 = w.x,
                                    weight1 = w.y,
                                    weight2 = w.z,
                                    weight3 = w.w,
                                    boneIndex0 = Mathf.Clamp(iRaw[v * 4 + 0], 0, maxBone),
                                    boneIndex1 = Mathf.Clamp(iRaw[v * 4 + 1], 0, maxBone),
                                    boneIndex2 = Mathf.Clamp(iRaw[v * 4 + 2], 0, maxBone),
                                    boneIndex3 = Mathf.Clamp(iRaw[v * 4 + 3], 0, maxBone),
                                };
                            }
                        }

                        int smCount = (int)r.ReadUInt32();
                        var subTris = new int[smCount][];
                        for (int s = 0; s < smCount; s++)
                        {
                            int ic = (int)r.ReadUInt32();
                            var tris = new int[ic];
                            for (int k = 0; k < ic; k++)
                                tris[k] = r.ReadUInt16();
                            subTris[s] = tris;
                        }

                        string meshAssetPath = $"{MeshDir}/{rigKey}_{mi:00}_{rawMeshName}.asset";
                        Mesh existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath);
                        Mesh mesh = existingMesh != null ? existingMesh : new Mesh();
                        if (existingMesh != null) mesh.Clear();

                        mesh.name = rawMeshName;
                        mesh.vertices = verts;
                        if (norms != null) mesh.normals = norms;
                        if (tans != null) mesh.tangents = tans;
                        if (cols != null) mesh.colors32 = cols;
                        if (uv0 != null) mesh.uv = uv0;
                        if (uv1 != null) mesh.uv2 = uv1;
                        if (bws != null && bindPoses != null && bindPoses.Length > 0)
                        {
                            mesh.boneWeights = bws;
                            mesh.bindposes = bindPoses;
                        }
                        mesh.subMeshCount = smCount;
                        for (int s = 0; s < smCount; s++)
                            mesh.SetTriangles(subTris[s], s, false);
                        if (norms == null) mesh.RecalculateNormals();
                        mesh.RecalculateBounds();

                        if (existingMesh == null)
                            AssetDatabase.CreateAsset(mesh, meshAssetPath);
                        else
                            EditorUtility.SetDirty(mesh);

                        meshes[mi] = mesh;
                    }
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                }

                for (int mi = 0; mi < meshCount; mi++)
                {
                    string p = AssetDatabase.GetAssetPath(meshes[mi]);
                    if (!string.IsNullOrEmpty(p))
                        meshes[mi] = AssetDatabase.LoadAssetAtPath<Mesh>(p);
                }

                // 3. Hierarchy Nodes
                int nodeCount = (int)r.ReadUInt32();
                var specs = new NodeSpec[nodeCount];
                var gos = new GameObject[nodeCount];

                for (int i = 0; i < nodeCount; i++)
                {
                    var ns = new NodeSpec
                    {
                        name = ReadStr(r),
                        parent = r.ReadInt32(),
                        active = r.ReadByte() != 0,
                        pos = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()),
                        rot = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()),
                        scl = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()),
                        rtype = r.ReadByte()
                    };
                    if (ns.rtype != 0)
                    {
                        ns.meshIdx = r.ReadInt32();
                        int mc = (int)r.ReadUInt32();
                        ns.matIndices = new int[mc];
                        for (int k = 0; k < mc; k++) ns.matIndices[k] = r.ReadInt32();
                        if (ns.rtype == 2)
                        {
                            ns.rootBone = r.ReadInt32();
                            int bc = (int)r.ReadUInt32();
                            ns.boneIndices = new int[bc];
                            for (int k = 0; k < bc; k++) ns.boneIndices[k] = r.ReadInt32();
                        }
                    }
                    specs[i] = ns;
                }

                try
                {
                    for (int i = 0; i < nodeCount; i++)
                    {
                        var ns = specs[i];
                        var go = new GameObject(i == 0 ? rigKey : ns.name);
                        gos[i] = go;
                        if (ns.parent >= 0)
                            go.transform.SetParent(gos[ns.parent].transform, false);
                        go.transform.localPosition = ns.pos;
                        go.transform.localRotation = ns.rot;
                        go.transform.localScale = ns.scl;
                        go.SetActive(ns.active);
                    }

                    // 4. Optional Humanoid Avatar
                    bool hasAvatar = r.ReadByte() != 0;
                    Avatar builtAvatar = null;
                    if (hasAvatar)
                    {
                        string avName = ReadStr(r);
                        float armTwist = r.ReadSingle();
                        float foreArmTwist = r.ReadSingle();
                        float upperLegTwist = r.ReadSingle();
                        float legTwist = r.ReadSingle();
                        float armStretch = r.ReadSingle();
                        float legStretch = r.ReadSingle();
                        float feetSpacing = r.ReadSingle();

                        int tPoseCount = (int)r.ReadUInt32();
                        var tPoseMap = new Dictionary<int, (Vector3 p, Quaternion q, Vector3 s)>();
                        for (int i = 0; i < tPoseCount; i++)
                        {
                            int nidx = r.ReadInt32();
                            ReadStr(r); // boneName
                            var tp = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                            var tq = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                            var ts = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                            if (nidx >= 0) tPoseMap[nidx] = (tp, tq, ts);
                        }

                        int hBoneCount = (int)r.ReadUInt32();
                        var humanBones = new List<HumanBone>(hBoneCount);
                        string[] traitBoneNames = HumanTrait.BoneName;
                        for (int i = 0; i < hBoneCount; i++)
                        {
                            int rawIdx = r.ReadInt32();
                            string bName = ReadStr(r);
                            int traitIdx = rawIdx < 9 ? rawIdx : (rawIdx == 9 ? (int)HumanBodyBones.UpperChest : rawIdx - 1);
                            if (traitIdx >= 0 && traitIdx < traitBoneNames.Length)
                            {
                                var hb = new HumanBone
                                {
                                    humanName = traitBoneNames[traitIdx],
                                    boneName = bName
                                };
                                hb.limit.useDefaultValues = true;
                                humanBones.Add(hb);
                            }
                        }

                        // 构建完整 SkeletonBone 列表并临时切到标准 T-Pose 生成 Humanoid Avatar
                        var skelBones = new SkeletonBone[nodeCount];
                        for (int i = 0; i < nodeCount; i++)
                        {
                            Vector3 sp = i == 0 ? Vector3.zero : specs[i].pos;
                            Quaternion sq = i == 0 ? Quaternion.identity : specs[i].rot;
                            Vector3 ss = i == 0 ? Vector3.one : specs[i].scl;
                            if (i > 0 && tPoseMap.TryGetValue(i, out var tpv))
                            {
                                sp = tpv.p; sq = tpv.q; ss = tpv.s;
                                gos[i].transform.localPosition = sp;
                                gos[i].transform.localRotation = sq;
                                gos[i].transform.localScale = ss;
                            }
                            skelBones[i] = new SkeletonBone
                            {
                                name = gos[i].name,
                                position = sp,
                                rotation = sq,
                                scale = ss
                            };
                        }

                        var hd = new HumanDescription
                        {
                            human = humanBones.ToArray(),
                            skeleton = skelBones,
                            upperArmTwist = armTwist,
                            lowerArmTwist = foreArmTwist,
                            upperLegTwist = upperLegTwist,
                            lowerLegTwist = legTwist,
                            armStretch = armStretch,
                            legStretch = legStretch,
                            feetSpacing = feetSpacing,
                            hasTranslationDoF = false
                        };

                        builtAvatar = AvatarBuilder.BuildHumanAvatar(gos[0], hd);
                        builtAvatar.name = rigKey + "_Avatar";

                        // 恢复原始绑定姿态
                        for (int i = 1; i < nodeCount; i++)
                        {
                            gos[i].transform.localPosition = specs[i].pos;
                            gos[i].transform.localRotation = specs[i].rot;
                            gos[i].transform.localScale = specs[i].scl;
                        }

                        string avPath = $"{AvatarDir}/{rigKey}_Avatar.asset";
                        if (File.Exists(avPath)) AssetDatabase.DeleteAsset(avPath);
                        AssetDatabase.CreateAsset(builtAvatar, avPath);
                        builtAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(avPath);

                        if (builtAvatar == null || !builtAvatar.isValid || !builtAvatar.isHuman)
                            Debug.LogError($"Avatar 构建异常: {rigKey} valid={builtAvatar?.isValid} human={builtAvatar?.isHuman}");

                        var animator = gos[0].AddComponent<Animator>();
                        animator.avatar = builtAvatar;
                        animator.runtimeAnimatorController = controller;
                        animator.applyRootMotion = false;
                        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    }

                    // 5. 挂载渲染组件
                    for (int i = 0; i < nodeCount; i++)
                    {
                        var ns = specs[i];
                        if (ns.rtype == 0 || ns.meshIdx < 0 || ns.meshIdx >= meshes.Length) continue;

                        var assignedMats = new Material[ns.matIndices.Length];
                        for (int k = 0; k < ns.matIndices.Length; k++)
                        {
                            int mi = ns.matIndices[k];
                            assignedMats[k] = (mi >= 0 && mi < mats.Length) ? mats[mi] : mats[0];
                        }

                        if (ns.rtype == 1)
                        {
                            var mf = gos[i].AddComponent<MeshFilter>();
                            mf.sharedMesh = meshes[ns.meshIdx];
                            var mr = gos[i].AddComponent<MeshRenderer>();
                            mr.sharedMaterials = assignedMats;
                        }
                        else if (ns.rtype == 2)
                        {
                            var smr = gos[i].AddComponent<SkinnedMeshRenderer>();
                            smr.sharedMesh = meshes[ns.meshIdx];
                            smr.sharedMaterials = assignedMats;
                            if (ns.rootBone >= 0 && ns.rootBone < gos.Length)
                                smr.rootBone = gos[ns.rootBone].transform;
                            var boneTrs = new Transform[ns.boneIndices.Length];
                            for (int b = 0; b < ns.boneIndices.Length; b++)
                            {
                                int bi = ns.boneIndices[b];
                                boneTrs[b] = (bi >= 0 && bi < gos.Length) ? gos[bi].transform : gos[0].transform;
                            }
                            smr.bones = boneTrs;
                            smr.updateWhenOffscreen = true;
                        }
                    }

                    postConfigure?.Invoke(gos[0]);

                    string prefabPath = $"{PrefabDir}/{rigKey}.prefab";
                    var prefab = PrefabUtility.SaveAsPrefabAsset(gos[0], prefabPath);
                    return prefab;
                }
                finally
                {
                    if (gos[0] != null)
                        UnityEngine.Object.DestroyImmediate(gos[0]);
                }
            }
        }

        static GameObject BuildEquippedAnglerPrefab(
            string prefabName,
            GameObject anglerPrefab,
            GameObject spinRodPrefab,
            GameObject poleRodPrefab,
            MocapFishingDriver.RodStyle defaultStyle,
            AnimationClip refWaitClip)
        {
            if (anglerPrefab == null) return null;
            var root = (GameObject)PrefabUtility.InstantiatePrefab(anglerPrefab);
            root.name = prefabName;

            try
            {
                Transform rodAttach = LakeActor.Find(root.transform, "RodAttach");
                if (rodAttach == null) rodAttach = LakeActor.Find(root.transform, "Character01_RightHand");

                // 采样持竿待机帧自动校准鱼竿握把方向（使竿尖朝前上方，渔轮朝下对准左手摇柄）
                Quaternion calibratedLocalRot = Quaternion.Euler(0f, 180f, 180f);
                if (refWaitClip != null && rodAttach != null)
                {
                    refWaitClip.SampleAnimation(root, 0.2f);
                    Vector3 desiredFwdWorld = (root.transform.forward + Vector3.up * 0.52f).normalized;
                    Vector3 desiredUpWorld = Vector3.Cross(desiredFwdWorld, root.transform.right).normalized;
                    Quaternion desiredWorldRot = Quaternion.LookRotation(desiredFwdWorld, desiredUpWorld);
                    calibratedLocalRot = Quaternion.Inverse(rodAttach.rotation) * desiredWorldRot;
                }

                // 恢复预制体默认姿态：重新实例化一份干净的再写入校准出的握持挂点旋转
                UnityEngine.Object.DestroyImmediate(root);
                root = (GameObject)PrefabUtility.InstantiatePrefab(anglerPrefab);
                root.name = prefabName;
                rodAttach = LakeActor.Find(root.transform, "RodAttach");
                if (rodAttach == null) rodAttach = LakeActor.Find(root.transform, "Character01_RightHand");

                var gripSocket = new GameObject("RodGripSocket").transform;
                gripSocket.SetParent(rodAttach, false);
                gripSocket.localPosition = Vector3.zero;
                gripSocket.localRotation = calibratedLocalRot;
                gripSocket.localScale = Vector3.one;

                // 创建默认银丝材质用于鱼线
                Material lineMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/QingLan/Materials/Ribbon.mat");
                if (lineMat == null)
                    lineMat = new Material(Shader.Find("Sprites/Default"));

                MocapRodBender spinBender = null;
                if (spinRodPrefab != null)
                {
                    var sr = (GameObject)PrefabUtility.InstantiatePrefab(spinRodPrefab, gripSocket);
                    sr.name = "Rod_Spinning";
                    sr.transform.localPosition = Vector3.zero;
                    sr.transform.localRotation = Quaternion.identity;
                    spinBender = sr.GetComponent<MocapRodBender>();
                    AttachFishingLineRenderer(sr, spinBender, lineMat);
                }

                MocapRodBender poleBender = null;
                if (poleRodPrefab != null)
                {
                    var pr = (GameObject)PrefabUtility.InstantiatePrefab(poleRodPrefab, gripSocket);
                    pr.name = "Rod_Pole";
                    pr.transform.localPosition = Vector3.zero;
                    pr.transform.localRotation = Quaternion.identity;
                    poleBender = pr.GetComponent<MocapRodBender>();
                    AttachFishingLineRenderer(pr, poleBender, lineMat);
                }

                // 创建跟随鱼漂节点
                var bobberGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bobberGo.name = "MocapBobber";
                UnityEngine.Object.DestroyImmediate(bobberGo.GetComponent<Collider>());
                bobberGo.transform.SetParent(root.transform, false);
                bobberGo.transform.localPosition = new Vector3(0f, 0.05f, 6.5f);
                bobberGo.transform.localScale = new Vector3(0.11f, 0.19f, 0.11f);
                Material flameMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/QingLan/Materials/Flame.mat");
                if (flameMat != null)
                    bobberGo.GetComponent<Renderer>().sharedMaterial = flameMat;

                var driver = root.AddComponent<MocapFishingDriver>();
                driver.animator = root.GetComponent<Animator>();
                driver.spinningRod = spinBender;
                driver.poleRod = poleBender;
                driver.bobberTarget = bobberGo.transform;
                driver.rodStyle = defaultStyle;
                driver.ApplyRodVisibility();

                string outPath = $"{PrefabDir}/{prefabName}.prefab";
                return PrefabUtility.SaveAsPrefabAsset(root, outPath);
            }
            finally
            {
                if (root != null)
                    UnityEngine.Object.DestroyImmediate(root);
            }
        }

        static void AttachFishingLineRenderer(GameObject rodGo, MocapRodBender bender, Material lineMat)
        {
            if (bender == null) return;
                var lineGo = new GameObject("FishingLine");
            lineGo.transform.SetParent(rodGo.transform, false);
            var lr = lineGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.sharedMaterial = lineMat;
            lr.startWidth = 0.008f;
            lr.endWidth = 0.006f;
            Color c = new Color(0.95f, 0.88f, 0.65f, 0.82f);
            lr.startColor = c;
            lr.endColor = c;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bender.lineRenderer = lr;
        }

        [MenuItem("Tools/青岚湖/打开拆包钓鱼动作库预览场", false, 21)]
        public static void OpenOrBuildShowcaseScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("请先退出播放模式再切换预览场场景。");
                return;
            }
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (!File.Exists(MarkerPrefab))
                BuildAllAssets();

            EnsureFolder("Assets/QingLan", "Scenes");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                UnityEditor.SceneManagement.NewSceneMode.Single);

            // 复用青岚湖水面、栈桥与月光环境，保证预览光影质感拉满
            var lakeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/QingLan/Materials/Lake.mat");
            var mtnMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/QingLan/Materials/Mountain.mat");
            var pierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/QingLan/Prefabs/Pier.prefab");
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/QingLan/Art/QingLan.ttf");

            var envRoot = new GameObject("01 · 预览场湖景与栈桥").transform;
            if (mtnMat != null)
            {
                var sky = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sky.name = "雪山远景";
                UnityEngine.Object.DestroyImmediate(sky.GetComponent<Collider>());
                sky.transform.SetParent(envRoot, false);
                sky.transform.localScale = Vector3.one * 240f;
                sky.GetComponent<Renderer>().sharedMaterial = mtnMat;
            }
            if (lakeMat != null)
            {
                var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
                water.name = "湖面";
                UnityEngine.Object.DestroyImmediate(water.GetComponent<Collider>());
                water.transform.SetParent(envRoot, false);
                water.transform.localPosition = new Vector3(0f, -0.45f, 0f);
                water.transform.localScale = new Vector3(50f, 1f, 50f);
                water.GetComponent<Renderer>().sharedMaterial = lakeMat;
            }
            if (pierPrefab != null)
            {
                var pier = (GameObject)PrefabUtility.InstantiatePrefab(pierPrefab, envRoot);
                pier.name = "木栈桥展示台";
                pier.transform.localPosition = new Vector3(2.85f, -0.49f, -0.95f);
            }
            else
            {
                var stage = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stage.name = "展示台";
                stage.transform.SetParent(envRoot, false);
                stage.transform.localPosition = new Vector3(0f, -0.25f, 0f);
                stage.transform.localScale = new Vector3(5f, 0.5f, 4f);
            }

            // 灯光配置（主光+轮廓光，清晰看清人物五官、服装法线与鱼竿导环）
            var lightRoot = new GameObject("02 · 灯光").transform;
            var keyLight = new GameObject("主方向光").AddComponent<Light>();
            keyLight.transform.SetParent(lightRoot, false);
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(0.95f, 0.96f, 1.0f);
            keyLight.intensity = 1.45f;
            keyLight.shadows = LightShadows.Soft;
            keyLight.transform.rotation = Quaternion.Euler(38f, -145f, 0f);

            var fillLight = new GameObject("暖色补光").AddComponent<Light>();
            fillLight.transform.SetParent(lightRoot, false);
            fillLight.type = LightType.Point;
            fillLight.color = new Color(1f, 0.72f, 0.42f);
            fillLight.intensity = 1.8f;
            fillLight.range = 8f;
            fillLight.transform.position = new Vector3(1.8f, 2.2f, -2.2f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.46f, 0.55f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.38f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.22f, 0.28f);

            // 相机
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 450f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.08f, 0.16f);
            camGo.AddComponent<AudioListener>();

            // 放置男女持竿钓手预制体
            var actorsRoot = new GameObject("03 · 拆包男女钓手与柔性鱼竿").transform;
            var malePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Male_Angler_Equipped_Spinning.prefab");
            var femalePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Female_Angler_Equipped_Pole.prefab");

            MocapFishingDriver maleDrv = null, femaleDrv = null;
            MocapOutfitPreset maleOut = null, femaleOut = null;

            if (malePrefab != null)
            {
                var maleGo = (GameObject)PrefabUtility.InstantiatePrefab(malePrefab, actorsRoot);
                maleGo.name = "男钓手 · 路亚纺车竿";
                maleGo.transform.localPosition = new Vector3(-0.85f, 0f, 0f);
                maleGo.transform.localRotation = Quaternion.identity;
                maleDrv = maleGo.GetComponent<MocapFishingDriver>();
                maleOut = maleGo.GetComponent<MocapOutfitPreset>();
                if (maleDrv != null) maleDrv.waterLevelY = -0.44f;
            }

            if (femalePrefab != null)
            {
                var femaleGo = (GameObject)PrefabUtility.InstantiatePrefab(femalePrefab, actorsRoot);
                femaleGo.name = "女钓手 · 台钓长节手竿";
                femaleGo.transform.localPosition = new Vector3(0.85f, 0f, 0f);
                femaleGo.transform.localRotation = Quaternion.identity;
                femaleDrv = femaleGo.GetComponent<MocapFishingDriver>();
                femaleOut = femaleGo.GetComponent<MocapOutfitPreset>();
                if (femaleDrv != null) femaleDrv.waterLevelY = -0.44f;
            }

            // 收集全部 164 条分类动作供右侧动作浏览器实时点击播放
            string[,] cats =
            {
                { "01_Idle_Locomotion", "待机移动" },
                { "02_Spinning_Lure", "路亚纺车" },
                { "03_Pole_Float", "台钓手竿" },
                { "04_Baitcasting_Fly", "水滴飞蝇" },
                { "05_Catch_Showcase_Bait", "抱鱼打窝" }
            };

            var groups = new MocapClipGroup[cats.GetLength(0)];
            for (int i = 0; i < cats.GetLength(0); i++)
            {
                string folder = $"{AnimDir}/{cats[i, 0]}";
                string[] guids = AssetDatabase.FindAssets("t:AnimationClip", new[] { folder });
                var list = new List<AnimationClip>(guids.Length);
                foreach (string g in guids)
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g));
                    if (clip != null) list.Add(clip);
                }
                list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                groups[i] = new MocapClipGroup { title = cats[i, 1], clips = list.ToArray() };
            }

            var ctrlGo = new GameObject("00 · 动作库交互预览控制台");
            var showcase = ctrlGo.AddComponent<MocapShowcaseController>();
            showcase.viewCamera = cam;
            showcase.uiFont = font;
            showcase.maleDriver = maleDrv;
            showcase.femaleDriver = femaleDrv;
            showcase.maleOutfit = maleOut;
            showcase.femaleOutfit = femaleOut;
            showcase.clipGroups = groups;

            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, ShowcaseScenePath);
            Selection.activeGameObject = ctrlGo;
            Debug.Log("[青岚湖·拆包动作库预览场] 已打开！点击顶部 Play 即可交互实操全套钓鱼状态机、换装、鱼竿弯弓与全部 164 条拆包动作。");
        }
    }
}
