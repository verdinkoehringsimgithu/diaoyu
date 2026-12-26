Shader "QingLan/Lake" {
 Properties {
  _MainTex ("晴日远景",2D)="white"{}
  _Noise ("涟漪",2D)="gray"{}
  _Deep ("深水",Color)=(.054,.51,.59,1)
  _Waves ("波浪",Range(0,2))=.56
  _Pace ("流速",Range(0,3))=1
  _Glint ("日光",Range(0,3))=.91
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
   #include "DayView.cginc"
   struct v2f {float4 pos:SV_POSITION;float4 screen:TEXCOORD0;float3 wp:TEXCOORD1;};
   sampler2D _MainTex,_Noise,_QLMirror;
   half4 _Deep,_QLColor;float _Pace,_Waves,_Glint,_QLReflect,_Shift;
   float4 _QLPrey0,_QLPrey1,_QLPrey2;
   float4 _QLWave;float _QLDrain,_QLSpace,_QLShowNight;
   v2f vert(appdata_base v){v2f o;v.vertex.y-=_QLDrain;o.pos=UnityObjectToClipPos(v.vertex);o.screen=ComputeScreenPos(o.pos);o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
   float fry(float2 v,float t){
    v.y+=.038*sin(t*6+v.x*9)*saturate(-v.x*4);
    float body=1-smoothstep(.86,1.04,length(v*float2(3.6,11)));
    float tail=(1-smoothstep(.074,.097,abs(v.y)+(.39+v.x)*.46))*smoothstep(-.415,-.371,v.x)*step(v.x,-.195);
    return max(body,tail);
   }
   half3 swimPrey(half3 water,float2 p,float2 noise,float4 fish){
    float2 uv=(p-fish.xy+noise*.09)/1.55;
    uv.x=-uv.x;
    uv.y=uv.y*.61+.035*sin(fish.w+uv.x*5);
    half body=fry(uv,fish.w*.33);
    float rim=1-smoothstep(.45,1.03,length(uv*float2(4.5,12)));
    float ring=1-smoothstep(.006,.019,abs(length(uv*float2(.85,1.25))-.29-.025*sin(fish.w)));
    return lerp(water,half3(.013,.21,.23)+half3(.32,.27,.09)*rim,fish.z*.84*body)+ring*.088*fish.z;
   }
   half4 frag(v2f i):SV_Target {
    clip(.15-_QLSpace);float2 p=i.wp.xz;float3 ray=i.wp-_WorldSpaceCameraPos;float t=_Time.y*_Pace;
    float2 q=tex2D(_Noise,p*.064+float2(.001,.016)*t).rg;
    float2 n=q*.46+.34*tex2D(_Noise,p*float2(.124,.32)-float2(.015,.041)*t).gb+.2*tex2D(_Noise,p*.027+t*.004).br-.5;
    float2 delta=p-_QLWave.xy;
    float r=length(delta);float age=max(0,_Time.y-_QLWave.z);
    float front=r-2.38*age;
    float wake=sin(front*16)*exp(-abs(front)*2.5-age)*_QLWave.w;
    n+=wake*delta/(r+.1)*.34;
    float2 dd=n*float2(.048,.16)*_Waves*saturate(44/max(ray.z,1));
    float2 uv=DayView(ray,_Shift,1)+dd;
    uv.y=max(.169,uv.y);
    half3 sky=SpringLandscape(_MainTex,uv);
    float dist=length(ray.xz);
    float shallow=1-smoothstep(3,13,dist);
    float2 v=p*.22+n*.042;
    float2 ca=tex2D(_Noise,v+t*.014).rg-tex2D(_Noise,v.yx*.86-t*.018).gr;
    float bands=pow(saturate(1-abs(ca.x+ca.y)*5),4);
    half3 bed=lerp(_Deep.rgb,half3(.12,.59,.47)+half3(.23,.26,.11)*(q.y-.28)+bands*half3(.11,.16,.064),shallow);
    half3 c=lerp(bed,sky*half3(.66,.88,.89),smoothstep(7,115,dist)*.62+.075);
    c+=n.y*float3(.15,.26,.29);
    if(dist<11&&_QLDrain<.14){
     float fish=0;
     for(int k=0;k<4;k++){
      float phase=t*.32+1.9*k;
      float2 path=float2(-1.25+.85*sin(phase),-5.63+.43*k+.26*cos(phase));
      float2 dir=normalize(float2(.85*cos(phase),-.26*sin(phase)));
      float2 offset=p-path+n*.12;
      fish+=fry(float2(dot(offset,dir),dot(offset,dir.yx*float2(-1,1))),t+k);
     }
     c=lerp(c,float3(.045,.29,.29),.7*saturate(fish));
    }
    if(_QLPrey0.z+_QLPrey1.z+_QLPrey2.z>0){
     c=swimPrey(c,p,n,_QLPrey0);
     c=swimPrey(c,p,n,_QLPrey1);
     c=swimPrey(c,p,n,_QLPrey2);
    }
    float2 screen=i.screen.xy/i.screen.w;
    float2 reflectUV=float2(screen.x,1-screen.y)+dd*.58;
    half4 obj=tex2D(_QLMirror,reflectUV);
    c=lerp(c,obj.rgb*.76+.13*bed,obj.a*.71*_QLReflect);
    float sun=.21+.79*exp(-pow(abs(ray.x/max(.01,dist)-.19)*6,2));
    float glitter=smoothstep(.23,.34,n.y+.32*(q.x-.5));
    c+=_Glint*sun*glitter*float3(1.15,1.1,.89);
    c+=_QLColor.rgb*(_QLWave.w*exp(-r*.59-age*1.89)*(.35+glitter)+max(wake,0)*.75);
    c=lerp(c,sky*float3(.89,.98,1),smoothstep(185,306,dist));
    if(_QLDrain>0){
     float h=tex2D(_Noise,p*.095).r*.41+tex2D(_Noise,p*.45).g*.15;
     float edge=saturate((_QLDrain-.7+h-.003*max(p.y,0))*6);
     float3 mud=lerp(float3(.074,.039,.026),float3(.64,.42,.24),h*1.7);
     mud*=.63+.56*tex2D(_Noise,p*1.38).r;
     c=lerp(c,mud,edge);
     float2 pit=p-float2(-.5,7);
     float swirl=sin(atan2(pit.y,pit.x)*4+length(pit)*6+t*9);
     c+=float3(.4,.78,1)*smoothstep(.76,1,swirl)*saturate(1-length(pit)/6)*(1-edge)*saturate(_QLDrain*8);
    }
    c*=lerp(float3(1,1,1),float3(.28,.48,.68),saturate(_QLShowNight));
    return half4(c,1);
   }
   ENDCG
  }
 }
}
