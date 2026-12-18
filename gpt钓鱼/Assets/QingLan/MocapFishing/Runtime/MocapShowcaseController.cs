using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace QingLan.Mocap
{
    [Serializable]
    public class MocapClipGroup
    {
        public string title;
        public AnimationClip[] clips;
    }

    /// <summary>
    /// 拆包钓鱼动作库 3D 交互预览场控制器：
    /// 支持男女钓手同台展示、路亚纺车竿/台钓手竿切换、4 套穿搭换装、鱼竿极限弯弓测试、
    /// 完整钓鱼状态机按键实操，以及全部 164 条拆包 Humanoid .anim 动作即点即播。
    /// </summary>
    public class MocapShowcaseController : MonoBehaviour
    {
        public Camera viewCamera;
        public Font uiFont;
        public MocapFishingDriver maleDriver;
        public MocapFishingDriver femaleDriver;
        public MocapOutfitPreset maleOutfit;
        public MocapOutfitPreset femaleOutfit;
        public MocapClipGroup[] clipGroups;

        int targetMode = 2; // 0: 男钓手, 1: 女钓手, 2: 双人同步
        int selectedGroup = 1; // 默认展示 02 路亚纺车竿分类
        Vector2 clipScroll;
        string activeDirectClipName = "";
        bool manualBendOverride = false;
        float manualBendValue = 0.45f;
        bool hideUi = false;

        // 环绕相机参数
        Vector3 orbitPivot = new Vector3(0f, 1.08f, 0f);
        float orbitYaw = 158f;
        float orbitPitch = 11f;
        float orbitDistance = 3.9f;

        PlayableGraph maleGraph;
        PlayableGraph femaleGraph;
        GUIStyle boxStyle, btnStyle, btnActiveStyle, titleStyle, subStyle;

        void Start()
        {
            if (viewCamera == null) viewCamera = Camera.main;
            UpdateCameraTransform();
        }

        void OnDestroy()
        {
            StopDirectPlayables();
        }

        void StopDirectPlayables()
        {
            if (maleGraph.IsValid()) maleGraph.Destroy();
            if (femaleGraph.IsValid()) femaleGraph.Destroy();
            activeDirectClipName = "";
        }

        void PlayClipOnTarget(AnimationClip clip)
        {
            if (clip == null) return;
            StopDirectPlayables();
            activeDirectClipName = $"{clip.name} ({clip.length:F2}s)";

            if ((targetMode == 0 || targetMode == 2) && maleDriver != null && maleDriver.animator != null)
            {
                maleDriver.enabled = false;
                AnimationPlayableUtilities.PlayClip(maleDriver.animator, clip, out maleGraph);
            }
            if ((targetMode == 1 || targetMode == 2) && femaleDriver != null && femaleDriver.animator != null)
            {
                femaleDriver.enabled = false;
                AnimationPlayableUtilities.PlayClip(femaleDriver.animator, clip, out femaleGraph);
            }
        }

        void ResumeFishingStateMachine()
        {
            StopDirectPlayables();
            if (maleDriver != null) { maleDriver.enabled = true; maleDriver.ResumeStateMachine(); }
            if (femaleDriver != null) { femaleDriver.enabled = true; femaleDriver.ResumeStateMachine(); }
        }

        void ForEachSelectedDriver(Action<MocapFishingDriver> act)
        {
            if (maleGraph.IsValid() || femaleGraph.IsValid())
                ResumeFishingStateMachine();
            if ((targetMode == 0 || targetMode == 2) && maleDriver != null) act(maleDriver);
            if ((targetMode == 1 || targetMode == 2) && femaleDriver != null) act(femaleDriver);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.H)) hideUi = !hideUi;

            // 右键或中键拖拽旋转机位，滚轮缩放
            if (Input.GetMouseButton(1) || Input.GetMouseButton(2))
            {
                orbitYaw += Input.GetAxis("Mouse X") * 4.2f;
                orbitPitch = Mathf.Clamp(orbitPitch - Input.GetAxis("Mouse Y") * 3.2f, -15f, 65f);
            }
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f && Event.current == null)
            {
                // 仅当鼠标不在右侧滚动列表区域时缩放镜头
                if (Input.mousePosition.x < Screen.width - 330f && Input.mousePosition.x > 330f)
                    orbitDistance = Mathf.Clamp(orbitDistance - scroll * 2.6f, 1.35f, 9.5f);
            }

            if (manualBendOverride)
            {
                ApplyBendOverride(maleDriver, manualBendValue);
                ApplyBendOverride(femaleDriver, manualBendValue);
            }

            UpdateCameraTransform();
        }

        static void ApplyBendOverride(MocapFishingDriver drv, float val)
        {
            if (drv == null) return;
            var rod = drv.ActiveRod;
            if (rod != null) rod.bendAmount = val;
        }

        void UpdateCameraTransform()
        {
            if (viewCamera == null) return;
            Quaternion rot = Quaternion.Euler(orbitPitch, orbitYaw, 0f);
            Vector3 pos = orbitPivot - (rot * Vector3.forward) * orbitDistance;
            viewCamera.transform.SetPositionAndRotation(pos, rot);
        }

        void InitStyles()
        {
            if (boxStyle != null) return;
            var bgTex = MakeTex(new Color(0.02f, 0.06f, 0.12f, 0.88f));
            var btnTex = MakeTex(new Color(0.11f, 0.22f, 0.34f, 0.90f));
            var actTex = MakeTex(new Color(0.95f, 0.76f, 0.36f, 0.96f));

            boxStyle = new GUIStyle(GUI.skin.box) { normal = { background = bgTex, textColor = Color.white } };
            btnStyle = new GUIStyle(GUI.skin.button)
            {
                font = uiFont, fontSize = 13, alignment = TextAnchor.MiddleCenter,
                normal = { background = btnTex, textColor = new Color(0.96f, 0.94f, 0.86f) },
                hover = { background = MakeTex(new Color(0.20f, 0.38f, 0.54f, 0.95f)), textColor = Color.white }
            };
            btnActiveStyle = new GUIStyle(btnStyle)
            {
                normal = { background = actTex, textColor = new Color(0.04f, 0.08f, 0.14f) },
                hover = { background = actTex, textColor = Color.black }
            };
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = uiFont, fontSize = 16, fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.82f, 0.45f) }
            };
            subStyle = new GUIStyle(GUI.skin.label)
            {
                font = uiFont, fontSize = 12, wordWrap = true,
                normal = { textColor = new Color(0.85f, 0.90f, 0.95f) }
            };
        }

        static Texture2D MakeTex(Color c)
        {
            var t = new Texture2D(2, 2);
            t.SetPixels(new[] { c, c, c, c });
            t.Apply();
            return t;
        }

        void OnGUI()
        {
            InitStyles();
            if (GUI.Button(new Rect(Screen.width * 0.5f - 70, 12, 140, 28), hideUi ? "显示面板 (H)" : "隐藏面板 (H)", btnStyle))
                hideUi = !hideUi;
            if (hideUi) return;

            DrawLeftControlPanel();
            DrawRightClipBrowser();
        }

        void DrawLeftControlPanel()
        {
            Rect panel = new Rect(14, 14, 310, Screen.height - 28);
            GUI.Box(panel, GUIContent.none, boxStyle);

            GUILayout.BeginArea(new Rect(panel.x + 12, panel.y + 10, panel.width - 24, panel.height - 20));
            GUILayout.Label("拆包钓鱼动作与鱼竿预览台", titleStyle);
            GUILayout.Label("右键拖拽旋转镜头 · 滚轮推拉特写", subStyle);
            GUILayout.Space(6);

            // 控制对象选择
            GUILayout.Label("1. 受控角色选择", subStyle);
            GUILayout.BeginHorizontal();
            string[] targets = { "男钓手", "女钓手", "双人同步" };
            for (int i = 0; i < 3; i++)
                if (GUILayout.Button(targets[i], targetMode == i ? btnActiveStyle : btnStyle, GUILayout.Height(26)))
                {
                    targetMode = i;
                    orbitPivot = i == 0 ? new Vector3(-0.85f, 1.08f, 0f) : (i == 1 ? new Vector3(0.85f, 1.08f, 0f) : new Vector3(0f, 1.08f, 0f));
                }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("2. 钓具流派与抛投姿态", subStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("路亚纺车竿+渔轮", btnStyle, GUILayout.Height(26)))
                ForEachSelectedDriver(d => d.SetRodStyle(MocapFishingDriver.RodStyle.SpinningLure));
            if (GUILayout.Button("台钓长节手竿", btnStyle, GUILayout.Height(26)))
                ForEachSelectedDriver(d => d.SetRodStyle(MocapFishingDriver.RodStyle.PoleFloat));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            string[] casts = { "高抛", "侧抛", "单手抛", "水漂抛" };
            var curCast = maleDriver != null ? (int)maleDriver.castVariant : 0;
            for (int i = 0; i < 4; i++)
            {
                if (GUILayout.Button(casts[i], curCast == i ? btnActiveStyle : btnStyle, GUILayout.Height(24)))
                {
                    int ci = i;
                    ForEachSelectedDriver(d => { d.castVariant = (MocapFishingDriver.CastVariant)ci; d.TriggerCast(); });
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("3. 钓鱼阶段动作点击预览", subStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("蓄力抛竿", btnStyle, GUILayout.Height(28)))
                ForEachSelectedDriver(d => { d.ApplyRodVisibility(); d.TriggerCast(); });
            if (GUILayout.Button("抽竿逗钓", btnStyle, GUILayout.Height(28)))
                ForEachSelectedDriver(d => d.TriggerTwitch());
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("咬钩摇轮搏鱼", btnStyle, GUILayout.Height(28)))
                ForEachSelectedDriver(d => { d.fightProgress = 0f; d.TriggerBiteFight(); });
            if (GUILayout.Button("刺鱼提竿", btnActiveStyle, GUILayout.Height(28)))
                ForEachSelectedDriver(d => d.TriggerStrike());
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("双手抱大鱼展示", btnStyle, GUILayout.Height(26)))
                ForEachSelectedDriver(d => d.TriggerShowcase());
            bool isAuto = maleDriver != null && maleDriver.autoCycleDemo;
            if (GUILayout.Button(isAuto ? "自动连播: 开" : "自动连播: 关", isAuto ? btnActiveStyle : btnStyle, GUILayout.Height(26)))
                ForEachSelectedDriver(d => d.autoCycleDemo = !isAuto);
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("4. 柔性多节鱼竿弯弓弧度测试", subStyle);
            manualBendOverride = GUILayout.Toggle(manualBendOverride, $" 手动锁定弯弓受力: {(manualBendValue * 100f):F0}%");
            if (manualBendOverride)
                manualBendValue = GUILayout.HorizontalSlider(manualBendValue, 0f, 1.45f);

            GUILayout.Space(6);
            GUILayout.Label("5. 模块化钓手穿搭一键换装", subStyle);
            for (int p = 0; p < MocapOutfitPreset.PresetLabels.Length; p += 2)
            {
                GUILayout.BeginHorizontal();
                for (int k = p; k < Mathf.Min(p + 2, MocapOutfitPreset.PresetLabels.Length); k++)
                {
                    int presetIdx = k;
                    if (GUILayout.Button(MocapOutfitPreset.PresetLabels[k], btnStyle, GUILayout.Height(24)))
                    {
                        if ((targetMode == 0 || targetMode == 2) && maleOutfit != null) maleOutfit.ApplyPreset(presetIdx);
                        if ((targetMode == 1 || targetMode == 2) && femaleOutfit != null) femaleOutfit.ApplyPreset(presetIdx);
                    }
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6);
            GUILayout.Label("6. 快捷观察机位", subStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("正面全景", btnStyle, GUILayout.Height(24)))
            {
                orbitPivot = new Vector3(0f, 1.08f, 0f); orbitYaw = 160f; orbitPitch = 11f; orbitDistance = 3.9f;
            }
            if (GUILayout.Button("握竿摇轮特写", btnStyle, GUILayout.Height(24)))
            {
                orbitPivot = new Vector3(-0.78f, 1.12f, 0.28f); orbitYaw = 128f; orbitPitch = 8f; orbitDistance = 1.45f;
            }
            if (GUILayout.Button("侧面看弯弓", btnStyle, GUILayout.Height(24)))
            {
                orbitPivot = new Vector3(-0.85f, 1.35f, 0.95f); orbitYaw = 92f; orbitPitch = 6f; orbitDistance = 3.6f;
            }
            GUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();
            string curStatus = !string.IsNullOrEmpty(activeDirectClipName)
                ? "直播剪辑: " + activeDirectClipName
                : "状态机: " + (maleDriver != null ? maleDriver.CurrentClipLabel : "-");
            GUILayout.Label(curStatus, subStyle);
            GUILayout.EndArea();
        }

        void DrawRightClipBrowser()
        {
            if (clipGroups == null || clipGroups.Length == 0) return;

            Rect panel = new Rect(Screen.width - 334, 14, 320, Screen.height - 28);
            GUI.Box(panel, GUIContent.none, boxStyle);

            GUILayout.BeginArea(new Rect(panel.x + 10, panel.y + 10, panel.width - 20, panel.height - 20));
            GUILayout.Label("全部 164 条 Humanoid 动作库", titleStyle);

            if (!string.IsNullOrEmpty(activeDirectClipName))
            {
                if (GUILayout.Button("◀ 退出单条预览 · 恢复钓鱼状态机", btnActiveStyle, GUILayout.Height(26)))
                    ResumeFishingStateMachine();
            }

            // 5 个分类切换按钮
            for (int i = 0; i < clipGroups.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int k = i; k < Mathf.Min(i + 2, clipGroups.Length); k++)
                {
                    int gi = k;
                    var g = clipGroups[gi];
                    int cnt = g.clips != null ? g.clips.Length : 0;
                    if (GUILayout.Button($"{g.title} ({cnt})", selectedGroup == gi ? btnActiveStyle : btnStyle, GUILayout.Height(24)))
                        selectedGroup = gi;
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6);
            clipScroll = GUILayout.BeginScrollView(clipScroll);
            var activeGroup = clipGroups[Mathf.Clamp(selectedGroup, 0, clipGroups.Length - 1)];
            if (activeGroup != null && activeGroup.clips != null)
            {
                foreach (var clip in activeGroup.clips)
                {
                    if (clip == null) continue;
                    bool playing = activeDirectClipName.StartsWith(clip.name + " ");
                    string label = $"{clip.name}   [{clip.length:F2}s]";
                    if (GUILayout.Button(label, playing ? btnActiveStyle : btnStyle, GUILayout.Height(25)))
                        PlayClipOnTarget(clip);
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
