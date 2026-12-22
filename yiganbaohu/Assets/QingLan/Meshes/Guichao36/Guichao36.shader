Shader "QingLan/Guichao36"
{
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct V { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 view:TEXCOORD1; float4 pigment:COLOR0; };
   V vert(appdata_full a){
    V o;
    o.pos=UnityObjectToClipPos(a.vertex);
    o.n=UnityObjectToWorldNormal(a.normal);
    o.view=WorldSpaceViewDir(a.vertex);
    o.pigment=a.color;
    return o;
   }
   fixed4 frag(V i):SV_Target {
    float3 n=normalize(i.n),v=normalize(i.view);
    float3 l=normalize(float3(-.32,.82,-.48));
    float3 c=i.pigment.rgb;
    float metal=i.pigment.a;
    float spec=pow(saturate(dot(n,normalize(l+v))),30);
    float rim=pow(1-saturate(dot(n,v)),3);
    c=c*(.83+.34*saturate(dot(n,l))+.08*n.y)+(.10+.22*metal)*spec+rim*float3(.105,.135,.15);
    #ifndef UNITY_COLORSPACE_GAMMA
    c=GammaToLinearSpace(c);
    #endif
    return float4(c,1);
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}