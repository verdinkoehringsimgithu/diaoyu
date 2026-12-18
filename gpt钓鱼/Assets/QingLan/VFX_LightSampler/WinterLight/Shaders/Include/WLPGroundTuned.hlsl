// The noise texture is read through WLP_NOISE, so the same code runs in the plain shaders and in Shader Graph
// The tuned twin of WLPGround.hlsl (the ground circle settings in its #ifdef HG_TUNED blocks; the shaders that
// include it define HG_TUNED). WLPGround.hlsl itself is as shipped.
#ifndef WLP_NOISE
#define WLP_NOISE(uv) tex2D(noise, uv)
#endif
#ifndef GLSL_MOD_DEFINED
#define GLSL_MOD_DEFINED
float glsl_mod(float x, float y) { return x - y * floor(x / y); }
float2 glsl_mod(float2 x, float2 y) { return x - y * floor(x / y); }
#endif
// What the player's abilities do to the ground, in one quad: the flash of a hit frame, the ring that
// runs out to exactly its radius, the scar that stays (burnt, frosted, stained, scored: by theme),
// the thin mark of something about to land, and what ground that STAYS has become (burning, a
// slick, frozen, snowed under, written on, sinking, fouled).
// One material for all of them; what differs is per instance, and they age by the clock ("now"),
// so one is a node and nothing else, nothing is done for it per frame, and every one of them in a
// level is drawn in one go (the renderer puts what shares a mesh and a material into one draw:
// thirty grounds are one draw call, whatever each is).
// Premultiplied: light is added, what lies on the floor covers. It lies under the marks of
// anything hostile (render priority 1; marks are 3 and 4), so nothing of the player's hides a warning.
// Local space: x across, y along the node's forward (+Z), in metres from the middle of the quad.
//   mode 0 blast   flash, ring, scar
//        1 nova    a ring running out, a thin trace of where it went
//        2 inward  a ring closing on the middle
//        3 line    a front running from the near end to the far one, a scar behind it ("extra": its width)
//        4 swirl   held: streaks turning about the middle and drawn in (a whirl's or a well's floor)
//        5 gather  something is coming down here: a ring closing to the radius, the floor darkening
//        6 aura    held: a thin ring that turns slowly under whoever wears it
//        7 mark    something of the player's will land here when its time is up: a hairline at its
//                  reach (a part of a ring with "arc", a ring with a hole with "extra"), a front
//                  that fills it as the time runs, a ring closing on it from outside. Thin, and
//                  nothing in it: plainly not a thing that stays
//        8 mark, a line   the same along a bar ("extra": its width)
// Ground that stays (shape: radius, mode, variant, seed; style: when it last beat, the way its
// wind blows in radians, when its count began, how long it counts):
//       10 worked   the theme's own pattern, quiet (scored, arcing, a rift ...): "variant" picks it
//       11 burning  char, the heat showing through its cracks, embers
//       12 slick    a pool that lies and shines and harms nobody. variant 0 oil, 1 water, 2 blood
//       13 frost    a sheet of ice, cracked, rimed at its edge
//       14 snow     drifts with no edge to speak of, and snow racing over them down the wind
//       15 rune     written ground. variant 0 a band of runes turning about two squares (a circle
//                   to stand in), 1 a seal with chains drawn tight (it holds), 2 a dial (it counts),
//                   3 a reticle (a killing ground)
//       16 mire     wet earth drawn round and down into its middle
//       17 fouled   black sludge in scales, the venom showing only at their lips
//       18 fume     what a cloud lies on: its reach and little more (low quality: the cloud itself, flat)
//       19 churn    what a great cloud that turns lies on: arms drawn round, a dark heart
//       20 rim      the edge of its reach and nothing in it (under a whirl, a well, a dome)
//       21 strewn   small sharp things lying all over it, each with a glint (caltrops)
//       22 hallowed rays of light turning about the middle, a ring of light, motes rising

// The body of the one ground material (WLP_Ground.shader; WLP_GroundTuned.shader with HG_TUNED defined, the
// material of the grounds whose ground circle settings are not the original look). See WLP_Ground.shader for what it draws.


#ifdef HG_TUNED
// The game's ground circle settings (only in WLP_GroundTuned, the material of the grounds whose settings are not as
// shipped; WLP_Ground draws the rest as it always did): x opacity, all of it; y edge fade, how much the fill fades toward
// its edge (the rim is not touched); z rim, how much of the circle itself shows: the line at the reach and the glow
// leaning in from it, the ring a blast or nova runs out or an inward ring closes, a scar's torn edge.
#endif

// (premultiplied "over": cl at al laid on what is there)
void lay(inout float3 c, inout float a, float3 cl, float al) {
	al = clamp(al, 0.0, 1.0);
	c = cl * al + c * (1.0 - al);
	a = al + a * (1.0 - al);
}

float seg(float2 q, float2 a, float2 b) {
	float2 pa = q - a;
	float2 ba = b - a;
	return length(pa - ba * clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0));
}

// A rune in a cell (q: -1..1 across, -1..1 up): a stave and the strokes off it, by the dice "k".
float rune(float2 q, float k) {
	float4 h = frac(sin(float4(k * 12.9898, k * 78.233, k * 37.719, k * 93.989)) * 43758.5453);
	float d = seg(q, float2(0.0, -0.8), float2(0.0, 0.8));
	float2 a1 = float2(0.0, lerp(-0.6, 0.6, h.x));
	float2 b1 = float2(h.y < 0.5 ? -0.55 : 0.55, clamp(a1.y + lerp(-0.7, 0.7, h.z), -0.8, 0.8));
	d = min(d, seg(q, a1, b1));
	float2 a2 = float2(0.0, lerp(0.7, -0.7, h.z));
	float2 b2 = float2(h.w < 0.5 ? 0.55 : -0.55, clamp(a2.y + lerp(-0.6, 0.6, h.x), -0.8, 0.8));
	d = min(d, seg(q, a2, b2));
	if (h.w > 0.35) {
		d = min(d, seg(q, b1, float2(b1.x, clamp(b1.y + (h.y - 0.5) * 1.1, -0.8, 0.8))));
	}
	if (h.x > 0.55) {
		float y = h.z < 0.5 ? -0.8 : 0.8;
		d = min(d, seg(q, float2(-0.4, y), float2(0.4, y)));
	}
	return d;
}

// The outline of a square of half-width "s", turned by "turn": metres from its line.
float square(float2 p, float s, float turn) {
	float cs = cos(turn);
	float sn = sin(turn);
	float2 q = float2(p.x * cs - p.y * sn, p.x * sn + p.y * cs);
	return abs(max(abs(q.x), abs(q.y)) - s);
}

// What the theme leaves on the floor: x how dark the stain, y how bright its lines, z how the
// lines cool (1 gone in a second, 0 they stay), w which lines (0 cells, 1 ridges, 2 grain).
float4 scar_of(int th) {
	if (th == 0) return float4(0.75, 1.0, 0.8, 0.0);      // fire: char, embers in the cracks
	if (th == 1) return float4(0.25, 0.75, 0.0, 0.0);     // cold: rime, ice along the cracks
	if (th == 2) return float4(0.5, 0.6, 1.0, 0.0);       // lightning: burnt, the cracks alight a moment
	if (th == 3) return float4(0.9, 0.8, 0.2, 1.0);       // void: a black stain, seams in it
	if (th == 4) return float4(0.2, 0.0, 0.0, 1.0);       // steel: a shadow of where it struck, no more
	if (th == 5) return float4(0.55, 0.0, 0.0, 0.0);      // stone: broken ground
	if (th == 6) return float4(0.85, 0.35, 0.0, 2.0);     // blood: a pool
	if (th == 7) return float4(0.7, 0.7, 0.3, 2.0);       // venom: a stain that bubbles
	if (th == 8) return float4(0.15, 0.0, 1.0, 1.0);      // wind: swept
	if (th == 9) return float4(0.35, 0.4, 0.0, 2.0);      // bone: dust and splinters
	if (th == 10) return float4(0.3, 0.0, 0.0, 1.0);      // hunt: scuffed
	if (th == 12) return float4(0.03, 0.35, 1.0, 2.0);    // holy: no stain, a few glints that go out at once
	return float4(0.5, 0.7, 0.5, 0.0);                    // (element 11): a figure burnt in, its lines alight a while
}

