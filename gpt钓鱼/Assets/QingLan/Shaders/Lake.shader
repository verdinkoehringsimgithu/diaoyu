Shader "QingLan/Lake" {
 Properties {
  _MainTex ("月夜远景",2D)="white"{}
  _Noise ("涟漪",2D)="gray"{}
  _Deep ("深水",Color)=(.014,.092,.157,1)
  _Waves ("波浪",Range(0,2))=.9
  _Pace ("流速",Range(0,3))=1
  _Glint ("月光",Range(0,3))=.91
  _Shift ("远景水平偏移",Range(-.25,.25))=0
 }
 SubShader {
  Tags {"Queue"="Geometry-5" "RenderType"="Opaque"}
  Cull Off
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct v2f {float4 pos:SV_POSITION;float4 screen:TEXCOORD0;float3 wp:TEXCOORD1;};
   sampler2D _MainTex,_Noise,_QLMirror;
   half4 _Deep,_QLColor;float _Pace,_Waves,_Glint,_QLReflect,_Shift;
   float4 _QLWave;
   v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.screen=ComputeScreenPos(o.pos);o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
   half4 frag(v2f i):SV_Target {
    float2 p=i.wp.xz;float3 ray=i.wp-_WorldSpaceCameraPos;float t=_Time.y*_Pace;
    float2 q=tex2D(_Noise,p*.064+float2(.001,.016)*t).rg;
    float2 n=q*.46+.34*tex2D(_Noise,p*float2(.124,.32)-float2(.015,.041)*t).gb+.2*tex2D(_Noise,p*.027+t*.004).br-.5;
    float2 delta=p-_QLWave.xy;
    float r=length(delta);float age=max(0,_Time.y-_QLWave.z);
    float front=r-2.38*age;
    float wake=sin(front*16)*exp(-abs(front)*2.5-age)*_QLWave.w;
    n+=wake*delta/(r+.1)*.34;
    float2 dd=n*float2(.048,.16)*_Waves*saturate(44/max(ray.z,1));
    float a=saturate((_ScreenParams.x/_ScreenParams.y-.65)*2);
    float2 uv=float2(.5+_Shift+(1-a)*.032,.327)+float2(ray.x,-ray.y)/max(.01,ray.z)*lerp(float2(.69,1.57),float2(.79,1.84),a)+dd;
    half3 sky=tex2D(_MainTex,clamp(uv,.001,.999)).rgb;
    half3 c=lerp(_Deep.rgb,sky*half3(.69,.87,.97),saturate(.13+ray.z*.016));
    float2 screen=i.screen.xy/i.screen.w;
    float2 reflectUV=float2(screen.x,1-screen.y)+dd*.46;
    half4 obj=tex2D(_QLMirror,reflectUV);
    c=lerp(c,obj.rgb*.63,obj.a*.88*_QLReflect);
    float moon=exp(-pow(abs(uv.x-.661)*31,2)-pow(abs(uv.y-.648)*2.38,2));
    float sparkle=smoothstep(.063,.266,n.y+.23*(q.x-.5));
    c+=_Glint*moon*float3(.38,.76,1)*(.18+sparkle*2.69);
    c+=_QLColor.rgb*(_QLWave.w*exp(-r*.59-age*1.89)*(.35+sparkle)+max(wake,0)*.75);
    c+=float3(.17,.4,.62)*saturate(n.y-.21);
    c=lerp(c,float3(.35,.61,.78),.7*smoothstep(72,241,ray.z));
    return half4(c,1);
   }
   ENDCG
  }
 }
}
