using UnityEngine;
using static UnityEngine.Mathf;

namespace QingLan {
 public partial class LakeDirector {
    Transform Frog(Transform root){
        var f=Node(root,"青蛙钓手");
        Shape(f,V(0,0,0),V(1.32f,1.38f,1.16f),Green);
        Shape(f,V(0,-.06f,-.32f),V(1.14f,1.22f,.65f),0xf4ed96);
        Shape(f,V(0,.75f,0),V(1.88f,1.12f,1.34f),Green);
        Shape(f,V(0,.59f,-.65f),V(.94f,.16f,.09f),Dark);
        Shape(f,V(.08f,.56f,-.71f),V(.41f,.09f,.07f),Pink);
        foreach(int side in new[]{-1,1}){
            var e=V(side*.53f,1.19f,-.19f);
            Shape(f,e,Vector3.one*.84f,Green);
            Shape(f,e+V(0,0,-.18f),Vector3.one*.71f,White);
            Shape(f,e+V(0,0,-.42f),Vector3.one*.39f,Dark);
            Shape(f,e+V(-.06f,.07f,-.61f),Vector3.one*.095f,White);
            Shape(f,V(side*.62f,.62f,-.52f),V(.32f,.18f,.16f),0xff8075);
            Shape(f,V(side*.67f,-.44f,0),V(.72f,.57f,.85f),Green);
            Shape(f,V(side*.64f,.06f,-.45f),V(.32f,.78f,.32f),Green,PrimitiveType.Sphere,side*28);
            for(int j=-1;j<=1;j++)Shape(f,V(side*.6f+j*.18f,-.69f,-.49f),V(.17f,.18f,.58f),Green);
        }
        return f;
    }
    void BuildSpell(Act a){
        if(a.level==1)return;
        if(a.level==2){
            var pl=a.Add(Node(a.root,"马桶搋子"));
            Tube(pl,V(0,1,0),.12f,2,0xb55a23);
            Shape(pl,V(0,2,0),V(.7f,.49f,.7f),Red);
            Tube(pl,V(0,2.17f,0),.91f,.13f,Red);
            a.Add(Prop(a.root,boot,1.2f));
            a.Add(Tube(a.root,V(0,0,0),.45f,.65f,0x909ca5));
        }else{
            var f=a.Add(Frog(a.root));
            Tube(f,V(1.25f,.78f,-.63f),.065f,2.75f,Gold,-42);
            Tube(f,V(2.14f,.78f,-.63f),.018f,2,White);
            a.Add(Frog(a.root));
        }
    }
    void Spell(Act a,float u,float fade){
        if(a.level==1){showText="这鱼塘谁倒的垃圾？";return;}
        host.Stow(true);
        var p=host.rig.position;
        if(a.level==2){
            showText="搋子也能钓鱼？";
            var pl=a.parts[0];pl.position=p+V(.43f,1.75f,.28f);
            pl.rotation=Quaternion.Euler(0,0,-61+22*Sin(t*7));
            for(int j=1;j<=2;j++){
                float v=Repeat(u*3+j*.5f,1);
                var r=a.parts[j];r.position=Vector3.Lerp(p+V(3,0,4),pl.TransformPoint(Vector3.up*2.2f),v)+Vector3.up*(2*Sin(PI*v));
                r.Rotate(0,0,240*Time.deltaTime);
            }
            return;
        }
        if(hiddenHost==null){
            hiddenHost=System.Array.FindAll(host.rig.GetComponentsInChildren<Renderer>(),r=>r.enabled);
            foreach(var r in hiddenHost)r.enabled=false;
        }
        float hop=Max(0,Sin(u*PI*6));
        a.parts[0].position=p+V(0,1.36f+hop,.03f);
        a.parts[0].localScale=V(1.1f,1.1f+.18f*hop,1.1f);
        a.parts[1].position=a.parts[0].TransformPoint(V(2.14f,-.42f,-.63f));
        a.parts[1].localScale=Vector3.one*.36f;
        a.parts[1].rotation=Quaternion.Euler(0,0,24*Sin(11*t));
        showText=shows[2]!=null?"肌肉蛙王，在线举铁！":"呱？钓上来的是我表弟！";
    }
    readonly Vector3[] armRest=new Vector3[2];
    void BuildPower(Act a){
        for(int i=0;i<2;i++){
            var arm=a.Add(LakeActor.Find(host.rig,i==0?"part_15":"part_17"));
            if(arm)armRest[i]=arm.localScale;
        }
        for(int i=0;i<(a.level==3?14:a.level==2?1:0);i++)a.Add(Prop(a.root,i%2==0?koi:carp,1));
    }
    void Power(Act a,float u,float fade){
        float s=1+fade*(a.level==3?.68f:a.level==2?.18f:0);
        if(a.level==3){
            host.rig.position+=V(.75f,0,2.7f)*fade;
            host.rig.rotation=Quaternion.Slerp(host.rig.rotation,Quaternion.Euler(0,-26,0),fade);
        }
        host.rig.localScale*=s;
        var p=host.rig.position;
        for(int i=0;i<2;i++){
            var arm=a.parts[i];
            float width=1+fade*(.38f+.19f*a.level+.06f*Sin(t*9));
            if(arm)arm.localScale=Vector3.Scale(armRest[i],V(width,1,width));
        }
        for(int i=2;i<a.parts.Count;i++){
            float f=a.level==2?u:Repeat(u*2+i*.17f,1);
            var r=a.parts[i];
            r.position=Vector3.Lerp(p+V(3.2f+Sin(i*33),0,2),p+V(.36f,2.38f,-1.24f),f)+V(Sin(i*7)*f,3.5f*Sin(f*PI),-2*Sin(f*PI));
            r.localScale=Vector3.one*((a.level==2?4:1.6f)*fade*Sin(f*PI));
            r.rotation=Quaternion.Euler(0,30*Sin(i+t*6),f*220);
        }
        if(a.level>1)showText=a.level==3?"谁还用鱼竿啊？  +50 条":"大力出奇迹！";
    }
    Transform Hair(Transform parent){
        var h=Node(parent,"爆炸头");
        for(int k=0;k<10;k++)Shape(h,V(.29f*Cos(k*2.4f),.22f*Sin(k*1.7f),.24f*Sin(k*2.4f)),Vector3.one*.48f,0x251832);
        return h;
    }
    void BuildMirror(Act a){
        for(int j=0;j<(a.level==2?3:1);j++){
            var r=a.Add(Node(a.root,"反弹镜"));
            Shape(r,V(0,0,0),V(1.55f,1.86f,.19f),Pink);
            Shape(r,V(0,0,-.05f),V(1.38f,1.68f,.16f),Ice);
            Box(r,V(.23f,.13f,-.15f),V(.095f,.7f,.02f),White,-32);
            Tube(r,V(0,-1,0),.14f,.7f,Gold);
            for(int i=-1;i<=1;i++)Shape(r,V(i*.34f,.88f-Abs(i)*.1f,0),Vector3.one*.23f,Gold);
        }
        if(a.target!=null){a.Add(Hair(a.root));a.Add(Prop(a.root,gifts[5].model,.55f));}
    }
    void Reflect(Act a,float u,float fade){
        var p=host.rig.position+Vector3.up*1.8f;
        for(int j=0;j<(a.level==2?3:1);j++){
            var r=a.parts[j];float v=t*2+j*2*PI/3;
            r.position=p+(a.level==2?V(1.55f*Cos(v),.2f*Sin(3*v),1.55f*Sin(v)):V(2,1.2f*fade,1.55f));
            r.localScale=Vector3.one*(fade*(a.level==3?1.95f:1));
            r.rotation=Quaternion.Euler(-10,22*Sin(v),9*Cos(v));
        }
        if(a.target==null)return;
        Vector3 q=p+V(2,2,3);
        foreach(var seat in seats)if(seat!=host&&seat.gameObject.activeSelf&&seat.nickname==a.target)q=seat.LabelPosition-Vector3.up*.35f;
        a.parts[1].position=q;a.parts[1].localScale=Vector3.one*(u>.45f?fade:0);
        a.parts[2].position=Vector3.Lerp(p,q,Clamp01(u*2.2f))+Vector3.up*Sin(PI*Clamp01(u*2.2f))*2;
        a.parts[2].gameObject.SetActive(u<.46f);
        if(a.rocket){
            var r=a.parts[3];r.position=p+V(1.6f,10*u*u,.4f);
            r.rotation=Quaternion.Euler(0,0,24*Sin(u*7));r.localScale=Vector3.one*fade;
        }
        showText="反弹给 "+a.target+" ！";
    }
    void BuildStorm(Act a){
        if(a.level==3)foreach(var seat in seats)a.Add(Hair(a.root));
        if(a.level>=2)for(int j=0;j<12;j++)a.Add(Prop(a.root,j%2==0?carp:koi,1.3f));
    }
    void Storm(Act a,float u,float fade){
        for(int i=0;i<a.parts.Count;i++){
            var r=a.parts[i];
            if(a.level==3&&i<seats.Length){
                r.gameObject.SetActive(seats[i].gameObject.activeSelf);
                r.position=seats[i].LabelPosition-Vector3.up*(i==0?.46f:.24f);
                r.localScale=Vector3.one*(fade*(i==0?1.38f:.9f));
            }else{
                float f=Repeat(u*2+i*.12f,1);
                r.position=Vector3.Lerp(V(Sin(i*3.7f)*6,0,7+i%6),host.transform.position,f)+Vector3.up*(4*Sin(PI*f));
                r.rotation=Quaternion.Euler(0,i*50,90-180*f);
                r.localScale=Vector3.one*1.5f*fade;
            }
        }
        if(a.level==3)showText="科学钓鱼，效率第一！  +40 条";
    }
    void BuildBlast(Act a){
        if(a.level==1)return;
        for(int i=0;i<4;i++)a.Add(Prop(a.root,gifts[5].model,.63f));
        a.Add(Hair(a.root));
        if(a.level!=3)return;
        dock=GameObject.Find("木栈桥");
        var cap=a.Add(Node(a.root,"爱心蘑菇云"));
        for(int j=0;j<18;j++){
            float r=j<12?1.6f:.72f;
            Shape(cap,V(Cos(j*2.4f)*r,3.6f+(j<12?0:.52f),Sin(j*2.4f)*r),V(1.85f,1.7f,1.8f),j%3==0?0xff88b7:Pink);
        }
        for(int j=0;j<6;j++)Shape(cap,V(.16f*Sin(j),.61f*j,0),Vector3.one*(1.25f+.16f*Cos(j)),0xff6695);
        for(int i=0;i<13;i++)a.Add(Box(a.root,Vector3.zero,V(1.9f,.14f,.43f),0x934f27));
    }
    void Blast(Act a,float u,float fade){
        if(a.level==1)return;
        var p=host.transform.position;
        for(int i=0;i<4;i++){
            var b=a.parts[i];float v=Clamp01(u*3-i*.24f);
            b.position=p+V(i-1,7*(1-v*v)+1,.5f);
            b.gameObject.SetActive(v<1);
            if(v>=1&&i>=a.beat){fx.Splash(b.position,gifts[5].color,50);a.beat=i+1;}
        }
        a.parts[4].position=host.LabelPosition-Vector3.up*.46f;
        a.parts[4].localScale=Vector3.one*(u>.21f?1.46f*fade:0);
        if(a.level!=3)return;
        float f=Blend(.15f,.36f,u)*Blend(.93f,.7f,u);
        var cap=a.parts[5];cap.position=p+V(1.42f,0,2.9f);cap.localScale=Vector3.one*f;
        bool broken=u>.2f&&u<.89f;
        if(dock&&dockHidden!=broken){dock.SetActive(!broken);dockHidden=broken;}
        for(int i=6;i<a.parts.Count;i++){
            var b=a.parts[i];b.gameObject.SetActive(broken);
            b.position=p+V(i==6?0:Cos(i*2.4f)*3*f,-.4f+f*(i==6?.1f:1.9f*Abs(Sin(i+t))*Blend(.68f,.3f,u)),i==6?0:Sin(i*2.4f)*3*f);
            b.rotation=Quaternion.Euler(0,i*33,i==6?0:128*f*Blend(.68f,.3f,u));
        }
        if(broken&&spin<=t&&jet<=t){host.rig.position-=Vector3.up*.34f;host.Stow(true);stowed=true;}
        showText="爱我就别炸我！";
    }
 }
}
