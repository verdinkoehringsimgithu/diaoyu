// Shared by the two passes of Nature's Light/Rock: a lit mesh particle (slabs of ground, thrown stones) that can move
// and turn by its Custom Data as the Solid shader's parts do.
#ifndef NLP_ROCK
#define NLP_ROCK
#include "UnityCG.cginc"
#include "NLPLanes.hlsl"
float4 _RockColour, _Tint;
float _Move, _Turn, _Fade, _Fold, _Intensity;
struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 lp : TEXCOORD0; float4 t1 : TEXCOORD1; float4 t2 : TEXCOORD2; float4 t3 : TEXCOORD3; float t4 : TEXCOORD4; };
struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float4 color : COLOR; float3 wp : TEXCOORD1; };
float3 RockTurn(float3 v, float3 r)
{
    float a = length(r);
    if (a < 1e-5) return v;
    float3 k = r / a; float c = cos(a), s = sin(a);
    return v * c + cross(k, v) * s + k * dot(k, v) * (1.0 - c);
}
v2f RockVert(appdata i)
{
    v2f o;
    float4 p = i.vertex;
    float3 nrm = i.normal;
    // (the streams as Solid's: moving, t2 Custom2.xyz; turning, t1 Custom1.xyzw, t2 AgePercent, InvStartLifetime,
    // Custom2.xy, t3 Custom2.zw, Center.xy, t4 Center.z)
    float3 move = i.t2.xyz;
    if (_Turn > 0.5)
    {
        move = float3(i.t2.zw, i.t3.x);
        float3 r = FxToWorld(float3(i.t1.zw, i.t3.y));
        float3 centre = float3(i.t3.zw, i.t4);
        p.xyz = centre + RockTurn(p.xyz - centre, r);
        nrm = RockTurn(nrm, r);
    }
    if (_Move > 0.5) p.xyz += FxToWorld(move);
    if (_Fold > 0.5)
    {
        // (many stones on one mesh particle, UV2.x which one: where each is, how it is turned and its size at this
        // moment from the timeline texture, three rows a stone (Include/NLPLanes.hlsl; the streams then: Position,
        // Normal, Color, UV, UV2, UV3, UV4, Center, AgePercent, InvStartLifetime). The mesh arrives turned as the
        // effect stands: back into the stone's own space first)
        float now = NLPNow(i.t2.w, i.t3.x);
        float row = i.lp.z * 3.0;
        float4 place = NLPLane(row, now), turn = NLPLane(row + 1.0, now), size = NLPLane(row + 2.0, now);
        float3 own = FxFromWorld(i.vertex.xyz - i.t2.xyz) * size.xyz * step(0.5, place.w);
        p.xyz = NLPWorld(i.t2.xyz, place.xyz + QuatTurn(turn, own));
        nrm = FxToWorld(QuatTurn(turn, FxFromWorld(i.normal)));
    }
    o.pos = UnityObjectToClipPos(p);
    o.n = UnityObjectToWorldNormal(nrm);
    o.wp = mul(unity_ObjectToWorld, p).xyz;
    o.color = i.color;
    return o;
}
// (two-sided: a thin slab seen from below is lit as its upper face)
float3 RockNormal(v2f i)
{
    float3 n = normalize(i.n);
    return dot(n, _WorldSpaceCameraPos - i.wp) < 0.0 ? -n : n;
}
// (what it glows by itself: the effect's tint times Glow, a chip of stone lit from within by the spell)
float3 RockGlow() { return _Tint.rgb * _Intensity; }
float3 RockAlbedo(v2f i) { return _RockColour.rgb * i.color.rgb; }
float4 RockShade(v2f i, float3 lightDir, float3 lightCol)
{
    float3 n = RockNormal(i);
    float3 ambient = ShadeSH9(float4(n, 1.0));
    float3 c = RockAlbedo(i) * (ambient + saturate(dot(n, lightDir)) * lightCol);
    return float4(c, 1.0);
}
#endif
