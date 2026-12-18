using UnityEngine;

namespace QingLan
{
 [RequireComponent(typeof(Camera))]
 public class LakeLens : MonoBehaviour
 {
    public Material lens;
    [Header("电影光效")]
    public bool reflections = true;
    [Range(.2f,1f)] public float mirrorResolution = .5f;
    [Range(0,2)] public float bloom = .58f;
    [Range(.1f,1.4f)] public float threshold = .73f;
    [Range(0,1.4f)] public float vignette = .59f;
    Camera mirror;
    RenderTexture reflection;
    void OnPreCull(){
        Shader.SetGlobalFloat("_QLReflect",0);
        if(!reflections) return;
        Camera cam=GetComponent<Camera>();
        if(!mirror){
            var go=new GameObject("湖面倒影相机",typeof(Camera));
            go.hideFlags=HideFlags.HideAndDontSave;
            mirror=go.GetComponent<Camera>(); mirror.enabled=false;
        }
        int w=Mathf.Clamp((int)(cam.pixelWidth*mirrorResolution),32,1920);
        int h=Mathf.Clamp((int)(cam.pixelHeight*mirrorResolution),32,1920);
        if(!reflection || reflection.width!=w || reflection.height!=h){
            if(reflection){mirror.targetTexture=null;reflection.Release();Destroy(reflection);}
            reflection=new RenderTexture(w,h,16,RenderTextureFormat.ARGB32);
            reflection.hideFlags=HideFlags.HideAndDontSave;
        }
        mirror.CopyFrom(cam);mirror.enabled=false;
        mirror.cullingMask=cam.cullingMask & ~(1<<4) & ~(1<<2);
        mirror.allowHDR=false;mirror.allowMSAA=false;
        mirror.targetTexture=reflection;
        mirror.clearFlags=CameraClearFlags.SolidColor;
        mirror.backgroundColor=new Color(0,0,0,0);
        Vector3 pos=cam.transform.position;pos.y=-pos.y;
        Vector3 e=cam.transform.eulerAngles;
        mirror.transform.SetPositionAndRotation(pos,Quaternion.Euler(-e.x,e.y,-e.z));
        mirror.ResetWorldToCameraMatrix();
        mirror.Render();
        Shader.SetGlobalTexture("_QLMirror",reflection);
        Shader.SetGlobalFloat("_QLReflect",1);
    }
    void OnDisable(){
        Shader.SetGlobalFloat("_QLReflect",0);
        Shader.SetGlobalVector("_QLWave",Vector4.zero);
        if(mirror){mirror.targetTexture=null;Destroy(mirror.gameObject);}
        if(reflection){reflection.Release();Destroy(reflection);}
    }
    void OnRenderImage(RenderTexture src,RenderTexture dst){
        if(!lens || !lens.shader.isSupported || bloom<=0){Graphics.Blit(src,dst);return;}
        var fmt=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)?RenderTextureFormat.ARGBHalf:RenderTextureFormat.ARGB32;
        int w=Mathf.Max(8,src.width/4),h=Mathf.Max(8,src.height/4);
        var x=RenderTexture.GetTemporary(w,h,0,fmt);
        var y=RenderTexture.GetTemporary(w,h,0,fmt);
        x.filterMode=y.filterMode=FilterMode.Bilinear;
        lens.SetFloat("_Threshold",threshold);lens.SetFloat("_Amount",bloom);lens.SetFloat("_Vignette",vignette);
        Graphics.Blit(src,x,lens,0);
        for(int i=1;i<=2;i++){
            lens.SetVector("_Axis",new Vector4(i,0,0,0));Graphics.Blit(x,y,lens,1);
            lens.SetVector("_Axis",new Vector4(0,i,0,0));Graphics.Blit(y,x,lens,1);
        }
        lens.SetTexture("_GlowTex",x);Graphics.Blit(src,dst,lens,2);
        RenderTexture.ReleaseTemporary(x);RenderTexture.ReleaseTemporary(y);
    }
 }
}
