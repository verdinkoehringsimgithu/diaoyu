using UnityEngine;
using System;
using System.Collections.Generic;

namespace QingLan
{
 [Serializable] public class LakeGift {
    public string title,caption;
    public GameObject model;
    public Color color=Color.white;
    [Min(.1f)] public float seconds=3;
    [Range(.1f,3)] public float scale=1;
    [Range(0,3)] public float power=1;
    public AudioClip sound;
 }
 [RequireComponent(typeof(AudioSource))]
 public class LakeDirector : MonoBehaviour
 {
    [Header("对局规则")]
    [Min(5)] public float duration=180;
    [Min(1)] public int goal=12;
    [Min(.5f)] public float reelSeconds=13;
    [Range(.01f,1)] public float likeBoost=.25f;
    [Range(1,6)] public float speedBoost=2;
    [Range(1,5)] public int bigFish=2;
    [Range(0,5)] public int lostFish=1,bonus=1;
    [Header("镜头与声音")]
    [Range(0,2)] public float cameraMotion=1;
    [Range(0,1)] public float volume=.5f;
    public bool autoPortrait=true,hidePanel;
    public Camera main;
    public Transform portrait;
    public Font font,brush;
    public Texture2D icons;
    public Material lineMaterial,particleMaterial;
    public GameObject carp,boot,koi;
    public LakeActor[] seats;
    [Header("礼物按键 1—8 · 从点赞到超能喷射")]
    public LakeGift[] gifts;
    [HideInInspector] public LakeEffects fx;
    bool strong,shoe,playingTour,finished;
    float t,fast,spin,bang,jet,jetStart=-10,spinOffset,next,toastEnd,shock,nextBiteRipple;
    int nextIndex;
    int[] order={7,6,4,2,3,0,1,5};
    string nickname="摸鱼小王",chat="加入",message;
    Vector3[] widePos,wideFloats,wideScale;
    Quaternion[] wideAngle;
    bool lastVertical;
    readonly float[,] mobile={
      {-2.844f,.934f,2.37f,2.16f},{-2.32f,-26.21f,1.6f,1.193f},{3.05f,-15.21f,-1.43f,1.26f},{1.227f,-2.42f,-1.72f,.996f},
      {-.881f,-7.49f,1.82f,1.012f},{-7.44f,-17.1f,1.377f,1.23f},{6.84f,-29.54f,1.81f,1.213f},{1.737f,-36.8f,1.547f,1.147f}};
    public void Reframe(){
        bool v=Vertical;
        if(lastVertical==v)return;
        for(int i=0;i<seats.Length;i++){
            var a=seats[i];float yaw=mobile[i,2],s=mobile[i,3];
            var p=a.transform;
            p.position=v?new Vector3(mobile[i,0],widePos[i].y,-mobile[i,1]):widePos[i];
            Vector3 spot;
            if(v){
                p.localScale=wideScale[i]*(s/a.rig.parent.localScale.x);
                p.localRotation=Quaternion.Euler(0,-yaw*Mathf.Rad2Deg,0)*Quaternion.Inverse(a.rig.parent.localRotation);
                spot=i==0?new Vector3(-.36f,.06f,1.48f):p.position+new Vector3(Mathf.Sin(yaw)*s*2.05f,.04f,-Mathf.Cos(yaw)*s*2.15f-.73f);
            }else{
                p.localScale=wideScale[i];p.localRotation=wideAngle[i];spot=wideFloats[i];
            }
            a.UpdateWaterSpot(spot);
        }
        lastVertical=v;
    }
    Vector3 home;Quaternion angle;float fov;
    AudioSource audioOut;
    LakeActor host {get{return seats[0];}}
    public int Count {get{int n=0;foreach(var a in seats)if(a.gameObject.activeSelf)n++;return n;}}
    public bool Touring {get{return playingTour;}}
    public bool Vertical {get{return autoPortrait && main.aspect<1;}}
    public float Clock {get{return t;}}
    public void Hint(string s,float d=2.3f){message=s;toastEnd=t+d;}
    void Start(){
        audioOut=GetComponent<AudioSource>();
        home=main.transform.position;angle=main.transform.rotation;fov=main.fieldOfView;
        int n=seats.Length;
        widePos=new Vector3[n];wideFloats=new Vector3[n];wideScale=new Vector3[n];wideAngle=new Quaternion[n];
        for(int i=0;i<n;i++){
            var a=seats[i];
            widePos[i]=a.transform.position;wideFloats[i]=a.hook.position;
            wideScale[i]=a.transform.localScale;wideAngle[i]=a.transform.localRotation;
            a.Prepare(lineMaterial);
            a.UpdateWaterSpot(wideFloats[i]);
        }
        Reframe();
        fx=gameObject.AddComponent<LakeEffects>();fx.Setup(this);RestartRound();
    }
    public void RestartRound(){
        playingTour=strong=shoe=finished=false;t=fast=spin=bang=jet=shock=nextBiteRipple=0;jetStart=-10;spinOffset=0;
        for(int i=0;i<seats.Length;i++){
            seats[i].ResetForNewRound(i==0?0.05f:0.18f*i);
        }
        if(fx)fx.ClearAll();
        Hint("发送「加入」登船 · 0 键连播礼物",3.3f);
    }
    public void Tour(){if(finished)RestartRound();playingTour=!playingTour;nextIndex=0;next=t;}
    public void Submit(string who,string s){
        if(finished)return;
        who=(who??"").Trim(); if(who.Length==0)who="新钓友";who=who.Substring(0,Math.Min(8,who.Length));
        s=(s??"").Trim();
        if(s=="加入"||s=="钓鱼"||s==""){
            LakeActor empty=null;
            foreach(var a in seats){
                if(a.gameObject.activeSelf&&a.nickname==who){Hint(who+" 已在鱼塘");return;}
                if(!a.gameObject.activeSelf&&!empty)empty=a;
            }
            if(!empty){Hint("钓位已满");return;}
            empty.nickname=who;empty.gameObject.SetActive(true);
            empty.ResetForNewRound(0.1f);
            Hint(who+" 加入鱼塘");
            fx.Splash(empty.transform.position,Color.cyan,32);return;
        }
        for(int i=0;i<gifts.Length;i++)if(s==gifts[i].title){PlayGift(i);return;}
        if(s=="排行"||s=="渔获"){LakeActor leader=host;foreach(var a in seats)if(a.gameObject.activeSelf&&a.caught>leader.caught)leader=a;Hint("领先 · "+leader.nickname+"  "+leader.caught+" 条");return;}
        Hint(who+"  "+s);
    }
    public void PlayGift(int id){playingTour=false;Trigger(id);}
    void Trigger(int id){
        if(finished||id<0||id>=8||!fx)return;
        var g=gifts[id];Hint(g.title+"  ·  "+g.caption);
        if(g.sound&&volume>0)audioOut.PlayOneShot(g.sound,volume);
        fx.Cast(id,g);float dur=Mathf.Max(.1f,g.seconds),end=t+dur;
        switch(id){
            case 0:host.progress=Mathf.Clamp01(host.progress+likeBoost);break;
            case 1:shoe=true;break;
            case 2:strong=true;break;
            case 3:{
                float curYaw=spin>t?(spin-t)*360f+spinOffset:0f;
                spin=Mathf.Max(spin,t)+dur;
                spinOffset=((curYaw-(spin-t)*360f)%360f+360f)%360f;
                break;
            }
            case 4:fast=Mathf.Max(fast,t)+dur;break;
            case 7:{
                float held=t<jet?Mathf.Min(t-jetStart,jet-t):0f;
                jetStart=t-Mathf.Max(0f,held);jet=end;
                break;
            }
        }
    }
    public void Impact(int id,Vector3 point,Color c){
        shock=Mathf.Max(shock,id>=5?.97f:.4f);
        if(id==5){host.caught=Mathf.Max(0,host.caught-lostFish);bang=t+1.76f;Hint("炸飞鱼桶 · 主播剩 "+host.caught+" 条");}
        if(id==6){for(int i=1;i<seats.Length;i++)if(seats[i].gameObject.activeSelf)seats[i].caught+=bonus;Hint("空投开箱 · 钓友各得 "+bonus+" 条");}
        fx.Splash(point,c,id>=5?135:59);
    }
    float Jump(float start,float end,float dur){
        if(t>=end)return 0f;
        float ramp=Mathf.Min(.48f,Mathf.Max(.01f,dur)*.3f);
        return Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(end-t,t-start)/ramp));
    }
    void Update(){
        if(finished||!fx)return;
        Reframe();t+=Time.deltaTime;
        if(playingTour&&t>=next){
            if(nextIndex>=order.Length)playingTour=false;
            else{int k=order[nextIndex++];Trigger(k);next=t+Mathf.Min(gifts[k].seconds,k==4?4.2f:7f)+.14f;}
        }
        fx.Step(t);
        float spinRate=spin>t?Mathf.Max(360f,spinOffset/Mathf.Max(.05f,(spin-t)*.5f)):720f;
        spinOffset=Mathf.MoveTowards(spinOffset,0f,spinRate*Time.deltaTime);
        for(int i=0;i<seats.Length;i++){
            var a=seats[i];if(!a.gameObject.activeSelf)continue;
            bool h=i==0;
            if(!h||(t>=jet&&t>=spin&&t>=bang)){
                float deltaP=Time.deltaTime*(fast>t?speedBoost:1)/Mathf.Max(.5f,reelSeconds+(h?0:(i*5%7)-2));
                Vector3 splashPos;
                if(a.AdvanceFishingLifecycle(deltaP,fast>t,out splashPos)){
                    fx.Splash(splashPos,new Color(.52f,.88f,1f),h?16:8);
                }
                if(h&&a.progress>=0.68f&&t>=nextBiteRipple){
                    nextBiteRipple=t+0.30f;
                    fx.Splash(a.hook.position,new Color(.38f,.85f,1f),10);
                }
                if(a.progress>=1){
                    bool fail=h&&shoe;int add=fail?0:(h&&strong?bigFish:1);
                    a.progress=0;a.caught+=add;
                    a.PullWithResult(fail,add>1);
                    fx.Catch(a,fail?boot:carp,add>1);
                    if(h){if(fail)shoe=false;else strong=false;Hint(fail?"竟然钓出一只靴子！":"老周收竿  +"+add+" 条",1.45f);}
                }
            }
            a.Pose(t,i,h&&strong,h&&spin>t?(spin-t)*360f+spinOffset:0f,h?Jump(jetStart,jet,gifts[7].seconds):0f,h?Jump(bang-1.76f,bang,1.76f):0f);
        }
        if(host.caught>=goal||t>=duration){finished=true;playingTour=false;fx.ClearAll();}
    }
    void LateUpdate(){
        if(!fx)return;
        shock*=Mathf.Exp(-6*Time.deltaTime);
        bool v=Vertical&&portrait!=null;
        var origin=v?portrait.position:home;
        main.transform.SetPositionAndRotation(origin+(Vector3.right*Mathf.Sin(t*127)+Vector3.up*Mathf.Sin(t*79))*(.046f*cameraMotion*shock),v?portrait.rotation:angle);
        main.fieldOfView=(v?Mathf.Clamp(2*Mathf.Rad2Deg*Mathf.Atan(.345f/main.aspect),58,93):fov)*(1-Mathf.Clamp(fx.zoom*cameraMotion,0,.25f));
    }
    public string Status {
      get {
        if(finished)return host.caught>=goal?"老周挑战成功！":"捣蛋队获胜！";
        if(t<toastEnd)return message;
        if(jet>t)return "苍龙出水 · "+Mathf.CeilToInt(jet-t)+" 秒";
        if(spin>t)return "旋转中 · "+Mathf.CeilToInt(spin-t)+" 秒";
        if(fast>t)return "加速收线 · "+Mathf.CeilToInt(fast-t)+" 秒";
        return shoe?"下竿变靴":strong?"下一条大鱼翻倍":"";
      }
    }
    LakeHud hud;
    void OnGUI(){
        if(!fx||!main)return;
        if(hud==null)hud=new LakeHud(this);
        hud.Draw(ref nickname,ref chat,finished);
    }
 }
}
