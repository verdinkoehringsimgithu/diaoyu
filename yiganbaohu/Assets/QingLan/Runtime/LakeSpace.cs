using UnityEngine;
using static UnityEngine.Mathf;
namespace QingLan {
 public partial class LakeDirector {
    void BuildPump(Act a){
        var p=a.Add(Node(a.root,"抽水机"));
        Box(p,V(0,.52f,0),V(1.42f,1.04f,1),0xec4d24);
        Box(p,V(0,1.08f,0),V(1.55f,.13f,1.05f),Gold);
        for(int i=-2;i<=2;i++)Box(p,V(i*.18f,.5f,-.53f),V(.1f,.71f,.12f),Dark);
        Tube(p,V(.44f,1.43f,0),.44f,.57f,Ice);
        for(int i=0;i<(a.level==1?1:a.level==2?3:5);i++){
            var pipe=Node(p,"吸水管");pipe.localRotation=Quaternion.Euler(0,i*72,0);
            Tube(pipe,V(1.1f,.63f,0),.29f,1.5f,Dark,90);
            Tube(pipe,V(1.79f,-.13f,0),.31f,1.8f,Dark);
            Tube(pipe,V(1.79f,-.57f,0),.5f,.22f,Gold);
        }
        a.Add(Prop(a.root,gifts[6].model,1.25f));
        var debris=a.Add(Node(a.root,"搁浅"));
        for(int i=0;i<47;i++){
            float x=Sin(i*7.91f)*(3+i*.22f),z=Cos(i*11.32f)*3+i*.63f;
            Shape(debris,V(x,.04f,z),V(.5f+i%4*.22f,.32f,.74f),i%2==0?0x514343:0x896d50);
        }
        for(int i=0;i<4;i++){
            var hoop=Loop(debris,.56f,Dark,.21f);
            hoop.transform.localPosition=V(1.2f-i*1.8f,.25f,2+i*4);
            hoop.transform.localRotation=Quaternion.Euler(62,13*i,0);
        }
        var bike=Node(debris,"沉底单车");bike.localPosition=V(.5f,.32f,4);
        bike.localRotation=Quaternion.Euler(42,25,0);
        for(int i=-1;i<=1;i+=2){
            Loop(bike,.62f,Dark,.11f).transform.localPosition=V(i,0,0);
            Tube(bike,V(.52f*i,.39f,0),.1f,1.25f,Red,i*50);
        }
        Tube(bike,V(0,0,0),.11f,2,Red,90);
        Tube(bike,V(.86f,.56f,0),.1f,1.44f,Gold,14);
        Box(bike,V(-.13f,.92f,0),V(.55f,.16f,.22f),Dark);
        for(int i=0;i<19;i++)a.Add(Prop(a.root,i%3==0?koi:carp,1.45f));
        for(int i=0;i<3;i++)a.Add(Loop(a.root,1,Ice,.065f).transform);
    }
    void Pump(Act a,float u,float fade){
        float level=(a.level==3?1:a.level==2?.5f:.08f)*Blend(.17f,.53f,u)*Blend(.96f,.8f,u);
        Shader.SetGlobalFloat("_QLDrain",level);
        boatDrop=level;
        for(int j=1;j<seats.Length;j++)seats[j].transform.position-=Vector3.up*boatDrop;
        var p=V(Vertical?-.5f:1.5f,-level,7);
        var pump=a.parts[0];pump.position=p;
        pump.localScale=Vector3.one*(a.level==3?1.6f:1)*Blend(0,.21f,u)*Blend(.92f,.79f,u);
        pump.rotation=Quaternion.Euler(0,8*Sin(t*19),3*Sin(t*37));
        a.parts[1].position=p+Vector3.up*(9*(1-Pow(Clamp01(u/.17f),2)));
        a.parts[1].gameObject.SetActive(u<.19f);
        a.parts[2].position=Vector3.down*1.03f;
        a.parts[2].gameObject.SetActive(level>.18f);
        for(int i=3;i<22;i++){
            var fish=a.parts[i];fish.gameObject.SetActive(level>.42f);
            fish.position=V(Sin(i*4.5f)*(3+i*.33f),-1+.62f*Abs(Sin(t*6+i)),i*1.44f-4);
            fish.rotation=Quaternion.Euler(70*Sin(t*9+i),45*i,14*Sin(t*18+i));
        }
        for(int i=22;i<25;i++){
            var r=a.parts[i];r.position=p+Vector3.up*.1f;
            r.rotation=Quaternion.Euler(90,0,0);
            r.localScale=Vector3.one*(1+4*Repeat(i/3f-t*.6f,1))*fade;
            r.gameObject.SetActive(level<.85f);
        }
        if(u>.79f&&!a.fired){a.fired=true;fx.Splash(p,IceColor,142);shock=.85f;}
        if(shows[5]!=null||shows[4]!=null){
            bool shorted=shows[4]!=null;
            Vector3 vent=shorted?host.transform.position:p;
            if(shorted&&spin<=t)host.rig.position+=Vector3.up*(2*fade);
            for(int k=0;k<5;k++)fx.JetFoam(vent,shorted);
        }
        if(t>a.beat){a.beat=t+.14f;fx.Water(p+V(Sin(t*8)*2,0,Cos(t*8)*2),false,1);}
        showText=shows[4]!=null?"抽水机短路，反向喷水！":shows[5]!=null?"地下温泉开张啦！":(level>.87f?"我水呢？！  钓鱼改赶海了？":u>.8f?"快跑！湖水倒灌啦！":"抽水机启动")+"   "+CeilToInt(drain-t)+" 秒";
    }
    static readonly Color IceColor=new Color(.35f,.79f,1);
    void BuildRocket(Act a){
        var ship=a.Add(Node(a.root,"老周一号"));
        Tube(ship,Vector3.zero,1.12f,.72f,Dark);
        Tube(ship,V(0,-.33f,0),1.27f,.21f,Red);
        Tube(ship,V(0,.38f,0),1.45f,.17f,Gold);
        for(int i=-1;i<=1;i+=2){
            Tube(ship,V(.77f*i,.12f,0),.43f,1.54f,White);
            Shape(ship,V(.77f*i,.88f,0),V(.44f,.62f,.44f),Red);
            Tube(ship,V(.77f*i,-.56f,0),.54f,.28f,Gold);
        }
        var fire=a.Add(Node(ship,"尾焰"));
        for(int i=-1;i<=1;i++){
            Shape(fire,V(i*.76f,-1.3f,0),V(.47f,2,.47f),Gold);
            Shape(fire,V(i*.76f,-.81f,-.14f),V(.37f,1.12f,.37f),White);
        }
        var fish=a.Add(Node(a.root,"太空鱼"));
        Prop(fish,koi,2.4f);
        Loop(fish,.72f,Ice,.11f);
        Loop(fish,.8f,White,.035f);
        Box(fish,V(0,-.72f,0),V(.77f,.25f,.54f),White);
        a.Add(Prop(a.root,boot,1.1f));
        a.Add(Prop(a.root,boot,1.1f));
        a.Add(Prop(a.root,gifts[3].model,1.45f));
        a.Add(Shape(a.root,Vector3.zero,V(1.51f,1.52f,1.34f),0x746767));
        a.Add(LakeEffects.Ribbon("太空竿",a.root,lineMaterial,Color.yellow,.048f,3).transform);
        a.Add(LakeEffects.Ribbon("太空鱼线",a.root,lineMaterial,Color.white,.012f,2).transform);
    }
    void Rocket(Act a,float u,float fade){
        bool space=a.level==3;
        float fly=space?Blend(.16f,.49f,u)*Blend(.92f,.7f,u):a.level==2?Blend(.06f,.46f,u)*Blend(.94f,.55f,u):Sin(PI*u);
        skyLift=fly*(space?59:a.level==2?54:0);
        orbit=fly*(space?1:a.level==2?.55f:0);
        Shader.SetGlobalFloat("_QLSpace",orbit);
        var p=host.rig.position;
        var dest=p+V(1.13f,Vertical?1.23f:.55f,2.1f);
        host.rig.position=Vector3.Lerp(p,dest,fly)+Vector3.up*(skyLift+(a.level==1?fly*2.6f:.3f*Sin(t*3)*fly));
        host.rig.rotation=Quaternion.Slerp(host.rig.rotation,Quaternion.Euler(0,-28,19*Sin(2*t)),fly);
        if(space&&u>.46f&&u<.72f){
            float lift=Sin(PI*(u-.46f)/.26f);
            host.rig.position+=V(-.4f*lift,.67f*lift,0);
            host.rig.rotation*=Quaternion.Euler(0,0,21*Sin(t*2)*lift);
        }
        var ship=a.parts[0];ship.position=host.rig.position-Vector3.up*.14f;
        ship.localScale=Vector3.one*fade;
        ship.rotation=Quaternion.Euler(0,0,Sin(t*15)*6);
        bool burn=u<(space?.69f:.6f)&&u>(space?.15f:.04f);
        a.parts[1].localScale=V(1,burn?.95f+.22f*Sin(t*31):.001f,1);
        if(burn&&t>a.beat){fx.Splash(ship.position-Vector3.up*1.7f,new Color(1,.38f,.03f),14);a.beat=t+.05f;}
        var fish=a.parts[2];fish.gameObject.SetActive(space&&u>.4f&&u<.76f);
        fish.position=ship.position+V(2.66f+.28f*Sin(t*2),2.07f+.35f*Sin(t*3),.5f);
        fish.rotation=Quaternion.Euler(0,22*Sin(t*2),14*Cos(t*6));
        var rod=a.parts[7].GetComponent<LineRenderer>();
        var line=a.parts[8].GetComponent<LineRenderer>();
        rod.enabled=line.enabled=fish.gameObject.activeSelf;
        var end=fish.position+V(.25f,1.1f,0);
        rod.SetPosition(0,ship.position+V(.45f,1.81f,-.62f));
        rod.SetPosition(1,ship.position+V(1.4f,3.63f,-.62f));
        rod.SetPosition(2,end);
        line.SetPosition(0,end);line.SetPosition(1,fish.position);
        for(int k=3;k<=4;k++){
            a.parts[k].gameObject.SetActive(u>.89f);
            a.parts[k].position=p+V(k-2,8*(1-Blend(.89f,.99f,u)),.73f);
            a.parts[k].rotation=Quaternion.Euler(0,0,t*630);
        }
        a.parts[5].gameObject.SetActive(donutFlight);
        a.parts[5].position=ship.position+Vector3.up*.6f;
        a.parts[6].gameObject.SetActive(space&&a.meteor&&u>.4f&&u<.75f);
        a.parts[6].position=ship.position+V(-1.9f-Blend(.45f,.66f,u)*3,2,1);
        if(!a.fired&&u>.91f){a.fired=true;shock=.92f;fx.Splash(p,IceColor,166);}
        showText=(space&&u<.16f?"倒计时 "+CeilToInt(3-u*18.75f):u>.88f?"请求地面支援！":space&&u>.42f&&u<.72f?"主播已离开地球 · 这里也有鱼吗？":u>.7f?"地球，我回来了！":"老周一号 · 发射！")+"  "+CeilToInt(jet-t)+" 秒";
    }
    bool donutFlight;
 }
}
