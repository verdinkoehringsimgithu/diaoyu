using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace QingLan
{
 public class LakeEffects : MonoBehaviour
 {
    class Shot {
        public int id;
        public float time,span,baseSpan;
        public bool impact,second;
        public LakeGift gift;
        public GameObject root;
        public Transform model,carp,lid,canopy,cords;
        public Transform[] spine;
        public List<LineRenderer> lines=new List<LineRenderer>();
    }
    class CatchArc {public Transform fish;public Vector3 from,to;public float start,scale;}
    List<Shot> shots=new List<Shot>();
    List<CatchArc> catches=new List<CatchArc>();
    ParticleSystem sparks;
    Light flash;
    LakeDirector lake;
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
    public void Splash(Vector3 p,Color c,int count){
        Shader.SetGlobalVector("_QLWave",new Vector4(p.x,p.z,Time.time,1));
        Shader.SetGlobalColor("_QLColor",c);
        for(int j=0;j<count;j++){
            var v=Random.insideUnitSphere*2.7f;v.y=Abs(v.y)+.56f;
            Speck(p,v,j%5==0?Color.white:c,Random.Range(.055f,.22f),Random.Range(.42f,1.48f));
        }
    }
    public void Catch(LakeActor a,GameObject model,bool large){
        if(!model)return;
        var f=Instantiate(model).transform;
        catches.Add(new CatchArc{fish=f,from=a.hook.position,to=a.transform.position+Vector3.up*1.26f,start=lake.Clock,scale=large?2.4f:1.32f});
        Splash(a.hook.position,new Color(.34f,.81f,1),24);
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
        if(id==7)return Dragon(.018f);
        return at;
    }
    public void Cast(int k,LakeGift g){
        if(!g.model)return;
        float now=lake.Clock,dur=Max(.1f,k==4?Min(4.2f,g.seconds):g.seconds);
        if(k==3||k==4){
            for(int i=shots.Count-1;i>=0;i--){
                if(shots[i].id!=k)continue;
                var cur=shots[i];float remain=cur.time+cur.span-now;
                if(remain>0){
                    cur.baseSpan=dur;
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
                if(!old.impact){old.impact=true;lake.Impact(old.id,ImpactPoint(old.id),old.gift.color);}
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
        var s=new Shot{gift=g,id=k,time=startTime,span=dur,baseSpan=dur,root=new GameObject("演出 · "+g.title)};
        s.root.transform.SetParent(transform,false);
        if(startTime>now)s.root.SetActive(false);
        s.model=Instantiate(g.model,s.root.transform).transform;
        if(k==2&&lake.koi)s.carp=Instantiate(lake.koi,s.root.transform).transform;
        if(k==6){
            s.lid=LakeActor.Find(s.model,"lid");s.cords=LakeActor.Find(s.model,"cords");s.canopy=LakeActor.Find(s.model,"canopy");
        }
        if(k==7){
            s.spine=new Transform[53];
            for(int j=0;j<53;j++)s.spine[j]=LakeActor.Find(s.model,j==0?"dragon_head":"segment_"+j);
        }
        int n=k==4?9:k==7?4:k==3?3:k==6?7:1;
        for(int j=0;j<n;j++){
            var l=Ribbon("流光",s.root.transform,lake.lineMaterial,g.color,k==4?.035f:.042f,k==5?120:36);
            l.endWidth=.009f;s.lines.Add(l);l.enabled=false;
        }
        shots.Add(s);
    }
    Vector3 Dragon(float u){
        float x=lake.Vertical?-.703f:.985f,k=lake.Vertical?.6f:1;
        return new Vector3(x+k*(4.91f*Cos(3.96f*u+.079f)+.826f*Sin(u*9)),.114f+4.74f*Sin(PI*u)+.404f*Sin(PI*3.22f*u),4.15f-3.41f*Sin(4.165f*u-.743f));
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
        for(int i=catches.Count-1;i>=0;i--){
            var k=catches[i];float u=Clamp01((t-k.start)/1.3f);
            k.fish.position=Arc(k.from,k.to,u,2.33f);
            k.fish.rotation=Quaternion.Euler(0,(k.from.x>k.to.x?180:0)+Sin(u*17)*22,61-136*u);
            k.fish.localScale=Vector3.one*(k.scale*Min(1,(1-u)*5));
            if(u>=1){Destroy(k.fish.gameObject);catches.RemoveAt(i);}
        }
        zoom=0;flash.intensity=0;
        Shot leadJet=null;float leadJetFade=-1;
        for(int i=0;i<shots.Count;i++){
            var s=shots[i];if(s.id!=7||t<s.time)continue;
            float b=Max(.1f,s.baseSpan),f=SmoothStep(0,1,Min(t-s.time,Max(0,s.time+s.span-t))*7f/b);
            if(f>=leadJetFade){leadJetFade=f;leadJet=s;}
        }
        for(int i=shots.Count-1;i>=0;i--){
            var s=shots[i];
            if(t<s.time){if(s.root.activeSelf)s.root.SetActive(false);continue;}
            if(!s.root.activeSelf)s.root.SetActive(true);
            float u=Clamp01((t-s.time)/s.span);
            Act(s,u,t,s==leadJet);
            if(u>=1){Destroy(s.root);shots.RemoveAt(i);}
        }
    }
    void Act(Shot s,float u,float t,bool jetStream){
        var h=lake.seats[0];int id=s.id;
        float power=s.gift.power,size=s.gift.scale;
        float elapsed=Max(0,t-s.time),remain=Max(0,s.time+s.span-t),baseSpan=Max(.1f,s.baseSpan);
        float fade=SmoothStep(0,1,Min(elapsed,remain)*7f/baseSpan),mid=lake.Vertical?-.95f:0;
        Color c=s.gift.color;
        Vector3 at=h.rig.position+Vector3.up*1.33f,light=at,contact=at;
        Vector3 centre=new Vector3(mid,2.42f,2.5f);
        float when=id==6?.527f:id==5?.263f:id==7?.07f:id==1?.49f:id==0?.46f:id==4?.19f:.1f;
        var m=s.model;m.localScale=Vector3.one*(Max(.001f,fade)*size);
        foreach(var l in s.lines)l.enabled=false;
        if(id==0||id==1||id==5){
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
        }else if(id==3){
            light=m.position=at-Vector3.up*.18f;m.rotation=Quaternion.Euler(7*Cos(t*6),-t*241,7*Sin(t*4));m.localScale*=1.18f;
            for(int k=0;k<3;k++){
                var l=s.lines[k];l.enabled=true;
                for(int j=0;j<36;j++){
                    float v=j/35f,a=v*4+2.0944f*k+t*5;
                    l.SetPosition(j,m.position+new Vector3(1.59f*Cos(a),v*1.27f-.68f,1.59f*Sin(a))*size*fade);
                }
            }
        }else if(id==4){
            light=contact=m.position=centre;m.localScale*=.73f;m.rotation=Quaternion.Euler(0,70*Sin(t*3),24);
            if((s.impact||elapsed>.17f*baseSpan)&&remain>.1f*baseSpan){
                Zap(s.lines[8],centre+new Vector3(1.7f,5.3f,0),centre);
                for(int j=0;j<lake.seats.Length;j++){
                    var a=lake.seats[j];if(a.gameObject.activeSelf&&(j==0||Sin(5*t+j*2)>-.33f))Zap(s.lines[j],centre,a.rig.position+Vector3.up);
                }
            }
        }else if(id==6){
            float v=Clamp01(u/when),open=SmoothStep(0,1,(u-when)*10);
            var p=new Vector3(mid+.35f*Sin(v*6.28f)*(1-v),.41f+(1-v)*(5.62f-.67f*Sin(PI*v)),1.82f);
            m.position=contact=p;light=p+new Vector3(-.35f,1.12f,-1.44f);
            m.localScale*=1.14f;m.rotation=Quaternion.Euler(0,0,8*Sin(t*3)*(1-open));
            if(s.lid)s.lid.localRotation=Quaternion.Euler(open*98,0,0);
            if(s.canopy){s.canopy.localScale=Vector3.one*(1-open);s.canopy.gameObject.SetActive(open<.99f);}
            if(s.cords){s.cords.localScale=new Vector3(1,1-open,1);s.cords.gameObject.SetActive(open<.99f);}
            float f=Clamp01((u-when)*3.39f);
            if(f>0&&f<1)for(int k=1;k<lake.seats.Length;k++){
                if(!lake.seats[k].gameObject.activeSelf)continue;
                var l=s.lines[k-1];l.enabled=true;
                for(int j=0;j<36;j++)l.SetPosition(j,Arc(p+Vector3.up*.39f,lake.seats[k].transform.position+Vector3.up,f-.009f*j,2.42f));
            }
        }else if(id==7){
            m.localScale=Vector3.one;
            float progress=(u-.0377f)/.58667f;
            contact=Dragon(.018f);light=Dragon(Clamp01(progress));
            for(int j=0;j<s.spine.Length;j++){
                var part=s.spine[j];if(!part)continue;
                float f=progress-j*.0113f;
                part.gameObject.SetActive(f>0&&f<1);if(f<=0||f>=1)continue;
                var p=Dragon(f);Vector3 tangent=(Dragon(f+.001f)-Dragon(f-.001f)).normalized;
                var z=Vector3.Cross(tangent,Vector3.up).normalized;
                part.SetPositionAndRotation(p,Quaternion.LookRotation(z,Vector3.Cross(z,tangent)));
                float thin=1-Pow(j/53f,2)*.95f;
                part.localScale=Vector3.one*(size*thin*Clamp01(Min(f,1-f)*24)*(lake.Vertical?1.03f:1.4f));
            }
            if(!s.second&&progress>=1){s.second=true;Splash(Dragon(.984f),c,180);}
            for(int k=0;k<3;k++){
                var l=s.lines[k];l.enabled=true;
                for(int j=0;j<36;j++){
                    float f=Clamp01(progress-.0182f*j),a=f*34-t*8+2.0944f*k;
                    l.SetPosition(j,Dragon(f)+new Vector3(Sin(a),Cos(a),Sin(a))*(.37f*fade*Sin(PI*f)));
                }
            }
            if(jetStream){
                var stream=s.lines[3];stream.enabled=true;stream.startWidth=.33f*fade;
                for(int j=0;j<36;j++){
                    float a=j*.23f+t*11;
                    stream.SetPosition(j,Vector3.Lerp(h.transform.position,at,j/35f)+new Vector3(.08f*Cos(a),0,.08f*Sin(a)));
                }
                for(int k=0;k<6;k++)Speck(h.transform.position+Vector3.up*.29f,Vector3.up*Random.Range(2.4f,4.7f)+Random.insideUnitSphere,c,.16f,.61f);
            }
        }
        if(!s.impact&&elapsed>=when*baseSpan){s.impact=true;lake.Impact(id,contact,c);}
        float energy=fade*power*(id==6?3.9f:6.1f);
        if(energy>flash.intensity){flash.intensity=energy;flash.color=c;flash.transform.position=light+new Vector3(.25f,.5f,-.64f);}
        for(int j=0;j<3;j++)Speck(light+Random.insideUnitSphere*.38f,Vector3.up*1.66f+Random.insideUnitSphere,c,.15f*fade,.62f);
        zoom=Max(zoom,fade*(id==5?.129f:id>=2?.078f:.039f));
    }
 }
}
