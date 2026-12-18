// Unholy Light: solid light on a mesh particle (a blade, a halo): bright at its edges, burning away in rags. Its life
// comes from the Particle System:
//   colour and alpha: Color over Lifetime       Custom Data 1 x: Flash (a burst of light), y: Dissolve (0..1)
//   time (its drift): the particle's age         the mesh's UV/UV2: where each vertex sits on the mesh (its pattern)
//   Move on: Custom Data 2 xyz moves it (metres, world space: a blade falling out of the sky), read at its age
// The renderer sends: Position, Normal, Color, UV, UV2, Custom1.xy, AgePercent, InvStartLifetime (+ Custom2.xyz with
// Move) (the prefabs do).
// Dark: the same shape in the Shade, blended over the light. Plain HLSL: Built-in renderer and URP alike.
Shader "Unholy Light/Solid Dark"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1, 0.7, 0.26, 1)
        [HDR] _Core ("Core", Color) = (1, 0.93, 0.7, 1)
        _Intensity ("Intensity", Float) = 1.8
        _Shade ("Shade", Color) = (0.05, 0, 0.02, 1)
        _Density ("Density", Float) = 2
        _TimeOffset ("Time Offset (s)", Float) = 0
        _Noise ("Noise", 2D) = "gray" {}
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
        [Toggle] _Move ("Moves by Custom Data 2 (xyz: metres from where it was born, in world space)", Float) = 0
        [Toggle] _AlphaData ("Alpha from Custom Data 2 w (a part that flickers faster than Color over Lifetime can say; not with Turn)", Float) = 0
        [Toggle] _Turn ("Turns by Custom Data (its turn as a rotation vector, radians: Custom1 z, w and Custom2 w; then the streams: Position, Normal, Color, UV, UV2, Custom1.xyzw, AgePercent, InvStartLifetime, Custom2.xyzw, Center)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Include/ULPTurn.hlsl"
            float4 _Tint, _Core;
            float4 _Shade; float _Density;
            float _Intensity, _TimeOffset, _Fade, _FlashAdd, _DissolveAdd, _Move, _Turn, _AlphaData;
            float3 TurnBy(float3 v, float3 r)
            {
                float a = length(r);
                if (a < 1e-5) return v;
                float3 k = r / a; float c = cos(a), s = sin(a);
                return v * c + cross(k, v) * s + k * dot(k, v) * (1.0 - c);
            }
            sampler2D _Noise;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 lp : TEXCOORD0; float4 t1 : TEXCOORD1; float4 t2 : TEXCOORD2; float4 t3 : TEXCOORD3; float t4 : TEXCOORD4; };
            struct v2f { float4 pos : SV_POSITION; float3 lp : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; float4 color : COLOR; float4 life : TEXCOORD3; };
            v2f vert (appdata i)
            {
                v2f o;
                float4 p = i.vertex;
                float3 nrm = i.normal;
                // (the streams: t1 Custom1.xy, AgePercent, InvStartLifetime and t2 Custom2.xyz; turning: t1 Custom1.xyzw,
                // t2 AgePercent, InvStartLifetime, Custom2.xy, t3 Custom2.zw, Center.xy, t4 Center.z)
                float4 life = i.t1;
                float3 move = i.t2.xyz;
                if (_Turn > 0.5)
                {
                    life = float4(i.t1.xy, i.t2.xy);
                    move = float3(i.t2.zw, i.t3.x);
                    float3 r = FxToWorld(float3(i.t1.zw, i.t3.y));
                    float3 centre = float3(i.t3.zw, i.t4);
                    p.xyz = centre + TurnBy(p.xyz - centre, r);
                    nrm = TurnBy(nrm, r);
                }
                if (_Move > 0.5) p.xyz += FxToWorld(move);
                o.pos = UnityObjectToClipPos(p);
                o.lp = i.lp.xyz * float3(-1, 1, 1);  // (the pattern's x axis is Unity's -x)
                o.n = UnityObjectToWorldNormal(nrm);
                o.v = normalize(_WorldSpaceCameraPos - mul(unity_ObjectToWorld, p).xyz);
                o.color = i.color;
                if (_AlphaData > 0.5 && _Turn < 0.5) o.color.a *= max(i.t2.w, 0.0);
                o.life = life;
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
                return float4(_Shade.rgb, saturate(_Density * (saturate(a + burn) * i.color.a * _Fade) * saturate(_Intensity)));
            }
            ENDHLSL
        }
    }
}
