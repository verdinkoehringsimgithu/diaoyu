using UnityEngine;
namespace QingLan {
 public class SkyLights : MonoBehaviour {
    [Range(0,2)] public float speed=.34f;
    [Range(0,3)] public float sway=1;
    Vector3[] p;
    void Start(){
        p=new Vector3[transform.childCount];for(int i=0;i<p.Length;i++)p[i]=transform.GetChild(i).localPosition;
    }
    void Update(){
        for(int i=0;i<Mathf.Min(p.Length,transform.childCount);i++){
            float t=Time.time*speed+i;var tr=transform.GetChild(i);
            tr.localPosition=p[i]+new Vector3(Mathf.Sin(t*.68f),Mathf.Cos(t)*.74f,0)*sway;
            tr.localRotation=Quaternion.Euler(0,0,Mathf.Sin(1.15f*t)*8);
        }
    }
 }
}
