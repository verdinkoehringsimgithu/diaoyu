// 远景背板着色器：不受光照，直接用顶点色（线性空间）+ 随相机距离的大气透视（雾霭色）+ 场景指数雾
// 用于：远山山脊、山坡、树林、村落、宝塔、渔舟、孔明灯灯体 等程序化背景
Shader "CinematicPond/Backdrop"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _HazeColor ("Haze Color", Color) = (0.34, 0.28, 0.48, 1)
        _HazeStart ("Haze Start (m)", Float) = 22
        _HazeEnd ("Haze End (m)", Float) = 150
        _HazeMax ("Haze Max", Range(0, 1)) = 0.72
    }
    SubShader
    {
        Tags { "Queue" = "Geometry+20" "RenderType" = "Opaque" "IgnoreProjector" = "True" "ForceNoShadowCasting" = "True" }
        Cull Off
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            fixed4 _Tint;
            fixed4 _HazeColor;
            float _HazeStart;
            float _HazeEnd;
            float _HazeMax;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float viewDist : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Tint;
                o.viewDist = distance(wp, _WorldSpaceCameraPos);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // 大气透视：越远越融入暮色雾霭
                float h = saturate((i.viewDist - _HazeStart) / max(1.0, _HazeEnd - _HazeStart));
                h = h * h * (3.0 - 2.0 * h) * _HazeMax;
                fixed3 c = lerp(i.color.rgb, _HazeColor.rgb, h);
                fixed4 o = fixed4(c, 1);
                UNITY_APPLY_FOG(i.fogCoord, o);
                return fixed4(o.rgb, 1);
            }
            ENDCG
        }
    }
    FallBack Off
}
