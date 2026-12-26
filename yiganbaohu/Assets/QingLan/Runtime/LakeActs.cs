using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan
{
    public partial class LakeDirector
    {
        static readonly string[] BlastDebrisProps = { "HeavyAnvil", "FishBarrel", "LobsterTrap", "CrushedCan", "OldBottle", "MetalBucket", "WoodMallet", "WarHammer", "Anchor" };

        // No gameplay components on props. An Act owns all visual children for early exit.
        Transform Shape(Transform root,string label,int tint,Vector3 size,PrimitiveType type=PrimitiveType.Sphere)
        {
            var go=GameObject.CreatePrimitive(type);
            go.name=label;
            var col=go.GetComponent<Collider>();
            col.enabled=false;
            Destroy(col);
            go.transform.SetParent(root,false);
            go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=Paint(tint);
            return go.transform;
        }

        static void Span(Transform piece,Vector3 from,Vector3 to,float width)
        {
            var axis=to-from;
            piece.position=(from+to)*.5f;
            piece.rotation=Quaternion.FromToRotation(Vector3.up,axis.normalized);
            piece.localScale=V(width,axis.magnitude+width*.36f,width);
        }

        Vector3 Across => Vector3.ProjectOnPlane(main.transform.right,Vector3.up).normalized;
        Vector3 Away => Vector3.Cross(Across,Vector3.up);
        void MaskActor()
        {
            if(hiddenHost!=null) return;
            hiddenHost=host.rig.GetComponentsInChildren<Renderer>(true);
            for(int i=0;i<hiddenHost.Length;i++)
                if(hiddenHost[i].forceRenderingOff) hiddenHost[i]=null;
                else hiddenHost[i].forceRenderingOff=true;
        }
        Vector3 ShowWater()
        {
            var spot=host.transform.position+Across*2.35f+Away*3.7f;
            spot.y=.06f;
            return spot;
        }
        Transform Detail(Transform root,string name,int tint,Vector3 at,Vector3 size,float angle=0)
        {
            var tr=Shape(root,name,tint,size);
            tr.localPosition=at;
            tr.localRotation=Quaternion.Euler(0,0,angle);
            return tr;
        }
        void BuildSpell(Act a)
        {
            var shoe=a.Add(Node(a.root,"妈妈的拖鞋"));
            // The sole lies in XZ. Roll the decorated face toward the camera before impact.
            for(int i=0;i<3;i++){
                int color=i==0?0xb72650:i==1?White:0xff6497;
                float y=i*.067f;
                Detail(shoe,"鞋跟",color,V(0,y,-.57f),V(1.04f,.16f,1.35f));
                Detail(shoe,"鞋掌",color,V(0,y,.42f),V(1.23f,.16f,1.78f));
                Shape(shoe,"鞋底",color,V(.99f,.127f,1.04f),PrimitiveType.Cube).localPosition=V(0,y,-.1f);
            }
            for(int i=0;i<6;i++)Detail(shoe,"防滑纹",0xe54477,V(0,.211f,-.93f+i*.143f),V(.64f,.027f,.046f));
            for(int j=0;j<=12;j++){
                float q=PI*j/12;
                var band=Shape(shoe,"鞋面",j==0||j==12?White:0xff396d,V(.163f,.115f,.73f),PrimitiveType.Cube);
                band.localPosition=V(.55f*Cos(q),.16f+.44f*Sin(q),.52f);
                band.localRotation=Quaternion.Euler(0,0,j*15-90);
            }
            for(int i=0;i<7;i++){
                float q=2*PI*i/7;
                var petal=Detail(shoe,"小雏菊",White,V(.179f*Sin(q),.68f,.51f+.179f*Cos(q)),V(.15f,.088f,.29f));
                petal.localRotation=Quaternion.Euler(0,q*Rad2Deg,0);
            }
            Detail(shoe,"花蕊",Gold,V(0,.73f,.51f),V(.28f,.12f,.28f));
            var burst=a.Add(Node(a.root,"拍扁"));
            for(int i=0;i<14;i++){
                float q=i*PI/7;
                Detail(burst,"炸线",i%2==0?Gold:White,V(-.85f*Sin(q),.58f*Cos(q),0),V(.068f,.44f+.12f*Cos(i*3),.057f),q*Rad2Deg);
            }
            for(int i=0;i<12;i++)a.Add(Detail(a.root,"Rush",i%2==0?White:Gold,Vector3.zero,Vector3.one));
            a.box=host.rig;
            a.boxScale=host.rig.localScale;
        }

        void Spell(Act a,float u,float fade)
        {
            float s=u*3f;
            float wind=Blend(.49f,1.2f,s),hit=Clamp01((s-1.2f)/.2f),slam=hit*hit;
            float recoil=Blend(1.62f,2.13f,s);
            float flat=Blend(1.32f,1.4f,s)*Blend(2.56f,2.29f,s);
            float spring=Sin(PI*InverseLerp(2.39f,2.95f,s));
            var p=host.transform.position;
            var up=Vector3.up;
            var side=Across;
            var shoe=a.parts[0];
            var at=p+up*(3.47f+1.04f*wind)+side*(.76f+.59f*wind+.034f*wind*Sin(s*76));
            shoe.position=Vector3.Lerp(at+side*4*(1-Blend(0,.52f,s)),p+up*.24f,slam)+recoil*(up*3.8f-side*4);
            shoe.rotation=Quaternion.LookRotation(Away)*Quaternion.Euler((-30-43*wind)*(1-slam)+recoil*380,54+36*slam,-29*wind*(1-slam)+recoil*190);
            shoe.localScale=Vector3.one*(1.2f+.18f*wind-.32f*slam)*Blend(2.14f,1.88f,s);
            for(int i=0;i<12;i++){
                float q=i*PI/6;
                var streak=a.parts[i+2];
                float v=Repeat(s*2.3f+i*.36f,1);
                var radial=side*Cos(q)+Away*Sin(q);
                streak.position=shoe.position+radial*(1.1f-.46f*v)+up*(v-.35f+hit);
                streak.localScale=V(.035f,.34f+hit*1.4f,.035f)*wind*(1-slam)*Sin(PI*v);
            }
            host.rig.localScale=Vector3.Scale(a.boxScale,V(1+.49f*flat,1-.887f*flat+.29f*spring,1+.49f*flat));
            host.rig.position+=up*.24f*spring;
            var burst=a.parts[1];
            burst.position=p+up*.32f-Away*.37f;
            burst.rotation=Quaternion.LookRotation(Away);
            burst.localScale=Vector3.one*Blend(1.36f,1.46f,s)*Blend(1.92f,1.55f,s)*1.49f;
            if(a.variant==0 && s>=1.14f){a.variant=1;PlaySfx(SfxKind.FishFlyWhoosh,.55f);}
            if(!a.fired&&s>=1.40f){a.fired=true;PlaySfx(SfxKind.ToadStomp);KickCamera(.8f);fx.PlayFrogHexBurst(p,2);}
            if(!a.landed&&s>=2.38f){a.landed=true;PlaySfx(SfxKind.DizzyDuck);}
        }

        void BuildPower(Act a)
        {
            var whale=a.Add(Prop(a.root,Resources.Load<GameObject>("NaturalCatch/BabyWhale"),1));
            var mf=whale.GetComponentInChildren<MeshFilter>();
            if(mf && mf.sharedMesh.isReadable)
            {
                a.skin=mf.mesh;
                a.rest=a.skin.vertices;
                a.vertices=new Vector3[a.rest.Length];
                a.skin.bounds=new Bounds(Vector3.zero,Vector3.one*2);
            }
            a.box=fx.GiftBox;
            if(a.box)a.boxScale=a.box.localScale;
            a.Add(Shape(a.root,"鲸影",0x09585e,Vector3.one));
            a.strings=new[]{
                LakeEffects.Ribbon("绷紧的钓线",a.root,lineMaterial,Color.white,.009f,9),
                LakeEffects.Ribbon("金钩",a.root,lineMaterial,new Color(1,.69f,.14f),.023f,18)};
            a.Add(Shape(a.root,"挂钩浮珠",Red,Vector3.one*.072f));
        }

        void Power(Act a,float u,float fade)
        {
            float s=5*u;
            var up=Vector3.up;
            var water=ShowWater();
            var tr=a.parts[0];
            var shadow=a.parts[1];
            shadow.position=water;
            shadow.rotation=Quaternion.LookRotation(Away);
            shadow.localScale=V(4,.04f,1.53f)*Blend(.15f,1,s)*Blend(1.6f,1.07f,s);
            float breach=Blend(.73f,1.65f,s);
            float dive=Blend(1.64f,2.32f,s)*Blend(3.17f,2.32f,s);
            float rise=breach*(1-.81f*dive),fall=Blend(3.23f,4.19f,s);
            if(s>=2.18f && a.variant==0){
                a.variant=1;
                fx.Splash(water+Across*1.32f,Color.white,58);
                PlaySfx(SfxKind.WaterHeavy);
                KickCamera(.23f);
            }
            float load=rise*(1-fall);
            if(s>.85f&&!a.fired){a.fired=true;fx.Splash(water,Color.white,90);PlaySfx(SfxKind.WaterHeavy);KickCamera(.24f);}
            var cam=main.transform;
            float width=8*Tan(main.fieldOfView*.5f*Deg2Rad)*main.aspect;
            var target=fx.GiftBoxPoint;
            var above=a.box ? a.box.TransformPoint(up*1.48f) : target+up*.84f;
            float sink=Blend(4.19f,4.68f,s);
            // The mouth follows the taut line. The body trails the lift and swings under the hook.
            float beat=(s-1.95f)*5.5f;
            float tug=Sin(beat)*Exp(-.63f*Max(0,s-2));
            var bite=water-up*.24f+Across*(.62f*dive);
            float haul=Blend(2.31f,3.1f,s);
            var high=main.ViewportToWorldPoint(V(.44f+.08f*haul+.018f*tug,.638f+.054f*haul+.014f*Cos(beat),4));
            var mouth=Vector3.Lerp(bite,high,rise)+cam.up*(.27f*Sin(PI*rise));
            float pitch=Lerp(21,51,breach)-23*dive+haul*(18+7*tug);
            pitch=Lerp(pitch,84,fall);
            tr.rotation=cam.rotation*Quaternion.AngleAxis(-pitch,Vector3.forward)
                *Quaternion.Euler(-15+35*Sin(beat)+28*dive,180+7*Sin(beat*.72f),0);
            tr.localScale=Vector3.one*Blend(.71f,1.13f,s)*Lerp(Lerp(1.5f,width*Lerp(.432f,.497f,haul),rise),.46f,fall)*Blend(4.71f,4.49f,s);
            var jaw=V(.752f,.047f,.038f);
            var hanging=mouth-tr.TransformVector(jaw);
            tr.position=Vector3.Lerp(hanging,Vector3.Lerp(above,target,sink*sink),fall)+cam.up*(.42f*Sin(PI*fall));
            if(a.skin)
            {
                // Flex the peduncle after the trunk. Rotate each section so the flukes turn with it.
                float stroke=(s-.85f)*8.6f;
                float strength=(.86f+.36f*dive-.34f*haul)*(1-.88f*fall);
                var body=Quaternion.AngleAxis(24*strength*Sin(stroke),Vector3.forward);
                var fluke=Quaternion.AngleAxis(39*strength*Sin(stroke-1.18f),Vector3.forward);
                var joint=V(-.48f,0,0);
                for(int i=0;i<a.rest.Length;i++)
                {
                    var v=a.rest[i];
                    var bent=Vector3.Lerp(v,joint+fluke*(v-joint),Blend(-.39f,-.58f,v.x));
                    a.vertices[i]=Vector3.Lerp(bent,body*bent,Blend(.09f,-.27f,v.x));
                }
                a.skin.vertices=a.vertices;
            }
            var lip=Vector3.Lerp(water+up*.06f,tr.TransformPoint(jaw),Blend(.56f,.85f,s));
            float hookSize=Blend(4.31f,3.78f,s);
            var hookRight=-cam.right;
            var eye=lip+(cam.up*.105f+hookRight*.055f)*hookSize;
            var line=a.strings[0];var hook=a.strings[1];
            line.enabled=hook.enabled=s>.16f&&s<4.31f;
            a.parts[2].gameObject.SetActive(hook.enabled);
            a.parts[2].position=eye;
            host.WhaleThread=line;
            host.WhaleEye=eye;
            host.rig.rotation=Quaternion.AngleAxis((-6+2*Sin(s*10))*load,Across)*host.rig.rotation;
            hook.startWidth=hook.endWidth=.023f*Blend(4.31f,3.78f,s);
            a.parts[2].localScale=Vector3.one*.072f*Blend(4.31f,3.78f,s);
            hook.SetPosition(0,eye);
            for(int j=0;j<=16;j++){
                float q=j*PI*1.09f/16;
                hook.SetPosition(j+1,lip+(hookRight*(.055f*Cos(q))-cam.up*(.052f*Sin(q))-cam.forward*.036f)*hookSize);
            }
            if(s>3.25f&&s<4.71f)fx.OpenGiftBox();
            if(s>4.68f&&!a.landed){a.landed=true;PlaySfx(SfxKind.CatchBig);KickCamera(.55f);}
            float squash=Sin(PI*2*InverseLerp(4.66f,4.97f,s))*Blend(4.98f,4.78f,s);
            if(a.box)a.box.localScale=Vector3.Scale(a.boxScale,V(1+.19f*squash,1-.45f*squash,1+.19f*squash));
        }

        void BuildMirror(Act a)
        {
            var eel=a.Add(Node(a.root,"放电小鳗"));
            Detail(eel,"脑袋",0x226ea0,Vector3.zero,V(.52f,.45f,.44f));
            Detail(eel,"下巴",Gold,V(-.04f,-.09f,-.025f),V(.46f,.27f,.43f));
            for(int k=-1;k<=1;k+=2){
                Detail(eel,"眼白",White,V(k*.104f,.061f,-.184f),V(.154f,.174f,.082f));
                Detail(eel,"瞳孔",Dark,V(k*.104f-.017f,.068f,-.224f),V(.078f,.093f,.033f));
            }
            Detail(eel,"嘴",Dark,V(-.047f,-.085f,-.235f),V(.136f,.051f,.033f),-8);
            var hair=a.Add(Node(a.root,"蓬松爆炸头"));
            Detail(hair,"发芯",0x25192b,Vector3.zero,V(.93f,.86f,.88f));
            for(int i=0;i<24;i++){
                float h=1-1.56f*i/23, r=Sqrt(1-h*h), q=i*2.4f;
                Detail(hair,"卷发",i%3==0?0x382339:0x281c2c,V(r*Cos(q),h,r*Sin(q))*.425f,Vector3.one*(.31f+.076f*Sin(q)));
            }
            var hat=a.Add(Node(a.root,"弹飞的草帽"));
            Detail(hat,"帽檐",0xd49744,Vector3.zero,V(.99f,.078f,.96f));
            Detail(hat,"草帽",0xe3a64a,V(0,.105f,0),V(.51f,.385f,.51f));
            Detail(hat,"帽带",0x492635,V(0,.057f,0),V(.542f,.122f,.538f));
            a.props=new Transform[18];
            for(int i=0;i<18;i++)
                a.props[i]=Shape(a.root,"鳗身",i%4==1?Gold:0x165984,Vector3.one);
            a.strings=new LineRenderer[6];
            for(int i=0;i<6;i++)
                a.strings[i]=LakeEffects.Ribbon(i==0?"钓线":"电弧",a.root,lineMaterial,
                    i%2==0?Color.white:new Color(.19f,.87f,1),i==0?.01f:.036f,i==0?2:9);
            for(int i=0;i<5;i++)a.Add(Shape(a.root,"青烟",0x96b0bc,Vector3.one));
            // A brief cartoon X-ray, projected over the animated pose.
            a.bones=host.ShockJoints();
            a.weave=new LineRenderer[9];
            for(int i=0;i<9;i++)
                a.weave[i]=LakeEffects.Ribbon("触电骨架",a.root,lineMaterial,Color.white,i<5?.057f:.035f,i<5?3:5);
            var skull=a.Add(Node(a.root,"惊讶骷髅"));
            Detail(skull,"头",White,Vector3.zero,V(.41f,.36f,.23f));
            Detail(skull,"下巴",White,V(0,-.148f,0),V(.26f,.19f,.14f));
            for(int k=-1;k<=1;k+=2)
                Detail(skull,"眼",Dark,V(.085f*k,0,-.098f),V(.098f,.129f,.052f));
        }

        // Keep the initial strike snappy. Hold the hair reveal and delay the dive into the box.
        internal static float EelBeat(float sec) => sec<1.7f ? sec : sec<4.45f ? 1.7f+(sec-1.7f)*.95f/2.75f : 2.65f+(sec-4.45f)*.85f/1.05f;
        void Reflect(Act a,float u,float fade)
        {
            float s=EelBeat(u*ShowLength(Mirror));
            var cam=main.transform;
            var side=cam.right;
            var up=cam.up;
            var water=ShowWater();
            var face=host.MirrorFace+up*.12f;
            var head=face+Vector3.up*.32f;
            float lift=Blend(.14f,.8f,s), shock=Blend(.81f,.92f,s)*Blend(1.77f,1.57f,s);
            float flop=Blend(2.58f,3.32f,s);
            var perch=host.rig.position+side*1.03f+Vector3.up*2.06f;
            var caught=Vector3.Lerp(water-up*.12f,perch,lift)+up*(.42f*Sin(PI*lift)+.088f*Sin(13*s)*lift);
            var eel=a.parts[0];
            eel.position=Vector3.Lerp(caught,fx.GiftBoxPoint,flop)+up*(.29f*Sin(PI*flop))-cam.forward*(.75f*Sin(PI*flop));
            eel.rotation=cam.rotation*Quaternion.Euler(0,34,10*Sin(17*s)+310*flop);
            eel.localScale=Vector3.one*Blend(.1f,.31f,s)*Blend(3.36f,3.24f,s);
            host.MirrorLine=a.strings[0];
            host.MirrorMouth=eel.position;
            var prev=eel.position;
            for(int i=0;i<18;i++){
                float f=(i+1)/18f;
                var p=eel.TransformPoint(V(1.28f*f,.27f*(Sin(9*f-14*s)-Sin(-14*s))-.21f*f,0));
                Span(a.props[i],prev,p,(.297f-.26f*f)*eel.localScale.x);
                prev=p;
            }
            for(int i=1;i<=5;i++){
                var arc=a.strings[i];
                arc.enabled=shock>.01f;
                if(!arc.enabled)continue;
                var start=i==1?eel.position:face+side*((i%2==0?-1:1)*.23f);
                var end=i==1?face:host.rig.position+side*((i%2==0?-1:1)*(i<4?.53f:1.03f))+up*(i<4?.34f:1.47f);
                for(int j=0;j<=8;j++){
                    float f=j/8f;
                    float q=Floor(s*25)*4.3f+j*23+i*13;
                    var jitter=(side*Sin(q)+up*Cos(q*2.8f))*.23f*Sin(PI*f);
                    arc.SetPosition(j,Vector3.Lerp(start,end,f)+jitter-cam.forward*.39f);
                }
            }
            float fly=Clamp01((s-1.03f)/2.15f);
            var hat=a.parts[2];
            hat.gameObject.SetActive(fly>0&&fly<1);
            hat.position=head+up*(6.57f*fly*(1-fly))+side*(.87f*Sin(fly*PI*2));
            hat.rotation=Quaternion.LookRotation(Away)*Quaternion.Euler(360*fly,0,22*Sin(PI*fly*2));
            var hair=a.parts[1];
            hair.position=head+up*.225f+cam.forward*.09f;
            hair.localScale=Vector3.one*(Blend(1.02f,1.34f,s)*Blend(3.18f,2.98f,s)*(1+.1f*shock*Sin(57*s)));
            for(int i=0;i<5;i++){
                float f=Blend(1.53f+.14f*i,2.47f+.14f*i,s);
                var smoke=a.parts[3+i];
                smoke.position=head+up*(.67f+f*.76f)+side*(.14f*Sin(f*6+i)+.16f*(i%2==0?-1:1));
                smoke.localScale=V(.17f,.25f,.17f)*Sin(PI*f);
            }
            bool xray=s>.94f && s<1.09f;
            var skull=a.parts[8];
            skull.gameObject.SetActive(xray);
            var offset=-cam.forward*.57f;
            skull.position=face+offset;
            skull.rotation=cam.rotation;
            for(int k=0;k<a.weave.Length;k++){
                var line=a.weave[k];
                line.enabled=xray;
                if(!xray)continue;
                if(k<5){
                    for(int j=0;j<3;j++){
                        var joint=a.bones[3*k+j];
                        line.SetPosition(j,(joint?joint.position:host.rig.position)+offset);
                    }
                }else{
                    var ribs=Vector3.Lerp(host.ChestBone.position,host.rig.position,.061f*(k-5))+offset;
                    for(int j=0;j<5;j++)line.SetPosition(j,ribs+side*((j-2)*.115f)-up*(.025f*(j-2)*(j-2)));
                }
            }
            if(s>2.5f&&s<3.46f)fx.OpenGiftBox();
            if(!a.fired&&s>.19f){a.fired=true;fx.Splash(water,Color.white,19);PlaySfx(SfxKind.WaterLight);}
            if(a.variant==0&&s>.83f){a.variant++;PlaySfx(SfxKind.MirrorDeflect);}
            if(a.variant==1&&s>1.16f){a.variant++;PlaySfx(SfxKind.MirrorDeflect);}
            if(a.variant==2&&s>1.72f){a.variant++;PlaySfx(SfxKind.DizzyDuck);}
            if(!a.landed&&s>3.28f){a.landed=true;PlaySfx(SfxKind.CatchNormal);}
        }

        const int NetSteps=14;
        // A raised corner pulls both adjacent edges up. The load stays in the central pocket.
        static Vector3 NetPoint(float x,float z,float tension)
        {
            float r=(x*x+z*z)*.5f;
            float lift=.43f*r+.72f*r*r+.33f*x*x*z*z;
            float width=1.11f-.26f*tension;
            return V(x*width, Lerp(-.12f,-.81f+lift,tension), z*width*.86f);
        }

        static void DrawSquareNet(Act a,float tension)
        {
            for(int i=0;i<=NetSteps;i++){
                float x=2f*i/NetSteps-1;
                for(int j=0;j<=NetSteps;j++){
                    float z=2f*j/NetSteps-1;
                    var point=NetPoint(x,z,tension);
                    a.weave[i].SetPosition(j,point);
                    a.weave[NetSteps+1+j].SetPosition(i,point);
                }
            }
            for(int k=0;k<4;k++){
                var corner=NetPoint(k%2==0?-1:1,k<2?-1:1,tension);
                a.parts[k+3].localPosition=corner;
                var cord=a.weave[a.weave.Length-4+k];
                cord.SetPosition(0,corner);
                cord.SetPosition(1,Vector3.Lerp(corner,V(0,1.64f,0),tension));
            }
        }

        void BuildPump(Act a)
        {
            const int steel=0x254057, brass=0xffb22a, orange=0xe95821;
            var motor=a.Add(Node(a.root,"抽水机"));
            Shape(motor,"底座",steel,V(1.6f,.22f,1),PrimitiveType.Cube).localPosition=V(0,-.57f,0);
            Shape(motor,"动力箱",orange,V(.83f,.94f,.85f),PrimitiveType.Cube).localPosition=V(.34f,.025f,0);
            for(int i=0;i<4;i++)
                Shape(motor,"散热片",steel,V(.49f,.047f,.05f),PrimitiveType.Cube).localPosition=V(.43f,.25f-i*.127f,-.443f);
            Detail(motor,"泵壳",brass,V(-.33f,0,0),V(1.12f,1.12f,1.06f));
            Detail(motor,"涡轮内腔",steel,V(-.33f,0,-.424f),V(.89f,.89f,.28f));
            var rotor=a.Add(Node(motor,"涡轮"));
            rotor.localPosition=V(-.33f,0,-.59f);
            for(int i=0;i<4;i++)
                Detail(rotor,"叶片",Ice,Vector3.zero,V(.092f,.71f,.05f),45*i);
            Detail(rotor,"轴",White,Vector3.zero,Vector3.one*.19f);
            var guard=Loop(motor,.455f,brass,.06f);guard.transform.localPosition=V(-.33f,0,-.554f);
            var net=a.Add(Node(a.root,"四角升网"));
            a.weave=new LineRenderer[2*(NetSteps+1)+4];
            for(int i=0;i<a.weave.Length;i++){
                bool cord=i>=a.weave.Length-4;
                int row=i%(NetSteps+1);
                bool edge=row==0 || row==NetSteps;
                var tint=cord || edge ? new Color(.93f,.66f,.33f,.97f) : new Color(.93f,.87f,.69f,.79f);
                var strand=a.weave[i]=LakeEffects.Ribbon(cord?"提绳":edge?"包边":"网线",
                    net,lineMaterial,tint,cord?.023f:edge?.035f:.012f,cord?2:NetSteps+1);
                strand.useWorldSpace=false;
                strand.numCornerVertices=0;
                strand.numCapVertices=0;
            }
            for(int i=0;i<4;i++)a.Add(Shape(net,"绳结",brass,Vector3.one*.088f));
            a.strings=new LineRenderer[3];
            for(int i=0;i<3;i++){
                var line=a.strings[i]=LakeEffects.Ribbon("抽水管",a.root,lineMaterial,
                    i==0?new Color(.042f,.105f,.16f):i==1?new Color(.075f,.65f,.86f):Color.white,
                    i==0?.32f:i==1?.21f:.083f,i==2?5:23);
            }
            a.fish=new Transform[12];
            for(int i=0;i<a.fish.Length;i++)
                a.fish[i]=CreatureProp(a.root,i%3==0?"Goldfish":i%3==1?"CrownKoi":"Puffer",1);
        }

        void Pump(Act a,float u)
        {
            float s=u*BatteryDrainSeconds;
            var up=Vector3.up;var right=Across;
            float drainAmount=1.08f*Blend(.62f,3.13f,s)*Blend(7.18f,5.89f,s);
            Shader.SetGlobalFloat("_QLDrain",drainAmount);
            boatDrop=drainAmount;
            for(int j=1;j<seats.Length;j++)if(seats[j])seats[j].transform.position-=up*boatDrop;
            var water=ShowWater()+Away*1.48f-up*boatDrop;
            var motor=a.parts[0];var net=a.parts[2];
            float on=Blend(0,.53f,s)*Blend(4.43f,3.22f,s);
            motor.position=water+up*(1.24f+drainAmount+.037f*Sin(s*43))+right*1.45f;
            motor.rotation=Quaternion.LookRotation(Away)*Quaternion.Euler(-9,-15,3*Sin(s*23));
            motor.localScale=Vector3.one*on*1.32f;
            a.parts[1].localRotation=Quaternion.Euler(0,0,-s*963);
            var mouth=motor.TransformPoint(V(-.87f,0,0));
            for(int i=0;i<3;i++){
                var l=a.strings[i];l.enabled=on>.07f;
                for(int j=0;j<l.positionCount;j++){
                    float v=i==2?Repeat(s*1.94f,1)*.8f+.05f*j:j/22f;
                    l.SetPosition(j,Vector3.Lerp(water-right*.62f,mouth,v)+Sin(PI*v)*(-right*.67f+up*.26f)-Away*(i*.069f));
                }
            }
            if(s>.55f&&s<2.9f&&t>a.beat){a.beat=t+.15f;fx.Splash(water-right*.62f,Color.white,22);}
            float scoop=Blend(2.62f,4.26f,s),carry=Blend(4.22f,5.72f,s),tip=Blend(5.34f,6.05f,s);
            var box=fx.GiftBoxPoint;
            var lift=water+up*Lerp(.05f,3.17f,scoop)+right*(.45f*(1-scoop));
            net.position=Vector3.Lerp(lift,box+up*1.52f-right*.22f,carry)+up*(1.85f*Sin(PI*carry)+1.38f*Blend(.42f,.76f,carry)*Blend(1,.84f,carry))-Away*(.62f*Sin(PI*carry));
            net.localScale=Vector3.one*(Blend(2.36f,2.91f,s)*Blend(6.98f,6.18f,s)*Lerp(1.82f,.56f,Blend(4.1f,5.16f,s)));
            float tension=scoop*Blend(6.56f,5.54f,s);
            net.rotation=Quaternion.LookRotation(Away)*Quaternion.Euler(-7,29+6*Sin(s*3),tip*112);
            if(s>2.36f && s<6.98f)DrawSquareNet(a,tension);
            if(!a.fired&&s>3.35f){a.fired=true;PlaySfx(SfxKind.WaterHeavy);KickCamera(.28f);}
            if(s>5.06f&&s<6.91f)fx.OpenGiftBox();
            for(int i=0;i<a.fish.Length;i++){
                var f=a.fish[i];float q=i*2.4f,r=.23f+.44f*(i%4)/3;
                var start=water+right*Cos(q)*2.42f+Away*Sin(q)*1.75f+up*(.32f+.28f*Abs(Sin(s*8+i)));
                var basket=NetPoint(r*Cos(q),r*Sin(q),tension);
                var hold=net.TransformPoint(basket+up*(.12f+.088f*(i%3)));
                float dump=Blend(5.62f+i*.054f,5.98f+i*.069f,s);
                f.position=Vector3.Lerp(Vector3.Lerp(start,hold,Blend(2.8f,3.69f,s)),box,dump)+up*(.29f*Sin(PI*dump));
                f.rotation=Quaternion.LookRotation(Away)*Quaternion.Euler(15,22*Sin(q),17*Sin(i+s*10)+dump*280);
                f.localScale=Vector3.one*Blend(.89f,1.86f,s)*Lerp(1.23f,.69f,carry)*Blend(1,.78f,dump);
            }
            if(!a.landed&&s>=6.72f){a.landed=true;PlaySfx(SfxKind.CatchBig);KickCamera(.22f);}
        }

        void BuildFrog(Act a)
        {
            a.Add(Prop(a.root,Resources.Load<GameObject>("Creatures/GreenFrog"),1));
            var body=a.parts[0].GetComponentInChildren<Renderer>();
            if(body && body.sharedMaterial.HasProperty("_Tint")){
                var block=new MaterialPropertyBlock();
                body.GetPropertyBlock(block);
                block.SetColor("_Tint",new Color(.55f,1f,.39f));
                body.SetPropertyBlock(block);
            }
            a.fish=new Transform[3];
            for(int i=0;i<3;i++)a.fish[i]=CreatureProp(a.root,i==1?"Goldfish":"CrownKoi",1);
            a.strings=new[]{LakeEffects.Ribbon("青蛙卷舌",a.root,lineMaterial,new Color(1,.14f,.3f),.085f,12)};
            a.Add(Shape(a.root,"舌尖",Pink,Vector3.one*.145f));
            fx.PlayFrogHexBurst(host.transform.position,1);
        }

        static readonly int[] PreyIds={
            Shader.PropertyToID("_QLPrey0"),Shader.PropertyToID("_QLPrey1"),Shader.PropertyToID("_QLPrey2")
        };

        void FrogSnack(Act a,float u)
        {
            float s=3.5f*u;
            var frog=a.parts[0];
            var up=Vector3.up;var basePos=host.transform.position;
            float change=Blend(.14f,.5f,s)*Blend(3.46f,3f,s);
            if(change>.36f)MaskActor();else RevealHost();
            float beats=Clamp((s-1)*2,0,2.999f);
            int n=FloorToInt(beats);float v=beats-n;
            var water=ShowWater()+Across*1.33f-Away*2.28f;
            float hop=Sin(PI*v);
            float belly=Blend(2.36f,2.65f,s)*Blend(3.03f,2.76f,s);
            float burp=Sin(PI*InverseLerp(2.72f,3.02f,s));
            if(s>2.75f&&!a.fired){a.fired=true;PlaySfx(SfxKind.DizzyDuck,.55f);}
            float gulp=Sin(PI*InverseLerp(.69f,1,v));
            frog.position=basePos+up*(.44f+.22f*hop+.12f*burp)+Across*.38f*hop;
            frog.rotation=Quaternion.LookRotation((Across*.9f+Away*(.18f+.16f*n)).normalized)*Quaternion.Euler(8+14*hop-25*burp,27*Sin(9*s)*Blend(1,.62f,s),0);
            frog.localScale=V(1+.17f*gulp,1+.22f*hop-.19f*gulp,1+.17f*gulp)*2.24f*change*(1+.18f*belly);
            var lip=frog.TransformPoint(V(0,.025f,.39f));
            var line=a.strings[0];
            line.enabled=s>1&&s<2.5f&&v<.91f;
            a.parts[1].gameObject.SetActive(line.enabled);
            for(int i=0;i<3;i++){
                float pull=i==n?Blend(.34f,.9f,v):i<n?1:0;
                var fish=a.fish[i];
                var surface=water+Across*((i-1)*.88f+.21f*Sin(4*s+i))+Away*((i-1)*.93f+.15f*Cos(5*s+i));
                surface.y=0;
                var spot=surface-up*.34f;
                float reveal=Blend(0,.21f,pull);
                Shader.SetGlobalVector(PreyIds[i],new Vector4(surface.x,surface.z,change*(1-reveal),s*8+i));
                fish.position=Vector3.Lerp(spot,lip,pull)+up*(.26f*Sin(PI*pull));
                fish.rotation=Quaternion.LookRotation(Away)*Quaternion.Euler(0,165,-12-32*Sin(PI*pull));
                fish.localScale=Vector3.one*(1.18f*change*Blend(1,.68f,pull));
                if(i!=n)continue;
                var end=Vector3.Lerp(lip,fish.position,Blend(0,.34f,v));
                for(int j=0;j<12;j++)line.SetPosition(j,Vector3.Lerp(lip,end,j/11f)-up*.085f*Sin(PI*j/11)*hop);
                a.parts[1].position=end;
                if(pull>.12f&&a.variant==n){a.variant++;PlaySfx(SfxKind.WaterMedium,.65f);fx.Splash(surface,Color.white,19);}
            }
            if(!a.landed&&s>3.15f){a.landed=true;fx.PlayPowerSurge(basePos,1);}
        }

        Vector3 BombSite => host.transform.position+Across*.79f-Away*.18f+Vector3.up*.38f;
        void BuildBlast(Act a)
        {
            var ball=a.Add(Node(a.root,"Love bomb"));
            Detail(ball,"Shell",0x452443,Vector3.zero,Vector3.one*.76f);
            Detail(ball,"Cap",Gold,V(0,.38f,0),V(.23f,.13f,.23f));
            for(int k=-1;k<=1;k+=2)
                Detail(ball,"Heart",0xff2760,V(.072f*k,.07f,-.347f),V(.2f,.34f,.112f),-39*k);
            a.Add(Detail(ball,"Fuse",0xc99549,V(0,.5f,0),V(.052f,.26f,.052f)));
            a.Add(Detail(ball,"Spark",Gold,V(0,.62f,0),Vector3.one*.1f));
            for(int i=0;i<9;i++)a.Add(Detail(ball,"Ember",i%2==0?Gold:White,Vector3.zero,Vector3.one*.04f));
        }
        void Blast(Act a,float u,float fade)
        {
            float s=u*2, toss=Clamp01(s/.84f), bounce=Clamp01((s-.84f)/.36f);
            var b=a.parts[0];
            b.position=BombSite+Across*(6.5f*(1-toss)+.44f*(1-bounce))
                +Vector3.up*(1.45f*(1-toss)+5.6f*toss*(1-toss)+.32f*Sin(PI*bounce));
            b.rotation=main.transform.rotation*Quaternion.Euler(0,0,540*(1-toss)+16*Sin(PI*bounce));
            b.localScale=Vector3.one*(1+.09f*Blend(1.15f,2,s)*Sin(42*s));
            float len=.26f*(1-u);
            a.parts[1].localPosition=V(0,.4f+len*.5f,0);
            a.parts[1].localScale=V(.055f,len,.055f);
            a.parts[2].localPosition=V(0,.4f+len,0);
            for(int j=0;j<9;j++){
                float v=Repeat(u*12+j*.38f,1);
                a.parts[j+3].localPosition=a.parts[2].localPosition+V(Cos(7*j)*v*.24f,v*(.3f-v*.16f),Sin(7*j)*v*.23f);
                a.parts[j+3].localScale=Vector3.one*.055f*(1-v);
            }
            if(!a.fired&&s>=.84f){a.fired=true;PlaySfx(SfxKind.ToadStomp,.38f);}
        }
    }
}
