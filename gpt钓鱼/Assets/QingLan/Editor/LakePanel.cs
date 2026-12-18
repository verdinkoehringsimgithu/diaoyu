using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace QingLan.EditorTools
{
 [CustomEditor(typeof(LakeDirector))]
 public class InspectorPanel : Editor {
    public override void OnInspectorGUI(){
        if(GUILayout.Button("打开青岚湖调校台",GUILayout.Height(32)))LakePanel.ShowPanel();
        DrawDefaultInspector();
    }
 }
 public class LakePanel : EditorWindow {
    int tab,gift;Vector2 scroll;
    LakeDirector d;
    static readonly string[] fields={"规则与镜头","礼物演出","场景材质","拆包动作库"};
    [MenuItem("Tools/青岚湖/调校台",false,2)]
    public static void ShowPanel(){
        var w=GetWindow<LakePanel>("青岚湖调校台");w.minSize=new Vector2(384,450);w.Show();
    }
    void OnEnable(){Selection.selectionChanged+=Repaint;}
    void OnDisable(){Selection.selectionChanged-=Repaint;}
    void Row(SerializedObject so,string k,string txt){
        var prop=so.FindProperty(k);if(prop!=null)EditorGUILayout.PropertyField(prop,new GUIContent(txt),true);
    }
    void Edit(string n,float lo,float hi,Material m,string prop){
        if(!m||!m.HasProperty(prop))return;
        EditorGUI.BeginChangeCheck();float f=EditorGUILayout.Slider(n,m.GetFloat(prop),lo,hi);
        if(EditorGUI.EndChangeCheck()){Undo.RecordObject(m,n);m.SetFloat(prop,f);EditorUtility.SetDirty(m);SceneView.RepaintAll();}
    }
    void OnGUI(){
        if(!d)d=Object.FindObjectOfType<LakeDirector>();
        GUILayout.Space(10);
        GUILayout.Label("青岚湖   /   月夜篇",EditorStyles.boldLabel);
        if(!d){
            EditorGUILayout.HelpBox("当前处于非月夜主场景（例如动作库预览场）。可一键切回青岚湖主场景或管理拆包动作库。",MessageType.Info);
            if(GUILayout.Button("返回 青岚湖 · 月夜篇 主场景",GUILayout.Height(34)))LakeSetup.Open();
            GUILayout.Space(6);
            DrawMocapToolsSection();
            return;
        }
        if(EditorApplication.isPlaying)EditorGUILayout.HelpBox("播放中的场景改动会在退出后还原。材质编辑会保留。",MessageType.Info);
        else EditorGUILayout.HelpBox("在编辑模式调整，下方保存。播放后点礼物测试，0 键连播。",MessageType.None);
        using(new EditorGUILayout.HorizontalScope()){
            if(GUILayout.Button(EditorApplication.isPlaying?"停止试玩":"开始试玩",GUILayout.Height(29)))EditorApplication.isPlaying=!EditorApplication.isPlaying;
            using(new EditorGUI.DisabledScope(!EditorApplication.isPlaying||!d.fx)){
                if(GUILayout.Button(d.Touring?"停止连播":"连播礼物",GUILayout.Height(29)))d.Tour();
                if(GUILayout.Button("重新开局",GUILayout.Height(29)))d.RestartRound();
            }
        }
        GUILayout.Space(6);tab=GUILayout.Toolbar(tab,fields);
        scroll=EditorGUILayout.BeginScrollView(scroll);
        var so=new SerializedObject(d);so.Update();
        if(tab==0){
            Row(so,"duration","时长（秒）");Row(so,"goal","主播目标（条）");Row(so,"reelSeconds","每竿秒数");
            Row(so,"likeBoost","点赞收线比例");Row(so,"speedBoost","电池加速倍率");Row(so,"bigFish","大鱼计数");
            Row(so,"lostFish","炸飞损失条数");Row(so,"bonus","空投奖励条数");Row(so,"volume","礼物音量");
            Row(so,"cameraMotion","镜头冲击");Row(so,"autoPortrait","竖屏自动构图");Row(so,"hidePanel","隐藏控制台");
            if(d.main){
                var lens=d.main.GetComponent<LakeLens>();
                if(lens){
                    var l=new SerializedObject(lens);
                    GUILayout.Space(9);GUILayout.Label("主镜头",EditorStyles.boldLabel);
                    Row(l,"reflections","物体倒影");Row(l,"mirrorResolution","倒影分辨率比例");
                    Row(l,"bloom","辉光");Row(l,"threshold","辉光阈值");Row(l,"vignette","暗角");l.ApplyModifiedProperties();
                }
                if(GUILayout.Button("选中主相机"))Selection.activeGameObject=d.main.gameObject;
            }
        }else if(tab==1){
            string[] choices=new string[d.gifts.Length];
            for(int i=0;i<choices.Length;i++)choices[i]=(1+i)+"  "+d.gifts[i].title;
            gift=GUILayout.SelectionGrid(gift,choices,2,GUILayout.Height(99));
            if(gift>=0&&gift<choices.Length){
                var node=so.FindProperty("gifts").GetArrayElementAtIndex(gift);
                string[] keys={"title","caption","model","color","seconds","scale","power","sound"};
                string[] labels={"礼物名","演出名","模型预制体","特效色","生效时长（秒）","模型大小","光照强度","音效"};
                for(int i=0;i<keys.Length;i++)EditorGUILayout.PropertyField(node.FindPropertyRelative(keys[i]),new GUIContent(labels[i]));
                using(new EditorGUI.DisabledScope(!Application.isPlaying||!d.fx))
                    if(GUILayout.Button("触发本件礼物",GUILayout.Height(33)))d.PlayGift(gift);
                if(GUILayout.Button("在 Project 中定位预制体"))EditorGUIUtility.PingObject(d.gifts[gift].model);
                EditorGUILayout.HelpBox("空投模型保留 lid、cords、canopy。苍龙保留 dragon_head、segment_1 至 segment_52。能量电池的电弧最长 4.2 秒，加速按生效时长。",MessageType.None);
            }
        }else if(tab==2){
            var lake=LakeSetup.Get("Lake");var sky=LakeSetup.Get("Mountain");
            GUILayout.Label("月夜布景",EditorStyles.boldLabel);
            Edit("远山亮度",.1f,2,sky,"_Brightness");Edit("岸边薄雾",0,1,sky,"_Mist");
            Edit("波浪幅度",0,2,lake,"_Waves");Edit("湖面流速",0,3,lake,"_Pace");Edit("月光倒影",0,3,lake,"_Glint");
            if(GUILayout.Button("选中湖面材质"))Selection.activeObject=lake;
            if(GUILayout.Button("选中远景材质"))Selection.activeObject=sky;
            GUILayout.Label("钓位与人物",EditorStyles.boldLabel);
            for(int i=0;i<d.seats.Length;i++){
                var a=d.seats[i];if(!a)continue;
                if(GUILayout.Button((i==0?"主播  ":"钓位 "+i+"   ")+a.nickname))Selection.activeGameObject=a.gameObject;
            }
        }else{
            DrawMocapToolsSection();
        }
        so.ApplyModifiedProperties();EditorGUILayout.EndScrollView();
        using(new EditorGUI.DisabledScope(EditorApplication.isPlaying)){
            if(GUILayout.Button("保存场景与材质",GUILayout.Height(32))){
                EditorSceneManager.SaveScene(d.gameObject.scene);AssetDatabase.SaveAssets();ShowNotification(new GUIContent("已保存"));
            }
        }
    }

    void DrawMocapToolsSection(){
        GUILayout.Label("拆包 Humanoid 钓鱼动作库与角色鱼竿预制体",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "已从 Pro Fishing Simulator 拆解出 164 条标准 Humanoid (.anim) 动捕钓鱼动作（路亚高抛/侧抛/单手抛/水漂抛、守漂微动、四向逗钓、左手摇轮、刺鱼、抄网、双手抱大鱼展示、台钓手竿、水滴轮与飞蝇钓），以及 55 骨骼男女钓手（4套穿搭）与多节柔性可弯弓鱼竿/纺车轮预制体。",
            MessageType.None);
        using(new EditorGUI.DisabledScope(EditorApplication.isPlaying)){
            if(GUILayout.Button("打开 拆包钓鱼动作库 3D 预览场",GUILayout.Height(32)))
                MocapFishingImporter.OpenOrBuildShowcaseScene();
            if(GUILayout.Button("生成 / 刷新 164 条拆包动作库与预制体",GUILayout.Height(28)))
                MocapFishingImporter.BuildAllAssets();
        }
        using(new EditorGUILayout.HorizontalScope()){
            if(GUILayout.Button("定位 .anim 动作库")){
                var obj=AssetDatabase.LoadAssetAtPath<Object>(MocapFishingImporter.AnimDir);
                if(obj){Selection.activeObject=obj;EditorGUIUtility.PingObject(obj);}
            }
            if(GUILayout.Button("定位 角色与鱼竿预制体")){
                var obj=AssetDatabase.LoadAssetAtPath<Object>(MocapFishingImporter.PrefabDir);
                if(obj){Selection.activeObject=obj;EditorGUIUtility.PingObject(obj);}
            }
        }
    }
 }
}
