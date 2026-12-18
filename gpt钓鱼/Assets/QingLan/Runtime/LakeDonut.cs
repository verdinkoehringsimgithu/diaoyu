using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan
{
    public partial class LakeDirector
    {
        GameObject pastry;
        Transform[] rings,cream;
        LineRenderer[] stars;
        Light blush;
        float donutStart,donutEnd,nextSpray;
        int donutLevel;
        string quip;
        readonly string[] jokes={"我不吃了！真吃不下了！","谁家甜甜圈这么大啊？","别转了！隔夜饭要出来了！","我是来钓鱼的，不是来参加马戏团的！"};
        struct Rock {
            public float at;
            public Vector3 rest;
            public Quaternion rotation;
            public bool moved;
        }
        Rock[] boats;
        static float Blend(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
        void BeginDonut(int level){
            if(!pastry){
                pastry=new GameObject("甜蜜陷阱");
                pastry.SetActive(false);
                pastry.transform.SetParent(transform,false);
                rings=new Transform[4];
                for(int i=0;i<rings.Length;i++)
                    rings[i]=Instantiate(gifts[3].model,pastry.transform).transform;
                blush=new GameObject("糖霜反光").AddComponent<Light>();
                blush.transform.SetParent(pastry.transform,false);
                blush.range=5;blush.color=new Color(1,.42f,.59f);
                stars=new LineRenderer[5];
                for(int i=0;i<stars.Length;i++)
                    stars[i]=LakeEffects.Ribbon("眩晕星",pastry.transform,lineMaterial,new Color(1,.76f,.12f),.05f,11);
                cream=new Transform[15];
                for(int i=0;i<cream.Length;i++){
                    var puff=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(puff.GetComponent<Collider>());
                    puff.name="奶油";puff.transform.SetParent(pastry.transform,false);
                    cream[i]=puff.transform;
                }
                boats=new Rock[seats.Length];
            }
            if(donutLevel==0||level>donutLevel){
                donutLevel=level;donutStart=t;donutEnd=spin;
                quip=jokes[Random.Range(0,jokes.Length)];
                nextSpray=t;
            }

        }
        string DonutStatus(){
            float s=26*Clamp01((t-donutStart)/Max(.01f,donutEnd-donutStart));
            string title=donutLevel==1?"甜蜜旋转":donutLevel==2?"甜甜圈不倒翁":s<3?"当心头顶！":s<6?"快把我放出来！":s<12?"水上飞轮":s<18?"钓友们，快闪开！":s<22?"起飞啦！":"满头奶油";
            if(donutLevel>1&&s>7&&s<11)title=quip;
            return title+"   ·   "+CeilToInt(spin-t)+" 秒";
        }
        void RestoreBoats(){
            if(boats==null)return;
            for(int i=1;i<boats.Length;i++)if(boats[i].moved){
                seats[i].transform.SetPositionAndRotation(boats[i].rest,boats[i].rotation);
                boats[i].moved=false;
            }
        }
        void StopDonut(){
            if(!pastry||donutLevel==0)return;
            RestoreBoats();host.Stow(false);stowed=false;pastry.SetActive(false);donutLevel=0;
            for(int i=1;i<boats.Length;i++)boats[i].at=0;
        }
        void RockBoats(Vector3 centre,bool hit){
            for(int i=1;i<boats.Length;i++){
                if(!seats[i].gameObject.activeSelf)continue;
                Transform p=seats[i].transform;
                ref Rock b=ref boats[i];
                Vector3 delta=p.position-centre;delta.y=0;
                if(hit&&delta.sqrMagnitude<8.4f&&(b.at==0||t-b.at>1.9f)){
                    b.at=t;fx.Splash(p.position,Color.cyan,40);
                    shock=Max(shock,.66f);
                }
                float u=(t-b.at)/1.5f;
                if(b.at<=0||u>=1)continue;
                b.rest=p.position;b.rotation=p.rotation;b.moved=true;
                float kick=Sin(PI*u)*(1-u);
                p.position+=(Vector3.up*3.35f+Vector3.right*(i%2==0?2.8f:-2.8f))*kick;
                p.rotation=Quaternion.Euler(9*kick,0,38*Sin(3*PI*u)*(1-u))*b.rotation;
            }
        }
        void Dizzy(float s){
            var head=host.LabelPosition-Vector3.up*.42f;
            for(int i=0;i<cream.Length;i++){
                var puff=cream[i];puff.gameObject.SetActive(s>=22);
                if(s<22)continue;
                float a=i*2.4f;
                float r=i<10?.36f:.18f;
                puff.position=head+new Vector3(Cos(a)*r,i<10?-.04f:.11f,Sin(a)*r);
                puff.localScale=new Vector3(.33f,i%3==0?.46f:.27f,.33f)*Blend(26,25.4f,s);
            }
            for(int i=0;i<stars.Length;i++){
                var star=stars[i];star.enabled=s>=22;
                if(!star.enabled)continue;
                float a=i*2*PI/stars.Length+t*3.8f;
                var c=head+new Vector3(Cos(a)*.94f,.53f+.21f*Sin(a*2),Sin(a)*.69f);
                for(int j=0;j<=10;j++){
                    float v=PI*j/5+t;
                    star.SetPosition(j,c+new Vector3(Sin(v),Cos(v),0)*(j%2==0?.18f:.08f));
                }
            }
        }
        void UpdateDonut(){
            if(donutLevel==0)return;
            if(t>=spin){StopDonut();return;}
            if(t>=donutEnd){
                donutStart=donutEnd;
                float remain=spin-donutStart;
                donutLevel=remain>=DonutTime(10)-.01f?3:remain>=DonutTime(5)-.01f?2:1;
                donutEnd=donutStart+Min(remain,DonutTime(donutLevel==3?10:donutLevel==2?5:1));
            }
            if(!pastry.activeSelf)pastry.SetActive(true);
            float u=Clamp01((t-donutStart)/Max(.01f,donutEnd-donutStart)),s=26*u;
            float fade=Blend(0,.11f,u)*Blend(1,.92f,u);
            bool big=donutLevel==3;
            host.Stow(true);
            var rig=host.rig;
            var origin=rig.position;
            var waist=origin+Vector3.up*1.38f;
            var centre=waist;
            var turn=Quaternion.identity;
            float size=1.12f*fade;
            Quaternion ringTurn=Quaternion.Euler(7*Cos(t*6),-t*241,7*Sin(t*4));
            if(donutLevel==1){
                turn=Quaternion.Euler(0,720*u,0);
            }else if(!big){
                float sway=Sin(t*4.9f)*23*fade;
                turn=Quaternion.Euler(4*Sin(7*t)*fade,0,sway);
                centre=origin+turn*Vector3.up*1.38f;
                ringTurn=turn*Quaternion.Euler(0,-110*t,0);
            }else{
                float tilt=Blend(4,6,s)*Blend(21.8f,20,s);
                float roll=0;
                size=(1.3f+.52f*tilt)*Blend(0,.65f,s)*Blend(22.6f,21.9f,s);
                if(s<3)centre+=Vector3.up*(8*(1-Pow(s/3,2)));
                else if(s<6){
                    turn=Quaternion.Euler(0,720*Blend(3,6,s),13*Sin(s*16)*Blend(6,5.4f,s));
                }else{
                    Vector3 a=seats[1].transform.position,b=seats[2].transform.position,c=seats[3].transform.position;
                    a.y=b.y=c.y=1.96f;
                    Vector3 bank=new Vector3(Vertical?-4.3f:-5,1.93f,6);
                    if(s<12){
                        float f=(s-6)/6;
                        centre=Vector3.Lerp(waist,a,f)+new Vector3(Sin(f*PI*2)*(Vertical?3:5),.65f*Sin(f*PI),0);
                        roll=-1080*f;
                    }else if(s<15){float f=(s-12)/3;centre=Vector3.Lerp(a,b,f);roll=-1080-360*f;}
                    else if(s<18){float f=(s-15)/3;centre=Vector3.Lerp(b,c,f);roll=-1440+360*f;}
                    else if(s<19){float f=s-18;centre=Vector3.Lerp(c,bank,f);roll=-1080+180*f;}
                    else{
                        float f=Clamp01((s-19)/3);
                        centre=Vector3.Lerp(bank,waist,f)+Vector3.up*(4*f*(1-f)*(Vertical?4.15f:2.8f));
                        roll=-900+900*f;
                    }
                    if(s>=22)centre+=Vector3.up*(Abs(Sin((s-22)*8))*Exp(-3*(s-22))*.67f);
                    turn=Quaternion.Euler(0,0,roll);
                    if(s<19&&t>=nextSpray){
                        nextSpray=t+.13f;
                        var water=centre;water.y=.06f;
                        fx.Water(water,false,1);
                        fx.Splash(water,new Color(.33f,.8f,1),12);
                    }
                }
                ringTurn=Quaternion.Euler(0,0,roll)*Quaternion.Euler(-90*tilt,t*140*(1-tilt),0);
            }
            if(!big||s>=3){
                rig.position=centre+turn*(origin-waist);
                if(big){
                    float face=Blend(5,6,s)*Blend(22,21,s);
                    rig.rotation=Quaternion.Slerp(rig.rotation,Quaternion.Euler(0,13,0),face);
                    rig.position-=Vector3.forward*(.4f*face);
                }
                rig.rotation=turn*rig.rotation;
            }
            for(int i=0;i<rings.Length;i++){
                bool show=i==0||donutLevel==2;
                var ring=rings[i];ring.gameObject.SetActive(show);
                if(!show)continue;
                float offset=donutLevel==2?(i-1.5f)*.51f:0;
                ring.SetPositionAndRotation(centre+turn*Vector3.up*offset,ringTurn*Quaternion.Euler(0,i*57,0));
                ring.localScale=Vector3.one*Max(.001f,size*gifts[3].scale*(1-i*.035f));
            }
            blush.transform.position=centre+new Vector3(.4f,1.45f,-1.5f);
            blush.intensity=fade*3.2f*gifts[3].power;
            RockBoats(centre,big&&s>=7&&s<19);
            Dizzy(big?s:0);
        }
    }
}
