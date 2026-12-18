using UnityEngine;
using UnityEditor;
using System;
using UnityEditor.SceneManagement;
using System.IO;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace QingLan.EditorTools
{
 public static class LakeSetup
 {
    public const string Root="Assets/QingLan/";
    public const string SceneFile=Root+"Scenes/MoonLake.unity";
    public static readonly string[] Models={"Angler","Guest","Carp","Boat","Pier","Boot","Heart","Wand","Pill","Ring","Battery","Blast","Chest","Dragon","Lamp","Koi"};
    static readonly string[] names={"点赞","仙女棒","能力药丸","甜甜圈","能量电池","爱的爆炸","神秘空投","超能喷射"};
    static readonly string[] captions={"赤心引线","焰星咒","金鳞跃水","糖霜漩涡","雷霆过载","绯心焰火","天降秘藏","苍龙出水"};
    static readonly string[] colors={"ff476d","ff5826","ffc357","ff76bc","42ffe6","ff3094","ffb53b","36d9ff"};
    static readonly float[] times={1.58f,2.32f,3.51f,2,3,3.46f,1,1.5f};
    static readonly string[] actors={"老周","山野阿远","江上清风","空军队长","钓友五","钓友六","钓友七","钓友八"};
    static readonly float[,] spots={
        {-2.844f,.934f,2.466f,2.016f},{4.92f,-24.56f,-1.44f,1.68f},{10.82f,-16.71f,-1.67f,1.591f},{4.86f,-5.07f,-1.93f,1.333f},
        {-.69f,-8.97f,1.68f,1.39f},{-12.72f,-16.431f,1.29f,1.56f},{2.784f,-13.6f,-1.67f,1.23f},{-5.583f,-25.91f,1.544f,1.426f}};
    static bool IsMine {get{return File.Exists("yiganbaohu.project");}}
    [InitializeOnLoadMethod]
    static void Install(){
        if(IsMine && !Application.isBatchMode && !File.Exists(SceneFile))
            EditorApplication.delayCall+=Auto;
    }
    static void Auto(){
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Auto;return;}
        if(!IsMine || EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(SceneFile))return;
        if(SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty|| !string.IsNullOrEmpty(SceneManager.GetActiveScene().path)){
            Debug.Log("青岚湖 · 请点击 Tools > 青岚湖 > 打开或生成场景。当前场景保持不变。");return;
        }
        Open();
    }
    [MenuItem("Tools/青岚湖/打开或生成场景",false,1)]
    public static void Open(){
        if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogWarning("请先退出播放模式。");return;}
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        if(File.Exists(SceneFile)){
            EditorSceneManager.OpenScene(SceneFile);
            Focus();return;
        }
        if(GraphicsSettings.currentRenderPipeline){EditorUtility.DisplayDialog("青岚湖","请用压缩包内随附的独立 Built-in 工程打开。当前工程启用了其他渲染管线。","知道了");return;}
        try{Build();}
        catch(Exception ex){Debug.LogException(ex);EditorUtility.DisplayDialog("青岚湖","首次生成中断。请查看 Console 第一条红色错误，处理后使用 Tools 菜单重新生成。","关闭");}
        finally{EditorUtility.ClearProgressBar();}
    }
    static T Read<T>(string rel) where T:UnityEngine.Object {
        var o=AssetDatabase.LoadAssetAtPath<T>(Root+rel);
        if(!o)throw new FileNotFoundException("缺少工程资源 "+Root+rel);
        return o;
    }
    static string MatPath(string key){return Root+"Materials/"+key+".mat";}
    public static Material Get(string key){return AssetDatabase.LoadAssetAtPath<Material>(MatPath(key));}
    static Material Mat(string key,string source,Action<Material> set=null){
        Material m=Get(key);if(m)return m;
        m=new Material(Read<Shader>("Shaders/"+source+".shader"));m.name=key;
        if(set!=null)set(m);
        AssetDatabase.CreateAsset(m,MatPath(key));return m;
    }
    static Vector3 Vec(BinaryReader r){return new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
    static Mesh LoadMesh(BinaryReader r,string name){
        int n=r.ReadInt32(),k=r.ReadInt32();
        if(n<1||n>65535||k<3||k>1500000||k%3!=0)throw new InvalidDataException(name);
        var v=new Vector3[n];var norm=new Vector3[n];var u=new Vector2[n];var c=new Color32[n];var t=new int[k];
        for(int i=0;i<n;i++){v[i]=Vec(r);norm[i]=Vec(r);u[i]=new Vector2(r.ReadSingle(),r.ReadSingle());}
        for(int i=0;i<n;i++)c[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
        for(int i=0;i<k;i++){t[i]=r.ReadUInt16();if(t[i]>=n)throw new InvalidDataException(name+" triangle");}
        string p=Root+"Meshes/"+name+".asset";
        var m=AssetDatabase.LoadAssetAtPath<Mesh>(p);
        if(m)return m;
        m=new Mesh{name=name,vertices=v,normals=norm,uv=u,colors32=c,triangles=t};
        m.RecalculateBounds();AssetDatabase.CreateAsset(m,p);return m;
    }
    static GameObject Model(string key,Material wood,Material shade,Material flame){
        string path=Root+"Prefabs/"+key+".prefab";
        var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(existing)return existing;
        var standard=Mat(key,"MoonCraft",m=>{
            int i=Array.IndexOf(Models,key)-6;
            if(i>=0&&i<8){
                ColorUtility.TryParseHtmlString("#"+colors[i],out var c);
                m.SetColor("_Emission",c*(i==7?.095f:.064f));
                m.SetFloat("_Smooth",.64f);m.SetFloat("_Metal",.32f);m.SetFloat("_Edge",.31f);
            }
            if(key=="Koi")m.SetColor("_Emission",new Color(.39f,.112f,.009f));
        });
        using(var r=new BinaryReader(File.OpenRead(Root+"Editor/Source/"+key+".bytes"))){
            if(r.ReadInt32()!=3)throw new InvalidDataException(key);
            int count=r.ReadInt32(),nodes=r.ReadInt32();
            if(count<1||count>200||nodes<1||nodes>512)throw new InvalidDataException(key);
            Mesh[] all=new Mesh[count];for(int i=0;i<count;i++)all[i]=LoadMesh(r,key+"_"+i.ToString("00"));
            var a=new GameObject[nodes];var mats=new[]{standard,wood,shade,flame};
            try{
                for(int i=0;i<nodes;i++){
                    var o=a[i]=new GameObject(r.ReadString());var p=r.ReadInt32();
                    if(p>=0)o.transform.SetParent(a[p].transform,false);
                    o.transform.localPosition=Vec(r);
                    o.transform.localRotation=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    o.transform.localScale=Vec(r);
                    int mi=r.ReadInt32(),style=r.ReadInt32();
                    if(mi<0)continue;
                    o.AddComponent<MeshFilter>().sharedMesh=all[mi];
                    var mr=o.AddComponent<MeshRenderer>();mr.sharedMaterial=mats[style];
                    if(style==2||style==3)mr.shadowCastingMode=ShadowCastingMode.Off;
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException(key);
                var prefab=PrefabUtility.SaveAsPrefabAsset(a[0],path);
                if(!prefab)throw new Exception("不能保存 "+path);return prefab;
            }finally{if(a[0])UnityEngine.Object.DestroyImmediate(a[0]);}
        }
    }
    static GameObject Node(string name,Transform parent,Vector3 pos){
        GameObject o=new GameObject(name);o.transform.SetParent(parent,false);o.transform.localPosition=pos;return o;
    }
    static GameObject Spawn(GameObject prefab,Transform p,string name,Vector3 pos,float size){
        var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,p);
        go.name=name;go.transform.localPosition=pos;go.transform.localScale=Vector3.one*size;
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);return go;
    }
    static GameObject Surface(PrimitiveType type,string name,Transform p,Vector3 scale,Material m,int layer){
        var o=GameObject.CreatePrimitive(type);o.name=name;
        UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());o.layer=layer;
        o.transform.SetParent(p,false);o.transform.localScale=scale;
        var mr=o.GetComponent<Renderer>();mr.sharedMaterial=m;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
        return o;
    }
    static Light MakeLight(Transform p,string name,Vector3 pos,LightType type,Color c,float power,float range){
        var l=Node(name,p,pos).AddComponent<Light>();l.type=type;l.color=c;l.intensity=power;l.range=range;return l;
    }
    static void Build(){
        foreach(var f in new[]{"Meshes","Materials","Scenes","Prefabs"})
            if(!AssetDatabase.IsValidFolder(Root+f))AssetDatabase.CreateFolder("Assets/QingLan",f);
        var pano=Read<Texture2D>("Art/Spring.png");
        var wood=Mat("Wood","MoonCraft",m=>{m.mainTexture=Read<Texture2D>("Art/Wood.png");m.SetColor("_Tint",new Color(1.48f,1.22f,.93f));});
        var shade=Mat("Contact","Silk",m=>{m.mainTexture=Read<Texture2D>("Art/Occlusion.png");m.SetFloat("_Dst",10);});
        var flame=Mat("Flame","MoonCraft",m=>m.SetColor("_Emission",new Color(.19f,.074f,.01f)));
        var lake=Mat("Lake","Lake",m=>{m.mainTexture=pano;m.SetTexture("_Noise",Read<Texture2D>("Art/Wave.png"));});
        var mountain=Mat("Mountain","Mountain",m=>m.mainTexture=pano);
        var line=Mat("Ribbon","Silk",m=>m.SetColor("_Tint",new Color(1.44f,1.44f,1.44f,1)));
        var particle=Mat("Spark","Silk",m=>{m.SetColor("_Tint",new Color(2,2,2,1));m.SetFloat("_Fade",1);});
        var lens=Mat("Lens","Lens");
        var models=new GameObject[Models.Length];
        for(int i=0;i<models.Length;i++){
            EditorUtility.DisplayProgressBar("青岚湖 · 创建可编辑模型",Models[i],(float)i/Models.Length);
            models[i]=Model(Models[i],wood,shade,flame);
        }
        AssetDatabase.SaveAssets();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var director=Node("00 · 对局与礼物参数",null,Vector3.zero).AddComponent<LakeDirector>();
        var env=Node("01 · 晴日与湖景",null,Vector3.zero).transform;
        var actorsRoot=Node("02 · 主播与钓友",null,Vector3.zero).transform;
        var camRoot=Node("03 · 镜头与后期",null,Vector3.zero).transform;
        var light=Node("04 · 灯光",null,Vector3.zero).transform;
        var cam=Node("Main Camera",camRoot,new Vector3(0,3.31f,-10)).AddComponent<Camera>();
        cam.tag="MainCamera";cam.transform.rotation=Quaternion.Euler(5.1f,0,0);cam.fieldOfView=39;
        cam.nearClipPlane=.08f;cam.farClipPlane=450;cam.allowHDR=true;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.02f,.068f,.14f);
        cam.gameObject.AddComponent<AudioListener>();cam.gameObject.AddComponent<LakeLens>().lens=lens;
        var portrait=Node("竖屏机位",camRoot,new Vector3(-1.45f,5.36f,-11.09f)).transform;
        portrait.rotation=Quaternion.Euler(15,0,0);director.portrait=portrait;director.main=cam;
        director.GetComponent<AudioSource>().playOnAwake=false;
        director.font=Read<Font>("Art/QingLan.ttf");director.brush=Read<Font>("Art/Brush.ttf");
        director.icons=Read<Texture2D>("Art/Gifts.png");
        director.likeIcon=Read<Texture2D>("Art/LikeHeart.png");
        director.lineMaterial=line;director.particleMaterial=particle;
        director.carp=models[2];director.boot=models[5];director.koi=models[15];
        Surface(PrimitiveType.Cube,"青山远景",env,Vector3.one*242,mountain,2);
        Surface(PrimitiveType.Plane,"湖面",env,new Vector3(61,1,61),lake,4);
        Spawn(models[4],env,"木栈桥",Vector3.zero,1);
        var sun=MakeLight(light,"晨阳",new Vector3(6,10,-5),LightType.Directional,new Color(1,.946f,.824f),1.23f,100);
        sun.transform.LookAt(Vector3.zero);sun.shadows=LightShadows.Soft;sun.shadowStrength=.44f;
        RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.74f,.86f,.97f);
        RenderSettings.ambientEquatorColor=new Color(.56f,.68f,.73f);
        RenderSettings.ambientGroundColor=new Color(.43f,.49f,.45f);
        MakeLight(light,"码头暖光",new Vector3(-1.61f,1.1f,-1.69f),LightType.Point,new Color(1,.47f,.12f),0f,4.9f);
        director.seats=new LakeActor[8];
        for(int i=0;i<8;i++){
            float x=spots[i,0],z=-spots[i,1],yaw=spots[i,2],size=spots[i,3];
            var p=Node((i==0?"主播 · ":"钓位 "+i+" · ")+actors[i],actorsRoot,new Vector3(x,i==0?.49f:.028f,z));
            var actor=p.AddComponent<LakeActor>();director.seats[i]=actor;actor.nickname=actors[i];
            var body=Spawn(models[i==0?0:1],p.transform,"角色",Vector3.zero,size);
            body.transform.localRotation=Quaternion.Euler(0,-Mathf.Rad2Deg*yaw,0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(body.transform);
            if(i>0){
                var tint=Mat("GuestTone"+i,"MoonCraft",m=>m.SetColor("_Tint",Color.HSVToRGB((i*.214f)%1,.42f,1)));
                var source=Get("Guest");
                foreach(var renderer in body.GetComponentsInChildren<MeshRenderer>(true)){
                    if(renderer.sharedMaterial!=source)continue;
                    renderer.sharedMaterial=tint;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
            }
            var point=i==0?new Vector3(.113f,.062f,1.48f):new Vector3(x+Mathf.Sin(yaw)*size*2.05f,.062f,z-Mathf.Cos(yaw)*size*2.15f-.73f);
            var bobber=Node("鱼漂 · 落点",p.transform,point-p.transform.position);
            actor.hook=bobber.transform;
            Surface(PrimitiveType.Sphere,"夜光漂",actor.hook,new Vector3(.128f,.208f,.128f),flame,0);
            if(i>0){
                Vector3 bulb=body.transform.TransformPoint(new Vector3(.30f,.79f,.82f));
                Spawn(models[14],p.transform,"渔灯",bulb-p.transform.position,.79f);
                MakeLight(p.transform,"渔灯暖光",bulb-p.transform.position,LightType.Point,new Color(1,.51f,.17f),0f,3.6f);
            }
            p.SetActive(i<4);
        }
        director.gifts=new LakeGift[8];
        for(int i=0;i<8;i++){
            ColorUtility.TryParseHtmlString("#"+colors[i],out Color tint);
            director.gifts[i]=new LakeGift{title=names[i],caption=captions[i],model=models[6+i],color=tint,seconds=times[i],sound=Read<AudioClip>("Art/Cue"+i+".wav")};
        }
        var air=Node("空中渔灯",env,Vector3.zero);
        for(int i=0;i<16;i++)Spawn(models[14],air.transform,"远灯 "+i,new Vector3(23*Mathf.Sin(i*21.8f),4.7f+3.21f*Mathf.Abs(Mathf.Sin(i*22.74f)),12+i*1.39f),.55f);
        air.AddComponent<SkyLights>();air.SetActive(false);
        EditorUtility.SetDirty(director);
        if(!EditorSceneManager.SaveScene(scene,SceneFile))throw new IOException("场景保存失败");
        if(IsMine&&EditorBuildSettings.scenes.Length==0)EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(SceneFile,true)};
        AssetDatabase.SaveAssets();Focus();Check();
    }
    static void Focus(){
        var d=UnityEngine.Object.FindObjectOfType<LakeDirector>();if(!d)return;
        Selection.activeGameObject=d.gameObject;
        var v=SceneView.lastActiveSceneView;
        if(v&&d.main){var tr=d.main.transform;v.LookAt(tr.position+tr.forward*11,tr.rotation,5.5f,false);}
    }
    [MenuItem("Tools/青岚湖/检查场景与着色器",false,3)]
    public static void Check(){
        List<string> errors=new List<string>();
        var d=UnityEngine.Object.FindObjectOfType<LakeDirector>();
        if(!d||!d.main||!d.font||!d.brush||!d.icons||!d.likeIcon||d.seats.Length!=8||d.gifts.Length!=8)errors.Add("请先打开晴日场景并检查对局引用");
        else{
            foreach(var a in d.seats)if(!a||!a.hook||!LakeActor.Find(a.transform,"tip")||!LakeActor.Find(a.transform,"rod"))errors.Add("钓位节点缺失");
            foreach(var g in d.gifts)if(g==null||!g.model||!g.sound)errors.Add("礼物模型或音效缺失");
        }
        foreach(string key in Models){
            var p=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/"+key+".prefab");
            if(!p||p.GetComponentsInChildren<MeshFilter>(true).Length<1)errors.Add("模型缺失 "+key);
        }
        foreach(string code in new[]{"Lake","MoonCraft","Silk","Mountain","Lens"}){
            var s=AssetDatabase.LoadAssetAtPath<Shader>(Root+"Shaders/"+code+".shader");if(!s||!s.isSupported||ShaderUtil.ShaderHasError(s))errors.Add("着色器异常 "+code);
        }
        if(errors.Count==0)Debug.Log("青岚湖 · 引用检查通过，16 个模型、8 个钓位、8 件礼物。可按 Play 试玩。");
        else Debug.LogError("青岚湖检查\n"+string.Join("\n",errors));
    }
 }
}
