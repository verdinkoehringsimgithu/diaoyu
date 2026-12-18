using UnityEngine;
using static UnityEngine.Mathf;
namespace QingLan {
 public partial class LakeDirector {
    Transform shallows;
    readonly Transform[] pads=new Transform[23], birds=new Transform[3];
    readonly Transform[,] wings=new Transform[3,2];
    void BuildSpring(){
        shallows=Node(transform,"浅滩 · 荷塘");
        for(int i=0;i<pads.Length;i++){
            var p=pads[i]=Node(shallows,"浮叶");
            float radius=.23f+.115f*Cos(4*i);
            var leaf=Shape(p,Vector3.zero,V(radius*2,.042f,radius*1.69f),i%2==0?0x80a137:0x508035);
            leaf.localRotation=Quaternion.Euler(0,i*123,4);
            if(i!=0&&i!=5&&i!=14&&i!=18)continue;
            Tube(p,V(0,.095f,0),.024f,.19f,0x658730);
            Shape(p,V(0,.21f,0),V(.135f,.1f,.135f),Gold);
            for(int j=0;j<14;j++){
                float a=j*2.4f;
                var petal=Shape(p,V(Sin(a),0,Cos(a))*(j<8?.108f:.06f)+V(0,j<8?.22f:.27f,0),
                    V(.102f,.21f,.066f),j<8?0xff89aa:0xffe5e6);
                petal.localRotation=Quaternion.Euler(j<8?54:23,a*Rad2Deg,0);
            }
        }
        for(int i=0;i<3;i++){
            var b=birds[i]=Node(transform,"春燕");
            Shape(b,Vector3.zero,V(.45f,.115f,.14f),0x173450);
            for(int j=0;j<2;j++){
                int side=j==0?-1:1;
                var w=wings[i,j]=Node(b,"翼");
                Shape(w,V(0,0,.26f*side),V(.18f,.049f,.63f),0x183651);
                Shape(w,V(-.112f,.04f,.63f*side),V(.09f,.032f,.46f),0x183651).localRotation=Quaternion.Euler(-side*12,-side*30,0);
                Shape(b,V(-.28f,0,.045f*side),V(.28f,.035f,.046f),0x173450).localRotation=Quaternion.Euler(0,side*16,0);
            }
        }
    }
    void SpringStep(){
        bool present=skyLift<1&&boatDrop<.15f;
        shallows.gameObject.SetActive(present);
        for(int i=0;i<birds.Length;i++){
            var b=birds[i];b.gameObject.SetActive(skyLift<1);
            float x=Repeat(t*2.8f+14-i*1.18f,52)-14;
            b.position=V(x,Vertical?11+i*.49f+Sin(t+i)*.28f:9.5f+i*.47f,22+i*1.28f);
            b.rotation=Quaternion.Euler(0,-45,9);
            for(int j=0;j<2;j++)wings[i,j].localRotation=Quaternion.Euler((j==0?-1:1)*(26+31*Sin(t*9+i)),0,0);
        }
        if(!present)return;
        for(int i=0;i<pads.Length;i++){
            int j=i<12?i:i-12;
            float x=i<12?(Vertical?.41f:3.5f): (Vertical?-4.8f:-6.3f);
            float z=i<12?(Vertical?-4.56f:-2.12f):1.5f;
            pads[i].position=V(x+Sin(j*2.4f)*Sqrt(j)*.37f,.038f+.017f*Sin(t+i),z+Cos(j*2.4f)*Sqrt(j)*.48f);
            pads[i].rotation=Quaternion.Euler(3*Sin(t+i),i*37,2*Cos(t+i));
        }
    }
 }
}
