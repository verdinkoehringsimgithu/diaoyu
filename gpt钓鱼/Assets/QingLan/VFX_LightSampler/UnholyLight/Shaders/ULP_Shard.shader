// Unholy Light: a shard of the Profane Shield on a mesh particle: black glass, faceted, red light burning in its cracks,
// along its edges and up from its foot. It slides up out of the ground at When, leaning in; a blow (Struck, set by the
// effect) lights it up; when it breaks (Broken, set by the effect) it is flung by Fling, tumbling by Spin, and burns
// away. Its numbers are in the shards' own axes (x mirrored here). Blended over, not added.
// The renderer must send these vertex streams, in this order: Position, Normal, Color, UV, Custom1.xy, AgePercent,
// InvStartLifetime, Center (the prefab does). Plain HLSL: Built-in renderer and URP alike.
Shader "Unholy Light/Shard"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (0.85, 0.08, 0.14, 1)
        [HDR] _Core ("Core", Color) = (1, 0.45, 0.42, 1)
        _Shade ("Shade", Color) = (0.05, 0, 0.02, 1)
        _Intensity ("Intensity", Float) = 1.6
        _Glass ("Glass", Float) = 0.92
        _Cells ("Cells", Float) = 1.6
        _Cracks ("Cracks", Float) = 1
        _Rim ("Rim", Float) = 0.08
        _Foot ("Foot", Float) = 0.12
        _Tall ("Tall (m)", Float) = 2
        _Noise ("Noise", 2D) = "gray" {}
        _Azimuth ("Azimuth (rad, x mirrored)", Float) = 0
        _Ring ("Ring radius (m)", Float) = 1.2
        _Lean ("Lean (rad)", Float) = 0.3
        _When ("When it rises (s)", Float) = 0
        _Fling ("Fling (m/s, x mirrored)", Vector) = (0, 0, 0, 0)
        _Spin ("Spin (rad/s, x mirrored)", Vector) = (0, 0, 0, 0)
        _Struck ("Struck at (s, set by the effect)", Float) = -10
        _Broken ("Broken at (s, set by the effect; less than 0: whole)", Float) = -1
        _MeshScale ("Mesh Scale (the particle's size, which only gives its bounds)", Float) = 1
        _TimeOffset ("Time Offset (s)", Float) = 0
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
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
            float4 _Tint, _Core, _Shade, _Fling, _Spin;
            float _Intensity, _Glass, _Cells, _Cracks, _Rim, _Foot, _Tall, _Azimuth, _Ring, _Lean, _When, _Struck, _Broken, _MeshScale, _TimeOffset, _Fade;
            sampler2D _Noise;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 life : TEXCOORD1; float centreZ : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float3 lp : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; float4 color : COLOR; float3 fx : TEXCOORD3; };
            float3 FxToLocal(float3 v) { float4 q = dot(_FxQuat, _FxQuat) > 1e-6 ? _FxQuat : float4(0, 0, 0, 1); q.xyz = -q.xyz; return v + 2.0 * cross(q.xyz, cross(q.xyz, v) + q.w * v); }
            float3 RotX(float3 v, float a) { float c = cos(a), s = sin(a); return float3(v.x, v.y * c - v.z * s, v.y * s + v.z * c); }
            float3 RotY(float3 v, float a) { float c = cos(a), s = sin(a); return float3(v.x * c + v.z * s, v.y, v.z * c - v.x * s); }
            float3 RotZ(float3 v, float a) { float c = cos(a), s = sin(a); return float3(v.x * c - v.y * s, v.x * s + v.y * c, v.z); }
            float Ramp(float x, float a, float b) { return saturate((x - a) / max(b - a, 1e-4)); }
            float Pulse(float x, float at, float attack, float hold, float release)
            {
                if (x < at) return 0.0;
                if (x < at + attack) return Ramp(x, at, at + attack);
                if (x < at + attack + hold) return 1.0;
                return 1.0 - Ramp(x, at + attack + hold, at + attack + hold + release);
            }
            // (a turn (x, y, z) in mirrored axes: Euler(x, -y, -z), turned z first, then x, then y)
            float3 Turn(float3 v, float3 r) { return RotY(RotX(RotZ(v, -r.z), r.x), -r.y); }
            v2f vert (appdata i)
            {
                v2f o;
                float t = i.life.x / max(i.life.y, 1e-4) + _TimeOffset;
                float3 centre = float3(i.life.z, i.life.w, i.centreZ);
                float3 m = FxToLocal(i.vertex.xyz - centre) / max(_MeshScale, 1e-4);
                float3 nm = FxToLocal(i.normal);
                float up = 1.0 - pow(1.0 - Ramp(t, _When, _When + 0.22), 3.0);
                float3 bse = float3(cos(_Azimuth), 0, sin(_Azimuth)) * _Ring;
                float3 rot = float3(0, -_Azimuth, _Lean);
                bool broken = _Broken >= 0.0 && t >= _Broken;
                if (broken)
                {
                    float dt = t - _Broken;
                    bse += _Fling.xyz * dt + float3(0, -6.0, 0) * dt * dt;
                    rot += _Spin.xyz * dt;
                }
                float3 at = bse + float3(0, -_Tall * (1.0 - up), 0);
                float3 w = float3(-at.x, at.y, at.z) + Turn(m, rot);
                float3 wp = centre + FxToWorld(w);
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1.0));
                o.lp = m * float3(-1, 1, 1);
                o.n = FxToWorld(Turn(nm, rot));
                o.v = normalize(_WorldSpaceCameraPos - wp);
                o.color = i.color;
                float flash = 0.6 * Pulse(t, 0.15, 0.04, 0.05, 0.35) + Pulse(t, _Struck, 0.02, 0.05, 0.45) + (_Broken >= 0.0 ? 0.5 * Pulse(t, _Broken, 0.02, 0.04, 0.2) : 0.0);
                float dissolve = _Broken >= 0.0 ? Ramp(t, _Broken + 0.15, _Broken + 0.8) : 0.0;
                o.fx = float3(flash, dissolve, t);
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float flash = i.fx.x, dissolve = i.fx.y, now = i.fx.z;
                float facing = abs(dot(normalize(i.n), normalize(i.v)));
                float fres = pow(1.0 - facing, 3.0);
                float3 lp = i.lp;
                float c = tex2D(_Noise, float2(lp.x + lp.z, lp.y) * _Cells * 0.35 + 0.2).r;
                float crack = 1.0 - smoothstep(0.02, 0.08, c);
                float drift = tex2D(_Noise, float2(lp.x + lp.z, lp.y) * 0.5 + float2(0.0, -now * 0.08)).g;
                float rise = _Foot * exp(-lp.y / max(_Tall, 0.01) * 4.0);
                float rag = smoothstep(dissolve, dissolve + 0.15, drift * 0.6 + c * 0.6);
                float lit = saturate(crack * _Cracks * (0.6 + 0.4 * drift) + fres * _Rim + rise * (0.5 + 0.5 * drift) + flash);
                float hot = crack * 0.3 + flash * 0.8 + rise * 0.2;
                float3 col = lerp(_Tint.rgb, _Core.rgb, saturate(hot)) * _Intensity;
                return float4(lerp(_Shade.rgb, col, lit), saturate(max(_Glass, lit)) * i.color.a * rag * _Fade);
            }
            ENDHLSL
        }
    }
}
