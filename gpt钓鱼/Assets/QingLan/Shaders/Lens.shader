Shader "QingLan/Lens" {
 Properties { _MainTex ("Source", 2D)="white"{} }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex, _GlowTex;
  float4 _MainTex_TexelSize;
  float _Threshold,_Amount,_Vignette;
  float2 _Axis;
  half4 bright(v2f_img i):SV_Target {
   half3 c=tex2D(_MainTex,i.uv).rgb;return half4(max(c-_Threshold,0),1);
  }
  half4 blur(v2f_img i):SV_Target {
   float2 d=_MainTex_TexelSize.xy*_Axis;
   half3 c=tex2D(_MainTex,i.uv).rgb*.228;
   c+=(tex2D(_MainTex,i.uv-1.385*d).rgb+tex2D(_MainTex,i.uv+1.385*d).rgb)*.316;
   c+=(tex2D(_MainTex,i.uv-3.23*d).rgb+tex2D(_MainTex,i.uv+3.23*d).rgb)*.07;
   return half4(c,1);
  }
  half4 film(v2f_img i):SV_Target {
   half3 c=tex2D(_MainTex,i.uv).rgb;
   float2 q=i.uv;
   #if UNITY_UV_STARTS_AT_TOP
   if(_MainTex_TexelSize.y<0)q.y=1-q.y;
   #endif
   c+=_Amount*tex2D(_GlowTex,q).rgb;
   float2 off=q-.5;
   c*=1-_Vignette*dot(off,off);
   return half4(c,1);
  }
  ENDCG
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment bright
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment blur
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment film
   ENDCG
  }
 }
}
