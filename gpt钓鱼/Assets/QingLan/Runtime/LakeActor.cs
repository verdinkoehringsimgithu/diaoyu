using UnityEngine;
namespace QingLan
{
 public class LakeActor : MonoBehaviour
 {
    public string nickname;
    public Transform hook;
    [HideInInspector] public int caught;
    [HideInInspector] public float progress;
    [HideInInspector] public Transform rig;
    Transform rod,tip,head;
    Vector3 start,scale;
    Quaternion turn,pitch,nod;
    LineRenderer line;
    float reel=-5;
    public Vector3 LabelPosition {get{return rig.position+Vector3.up*(1.55f*rig.lossyScale.y);}}
    public static Transform Find(Transform root,string key){
        foreach(var n in root.GetComponentsInChildren<Transform>(true))if(n.name==key)return n;
        return null;
    }
    public void Prepare(Material mat){
        rig=Find(transform,"angler");rod=Find(transform,"rod");tip=Find(transform,"tip");head=Find(transform,"head");
        start=rig.localPosition;turn=rig.localRotation;scale=rig.localScale;
        pitch=rod.localRotation;nod=head.localRotation;
        line=LakeEffects.Ribbon("银丝",transform,mat,new Color(.95f,.86f,.61f,.76f),.009f,12);
        reel=-5;caught=0;progress=0;
    }
    public void Pull(){reel=Time.time;}
    public void Pose(float t,int id,bool giant,float spin,float jet,float bang){
        float kick=Mathf.Sin(Mathf.PI*Mathf.Clamp01((Time.time-reel)/1.43f));
        float idle=Mathf.Sin(t*1.4f+id);
        rig.localPosition=start+Vector3.up*((id>0?.014f*idle:0)+.127f*kick+.99f*jet+.64f*bang);
        rig.localScale=scale*((giant?1.25f:1)*(1-.18f*jet-.1f*bang));
        rig.localRotation=turn*Quaternion.Euler(33*bang,spin,jet*10*Mathf.Sin(7*t)+12*bang);
        head.localRotation=nod*Quaternion.Euler(-5+3*idle,6*Mathf.Sin(t+id),0);
        rod.localRotation=pitch*Quaternion.Euler(5+39*kick+2*idle+Mathf.Sin(t*21)*Mathf.Clamp01(progress*6-5)*4,0,0);
        var end=hook.position;end.y+=.04f*Mathf.Sin(t*3+id)+.15f;
        for(int k=0;k<12;k++){
            float f=k/11f;
            line.SetPosition(k,Vector3.Lerp(tip.position,end,f)-Vector3.up*(.14f*Mathf.Sin(Mathf.PI*f)));
        }
    }
 }
}
