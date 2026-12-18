// Holy Light: solid light on a mesh particle (a blade, a halo): bright at its edges, burning away in rags. Its life
// comes from the Particle System:
//   colour and alpha: Color over Lifetime       Custom Data 1 x: Flash (a burst of light), y: Dissolve (0..1)
//   time (its drift): the particle's age         the mesh's UV/UV2: where each vertex sits on the mesh (its pattern)
//   Move on: Custom Data 2 xyz moves it (metres, world space: a blade falling out of the sky), read at its age
// The renderer sends: Position, Normal, Color, UV, UV2, Custom1.xy, AgePercent, InvStartLifetime (+ Custom2.xyz with
// Move) (the prefabs do).
// Additive. Plain HLSL: Built-in renderer and URP alike.
Shader "Holy Light/Solid"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1, 0.7, 0.26, 1)
        [HDR] _Core ("Core", Color) = (1, 0.93, 0.7, 1)
        _Intensity ("Intensity", Float) = 1.8
        _TimeOffset ("Time Offset (s)", Float) = 0
        _Noise ("Noise", 2D) = "gray" {}
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
        [Toggle] _Move ("Moves by Custom Data 2 (xyz: metres from where it was born, in world space)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Tint, _Core;
            float _Intensity, _TimeOffset, _Fade, _FlashAdd, _DissolveAdd, _Move;
            sampler2D _Noise;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 lp : TEXCOORD0; float4 life : TEXCOORD1; float3 move : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float3 lp : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; float4 color : COLOR; float4 life : TEXCOORD3; };
            v2f vert (appdata i)
            {
                v2f o;
                float4 p = i.vertex;
                if (_Move > 0.5) p.xyz += i.move;
                o.pos = UnityObjectToClipPos(p);
                o.lp = i.lp.xyz * float3(-1, 1, 1);  // (the pattern's x axis is Unity's -x)
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = normalize(_WorldSpaceCameraPos - mul(unity_ObjectToWorld, p).xyz);
                o.color = i.color;
                o.life = i.life;
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float flash = i.life.x + _FlashAdd, dissolve = max(i.life.y, _DissolveAdd);
                float now = i.life.z / max(i.life.w, 1e-4) + _TimeOffset;
                float facing = abs(dot(normalize(i.n), normalize(i.v)));
                float n = tex2D(_Noise, i.lp.xy * 1.3 + float2(0.0, -now * 0.4)).g;
                float rag = smoothstep(dissolve, dissolve + 0.2, n * 0.8 + 0.2);
                float a = (0.35 + 0.65 * pow(1.0 - facing, 2.0) + 0.3 * pow(facing, 6.0) + flash) * rag;
                float hot = pow(facing, 3.0) * 0.6 + flash;
                float burn = smoothstep(dissolve - 0.05, dissolve, n * 0.8 + 0.2) * (1.0 - rag) * step(0.001, dissolve);
                return float4(lerp(_Tint.rgb, _Core.rgb, saturate(hot + burn)) * _Intensity * i.color.rgb, saturate(a + burn) * i.color.a * _Fade);
            }
            ENDHLSL
        }
    }
}