void HGGroundFrag(float2 UV, out float3 ALBEDO, out float WLPHA) {
	ALBEDO = (float3)0;
	WLPHA = 0.0;
	float mode = shape.y;
	float radius = shape.x;
	float seed = shape.w;
	int th = ((int)(style.x + 0.5));
	float weight = style.y;
	float age = now - clock.x;
	float life = max(clock.y, 0.001);
	float own = c_body.a;
	// (a heavy blast's quad is wider than its radius: its shock runs on past its edge, "extra" radii out)
	float outrun = mode < 0.5 ? max(style.w, 1.0) : 1.0;
	bool bar = (mode > 2.5 && mode < 3.5) || (mode > 7.5 && mode < 8.5);
	float2 size = bar ? float2(style.w + 0.6, radius + 0.6) : ((mode > 4.5 && mode < 5.5) || (mode > 6.5 && mode < 7.5) ? ((float2)(radius * 3.4)) : (mode > 9.5 ? ((float2)(radius * 2.0 + 0.8)) : ((float2)(radius * 2.0 * outrun + 0.6))));
	float2 p = (UV - 0.5) * size;
	float r = length(p);
	float ang = atan2(p.x, p.y);
	float half_arc = radians(shape.z) * 0.5;
	float in_arc = shape.z >= 359.0 ? 1.0 : 1.0 - smoothstep(half_arc - 0.06, half_arc, abs(ang));
	float4 n = ((float4)(0.5));
	float4 n2 = ((float4)(0.5));
#ifdef HG_TUNED
	// what the fill keeps: 1 - edge_fade * reach^2, reach 0 in the middle, 1 at the reach (a bar: across or along it)
	float reach_ = clamp(bar ? max(abs(p.x) / max(style.w * 0.5, 0.001), abs(p.y) / max(radius * 0.5, 0.001)) : r / max(radius, 0.001), 0.0, 1.0);
	float fk = 1.0 - circle.y * reach_ * reach_;
	float norim = 1.0 - circle.z;
#endif
	if (mode < 6.5) {
		n = WLP_NOISE(p * 0.085 + float2(seed, seed * 1.7));
	}
	if (detail > 0.5 && mode < 3.5) {
		// (the lines are read a little off where they lie, by the clouds: straight cells look like wire)
		n2 = WLP_NOISE((p + (n.gb - 0.5) * 1.3) * 0.21 + float2(seed * 3.1, seed));
	}
	float3 add = ((float3)(0.0));
	float3 over = ((float3)(0.0));
	float cover = 0.0;
	float gone = smoothstep(0.0, 0.5, life - age) * step(0.0, age);
	if (mode < 2.5) {
		bool inward = mode > 1.5;
		float run = max(style.z, 0.05);
		float tr = clamp(age / run, 0.0, 1.0);
		float front = inward ? radius * pow(1.0 - tr, 1.6) : radius * (1.0 - pow(1.0 - tr, 2.6));
		// (a ring's reach is its radius whatever it weighs; a light one is thinner and dimmer, a heavy one stouter)
		float heft = mode < 0.5 ? 1.0 : clamp(0.3 + 0.7 * weight, 0.35, 1.5);
		float band = (0.035 * radius + 0.07) * (mode < 0.5 ? 1.0 : clamp(0.5 + 0.5 * weight, 0.6, 1.4));
		float torn = 0.5 + 0.8 * n.g;
		float lead = 1.0 - smoothstep(0.0, band * 0.55, abs(r - front));
		float body = (1.0 - smoothstep(0.0, band * 2.2, abs(r - front))) * torn;
		float wake = inward ? 0.0 : smoothstep(front - band * 9.0, front, r) * (1.0 - step(front, r)) * torn;
#ifdef HG_TUNED
		// (the light behind a ring is fill; with no rim it goes out as it nears the reach, or it draws the circle there)
		wake *= fk * (1.0 - norim * smoothstep(0.55, 1.0, r / max(radius, 0.001)));
#endif
		float ring_fade = (inward ? smoothstep(0.0, 0.2, tr) * (1.0 - smoothstep(0.85, 1.0, tr)) : pow(1.0 - tr, 1.3)) * heft;
		// a shadow runs ahead of the bright edge: on pale ground that is what is seen
		float shadow = (1.0 - smoothstep(0.0, band * 2.6, abs(r - front - (inward ? -band : band) * 1.6))) * 0.42 * ring_fade;
		float ring = max(lead, body * 0.55) * ring_fade;
		// (the player's own BURST runs no ring out along the floor and has no drawn edge: marks, above.
		// Its flash and its scar are the burst's; a ring at its reach is a mark. A ring that is the
		// whole of an ability, modes 1 and 2, is that ability's to answer for.)
		float keep = mode < 0.5 ? lerp(1.0, marks, own) : 1.0;
#ifdef HG_TUNED
		ring *= keep * circle.z;
		shadow *= keep * circle.z;
#else
		ring *= keep;
		shadow *= keep;
#endif
		wake *= keep;
		add += (lerp(c_body.rgb, c_core.rgb, lead * 0.7) * ring * (1.0 - 0.3 * own) + c_accent.rgb * wake * 0.35 * ring_fade) * in_arc;
		over += c_dark.rgb * shadow * in_arc;
		cover += shadow * in_arc;
		// on pale ground the ring itself is drawn in the theme's own colour, darkened: light is nothing there
		float inked = ring * pale * 0.75 * in_arc * (1.0 - cover);
		over += lerp(c_dark.rgb, c_body.rgb, 0.45) * inked;
		cover += inked;
		if (mode < 0.5) {
			// the hit frame: the whole of it lit to exactly its edge, most of it gone in a tenth of a second
			float edge_w = lerp(0.12, radius * 0.5, (1.0 - marks) * own);      // (lit to a hard edge, the flash was a disc)
			float inside = 1.0 - smoothstep(radius - edge_w, radius, r);
			float flash = exp(-age * 16.0) * inside * (0.35 + 0.65 * (1.0 - r / radius)) / (1.0 + radius * 0.2);
#ifdef HG_TUNED
			flash *= fk;
#endif
			add += lerp(c_body.rgb, c_core.rgb, 0.6) * flash * (0.9 - 0.4 * own) * weight * in_arc * (0.2 + 0.8 * c_core.a);
			// what does not shine (stone, bone) has no flash to speak of: its hard frame is its own
			// stuff thrown flat out over the floor from the middle, pale spokes of it, for a tenth of a second
			float dull = 1.0 - smoothstep(0.1, 0.45, c_core.a);
			float spoke = WLP_NOISE(float2(ang * 0.6366 + seed, 0.37 + seed * 0.1)).a;
			float thrown_ = smoothstep(0.5, 0.85, spoke) * smoothstep(radius * 0.08, radius * 0.3, r) * (1.0 - smoothstep(radius * 0.55, radius * (0.75 + 0.25 * tr), r)) * exp(-age * 8.0) * dull * in_arc;
#ifdef HG_TUNED
			thrown_ *= fk;
#endif
			over += c_body.rgb * thrown_ * 0.8;
			cover += thrown_ * 0.8;
		}
		if (outrun > 1.05) {
			// the shock of a heavy one outruns it: a thin torn ring of dust racing on past its edge
			// and dying out. It is dull and it is gone in a third of a second: the lit floor and the
			// scar say where the harm was, this says how hard
			float ts = clamp(age / (run * 1.7), 0.0, 1.0);
			float rs = radius * lerp(0.55, outrun, 1.0 - pow(1.0 - ts, 2.4));
			float live = (1.0 - ts) * (1.0 - ts) * step(0.0, age);
			float shock = (1.0 - smoothstep(0.0, band * 1.2, abs(r - rs))) * live * (0.4 + 1.0 * n.g);
			float drag = (1.0 - smoothstep(0.0, band * 7.0, rs - r)) * step(r, rs) * live * n.g;
			// (the player's own burst runs no ring out along the floor: marks, above. Its flash and its scar are the burst's; a ring at its reach is a mark.)
			float ringed = lerp(1.0, marks, own);
			shock *= ringed;
			drag *= ringed;
#ifdef HG_TUNED
			shock *= circle.z;
			drag *= fk;
#endif
			add += lerp(c_body.rgb, float3(0.62, 0.57, 0.5), 0.55) * (shock * 0.55 + drag * 0.14);
			float dim = shock * 0.3 * (1.0 - cover);
			over += c_dark.rgb * dim;
			cover += dim;
		}
		// what stays: a stain with a ragged edge, and its lines
		float4 sc = scar_of(th);
		float reach = radius * (mode < 0.5 ? 0.62 + 0.36 * n.g : 1.0);
		float stain_in = mode < 0.5 ? 1.0 - smoothstep(reach * 0.55, reach, r) : (1.0 - smoothstep(0.0, band * 3.0, abs(r - radius * 0.97))) * 0.5;
#ifdef HG_TUNED
		// (a blast's stain is fill; the thin trace a ring leaves at its reach is the circle)
		stain_in *= mode < 0.5 ? fk : circle.z;
#endif
		float appear = mode < 0.5 ? smoothstep(0.02, 0.12, age) : smoothstep(run * 0.6, run, age);
		float stain = stain_in * (0.55 + 0.6 * n2.g) * sc.x * appear * gone * in_arc * (inward ? 0.0 : 1.0) * min(heft, 1.0);
		if (mode < 0.5) {
			// its scar has an edge: a torn line where it reached, for as long as the scar lies
			// (the stain itself thins out toward its rim, and read a third smaller than the burst was)
			float brink = (1.0 - smoothstep(0.0, band * 1.4, abs(r - radius + band))) * smoothstep(0.25, 0.6, n.g + n2.g * 0.4) * appear * gone * in_arc * lerp(1.0, marks, own);
#ifdef HG_TUNED
			brink *= circle.z;
#endif
			stain = max(stain, brink * 0.55 * max(sc.x, 0.35));
			stain_in = max(stain_in, brink * 0.6);
		}
		float lines = 0.0;
		if (sc.w < 0.5) {
			lines = (1.0 - smoothstep(0.012, 0.06, n2.r)) * (0.45 + 0.9 * n.g);
		} else if (sc.w < 1.5) {
			lines = smoothstep(0.62, 0.8, n2.a) * (1.0 - smoothstep(0.8, 0.95, n2.a));
		} else {
			lines = smoothstep(0.72, 0.85, n2.b);
		}
		lines *= stain_in * appear * gone * in_arc * sc.y * (mode < 0.5 ? 1.0 : 0.6) * (inward ? 0.0 : 1.0);
		float cool = lerp(1.0, exp(-age * 2.2), sc.z);
		float flick = 0.8 + 0.2 * sin(now * 9.0 + n.b * 30.0);
		cover += stain * 0.8 * (1.0 - cover);
		over += c_dark.rgb * stain * 0.8;
		if (th == 1 || th == 9) {
			// frost and bone dust are pale things: they lie ON the stain
			float frost = lines * 0.75 + stain_in * appear * gone * in_arc * n.b * 0.25 * step(mode, 0.5);
			over = lerp(over, lerp(c_body.rgb, c_core.rgb, 0.6) * frost, frost);
			cover = max(cover, frost * 0.9);
		} else {
			add += lerp(c_accent.rgb, c_body.rgb, cool) * lines * cool * flick * 1.1;
		}
	} else if (mode < 3.5) {
		// ---- a line: the front runs out along it, a scar behind
		float len = radius;
		float half_w = style.w * 0.5;
		float y = p.y + len * 0.5;                      // 0 at the near end
		float run = max(style.z, 0.05);
		float front = len * clamp(age / run, 0.0, 1.0);
		float inside = (1.0 - smoothstep(half_w - 0.1, half_w, abs(p.x))) * step(0.0, y) * (1.0 - smoothstep(len - 0.1, len, y));
		float lead = (1.0 - smoothstep(0.0, 0.5, abs(y - front + 0.25 * (p.x * p.x) / max(half_w * half_w, 0.01)))) * inside * (1.0 - 0.6 * abs(p.x) / max(half_w, 0.01)) * step(age, run + 0.12);
		float wake = smoothstep(front - 3.0, front, y) * step(y, front) * inside * exp(-max(age - run, 0.0) * 6.0);
		float4 sc = scar_of(th);
		// what it leaves is torn at its sides and its ends (the front itself is as wide as it harms)
		float rag = (n.g - 0.5) * half_w * 1.1;
		float torn = (1.0 - smoothstep(half_w * 0.45, half_w, abs(p.x) + rag)) * smoothstep(0.0, 0.5, y + rag) * (1.0 - smoothstep(len - 0.6, len, y + rag));
		float behind = step(y, front) * torn * gone;
		float stain = behind * (0.5 + 0.6 * n2.g) * sc.x;
		float lines = (sc.w < 0.5 ? (1.0 - smoothstep(0.012, 0.06, n2.r)) * (0.45 + 0.9 * n.g) : (sc.w < 1.5 ? smoothstep(0.62, 0.8, n2.a) * (1.0 - smoothstep(0.8, 0.95, n2.a)) : smoothstep(0.72, 0.85, n2.b))) * behind * sc.y;
		float cool = lerp(1.0, exp(-max(age - y / len * run, 0.0) * 2.2), sc.z);
		cover = stain * 0.8;
		over = c_dark.rgb * cover;
		// (what does not shine runs along the ground as a thing, not as a lit strip, so a fissure reads as a crack)
		float shine = smoothstep(0.1, 0.45, c_core.a);
		add = (lerp(c_body.rgb, c_core.rgb, 0.6) * lead * (1.0 - 0.3 * own) + c_body.rgb * wake * 0.4) * lerp(0.22, 1.0, shine) + lerp(c_accent.rgb, c_body.rgb, cool) * lines * cool;
		if (shape.z < 1.5) {
			// ---- a drift: what a front that rolls leaves behind it. No ruled line anywhere: its
			// sides and its end wander, and its front is under the crest that leaves it
			float rag2 = (n.g - 0.5) * half_w * 1.5 + (n2.g - 0.5) * 0.7;
			float lain = (1.0 - smoothstep(half_w * 0.35, half_w * 0.95, abs(p.x) + rag2)) * smoothstep(-0.3, 0.9, y + rag2) * (1.0 - smoothstep(front - 1.4, front + 0.2, y + rag2 * 0.6)) * gone;
			bool pale_stuff = th == 1 || th == 9;
			cover = lain * (pale_stuff ? 0.4 : 0.5) * (0.55 + 0.7 * n2.g);
			over = (pale_stuff ? lerp(c_body.rgb, c_core.rgb, 0.6) * lerp(0.8, 0.3, pale) : c_dark.rgb * 1.2 + c_accent.rgb * 0.1) * cover;
			add = ((float3)(0.0));
		} else if (th == 5) {
			// ---- earth: the ground opens along it: a jagged crack, dark, one lip of it lit
			float wander = (n.g - 0.5) * 1.1 + (n2.a - 0.5) * 0.35;
			float off = p.x + wander * min(half_w, 0.9);
			float open_ = (0.05 + 0.09 * n2.g) * (0.6 + 0.4 * min(half_w, 1.4));
			float gap = (1.0 - smoothstep(open_ * 0.6, open_, abs(off))) * step(y, front) * step(0.0, y) * (1.0 - smoothstep(radius - 0.5, radius, y)) * gone;
			float lip = (1.0 - smoothstep(0.0, 0.05, abs(off - open_ * 1.1))) * step(y, front) * step(0.0, y) * gone * (0.4 + 0.6 * exp(-max(age - y / radius * run, 0.0) * 1.5));
			over = lerp(over, float3(0.012, 0.01, 0.008), gap);
			cover = max(cover, gap * 0.95);
			add += lerp(c_body.rgb, c_core.rgb, 0.5) * lip * 0.55 * (1.0 - gap);
		}
#ifdef HG_TUNED
		over *= fk;
		cover *= fk;
		add *= fk;
#endif
	} else if (mode < 4.5) {
		// ---- a whirl's floor: streaks drawn round and in, thickest at its edge, the middle left dark
		float inside = 1.0 - smoothstep(radius - 0.15, radius, r);
		float rn = max(r / radius, 0.03);
		// along one arm of a spiral this is the same: the streaks lie along the arms, and run in along them
		float arm = ang / 6.28318 + log(rn) * 0.45 * style.w;
		float streaks = 0.5;
		streaks = WLP_NOISE(float2(arm * 3.0 + now * 0.1 * style.w + seed, log(rn) * 0.2 + now * 0.14)).a;
		float bands = smoothstep(0.55, 0.82, streaks) * smoothstep(0.1, 0.45, rn) * (0.35 + 0.65 * rn);
		// (what does not shine, air or stone, draws its arms in dust: dark, so they do not read as a pale disc)
		float shine = smoothstep(0.1, 0.5, c_core.a);
		float rim = (1.0 - smoothstep(0.0, 0.1, abs(r - radius + 0.1))) * 0.6 * shine;
#ifdef HG_TUNED
		rim *= circle.z;
#endif
		float hush = (1.0 - smoothstep(0.0, radius * 0.5, r)) * 0.5;
		float lit = smoothstep(0.0, 0.3, age) * gone;
		// (on pale ground its streaks are drawn dark and stout, or they vanish on snow)
		cover = clamp((bands * lerp(0.7, 0.25 + 0.75 * pale, shine) + hush * (1.0 + 0.5 * pale)) * inside * lit * lerp(c_dark.a, 1.0, pale), 0.0, 0.85);
		over = c_dark.rgb * lerp(0.3, 1.0, shine) * cover;
#ifdef HG_TUNED
		cover *= fk;
		over *= fk;
		add = (c_body.rgb * bands * lerp(0.03, 0.3, shine) * fk + lerp(c_body.rgb, c_core.rgb, 0.4) * rim * 0.4) * inside * lit * (1.0 - 0.35 * own);
#else
		add = (c_body.rgb * bands * lerp(0.03, 0.3, shine) + lerp(c_body.rgb, c_core.rgb, 0.4) * rim * 0.4) * inside * lit * (1.0 - 0.35 * own);
#endif
	} else if (mode < 5.5) {
		// ---- something is coming down: a ring closes to where it will reach, the floor under it darkens
		float tr = clamp(age / life, 0.0, 1.0);
		float ring_r = radius * lerp(1.6, 1.0, tr * tr);
		float ring = (1.0 - smoothstep(0.0, 0.06 + 0.03 * radius * (1.0 - tr), abs(r - ring_r))) * (0.35 + 0.65 * tr);
		float edge = (1.0 - smoothstep(0.0, 0.05, abs(r - radius))) * 0.5;
		float inside = 1.0 - smoothstep(radius - 0.1, radius, r);
		float lit = smoothstep(0.0, 0.1, age) * step(age, life);
		cover = inside * (0.14 + 0.26 * tr) * lit;
		over = c_dark.rgb * cover;
#ifdef HG_TUNED
		cover *= fk;
		over *= fk;
		add = (c_body.rgb * (ring + edge) * 0.6 * circle.z + c_accent.rgb * inside * tr * tr * 0.07 * (0.6 + 0.8 * n.g) * fk) * lit;
#else
		add = (c_body.rgb * (ring + edge) * 0.6 + c_accent.rgb * inside * tr * tr * 0.07 * (0.6 + 0.8 * n.g)) * lit;
#endif
	} else if (mode < 6.5) {
		// ---- an aura: a thin ring with marks on it, turning slowly; a second, fainter, the other way
		float turn_ = ang + now * 0.7;
		float ring = 1.0 - smoothstep(0.015, 0.05, abs(r - radius * 0.92));
		float ticks = (1.0 - smoothstep(0.0, 0.1, abs(r - radius * 0.8))) * smoothstep(0.75, 0.9, sin(turn_ * 8.0));
		float inner = (1.0 - smoothstep(0.01, 0.035, abs(r - radius * 0.62))) * (0.5 + 0.5 * sin((ang - now * 1.1) * 3.0)) * 0.6;
		float wash = (1.0 - smoothstep(radius * 0.3, radius, r)) * 0.1 * (0.6 + 0.8 * n.g);
		float lit = smoothstep(0.0, 0.3, age) * gone;
		cover = (1.0 - smoothstep(radius * 0.6, radius, r)) * 0.14 * lit;
		over = c_dark.rgb * cover;
#ifdef HG_TUNED
		cover *= fk;
		over *= fk;
		add = (lerp(c_body.rgb, c_core.rgb, 0.5) * (ring * 0.8 + ticks * 0.5) * circle.z + c_body.rgb * (inner + wash) * fk) * lit * (0.8 + 0.2 * sin(now * 3.0));
#else
		add = (lerp(c_body.rgb, c_core.rgb, 0.5) * (ring * 0.8 + ticks * 0.5) + c_body.rgb * (inner + wash)) * lit * (0.8 + 0.2 * sin(now * 3.0));
#endif
	} else if (mode < 8.5) {
		// ---- the player's own mark where something will land: hairlines, and the time. Nothing in
		// it and nothing dark to speak of: it is plainly not a thing that stays
		float tr = clamp(age / life, 0.0, 1.0);
		float aa = max(fwidth(p.x) + fwidth(p.y), 0.004);
		float lw = max(0.028 + 0.004 * min(radius, 5.0), aa * 1.3);
		float lit = smoothstep(0.0, 0.08, age) * step(age, life + 0.04);
		float due = smoothstep(0.7, 1.0, tr);
		float inside = 0.0;
		float lines = 0.0;
		float filled = 0.0;
		float closes = 0.0;
		if (mode < 7.5) {
			float hole = style.w;               // a ring with a hole in it: where the hole ends
			inside = (1.0 - smoothstep(-aa, aa, r - radius)) * smoothstep(-aa, aa, r - hole) * in_arc;
			// its reach: a hairline, and strokes pointing in from it (a target, not a floor)
			lines = (1.0 - smoothstep(lw * 0.5, lw * 0.5 + aa, abs(r - radius + lw * 0.5))) * in_arc;
			if (hole > 0.01) {
				lines = max(lines, (1.0 - smoothstep(lw * 0.5, lw * 0.5 + aa, abs(r - hole - lw * 0.5))) * in_arc);
			}
			float nt = radius < 1.8 ? 4.0 : (radius < 3.3 ? 8.0 : 12.0);
			float off = abs(frac(ang / 6.28318 * nt + 0.5) - 0.5) / nt * 6.28318 * r;
			lines = max(lines, (1.0 - smoothstep(lw * 0.5, lw * 0.5 + aa, off)) * step(max(radius * 0.85, radius - 0.5), r) * inside);
			if (shape.z < 359.0) {
				// a part of a ring has its two sides
				lines = max(lines, (1.0 - smoothstep(lw * 0.5, lw * 0.5 + aa, abs(abs(ang) - half_arc) * r)) * step(r, radius) * step(hole, r));
			} else if (hole < 0.01) {
				// a full circle: a ring closes on it from outside (not on a small one: a row of
				// small marks would be a tangle of rings), and its middle is marked
				// (from a fifth outside, and faint until it is nearly home: from half again outside and as
				// bright as the true edge it said the area was half again as wide)
				float ring_r = radius * lerp(1.2, 1.0, tr * tr);
				lines = max(lines, (1.0 - smoothstep(lw * 0.5, lw * 0.5 + aa + 0.012 * radius * (1.0 - tr), abs(r - ring_r))) * (0.06 + 0.6 * tr * tr) * step(1.75, radius));
				closes = step(1.75, radius);
				float arm = 0.1 + 0.035 * radius;
				lines = max(lines, (1.0 - smoothstep(lw * 0.5, lw * 0.5 + aa, min(abs(p.x), abs(p.y)))) * step(max(abs(p.x), abs(p.y)), arm));
			}
			// the time: a front that fills it from the middle out (no line of its own where a ring
			// closes from outside already: reach, closing ring and front would be three rings for one blow)
			float front = lerp(hole, radius, tr);
			lines = max(lines, (1.0 - smoothstep(lw * 0.4, lw * 0.4 + aa, abs(r - front))) * inside * 0.8 * (1.0 - closes));
			filled = (1.0 - smoothstep(front - aa, front + aa, r)) * inside;
		} else {
			float y = p.y + radius * 0.5;       // 0 at the near end of the bar
			float hw = style.w * 0.5;
			float dbox = max(abs(p.x) - hw, max(-y, y - radius));
			inside = 1.0 - smoothstep(-aa, aa, dbox);
			lines = inside * smoothstep(-lw - aa, -lw + aa, dbox);
			lines = max(lines, (1.0 - smoothstep(lw * 0.5, lw * 0.5 + aa, abs(frac(y + 0.5) - 0.5))) * step(hw * 0.72, abs(p.x)) * inside);
			float front = radius * tr;
			lines = max(lines, (1.0 - smoothstep(lw * 0.4, lw * 0.4 + aa, abs(y - front))) * inside * 0.8);
			filled = (1.0 - smoothstep(front - aa, front + aa, y)) * inside;
		}
		float drawn = step(0.0, style.y);      // (weight -1: the shadow alone, of what comes down as a thing)
		lines *= drawn;
		filled *= drawn;
#ifdef HG_TUNED
		lines *= circle.z;
		filled *= fk;
#endif
		cover = inside * (0.05 + 0.08 * filled + 0.05 * due) * lit * drawn;
		// (what comes down as a thing throws its shadow there, growing and darkening: "run")
		cover += style.z * (1.0 - smoothstep(0.0, radius * lerp(0.3, 0.85, tr), r)) * tr * 0.6 * lit * step(mode, 7.5);
#ifdef HG_TUNED
		cover *= fk;
#endif
		over = c_dark.rgb * cover;
		float3 lc = lerp(c_body.rgb, c_core.rgb, 0.3 + 0.5 * due);
		add = (lc * lines * (0.75 + 0.5 * due * (0.6 + 0.4 * sin(now * 24.0))) + c_body.rgb * filled * (0.03 + 0.06 * due)) * lit;
		// on pale ground the lines are drawn in ink
		float inked = lines * pale * 0.8 * lit * (1.0 - cover);
		over += lerp(c_dark.rgb, c_body.rgb, 0.4) * inked;
		cover += inked;
	} else {
		// ---- ground that stays
		float R = radius;
		if (marks < 0.5) {
			// what lies there has no drawn edge: it ends where the stuff ends, unevenly (a
			// circle on the floor is a mark, and marks belong to the enemies)
			float ang0 = atan2(p.y, p.x);
			// (whole turns of the noise round the circle, so that it meets itself where the angle wraps)
			float4 ne = WLP_NOISE(float2(ang0 / 6.28318 * 2.0 + seed, seed * 0.37));
			float4 ne2 = WLP_NOISE(float2(ang0 / 6.28318 * 7.0 - seed * 0.5, seed * 0.9));
			R = radius * (0.84 + 0.2 * ne.g + 0.09 * ne2.r);
		}
		int look = ((int)(mode - 9.5));
		float variant = shape.z;
		float rn = max(r / R, 0.02);
		float left = clock.x + clock.y - now;
		float live = smoothstep(0.0, 0.3, age) * smoothstep(0.0, 0.5, left);
		float beat = exp(-max(now - style.x, 0.0) * 8.0) * step(style.x, now);
		float2 uv = p * 0.33 + float2(seed, seed * 1.7);
		float4 n1 = WLP_NOISE(uv);
		float d = r - R;                                // metres outside its edge
		float aa = max(fwidth(r), 0.004);               // metres to a pixel
		float inside = 1.0 - smoothstep(-aa, aa, d);
		float soft = 1.0 - smoothstep(-0.25, 0.0, d);
		float rim = inside * exp(d / 0.2) * lerp(0.35, 1.0, marks);              // a glow leaning in from the edge
		float lw = max(0.05, aa * 1.5);
		float line_ = inside * smoothstep(-lw - aa, -lw + aa, d) * marks;        // the edge itself, a hairline
#ifdef HG_TUNED
		// (the circle: the glow leaning in and the hairline go into rglow, laid on after the fill has faded)
		rim *= circle.z;
		line_ *= circle.z;
		float3 rglow = ((float3)(0.0));
		bool faded = false;
#endif
		float3 base = c_body.rgb;
		float3 hot = c_core.rgb;
		float3 deep = c_dark.rgb;
		float3 c = ((float3)(0.0));
		float a = 0.0;
		float3 glow = ((float3)(0.0));
		bool moving = detail > 1.5;
		if (look == 1) {
			// ---- burning: the floor is burnt black, and the heat shows through where it has cracked
			float cell = WLP_NOISE(uv * 1.7).r;
			float crack = 1.0 - smoothstep(0.02, 0.1, cell);
			float heat = moving ? 0.5 + 0.7 * WLP_NOISE(uv * 0.6 + float2(now * 0.13, -now * 0.09)).g : 0.85;
			lay(c, a, deep * 0.3, soft * (0.36 + 0.22 * n1.g));
			glow += lerp(c_accent.rgb, base, heat) * crack * heat * soft * 0.6;
			glow += hot * smoothstep(0.7, 1.0, crack) * heat * heat * soft * 0.3;
			if (detail > 0.5) {
				float ember = step(0.8, WLP_NOISE(uv * 2.6 + float2(0.0, now * 0.04)).b) * (0.5 + 0.5 * sin(now * 7.0 + n1.b * 50.0));
				glow += hot * ember * soft * 0.5;
			}
			// its edge is where it eats outward: the hottest line of it
#ifdef HG_TUNED
			rglow += lerp(c_accent.rgb, base, 0.6) * rim * (0.25 + 0.5 * n1.g) + base * line_ * 0.4;
#else
			glow += lerp(c_accent.rgb, base, 0.6) * rim * (0.25 + 0.5 * n1.g) + base * line_ * 0.4;
#endif
		} else if (look == 2) {
			// ---- a slick: a pool run out from where it was spilt. Its edge wanders, and never passes the radius
			float lobe = WLP_NOISE(float2(ang / 6.28318 * 2.0 + seed, seed * 0.37)).g;
			float run = lerp(0.25, 1.0, smoothstep(0.0, 0.5, age));
			float edge_r = (R * (0.8 + 0.2 * lobe) - (n1.g - 0.5) * 0.35 - 0.03) * run;
			float pool = (1.0 - smoothstep(-0.03, 0.02, r - edge_r)) * inside;
			// drops of it lie beyond the pool, inside the reach
			float cellr = WLP_NOISE(uv * 2.1 + 0.19).r;
			float blots = smoothstep(0.5, 0.62, cellr) * inside * step(R * 0.5 * run, r) * step(r, (R - 0.12) * run);
			float wet = max(pool, blots * 0.85);
			float3 ink = variant < 0.5 ? lerp(float3(0.012, 0.009, 0.006), deep, 0.25) : (variant < 1.5 ? lerp(deep, base * 0.1, 0.5) : c_accent.rgb * 0.3);
			// (a dark pool on a dark floor is told by its shine and by the floor about it being a shade lighter)
			lay(c, a, base * 0.05, (1.0 - smoothstep(0.0, 0.4, r - edge_r)) * inside * 0.1);
			lay(c, a, ink, wet * (variant < 0.5 ? 0.88 : (variant < 1.5 ? 0.62 : 0.8)));
			float3 shine = variant < 0.5 ? lerp(base, hot, 0.65) : (variant < 1.5 ? lerp(base, float3(0.85, 0.95, 1.0), 0.6) : lerp(base, hot, 0.5));
			// the light of the place lying on it: long streaks that crawl, in the patches the light reaches
			float2 g = float2(p.x * 0.9 + p.y * 0.35, p.y * 0.22 - p.x * 0.08);
			float sheen = WLP_NOISE(g * 0.2 + float2(seed, now * 0.012)).g;
			float broad = smoothstep(0.35, 0.75, WLP_NOISE(p * 0.07 + float2(seed * 2.0, now * 0.006)).g);
			glow += shine * (smoothstep(0.5, 0.8, sheen) * 0.3 + smoothstep(0.74, 0.8, sheen) * 0.3) * (0.2 + 0.8 * broad) * wet;
			// its lip: a bright hairline on the side the light comes from, where the pool stands proud of the floor
			float lip = (1.0 - smoothstep(0.0, 0.06, abs(r - edge_r + 0.05))) * inside * step(0.3, run);
			float facing = 0.5 + 0.5 * dot(p / max(r, 0.01), float2(-0.7071, 0.7071));
			glow += shine * lip * (0.07 + 0.5 * facing * facing);
			if (variant < 0.5) {
				// oil: the colours of a thin film, sliding
				float film = WLP_NOISE(p * 0.11 + float2(now * 0.015, seed)).g * 2.4 + sheen * 0.5;
				float3 hue = 0.5 + 0.5 * cos(6.28318 * (film + float3(0.0, 0.33, 0.67)));
				glow += hue * wet * broad * 0.07;
			} else if (variant < 1.5 && detail > 0.5) {
				// water: rings from where a drop falls, now here, now there
				for (int i = 0; i < 2; i++) {
					float per = 1.7 + 0.6 * ((float)(i));
					float t = now / per + seed + 0.5 * ((float)(i));
					float lap = floor(t);
					float tt = frac(t);
					float2 h2 = frac(sin(float2(lap * 12.9898 + ((float)(i)) * 3.1, lap * 78.233 + seed)) * 43758.5453);
					float2 at = (h2 * 2.0 - 1.0) * R * 0.55;
					float ring = (1.0 - smoothstep(0.0, 0.05, abs(length(p - at) - tt * 1.1))) * (1.0 - tt) * (1.0 - tt);
					glow += shine * ring * wet * 0.5;
				}
			}
			// its reach is a dashed hairline and no more: it harms nobody
			float dash = step(0.45, frac(ang / 6.28318 * max(12.0, floor(6.28318 * R / 0.55))));
#ifdef HG_TUNED
			rglow += base * line_ * dash * 0.3 * step(0.9, run);
#else
			glow += base * line_ * dash * 0.3 * step(0.9, run);
#endif
		} else if (look == 3) {
			// ---- frost: a sheet of ice with a ragged edge, cracked fine and coarse, rimed toward its rim
			float fine = WLP_NOISE(uv * 2.9).r;
			float coarse = WLP_NOISE(uv * 1.1 + 0.37).r;
			float crack = max(1.0 - smoothstep(0.02, 0.09, fine), 0.6 * (1.0 - smoothstep(0.02, 0.07, coarse)));
			float sheet = (1.0 - smoothstep(-0.45, 0.0, d + 0.42 * n1.g)) * inside;
			lay(c, a, lerp(deep, c_accent.rgb * 0.3, 0.5), sheet * 0.5);
#ifdef HG_TUNED
			// (no rim: the rime does not brighten toward the rim either)
			float rime = smoothstep(0.3, 0.75, n1.g * 0.6 + n1.a * 0.4 + 0.35 * circle.z * smoothstep(0.55, 1.0, rn));
#else
			float rime = smoothstep(0.3, 0.75, n1.g * 0.6 + n1.a * 0.4 + 0.35 * smoothstep(0.55, 1.0, rn));
#endif
			lay(c, a, lerp(base, hot, 0.55) * lerp(1.0, 0.35, pale), sheet * rime * 0.2);
			lay(c, a, lerp(lerp(base, hot, 0.7), deep, pale), sheet * crack * 0.42);
			if (detail > 0.5) {
				float glint = step(0.84, WLP_NOISE(uv * 3.3).b) * (0.5 + 0.5 * sin(now * 5.0 + n1.b * 60.0));
				glow += hot * glint * sheet * 0.7;
			}
#ifdef HG_TUNED
			rglow += base * rim * 0.22 + lerp(base, hot, 0.5) * line_ * 0.35;
#else
			glow += base * rim * 0.22 + lerp(base, hot, 0.5) * line_ * 0.35;
#endif
		} else if (look == 4) {
			// ---- snow: drifts lying down the wind, no edge but a hairline at the true reach, and
			// snow racing over them
			float2 wd = float2(sin(style.y), cos(style.y));
			float along = dot(p, wd);
			float across = dot(p, float2(wd.y, -wd.x));
			float drift = WLP_NOISE(float2(across * 0.12, along * 0.045) + seed).g;
			float heap = (1.0 - smoothstep(R * 0.5, R + 0.35, r + (n1.g - 0.5) * 1.8)) * (1.0 - smoothstep(R + 0.2, R + 0.4, r));
			lay(c, a, deep * 0.8, heap * 0.2);
			float snow = heap * smoothstep(0.3, 0.7, drift * 0.65 + n1.a * 0.45);
			lay(c, a, lerp(lerp(base, hot, 0.8) * 0.8, deep * 1.6, pale), snow * 0.36);
			if (detail > 0.5) {
				float race = WLP_NOISE(float2(across * 0.32, along * 0.05 - now * 0.55) + seed * 3.0).a;
				glow += hot * smoothstep(0.68, 0.92, race) * heap * 0.3;
			}
#ifdef HG_TUNED
			rglow += base * line_ * 0.2;
#else
			glow += base * line_ * 0.2;
#endif
		} else if (look == 5) {
			// ---- written ground: lines and nothing else. No crack, no stain: a drawn thing
			float w = max(0.012 + 0.006 * R, aa * 1.2);         // the width of a stroke
			float lines = 0.0;
			float faint = 0.0;
			float wash = 0.0;
			float breath = 0.78 + 0.22 * sin(now * 2.2 - rn * 5.0);
			if (variant < 0.5) {
				// a circle to stand in: a band of runes turning between two rings, two squares turning
				// against each other inside it
				float r0 = R * 0.77;
				float r1 = R * 0.95;
				float turn_ = ang + now * 0.14;
				float runes = 28.0;
				float s = turn_ / 6.28318 * runes;
				float2 q = float2((frac(s) * 2.0 - 1.0) * 1.35, (r - (r0 + r1) * 0.5) / ((r1 - r0) * 0.5) * 1.15);
				float dr = rune(q, floor(glsl_mod(s, runes)) + floor(seed) * 7.0 + 1.0) * (r1 - r0) * 0.5 / 1.15;
				lines = max(lines, (1.0 - smoothstep(w * 0.6, w * 0.6 + aa * 1.5, dr)) * step(abs(q.y), 1.1));
				lines = max(lines, 1.0 - smoothstep(w * 0.5, w * 0.5 + aa, abs(r - r0 + 0.03 * R)));
				lines = max(lines, 1.0 - smoothstep(w * 0.7, w * 0.7 + aa, abs(d + w)));
				float sq = min(square(p, R * 0.5, now * 0.11), square(p, R * 0.5, 0.7854 - now * 0.11));
				faint = 1.0 - smoothstep(w * 0.5, w * 0.5 + aa, sq);
				faint = max(faint, (1.0 - smoothstep(w * 0.4, w * 0.4 + aa, abs(r - R * 0.36))) * 0.7);
				wash = (1.0 - smoothstep(r0 - 0.1, r1, r)) * 0.3 + smoothstep(r0, r1, r) * inside * 0.55;
			} else if (variant < 1.5) {
				// a seal that holds: one square in its ring, chains drawn tight from the rim to the
				// middle, rings closing on it one after another
				lines = max(lines, 1.0 - smoothstep(w * 0.8, w * 0.8 + aa, abs(d + w * 1.2)));
				lines = max(lines, 1.0 - smoothstep(w * 0.6, w * 0.6 + aa, square(p, R * 0.66, 0.7854)));
				lines = max(lines, 1.0 - smoothstep(w * 0.5, w * 0.5 + aa, square(p, R * 0.4, 0.0)));
				float spoke = abs(frac(ang / 6.28318 * 4.0 + 0.5) - 0.5) / 4.0 * 6.28318 * r;        // metres off the nearest of four chains
				float links = step(0.4, frac(r / 0.34 + now * 1.1));
				float chain = (1.0 - smoothstep(w * 1.3, w * 1.3 + aa * 1.5, spoke)) * links * step(R * 0.1, r) * step(r, R * 0.93);
				lines = max(lines, chain);
				float t = frac(now * 0.7 + seed);
				float closing = (1.0 - smoothstep(0.0, 0.05 + 0.06 * R * t, abs(rn - (1.0 - t)))) * (1.0 - t) * inside;
				faint = closing;
				wash = (1.0 - smoothstep(0.0, R, r)) * 0.25 + 0.3 * inside;
			} else if (variant < 2.5) {
				// a dial: a stout rim, sixty strokes, and the stretch of the rim that is left of its count
				float ticks = frac(ang / 6.28318 * 12.0 + 0.5);
				float tick = (1.0 - smoothstep(w * 0.8, w * 0.8 + aa * 1.5, abs(ticks - 0.5) / 12.0 * 6.28318 * r)) * step(R * 0.8, r) * step(r, R * 0.93);
				float sixty = frac(ang / 6.28318 * 60.0 + 0.5);
				float tick2 = (1.0 - smoothstep(w * 0.5, w * 0.5 + aa * 1.5, abs(sixty - 0.5) / 60.0 * 6.28318 * r)) * step(R * 0.88, r) * step(r, R * 0.93);
				lines = max(max(tick, tick2 * 0.7), 1.0 - smoothstep(w * 0.9, w * 0.9 + aa, abs(d + w * 1.4)));
				lines = max(lines, 1.0 - smoothstep(w * 0.5, w * 0.5 + aa, abs(r - R * 0.76)));
				faint = 1.0 - smoothstep(w * 0.5, w * 0.5 + aa, square(p, R * 0.45, now * 0.2));
				float counting = step(0.0, style.z) * step(0.01, style.w);
				float gone_ = clamp((now - style.z) / max(style.w, 0.01), 0.0, 1.0);
				float turn01 = frac(ang / 6.28318 + 0.5);
				// (what is left of the count is lit round the rim, and its end is a hand to the middle)
				float arc_ = step(gone_, turn01) * (1.0 - smoothstep(0.0, 0.07 * R, abs(r - R * 0.845))) * counting;
				float hand = (1.0 - smoothstep(w, w + aa * 2.0, abs(turn01 - gone_) * 6.28318 * r)) * step(r, R * 0.93) * counting;
				glow += lerp(base, hot, 0.7) * (arc_ * 0.55 + hand * 0.9);
				wash = 0.3 * inside + (1.0 - smoothstep(0.0, R, r)) * 0.2;
			} else {
				// a reticle: a ring, four strokes in from it, a ring within
				lines = max(lines, 1.0 - smoothstep(w * 0.8, w * 0.8 + aa, abs(d + w * 1.2)));
				float quarter = abs(frac(ang / 6.28318 * 4.0 + 0.5) - 0.5) / 4.0 * 6.28318 * r;
				lines = max(lines, (1.0 - smoothstep(w, w + aa * 1.5, quarter)) * step(R * 0.72, r) * step(r, R));
				faint = (1.0 - smoothstep(w * 0.5, w * 0.5 + aa, abs(r - R * 0.55))) * step(0.5, frac(ang / 6.28318 * 24.0 + now * 0.05));
				wash = 0.18 * inside;
			}
			// (the floor is darkened under the writing, most where the writing is, or it is lost on pale stone)
			lay(c, a, deep, wash * (0.55 + 0.3 * pale) * inside);
			float3 ink = lerp(lerp(base, c_accent.rgb, 0.3), deep * 0.4, pale);
			lay(c, a, ink, lines * inside * 0.5);
			glow += lerp(lerp(base, c_accent.rgb, 0.25), hot, 0.22) * lines * inside * breath * 0.62;
			glow += lerp(c_accent.rgb, base, 0.5) * faint * inside * 0.55 * breath;
			glow += c_accent.rgb * inside * 0.045 * (0.5 + n1.g) * breath;
		} else if (look == 6) {
			// ---- a mire: wet earth drawn round and down into its middle
			float arm = ang / 6.28318 + log(rn) * 0.32;
			float swirl = WLP_NOISE(float2(arm * 2.0 + seed, log(rn) * 0.3 + now * 0.05)).a;
			float rings = 0.5 + 0.5 * sin(rn * 30.0 + now * 1.4 + swirl * 4.0 + ang * 2.0);
			lay(c, a, lerp(deep * 0.7, base * 0.14, swirl), soft * (0.62 + 0.22 * (1.0 - rn)));
			lay(c, a, deep * 0.2, (1.0 - smoothstep(0.0, 0.5, rn)) * 0.65 * soft);
			glow += lerp(base, hot, 0.35) * smoothstep(0.8, 1.0, rings) * soft * 0.11 * smoothstep(0.1, 0.5, rn);
			// its lip: the firm ground breaking off into it in clods
			float cell = WLP_NOISE(uv * 1.6).r;
			float clods = (1.0 - smoothstep(0.02, 0.09, cell)) * smoothstep(0.72, 0.98, rn) * inside;
			lay(c, a, deep * 0.35, clods * 0.8);
#ifdef HG_TUNED
			rglow += base * rim * 0.16 + base * line_ * 0.3;
#else
			glow += base * rim * 0.16 + base * line_ * 0.3;
#endif
		} else if (look == 7) {
			// ---- fouled: black sludge lying in scales, ragged at its rim; the venom shows only at
			// the lips of the scales and in what bursts on it
			float cell = WLP_NOISE(uv * 1.5).r;
			float lip = 0.26 + (moving ? 0.05 * sin(now * 2.6 + n1.b * 25.0) : 0.0);
			float ragged = (1.0 - smoothstep(-0.5, 0.0, d + 0.5 * n1.g)) * inside;
			lay(c, a, deep * 0.3, ragged * 0.4);
			lay(c, a, lerp(deep * 0.5, c_accent.rgb * 0.16, n1.a), ragged * smoothstep(lip, lip + 0.07, cell) * 0.8);
			float edge = 1.0 - smoothstep(0.0, 0.03, abs(cell - lip));
			glow += lerp(base, hot, 0.45) * edge * ragged * 0.3;
			if (detail > 0.5) {
				glow += hot * step(0.87, WLP_NOISE(uv * 3.1 + float2(now * 0.03, 0.0)).b) * (0.5 + 0.5 * sin(now * 6.0 + n1.b * 40.0)) * ragged * 0.45;
			}
#ifdef HG_TUNED
			rglow += base * rim * 0.2 + lerp(base, hot, 0.3) * line_ * 0.35;
#else
			glow += base * rim * 0.2 + lerp(base, hot, 0.3) * line_ * 0.35;
#endif
		} else if (look == 8) {
			// ---- what a cloud lies on: its reach, thin; the stuff itself hangs over it
			lay(c, a, deep * 0.35, soft * 0.16);
			float cell = WLP_NOISE(uv * 1.5).r;
			glow += base * (1.0 - smoothstep(0.0, 0.05, abs(cell - 0.3))) * soft * 0.09 * smoothstep(0.35, 1.0, rn);
#ifdef HG_TUNED
			rglow += base * rim * 0.26 + lerp(base, hot, 0.4) * line_ * 0.5;
#else
			glow += base * rim * 0.26 + lerp(base, hot, 0.4) * line_ * 0.5;
#endif
			if (detail < 0.5) {
				// low: no puffs are drawn over it. The cloud itself, flat: murk that drifts, thickest toward its rim
				float fog = WLP_NOISE(p * 0.1 + float2(now * 0.03, seed)).g * WLP_NOISE(p * 0.23 - float2(seed, now * 0.04)).g;
				lay(c, a, lerp(deep, base * 0.35, 0.4), smoothstep(0.12, 0.42, fog) * smoothstep(0.2, 0.8, rn) * soft * 0.45);
			}
		} else if (look == 9) {
			// ---- what a great cloud that turns lies on: arms of it drawn round, its heart dark
			float arm = ang / 6.28318 + log(rn) * 0.4 - now * 0.06;
			float streaks = WLP_NOISE(float2(arm * 3.0 + seed, log(rn) * 0.22 + now * 0.05)).a;
			float bands = smoothstep(0.5, 0.8, streaks) * smoothstep(0.12, 0.5, rn);
			lay(c, a, deep * 0.3, soft * (0.2 + 0.4 * (1.0 - smoothstep(0.0, 0.6, rn))));
			lay(c, a, lerp(deep * 0.6, c_accent.rgb * 0.2, 0.5), bands * soft * 0.55);
			glow += lerp(base, hot, 0.3) * smoothstep(0.78, 0.95, streaks) * soft * 0.3 * smoothstep(0.2, 0.7, rn);
#ifdef HG_TUNED
			rglow += base * rim * 0.3 + lerp(base, hot, 0.4) * line_ * 0.5;
#else
			glow += base * rim * 0.3 + lerp(base, hot, 0.4) * line_ * 0.5;
#endif
		} else if (look == 11) {
			// ---- strewn: four-pointed things of dark iron, one to a cell, each turned its own way, a glint on each
			lay(c, a, deep * 0.5, soft * 0.16);
			float2 gp = p * 1.9 + float2(seed, seed * 0.7);
			float2 cell = floor(gp);
			float2 hc = frac(sin(float2(dot(cell, float2(127.1, 311.7)), dot(cell, float2(269.5, 183.3)))) * 43758.5453);
			float2 f = frac(gp) - 0.5 - (hc - 0.5) * 0.45;
			float turn_ = hc.x * 6.28318;
			float2 q = float2(f.x * cos(turn_) - f.y * sin(turn_), f.x * sin(turn_) + f.y * cos(turn_));
			float star = min(abs(q.x), abs(q.y)) * 3.2 + max(abs(q.x), abs(q.y));
			float body = (1.0 - smoothstep(0.2, 0.26, star)) * inside * step(0.25, hc.y);
			lay(c, a, lerp(float3(0.2, 0.21, 0.24), base * 0.4, 0.3) * (0.6 + 0.6 * step(0.0, q.x * q.y)), body * 0.95);
			glow += lerp(base, hot, 0.6) * (1.0 - smoothstep(0.0, 0.1, length(q - float2(0.0, 0.11)))) * body * (0.6 + 0.4 * sin(now * 3.0 + hc.x * 40.0));
#ifdef HG_TUNED
			rglow += base * rim * 0.2 + lerp(base, hot, 0.3) * line_ * 0.4;
#else
			glow += base * rim * 0.2 + lerp(base, hot, 0.3) * line_ * 0.4;
#endif
		} else if (look == 12) {
			// ---- hallowed: rays of light turning slowly about the middle, a ring of light inside its
			// edge, motes rising. Light and nothing else: it barely darkens the floor
			float ang = atan2(p.x, p.y);
			float rays = pow(0.5 + 0.5 * sin(ang * 12.0 + (moving ? now * 0.25 : 0.0) + n1.g * 1.5), 6.0) * (1.0 - smoothstep(0.25, 1.0, rn));
			float ring1 = 1.0 - smoothstep(0.0, 0.05 + aa, abs(r - R * 0.8));
			float ring2 = 1.0 - smoothstep(0.0, 0.035 + aa, abs(r - R * 0.28));
			float motes = detail > 0.5 ? step(0.85, WLP_NOISE(uv * 2.8 + float2(0.0, moving ? -now * 0.06 : 0.0)).b) * (0.5 + 0.5 * sin(now * 4.0 + n1.b * 40.0)) : 0.0;
			float breath = 0.75 + 0.25 * sin(now * 1.5 + seed);
			lay(c, a, deep * 0.5, soft * 0.1);
			glow += base * soft * 0.05 * breath;
			glow += lerp(base, hot, 0.4) * rays * soft * 0.32 * breath;
			glow += lerp(base, hot, 0.5) * (ring1 * 0.55 + ring2 * 0.4) * inside;
			glow += hot * motes * soft * 0.45;
#ifdef HG_TUNED
			rglow += base * rim * 0.3 + hot * line_ * 0.4;
#else
			glow += base * rim * 0.3 + hot * line_ * 0.4;
#endif
		} else if (look == 10) {
			// ---- only its reach: a glow leaning in from its edge, and the edge
			// (quieter still under what does not shine: a pale ring under a whirl of air would read as a disc)
			float bright = lerp(0.4, 1.0, smoothstep(0.1, 0.5, c_core.a));
			lay(c, a, deep * 0.4, soft * 0.1);
#ifdef HG_TUNED
			rglow += (base * rim * 0.3 + lerp(base, hot, 0.4) * line_ * 0.5) * bright;
#else
			glow += (base * rim * 0.3 + lerp(base, hot, 0.4) * line_ * 0.5) * bright;
#endif
		} else {
			// ---- worked ground: the theme's own pattern, quiet, and a soft rim (the marks' own hand)
			int pat = ((int)(variant + 0.5));
			float vein = 0.0;
			float haze = 0.0;
			float glint = 0.0;
			if (pat == 3) {
				// arcs that crawl (where two drifting clouds are level with each other)
				float g1 = WLP_NOISE(uv * 1.25 + float2(now * 0.21, now * 0.05)).g;
				float g2 = WLP_NOISE(uv * 1.6 - float2(now * 0.07, now * 0.26)).g;
				vein = 1.0 - smoothstep(0.0, 0.035, abs(g1 - g2));
				vein *= moving ? 0.55 + 0.45 * step(0.35, frac(now * 11.0 + seed * 7.0 + g1 * 3.0)) : 0.8;
			} else if (pat == 4) {
				// a rift: the ground is gone dark; what is under it shows in the seams
				float cell = WLP_NOISE(uv * 1.05 + float2(0.0, now * 0.015)).r;
				vein = (1.0 - smoothstep(0.02, 0.1, cell)) * (0.7 + 0.3 * sin(now * 3.0 + n1.b * 12.0));
				haze = n1.a;
			} else if (pat == 5) {
				// it bubbles
				float cell = WLP_NOISE(uv * 1.5).r;
				float lip = 0.3 + (moving ? 0.07 * sin(now * 2.6 + n1.b * 25.0) : 0.0);
				vein = 1.0 - smoothstep(0.0, 0.07, abs(cell - lip));
				haze = smoothstep(lip, lip + 0.25, cell);
			} else if (pat == 1 || pat == 2) {
				float cell = WLP_NOISE(uv * (pat == 1 ? 1.7 : 2.9)).r;
				vein = 1.0 - smoothstep(0.02, 0.1, cell);
				haze = n1.g * 0.5;
			} else {
				// scored ground and dust
				float sc = WLP_NOISE(float2(uv.x * 2.4, uv.y * 0.3) + 0.11).g;
				vein = (1.0 - smoothstep(0.0, 0.03, abs(sc - 0.5))) * 0.5 * smoothstep(0.3, 0.6, n1.a);
				haze = n1.g;
			}
			// (on pale ground the pattern is all there is to see: laid on in ink, and much stronger)
			lay(c, a, deep * 0.5, soft * (0.2 + 0.16 * pale));
			lay(c, a, base, soft * haze * 0.03);
			lay(c, a, lerp(base, deep, pale), soft * vein * (0.34 + 0.5 * pale));
			glow += hot * soft * glint * 0.4;
#ifdef HG_TUNED
			c *= fk;
			a *= fk;
			glow *= fk;
			faded = true;
			lay(c, a, lerp(base, deep, pale), rim * (0.22 + 0.35 * pale));
#else
			lay(c, a, lerp(base, deep, pale), rim * (0.22 + 0.35 * pale));
#endif
		}
#ifdef HG_TUNED
		if (!faded) {
			c *= fk;
			a *= fk;
			glow *= fk;
		}
		glow += rglow;
#endif
		// one beat of light on it, for the tick it does its harm on
		glow *= 1.0 + 0.9 * beat;
		glow += base * rim * beat * 0.5;
		c *= live;
		a *= live;
		glow *= live;
		over = c;
		cover = a;
		add = glow;
	}
	// On pale ground light added to white is nothing: there what would glow is painted on in ink, a
	// dark shade of the element's own colour, as strong as the glow would have been.
	// The palette's dark alpha says how much it darkens the floor at all (holy: hardly; on pale ground,
	// where the shade is what is seen, always fully)
	float shade = lerp(c_dark.a, 1.0, pale);
	over *= shade;
	cover *= shade;
	float paint = pale * clamp(max(add.r, max(add.g, add.b)) * 1.6, 0.0, 0.85) * (1.0 - cover);
	float3 ink = lerp(c_dark.rgb, c_body.rgb * 0.5, 0.45);
#ifdef HG_TUNED
	// (premultiplied: both go down together)
	ALBEDO = (over + add * (1.0 - cover * 0.5) * (1.0 - pale) + ink * paint) * circle.x;
	WLPHA = clamp(cover + paint, 0.0, 1.0) * circle.x;
#else
	ALBEDO = over + add * (1.0 - cover * 0.5) * (1.0 - pale) + ink * paint;
	WLPHA = clamp(cover + paint, 0.0, 1.0);
#endif
}