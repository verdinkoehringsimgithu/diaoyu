using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace QingLan
{
 public class LakeEffects : MonoBehaviour
 {
    class Shot {
        public int id,tier;
        public float time,span,baseSpan;
        public bool impact,second;
        public LakeGift gift;
        public GameObject root;
        public Transform model,carp;

        public List<LineRenderer> lines=new List<LineRenderer>();
    }
    class CatchArc {public Transform fish;public LakeActor actor;public string owner;public float scale;}
    List<Shot> shots=new List<Shot>();
    List<CatchArc> catches=new List<CatchArc>();
    ParticleSystem sparks;
    Light flash;
    LakeDirector lake;
    public bool Fast;
    public float zoom;
    public static LineRenderer Ribbon(string name,Transform p,Material m,Color c,float width,int count){
        var o=new GameObject(name);o.transform.SetParent(p,false);
        var l=o.AddComponent<LineRenderer>();l.useWorldSpace=true;l.positionCount=count;
        l.sharedMaterial=m;l.startWidth=l.endWidth=width;l.startColor=l.endColor=c;
        l.numCapVertices=2;l.numCornerVertices=2;return l;
    }
    public void Setup(LakeDirector d){
        lake=d;
        var go=new GameObject("星屑与水花");go.transform.SetParent(transform,false);
        sparks=go.AddComponent<ParticleSystem>();sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var m=sparks.main;m.loop=true;m.simulationSpace=ParticleSystemSimulationSpace.World;m.maxParticles=1800;m.gravityModifier=.29f;
        var e=sparks.emission;e.enabled=false;var shape=sparks.shape;shape.enabled=false;
        var fade=sparks.colorOverLifetime;fade.enabled=true;
        var grad=new Gradient();grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});
        fade.color=grad;
        sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial=lake.particleMaterial;sparks.Play();
        flash=new GameObject("礼物动态光").AddComponent<Light>();flash.transform.SetParent(transform,false);flash.type=LightType.Point;flash.range=8;flash.intensity=0;
    }
    public void ClearAll(){
        foreach(var s in shots)Destroy(s.root);shots.Clear();
        foreach(var k in catches)if(k.fish)Destroy(k.fish.gameObject);catches.Clear();
        if(sparks)sparks.Clear();if(flash)flash.intensity=0;zoom=0;
        Shader.SetGlobalVector("_QLWave",Vector4.zero);
    }
    void Speck(Vector3 pos,Vector3 vel,Color c,float size,float life){
        var e=new ParticleSystem.EmitParams();
        e.position=pos;e.velocity=vel;e.startColor=c;e.startSize=size;e.startLifetime=life;
        sparks.Emit(e,1);
    }
    public void JetFoam(Vector3 pos,bool blue){
        Speck(pos,new Vector3(Random.Range(-.85f,.85f),Random.Range(4.2f,7.5f),Random.Range(-.85f,.85f)),blue?Color.cyan:Color.white,.23f,.68f);
    }
    public void Splash(Vector3 p,Color c,int count){
        Shader.SetGlobalVector("_QLWave",new Vector4(p.x,p.z,Time.time,1));
        Shader.SetGlobalColor("_QLColor",c);
        for(int j=0;j<count;j++){
            var v=Random.insideUnitSphere*2.7f;v.y=Abs(v.y)+.56f;
            Speck(p,v,j%5==0?Color.white:c,Random.Range(.055f,.22f),Random.Range(.42f,1.48f));
        }
    }
    AudioClip[] waterSounds=new AudioClip[3];
    public void Water(Vector3 p,bool host,int kind){
        if(host){
            if(!waterSounds[kind]){
                // Short band-limited noise bursts and a rising air bubble.
                int length=kind==1?15435:5733;
                float[] pcm=new float[length];
                var rng=new System.Random(123+kind);
                float smooth=0;
                for(int i=0;i<length;i++){
                    float sec=i/22050f;
                    smooth=Lerp(smooth,(float)rng.NextDouble()*2-1,.24f);
                    pcm[i]=Min(1,sec*180)*Exp(-6*sec)*(smooth*(kind==1?1.1f:.57f)
                       +.24f*Sin(2*PI*sec*((kind==0?510:155)+740*sec))*Exp(-17*sec));
                }
                var clip=AudioClip.Create("湖水"+kind,length,1,22050,false);
                clip.SetData(pcm,0);waterSounds[kind]=clip;
            }
            lake.GetComponent<AudioSource>().PlayOneShot(waterSounds[kind],lake.volume);
        }
        int count=kind==1?(host?64:12):host?12:4;
        for(int i=0;i<count;i++){
            float a=Random.value*PI*2;
            float speed=Random.Range(.35f,1.8f)*(kind==1?1:.52f);
            float vy=Random.Range(.55f,kind==1?2.65f:1.25f);
            Speck(p,new Vector3(Cos(a)*speed,vy,Sin(a)*speed),
                i%3==0?Color.white:new Color(.48f,.88f,1,.86f),Random.Range(.035f,.115f),vy*.69f);
        }
    }
    void OnDestroy(){foreach(var clip in waterSounds)if(clip)Destroy(clip);}
    public void Catch(LakeActor a,GameObject model,bool large){
        if(!model)return;
        var f=Instantiate(model,transform).transform;
        f.gameObject.SetActive(false);
        catches.Add(new CatchArc{fish=f,actor=a,owner=a.nickname,scale=large?2.4f:1.32f});
    }
    public void FollowLines(){
        for(int i=catches.Count-1;i>=0;i--){
            var k=catches[i];var a=k.actor;float age=a.Age;
            if(age>=1.48f||!a.gameObject.activeSelf||a.nickname!=k.owner){
                Destroy(k.fish.gameObject);catches.RemoveAt(i);continue;
            }
            if(age<.26f)continue;
            k.fish.gameObject.SetActive(true);
            k.fish.position=a.Lure-Vector3.up*.12f;
            k.fish.rotation=Quaternion.Euler(18*Sin(age*25),90+34*Sin(age*15),65+22*Sin(age*21));
            k.fish.localScale=Vector3.one*(k.scale*SmoothStep(0,1,(1.48f-age)*6));
        }
    }
    static int Limit(int k){return k==3||k==4?1:k==7?3:k==0?8:6;}
    Vector3 ImpactPoint(int id){
        var h=lake.seats[0];Vector3 at=h.rig.position+Vector3.up*1.33f;
        float mid=lake.Vertical?-.95f:0;
        if(id==1)return h.hook.position;
        if(id==2){
            float f=Clamp01((.1f-.04f)/.69f);
            return Arc(new Vector3(mid+(lake.Vertical?1.6f:3.21f),.03f,3.96f),new Vector3(mid-(lake.Vertical?1.36f:2.66f),.03f,.3f),f,3.68f);
        }
        if(id==4)return new Vector3(mid,2.42f,2.5f);
        if(id==6)return new Vector3(mid,.41f,1.82f);

        return at;
    }
    public void Cast(int k,LakeGift g,int tier){
        if(!g.model&&k!=LakeDirector.Mirror)return;
        float now=lake.Clock,dur=Max(.1f,k==4?Min(4.2f,g.seconds*tier):g.seconds);
        if(k==3||k==4){
            for(int i=shots.Count-1;i>=0;i--){
                if(shots[i].id!=k)continue;
                var cur=shots[i];float remain=cur.time+cur.span-now;
                if(remain>0){
                    cur.tier=Max(cur.tier,tier);cur.baseSpan=dur;
                    float fadeLen=dur/7f,elapsed=now-cur.time;
                    if(remain<fadeLen&&remain<elapsed){cur.time=now-remain;cur.span=remain*2f+dur;}
                    else cur.span+=dur;
                    return;
                }
                Destroy(cur.root);shots.RemoveAt(i);
            }
        }else{
            int limit=Limit(k),active=0;
            for(int i=0;i<shots.Count;i++)if(shots[i].id==k)active++;
            while(active>=limit){
                int oldest=-1;
                for(int i=0;i<shots.Count;i++)if(shots[i].id==k){oldest=i;break;}
                if(oldest<0)break;
                var old=shots[oldest];
                if(!old.impact){old.impact=true;lake.Impact(old.id,ImpactPoint(old.id),old.gift.color,old.tier);}
                Destroy(old.root);shots.RemoveAt(oldest);active--;
            }
        }
        float startTime=now;
        if(k!=3&&k!=4){
            for(int i=shots.Count-1;i>=0;i--)if(shots[i].id==k){
                if(shots[i].time+.1f>startTime)startTime=Min(now+.5f,shots[i].time+.1f);
                break;
            }
        }
        var s=new Shot{gift=g,id=k,tier=tier,time=startTime,span=dur,baseSpan=dur,root=new GameObject("演出 · "+g.title)};
        s.root.transform.SetParent(transform,false);
        s.model=g.model?Instantiate(g.model,s.root.transform).transform:s.root.transform;
        if(k==2&&lake.koi)s.carp=Instantiate(lake.koi,s.root.transform).transform;
        int n=k==4?lake.seats.Length+1:k==LakeDirector.Mirror?3:1;
        for(int j=0;j<n;j++){
            var l=Ribbon("流光",s.root.transform,lake.lineMaterial,g.color,k==4?.035f:.042f,k==5?120:36);
            l.endWidth=.009f;s.lines.Add(l);l.enabled=false;
        }
        if(startTime>now)s.root.SetActive(false);
        shots.Add(s);
    }
    Vector3 Arc(Vector3 a,Vector3 b,float f,float h){return Vector3.Lerp(a,b,f)+Vector3.up*(Sin(PI*Clamp01(f))*h);}
    void Zap(LineRenderer line,Vector3 a,Vector3 b){
        line.enabled=true;
        for(int j=0;j<line.positionCount;j++){
            float f=j/(line.positionCount-1f);
            line.SetPosition(j,Vector3.Lerp(a,b,f)+Random.insideUnitSphere*(Sin(PI*f)*.216f));
        }
    }
    public void Step(float t){
        zoom=0;flash.intensity=0;
        for(int i=shots.Count-1;i>=0;i--){
            var s=shots[i];if(t<s.time)continue;
            if(!s.root.activeSelf)s.root.SetActive(true);
            float u=Clamp01((t-s.time)/s.span);
            Act(s,u,t);
            if(u>=1){Destroy(s.root);shots.RemoveAt(i);}
        }
    }
    void Act(Shot s,float u,float t){
        var h=lake.seats[0];int id=s.id;
        float power=s.gift.power*(1+.15f*(s.tier-1)),size=s.gift.scale*(1+.14f*(s.tier-1));
        float elapsed=Max(0,t-s.time),remain=Max(0,s.time+s.span-t),baseSpan=Max(.1f,s.baseSpan);
        float fade=SmoothStep(0,1,Min(elapsed,remain)*7f/baseSpan),mid=lake.Vertical?-.95f:0;
        Color c=s.gift.color;
        Vector3 at=h.rig.position+Vector3.up*1.33f,light=at,contact=at;
        Vector3 centre=new Vector3(mid,2.42f,2.5f);
        float when=id==6?.527f:id==5?.263f:id==7?.07f:id==1?.49f:id==0?.46f:id==4?.19f:.1f;
        var m=s.model;m.localScale=Vector3.one*(Max(.001f,fade)*size);
        foreach(var l in s.lines)l.enabled=false;
        if(id==LakeDirector.Mirror){
            for(int k=0;k<s.lines.Count;k++){
                var line=s.lines[k];line.enabled=true;line.startWidth=line.endWidth=.042f*fade;
                var turn=Quaternion.Euler(0,t*95+60*k,23);
                for(int j=0;j<line.positionCount;j++){
                    float a=j*PI*2/(line.positionCount-1);
                    line.SetPosition(j,at+turn*new Vector3(1.22f*Cos(a),1.61f*Sin(a),0)*size*fade);
                }
            }
        }else if(id==0||id==1||id==5){
            float v=Clamp01(u/when);
            if(id==1)contact=h.hook.position;
            var from=contact+new Vector3(lake.Vertical?1.63f:3.8f,.46f,-1.2f);
            m.gameObject.SetActive(v<1);light=m.position=Arc(from,contact,v,1.83f);m.rotation=Quaternion.Euler(0,36*Sin(v*5),id==1?-48+20*Sin(4*v):12);
            m.localScale*=id==1?.69f:.58f;
            var l=s.lines[0];l.enabled=true;
            if(v<1){
                for(int j=0;j<l.positionCount;j++)l.SetPosition(j,Arc(from,contact,v-j*.38f/l.positionCount,1.83f));
            }else{
                float f=Clamp01((u-when)/(1-when));float radius=SmoothStep(0,1,f*3)*size;
                for(int j=0;j<l.positionCount;j++){
                    float a=2*PI*j/(l.positionCount-1f);
                    Vector3 q;
                    if(id==5){
                        q=new Vector3((lake.Vertical?-1.32f:-.5f),2.88f,2)+new Vector3(Pow(Abs(Sin(a)),3)*Sign(Sin(a)),(13*Cos(a)-5*Cos(2*a)-2*Cos(3*a)-Cos(4*a))*.053f,0)*(radius*(lake.Vertical?1.38f:2.46f));
                        if(j%9==Time.frameCount%9)Speck(q,Random.insideUnitSphere*.45f,c,.22f,.56f);
                    }else q=contact+new Vector3(Cos(a+t*5)*radius,id==1?a*.21f:f-.45f,Sin(a+t*5)*radius);
                    l.SetPosition(j,q);
                }
                l.startWidth=fade*(id==5?.072f:.038f);
            }
        }else if(id==2){
            float f=Clamp01((u-.04f)/.69f);
            var p=Arc(new Vector3(mid+(lake.Vertical?1.6f:3.21f),.03f,3.96f),new Vector3(mid-(lake.Vertical?1.36f:2.66f),.03f,.3f),f,3.68f);
            m.position=at+Vector3.up*(1.55f+.35f*u);m.localScale*=.49f;m.Rotate(0,100*Time.deltaTime,0);
            light=p;contact=p;
            if(s.carp){s.carp.position=p;s.carp.localScale=Vector3.one*(2.35f*size*fade*Clamp01((1-f)*9));s.carp.rotation=Quaternion.Euler(0,180+Sin(t*8)*17,67*Cos(f*PI));}
            if(f>=1&&!s.second){s.second=true;Splash(p,c,76);}
        }else if(id==4){
            light=contact=m.position=centre;m.localScale*=.73f;m.rotation=Quaternion.Euler(0,70*Sin(t*3),24);
            if((s.impact||elapsed>.17f*baseSpan)&&remain>.1f*baseSpan){
                Zap(s.lines[lake.seats.Length],centre+new Vector3(1.7f,5.3f,0),centre);
                for(int j=0;j<lake.seats.Length;j++){
                    var a=lake.seats[j];if(a.gameObject.activeSelf&&(j==0||Sin(5*t+j*2)>-.33f))Zap(s.lines[j],centre,a.rig.position+Vector3.up);
                }
            }
        }
        if(!s.impact&&elapsed>=when*baseSpan){
            s.impact=true;lake.Impact(id,contact,c,s.tier);
            for(int layer=1;layer<s.tier;layer++){
                for(int j=0;j<36;j++){
                    float a=j*PI/18;
                    var radial=new Vector3(Cos(a),.36f+layer*.19f,Sin(a));
                    Speck(contact,radial*(layer+2),layer==1?c:new Color(1,.84f,.38f),.17f,.82f);
                }
            }
        }
        float energy=fade*power*(id==6?3.9f:6.1f);
        if(energy>flash.intensity){flash.intensity=energy;flash.color=c;flash.transform.position=light+new Vector3(.25f,.5f,-.64f);}
        for(int j=0;j<3;j++)Speck(light+Random.insideUnitSphere*.38f,Vector3.up*1.66f+Random.insideUnitSphere,c,.15f*fade,.62f);
        zoom=Max(zoom,fade*(id==5?.129f:id>=2?.078f:.039f));
    }
 }
}
