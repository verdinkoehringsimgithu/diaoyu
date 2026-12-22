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
    static readonly string[] fields={"规则与镜头","礼物演出","场景材质"};
    [MenuItem("Tools/青岚湖/调校台",false,2)]
    public static void ShowPanel(){
        var w=GetWindow<LakePanel>("青岚湖调校台");w.minSize=new Vector2(364,430);w.Show();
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
        GUILayout.Label("青岚湖   /   晴日篇",EditorStyles.boldLabel);
        if(!d){
            if(GUILayout.Button("打开或生成场景",GUILayout.Height(34)))LakeSetup.Open();return;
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
            string[] choices=new string[9];
            for(int i=0;i<8;i++)choices[i]=(1+i)+"  "+d.Gift(LakeDirector.GiftAt(i)).title;
            choices[8]="L  点赞";
            gift=GUILayout.SelectionGrid(gift,choices,2,GUILayout.Height(121));
            if(gift>=0&&gift<choices.Length){
                int id=gift==8?0:LakeDirector.GiftAt(gift);
                var node=id==LakeDirector.Mirror?so.FindProperty("mirror"):so.FindProperty("gifts").GetArrayElementAtIndex(id);
                string[] keys={"title","caption","model","color","seconds","scale","power","sound"};
                string[] labels={"礼物名","演出名","模型预制体","特效色","生效时长（秒）","模型大小","光照强度","音效"};
                for(int i=0;i<keys.Length;i++)EditorGUILayout.PropertyField(node.FindPropertyRelative(keys[i]),new GUIContent(labels[i]));
                using(new EditorGUI.DisabledScope(!Application.isPlaying||!d.fx)){
                    using(new EditorGUILayout.HorizontalScope()){
                        foreach(int n in new[]{1,5,10}){
                            if(id==0&&n>1)break;
                            if(GUILayout.Button("触发 ×"+n,GUILayout.Height(33)))d.PlayGift(id,"调校台",n);
                        }
                    }
                }
                if(d.Gift(id).model&&GUILayout.Button("在 Project 中定位预制体"))EditorGUIUtility.PingObject(d.Gift(id).model);
                EditorGUILayout.HelpBox("空投模型保留 lid、cords、canopy。苍龙保留 dragon_head、segment_1 至 segment_52。能量电池的电弧最长 4.2 秒，加速按生效时长。",MessageType.None);
            }
        }else{
            var lake=LakeSetup.Get("Lake");var sky=LakeSetup.Get("Mountain");
            GUILayout.Label("晴日布景",EditorStyles.boldLabel);
            Row(so,"scenicDepth","远近视差");Row(so,"cloudSpeed","云层流速");Row(so,"shoreWind","岸边风力");
            Edit("远山亮度",.1f,2,sky,"_Brightness");Edit("岸边薄雾",0,1,sky,"_Mist");
            Edit("波浪幅度",0,2,lake,"_Waves");Edit("湖面流速",0,3,lake,"_Pace");Edit("日光倒影",0,3,lake,"_Glint");
            if(GUILayout.Button("选中湖面材质"))Selection.activeObject=lake;
            if(GUILayout.Button("选中远景材质"))Selection.activeObject=sky;
            GUILayout.Label("钓位与人物",EditorStyles.boldLabel);
            for(int i=0;i<d.seats.Length;i++){
                var a=d.seats[i];if(!a)continue;
                if(GUILayout.Button((i==0?"主播  ":"钓位 "+i+"   ")+a.nickname))Selection.activeGameObject=a.gameObject;
            }
        }
        so.ApplyModifiedProperties();EditorGUILayout.EndScrollView();
        using(new EditorGUI.DisabledScope(EditorApplication.isPlaying)){
            if(GUILayout.Button("保存场景与材质",GUILayout.Height(32))){
                EditorSceneManager.SaveScene(d.gameObject.scene);AssetDatabase.SaveAssets();ShowNotification(new GUIContent("已保存"));
            }
        }
    }
 }
}
