Shader "QingLan/MoonCraft" {
 Properties {
  _MainTex ("纹理", 2D) = "white" {}
  _Tint ("染色", Color) = (1,1,1,1)
  _Smooth ("光滑度", Range(0,1)) = .36
  _Metal ("金属度", Range(0,1)) = .13
  [HDR] _Emission ("自发光", Color) = (0,0,0,1)
  _Edge ("蓝色轮廓光", Range(0,1)) = .18
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Cull Off
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows addshadow
  #pragma target 3.0
  sampler2D _MainTex;
  half4 _Tint, _Emission;
  half _Smooth, _Metal, _Edge;
  struct Input { float2 uv_MainTex; float4 color : COLOR; float3 viewDir; };
  void surf(Input IN, inout SurfaceOutputStandard o) {
   half3 baseCol=IN.color.rgb;
   #ifndef UNITY_COLORSPACE_GAMMA
    baseCol=GammaToLinearSpace(baseCol);
   #endif
   fixed4 texSample=tex2D(_MainTex, IN.uv_MainTex);
   clip(texSample.a - 0.2);
   o.Albedo=texSample.rgb * baseCol * _Tint.rgb;
   o.Smoothness=_Smooth; o.Metallic=_Metal;
   half rim=1-saturate(dot(normalize(IN.viewDir),float3(0,0,1)));
   o.Emission=_Emission.rgb+half3(.17,.58,1)*_Edge*rim*rim+o.Albedo*.085;
   o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
