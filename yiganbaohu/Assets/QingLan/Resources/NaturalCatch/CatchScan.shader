Shader "QingLan/CatchScan"
{
 Properties {
  _MainTex ("Albedo", 2D) = "white" {}
  _Bronze ("Bronze carp", Range(0,1)) = 0
 }
 SubShader {
  Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
  Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Bronze;
   struct V {float4 pos:SV_POSITION; float4 pigment:COLOR0; float3 n:TEXCOORD1; float3 view:TEXCOORD2;};
   V vert(appdata_full a){
    V o;
    o.pos=UnityObjectToClipPos(a.vertex);
    o.n=UnityObjectToWorldNormal(a.normal);
    o.view=WorldSpaceViewDir(a.vertex);
    o.pigment=a.color;
    return o;
   }
   fixed4 frag(V i):SV_Target {
    float4 c=i.pigment;
    #ifndef UNITY_COLORSPACE_GAMMA
    c.rgb=GammaToLinearSpace(c.rgb);
    #endif
    clip(c.a-.24);
    float3 n=normalize(i.n), v=normalize(i.view);
    float3 l=normalize(float3(-.42,.86,-.29));
    float3 bronze=dot(c.rgb,float3(.58,.32,.10))*float3(1,.79,.49);
    float3 base=lerp(c.rgb,bronze,_Bronze);
    float gloss=pow(saturate(dot(n,normalize(l+v))),30)*.19;
    float rim=pow(1-saturate(abs(dot(n,v))),4)*.09;
    return float4(base*(.76+.31*saturate(dot(n,l))+.09*n.y)+gloss+rim*float3(.66,.9,1),1);
   }
   ENDCG
  }
 }
}
