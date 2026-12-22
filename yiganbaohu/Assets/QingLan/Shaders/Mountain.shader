Shader "QingLan/Mountain" {
 Properties {
  _MainTex ("晴日远景",2D)="white"{}
  _Mist ("薄雾", Range(0,1))=.105
  _Brightness ("亮度",Range(.1,2))=1
  _Shift ("远景水平偏移",Range(-.25,.25))=0
 }
 SubShader {
  // Draw behind opaque objects and water, before transparent effects.
  Tags {"Queue"="Geometry+499" "RenderType"="Background"}
  Cull Off ZWrite Off ZTest LEqual
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "DayView.cginc"
   struct v2f {float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
   sampler2D _MainTex;
   float _QLSpace;
   float hash21(float2 v){return frac(sin(dot(v,float2(41.3,289.1)))*43758.5453);}
   float cloud(float2 p){
    float2 g=floor(p),u=frac(p);u=u*u*(3-2*u);
    return lerp(lerp(hash21(g),hash21(g+float2(1,0)),u.x),lerp(hash21(g+float2(0,1)),hash21(g+1),u.x),u.y);
   }
   float _Mist,_Brightness,_Shift;
   v2f vert(appdata_base v){
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    #if defined(UNITY_REVERSED_Z)
     o.pos.z=0;
    #else
     o.pos.z=o.pos.w;
    #endif
    o.ray=mul(unity_ObjectToWorld,v.vertex).xyz-_WorldSpaceCameraPos;
    return o;
   }
   half4 frag(v2f i):SV_Target {
    float2 d=i.ray.xy/max(.001,i.ray.z);
    float a=saturate((_ScreenParams.x/_ScreenParams.y-.65)*2);
    float2 uv=DayView(i.ray,_Shift,0);
    half3 c=SpringLandscape(_MainTex,uv);
    float t=_Time.y;
    c=lerp(c,float3(.66,.85,.94),_Mist*saturate(1-abs(d.y)*18));
    if(_QLSpace>0){
     float2 q=d+float2(0,lerp(.258,.089,a));
     float fogBank=cloud(q*6+t*.14)+.5*cloud(q*13)+.22*cloud(q*42+t*.2);
     float3 vapor=lerp(float3(.095,.36,.75),float3(1,1,.99),smoothstep(.56,1.36,fogBank-q.y));
     c=lerp(c,vapor,smoothstep(.02,.42,_QLSpace));
     float2 grid=q*51,cell=floor(grid);
     float2 jitter=float2(hash21(cell+6.7),hash21(cell-9.8))*.65+.175;
     float star=saturate(1-length(frac(grid)-jitter)*6)*step(.78,hash21(cell));
     float3 space=float3(.009,.012,.055)+float3(.16,.07,.29)*pow(saturate(fogBank-abs(q.y+q.x*.55)),3)+star*2;
     float2 earth=(q-float2(.21,-.76))/.59;
     float radius=length(earth);
     space+=float3(.15,.47,1)*exp(-abs(radius-1)*38);
     if(radius<1){
       float3 N=float3(earth,sqrt(saturate(1-radius*radius)));
       float2 map=float2(atan2(N.x,N.z)+.012*t,asin(clamp(N.y,-1,1)));
       float terrain=cloud(map*5)+.36*cloud(map*19)+.14*cloud(map*58);
       float clouds=cloud(map*18+t*.02)+.52*cloud(map*56);
       float3 globe=lerp(float3(.013,.16,.62),float3(.18,.53,.31),smoothstep(.72,.79,terrain));
       globe=lerp(globe,float3(.97,.99,1),smoothstep(.76,1.15,clouds));
       space=globe*(.05+saturate(dot(N,float3(-.55,.46,.17))))+float3(.13,.62,1)*pow(radius,14);
     }
     float moonR=length(q-float2(.196,.245));
     if(moonR<.049)space=float3(.95,.89,.75)*(.6+.4*cloud(q*122));
     c=lerp(c,space,smoothstep(.56,.93,_QLSpace));
    }
    return half4(c*_Brightness,1);
   }
   ENDCG
  }
 }
}
