Shader "QingLan/Mountain" {
 Properties {
  _MainTex ("月夜远景",2D)="white"{}
  _Mist ("薄雾", Range(0,1))=.27
  _Brightness ("亮度",Range(.1,2))=1
  _Shift ("远景水平偏移",Range(-.25,.25))=0
 }
 SubShader {
  Tags {"Queue"="Background" "RenderType"="Background"}
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct v2f {float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
   sampler2D _MainTex;
   float _Mist,_Brightness,_Shift;
   v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.ray=mul(unity_ObjectToWorld,v.vertex).xyz-_WorldSpaceCameraPos;return o;}
   half4 frag(v2f i):SV_Target {
    float2 d=i.ray.xy/max(.001,i.ray.z);
    float a=saturate((_ScreenParams.x/_ScreenParams.y-.65)*2);
    float2 uv=float2(.5+_Shift+(1-a)*.032,.327)+d*lerp(float2(.69,1.57),float2(.79,1.84),a);
    uv=clamp(uv,.001,.999);
    half3 c=tex2D(_MainTex,uv).rgb;
    float t=_Time.y;
    float2 loc=(uv-float2(.253,.601))*float2(91,12);
    float2 loc2=(uv-float2(.919,.527))*float2(47,11);
    float falls=exp(-dot(loc,loc))+exp(-dot(loc2,loc2));
    c+=.19*c*falls*sin(uv.y*289+10*t+sin(uv.x*611)*3);
    float fog=saturate(1-abs(d.y-.017-.006*sin(d.x*20+t*.28))*25);
    c=lerp(c,float3(.46,.72,.88),_Mist*fog*(.65+.23*sin(d.x*28+t*.41)));
    return half4(c*_Brightness,1);
   }
   ENDCG
  }
 }
}
