// Arcane Light: Gravity Well's lens, a sphere on one mesh particle: the picture behind it is drawn in toward its middle
// (or pushed out, strength below 0), strongest half way to its edge; in its middle a black heart, rimmed in light.
// Where it is, how big, how strong, how big its heart and how bright its rim at each moment is read from the timeline
// texture (Include/ALPLanes.hlsl; rows: its place and whether it shows; its size, strength, heart and rim glow).
// Drawn before the pack's light (queue Transparent-1), over what is behind it, not added.
// The picture behind: in URP the camera's opaque texture: turn "Opaque Texture" on in the URP asset (Tools > Arcane
// Light > Welcome says how), or the lens shows grey; in the Built-in renderer a GrabPass.
Shader "Arcane Light/Warp"
{
    Properties
    {
        [HDR] _Second ("Rim colour (set by the effect: its accent)", Color) = (0.32, 0.78, 1, 1)
        _Intensity ("Rim brightness (times the recorded glow)", Float) = 1
        _Fade ("Fade (set by the effect when it lets go)", Range(0, 1)) = 1
        [NoScaleOffset] _Lanes ("Timeline (written by the forge)", 2D) = "black" {}
        _LaneSpan ("Timeline: first moment, step, samples, rows", Vector) = (0, 0.008333, 2, 4)
        _FxOffset ("The effect's origin from the particle", Vector) = (0, 0, 0, 0)
        _Loop ("Loop: from, every (s)", Vector) = (0, 0, 0, 0)
        _TimeOffset ("Born at (s)", Float) = 0
        _StrikeBuilt ("Strike as built (s)", Float) = 0
        _StrikeNow ("Strike now (set by the effect)", Float) = 0
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Include/ALPLanes.hlsl"
    float4 _Second;
    float _Intensity, _Fade;
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 t0 : TEXCOORD0; float4 t1 : TEXCOORD1; float4 t2 : TEXCOORD2; float t3 : TEXCOORD3; };
    struct v2f { float4 pos : SV_POSITION; float4 screen : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; float4 a : TEXCOORD3; };

    // (grab: the screen position of a GrabPass; else of the camera's own textures)
    v2f WarpVert (appdata i, bool grab)
    {
        v2f o;
        float t = ALPNow(i.t2.w, i.t3);
        float4 place = ALPLane(0.0, t), more = ALPLane(1.0, t);
        // (a ball: its size is all that matters of how the particle's mesh arrives)
        float3 w = ALPWorld(i.t2.xyz, place.xyz) + (i.vertex.xyz - i.t2.xyz) * more.x;
        o.pos = place.w > 0.5 ? mul(UNITY_MATRIX_VP, float4(w, 1.0)) : ALP_NOWHERE;
        float3 vp = mul(UNITY_MATRIX_V, float4(w, 1.0)).xyz;
        o.n = mul((float3x3)UNITY_MATRIX_V, i.normal);
        o.v = -vp;
        // (which way the picture's v runs for the camera's up: Unity turns the projection or the picture over on
        // some platforms and when it draws into a texture, and the two screen positions answer differently)
        float turned = UNITY_MATRIX_P._m11 < 0.0 ? -1.0 : 1.0;
        float up;
        if (grab)
        {
            o.screen = ComputeGrabScreenPos(o.pos);
            #if UNITY_UV_STARTS_AT_TOP
            up = -turned;
            #else
            up = turned;
            #endif
        }
        else
        {
            o.screen = ComputeScreenPos(o.pos);
            up = turned * _ProjectionParams.x;
        }
        o.a = float4(more.y, more.z, more.w, up);      // strength, heart, rim glow, the picture's up
        return o;
    }

    // Where the picture behind is read: drawn in toward the lens's middle, strongest half way to its edge.
    float2 WarpUv (v2f i)
    {
        float3 n = normalize(i.n);
        float facing = saturate(dot(n, normalize(i.v)));
        float2 off = float2(n.x, n.y * i.a.w) * facing * sqrt(max(1.0 - facing * facing, 0.0)) * i.a.x * _Fade;
        return i.screen.xy / i.screen.w + off;
    }

    // The lens's colour from the picture behind it (col, read at WarpUv): the black heart and its rim of light.
    float4 WarpShade (v2f i, float3 col)
    {
        float d = dot(normalize(i.n), normalize(i.v));
        // (the side facing away is not drawn, whichever way the sphere's triangles wind)
        if (d < 0.0) discard;
        float facing = saturate(d);
        float hole = i.a.y * _Fade;
        float edge = 1.0 - 0.15 * hole;
        float on = step(0.001, hole);
        float inside = smoothstep(edge - 0.004, edge + 0.004, facing) * on;
        col *= 1.0 - inside * 0.97;
        // (squares written out: pow of a number below 0 is nothing in HLSL)
        float e1 = (facing - edge) / 0.012, e2 = (facing - edge) / 0.05;
        float ring = exp(-e1 * e1) * on + exp(-e2 * e2) * on * 0.25;
        col += _Second.rgb * ring * i.a.z * _Intensity;
        return float4(col, 1.0);
    }
    ENDCG

    // URP: the camera's opaque texture
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-1" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend Off
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            sampler2D _CameraOpaqueTexture;
            v2f vert (appdata i) { return WarpVert(i, false); }
            float4 frag (v2f i) : SV_Target { return WarpShade(i, tex2D(_CameraOpaqueTexture, WarpUv(i)).rgb); }
            ENDCG
        }
    }
    // Built-in: what is on the screen when the lens is drawn
    SubShader
    {
        Tags { "Queue" = "Transparent-1" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        GrabPass { "_ArcaneLightBehind" }
        Blend Off
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            sampler2D _ArcaneLightBehind;
            v2f vert (appdata i) { return WarpVert(i, true); }
            float4 frag (v2f i) : SV_Target { return WarpShade(i, tex2D(_ArcaneLightBehind, WarpUv(i)).rgb); }
            ENDCG
        }
    }
}
