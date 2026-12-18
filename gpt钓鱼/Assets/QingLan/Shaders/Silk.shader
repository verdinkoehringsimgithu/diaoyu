Shader "QingLan/Silk" {
 Properties {
  _MainTex ("纹理", 2D) = "white" {}
  [HDR] _Tint ("光色", Color) = (1,1,1,1)
  _Fade ("边缘柔化", Range(0,1)) = 0
  [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("混合", Float) = 1
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Blend SrcAlpha [_Dst] Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct app {float4 pos:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct outputV {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 col:COLOR;};
   sampler2D _MainTex;
   half4 _Tint; float _Fade;
   outputV vert(app a){outputV o;o.pos=UnityObjectToClipPos(a.pos);o.uv=a.uv;o.col=a.color*_Tint;return o;}
   half4 frag(outputV i):SV_Target {
    half4 c=tex2D(_MainTex,i.uv)*i.col;
    half2 q=i.uv*2-1; c.a*=lerp(1,saturate(1-dot(q,q))*exp(-3*dot(q,q)),_Fade);
    return c;
   }
   ENDCG
  }
 }
}
