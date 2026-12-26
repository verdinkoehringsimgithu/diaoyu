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
   float _QLSpace, _QLShowNight;
   float hash21(float2 v){v=frac(v*float2(.1031,.1030));v+=dot(v,v.yx+33.33);return frac((v.x+v.y)*v.x);}
   float hash31(float3 v){v=frac(v*.1031);v+=dot(v,v.zyx+31.32);return frac((v.x+v.y)*v.z);}
   float cloud(float2 p){
    float2 g=floor(p),u=frac(p);u=u*u*(3-2*u);
    return lerp(lerp(hash21(g),hash21(g+float2(1,0)),u.x),lerp(hash21(g+float2(0,1)),hash21(g+1),u.x),u.y);
   }
   float noise3(float3 p){
    float3 g=floor(p),u=frac(p);u=u*u*(3-2*u);
    float a=hash31(g),b=hash31(g+float3(1,0,0));
    float c=hash31(g+float3(0,1,0)),d=hash31(g+float3(1,1,0));
    float e=hash31(g+float3(0,0,1)),f=hash31(g+float3(1,0,1));
    float h=hash31(g+float3(0,1,1)),j=hash31(g+float3(1,1,1));
    return lerp(lerp(lerp(a,b,u.x),lerp(c,d,u.x),u.y),lerp(lerp(e,f,u.x),lerp(h,j,u.x),u.y),u.z);
   }
   float starLayer(float2 p,float scale,float sparse,float time){
    float2 g=floor(p*scale),f=frac(p*scale);
    float seed=hash21(g+float2(19.7,53.1));
    float2 jitter=float2(hash21(g+7.3),hash21(g+31.8))*.72+.14;
    float radius=length(f-jitter);
    float size=lerp(.034,.078,hash21(g+13.9));
    float disk=1-smoothstep(size*.34,size,radius);
    float twinkle=.76+.24*sin(time*(1.3+4.2*seed)+seed*6.2831);
    float halo=.3*exp(-radius*11);
    return (disk+halo)*step(sparse,seed)*twinkle*(.68+.65*seed);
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
     float n0=cloud(q*3.2+float2(t*.006,-t*.003));
     float n1=cloud(q*7.4-float2(t*.009,t*.005));
     float n2=cloud(q*18.0+float2(t*.014,-t*.011));
     float nebNoise=n0*.56+n1*.30+n2*.14;
     float band=exp(-pow((q.y+q.x*.24+.035)*3.1,2));
     float nebDensity=smoothstep(.38,.70,nebNoise)*band;
     float3 nebTint=lerp(float3(.11,.025,.25),float3(.025,.15,.34),saturate(n1*.8+n2*.35-.22));
     float star=starLayer(q,33,.891,t)+starLayer(q+float2(.37,.16),67,.938,t)*.82;
     float dust=starLayer(q+float2(t*.002,0),98,.947,t)*.32;
     float lane=exp(-pow((q.y+q.x*.52+.08+(.5-n1)*.18)*9,2));
     float3 space=float3(.004,.008,.031)+nebTint*nebDensity*.88;
     space+=lane*(.16+n2*.65)*lerp(float3(.08,.15,.32),float3(.42,.19,.38),n0);
     space+=float3(.94,.92,1)*(star+dust*(.35+lane));
     for(int k=0;k<3;k++){
       float f=frac(t*.26+k*.339);
       float2 p=q-float2(.48-f*.97,.42-k*.182-f*.47);
       float h=dot(p,float2(.9,.436));
       float r=abs(dot(p,float2(-.436,.9)));
       space+=float3(.44,.77,1)*exp(-r*740-abs(h)*19)*step(0,h)*smoothstep(.1,.38,f)*(1-smoothstep(.64,.95,f));
     }
     float2 earth=(q-float2(.17,-.87))/.62;
     float radius=length(earth);
     if(radius<1){
       float3 N=float3(earth,sqrt(saturate(1-radius*radius)));
       float ca=cos(t*.012),sa=sin(t*.012);
       float3 P=float3(N.x*ca+N.z*sa,N.y,-N.x*sa+N.z*ca);
       float continental=noise3(P*4.2+17.3)*.58+noise3(P*8.7-5.1)*.24+noise3(P*22.0)*.12+noise3(P*64.0)*.06;
       float land=smoothstep(.505,.565,continental);
       float detail=noise3(P*28.0+3.2);
       float3 ocean=lerp(float3(.006,.035,.13),float3(.015,.24,.43),smoothstep(.39,.69,continental));
       float3 ground=lerp(float3(.055,.19,.095),float3(.39,.30,.17),smoothstep(.48,.78,detail));
       ground=lerp(ground,float3(.72,.70,.57),smoothstep(.77,.91,detail)*.43);
       float3 sunDir=normalize(float3(-.51,.38,.77));
       float daylight=smoothstep(-.19,.30,dot(N,sunDir));
       float3 globe=lerp(ocean,ground,land);
       float cloudField=noise3(P*11.0+float3(2.1,4.7,t*.012))*.52+noise3(P*26+4)*.28+noise3(P*75)*.20;
       float clouds=smoothstep(.564,.746,cloudField);
       globe=lerp(globe,float3(.73,.84,.94),clouds*.86);
       globe=globe*(.045+.955*daylight);
       float spec=pow(saturate(dot(reflect(-sunDir,N),float3(0,0,1))),28)*(.20+.80*(1-land));
       globe+=float3(.42,.69,1)*spec*.38;
       float limb=pow(saturate(1-N.z),3.2);
       globe+=float3(.025,.30,.94)*limb*(.30+.70*daylight);
       space=globe;
     }
     float limbGlow=exp(-abs(radius-1)*46);
     space+=float3(.14,.52,1)*limbGlow*.67;
     c=lerp(c,space,smoothstep(.07,.19,_QLSpace));
    }
    c*=lerp(float3(1,1,1),float3(.12,.21,.43),saturate(_QLShowNight));
    return half4(c*_Brightness,1);
   }
   ENDCG
  }
 }
}
