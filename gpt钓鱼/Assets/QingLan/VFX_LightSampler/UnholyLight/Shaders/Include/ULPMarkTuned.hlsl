// The noise texture is read through ULP_NOISE, so the same code runs in the plain shaders and in Shader Graph
// The tuned twin of ULPMark.hlsl (the ground circle settings in its #ifdef HG_TUNED blocks; the shaders that
// include it define HG_TUNED). ULPMark.hlsl itself is as shipped.
#ifndef ULP_NOISE
#define ULP_NOISE(uv) tex2D(noise, uv)
#endif
#ifndef GLSL_MOD_DEFINED
#define GLSL_MOD_DEFINED
float glsl_mod(float x, float y) { return x - y * floor(x / y); }
float2 glsl_mod(float2 x, float2 y) { return x - y * floor(x / y); }
#endif
// A mark on the ground: the exact area of something that is about to land, is landing, or stays.
// One quad per mark; "shape" picks it (the shape functions in this file). What it is made of:
//   - the edge: a bright line whose outer side is the edge of the area, with a dark line just
//     outside it. Value contrast both ways, so it holds on lava, snow, marble and black flagstone.
//   - the ground inside: darkened, with something happening in it by "element" (cracks that glow,
//     frost, crawling arcs, a rift, scoring and dust, bubbling), sampled from one shared noise
//     texture. It is kept thin: blending is in linear light, where a tenth of a bright colour over
//     dark ground already reads as a solid sheet. The energy is in lines and in motion.
//   - the fill: a burning front that runs from the origin to the far edge over "progress", lit
//     behind it and dormant ahead of it. That is the clock.
// "look" says whose it is, by more than colour:
//   0 hostile   dark ground, solid hot edge, a front that runs outward
//   1 announce  nothing to dodge (a rally, a summoning, bullets about to start): no ground at all,
//               a dashed line that turns, closing clockwise like a clock hand
//   2 safe      stand here: the ground is lit instead of darkened, a double line with teeth
//               pointing inward, breathing slowly
//   3 scar      what a landing leaves for a moment: burnt ground with no edge, so it cannot be
//               taken for a mark
//   4 own       the player's own ground: the pattern and a soft rim, nothing that shouts
// (No fog: a mark has to read from across an arena, and fog between it and the camera would wash out
// its darkness.)

// The body of a mark on the ground (ULP_Mark.shader; ULP_MarkTuned.shader with HG_TUNED defined, used while the
// ground circle settings are not the original look). See ULP_Mark.shader for what a mark is made of.

// The shapes a mark on the ground can have, as a signed distance in metres (negative inside).
// Shared by the mark itself and by its see-through outline, so both draw the same edge, and that
// edge is where the mark's contains() test says the area ends.
// Local space: x across, y along the mark's forward (+Z of its node).


// "along": 0 at the shape's origin, 1 at its far edge (what the fill grows along).
// "extent": how many metres that 0..1 covers.
float mark_sdf(float2 p, out float along, out float extent) {
	float r = length(p);
	float d = 1.0;
	if (shape == 0) {
		d = r - radius;
		extent = radius;
		along = r / radius;
	} else if (shape == 1) {
		d = max(r - radius, inner - r);
		extent = max(radius - inner, 0.01);
		along = (r - inner) / extent;
	} else if (shape == 2) {
		float ang = abs(atan2(p.x, p.y));
		d = max(r - radius, (ang - radians(arc) * 0.5) * r);
		d = min(d, r - 0.4);        // whoever stands on its point is in it (as contains() counts it)
		extent = radius;
		along = r / radius;
	} else if (shape == 3) {
		d = max(abs(p.x) - width * 0.5, max(-p.y, p.y - len));
		extent = len;
		along = p.y / len;
	} else {
		float a = max(abs(p.x) - width * 0.5, abs(p.y) - len * 0.5);
		float b = max(abs(p.y) - width * 0.5, abs(p.x) - len * 0.5);
		d = min(a, b);
		extent = len * 0.5;
		along = max(abs(p.x), abs(p.y)) / extent;
	}
	for (int i = 0; i < 4; i++) {
		if (holes[i].z > 0.0) {
			d = max(d, holes[i].z - length(p - holes[i].xy));
		}
	}
	return d;
}

#ifdef HG_TUNED
// ---- the game's ground circle settings (only in the tuned shaders, ULP_MarkTuned / ULP_MarkThroughTuned: a mark
// with the settings at the original look is drawn by ULP_Mark as it always was). The component's settings: the project's, or the effect's own.

// 0 in the middle of the shape, 1 at its edge (and outside it): a circle by the distance from its middle, a ring by
// the distance from the middle of its band, a cone by the farther of its distance out and its angle from its axis,
// a line and a cross by how far across or along their bar (the farther of the two).
float mark_reach(float2 p) {
	if (shape == 0) {
		return length(p) / max(radius, 0.001);
	}
	if (shape == 1) {
		return abs(length(p) - (radius + inner) * 0.5) / max((radius - inner) * 0.5, 0.001);
	}
	if (shape == 2) {
		return max(length(p) / max(radius, 0.001), abs(atan2(p.x, p.y)) / max(radians(arc) * 0.5, 0.001));
	}
	if (shape == 3) {
		return max(abs(p.x) / max(width * 0.5, 0.001), abs(p.y - len * 0.5) / max(len * 0.5, 0.001));
	}
	float a = max(abs(p.x) / max(width * 0.5, 0.001), abs(p.y) / max(len * 0.5, 0.001));
	float b = max(abs(p.y) / max(width * 0.5, 0.001), abs(p.x) / max(len * 0.5, 0.001));
	return min(a, b);
}

// What the fill's alpha is multiplied by: 1 - edge_fade * reach^2 (reach clamped to 0..1). At edge_fade 1 the fill is
// gone at the edge; the middle keeps nearly all.
float fill_fade(float2 p) {
	float q = clamp(mark_reach(p), 0.0, 1.0);
	return 1.0 - circle_edge_fade * q * q;
}
#endif


void over(inout float3 c, inout float a, float3 cl, float al) {
	al = clamp(al, 0.0, 1.0);
	float na = al + a * (1.0 - al);
	c = (cl * al + c * a * (1.0 - al)) / max(na, 0.0001);
	a = na;
}

void HGMarkFrag(float2 UV, out float3 ALBEDO, out float ALPHA) {
	ALBEDO = (float3)0;
	ALPHA = 0.0;
	// pale ground or not: one or the other. (Half-way between, a mark is a mid-grey thing on mid-grey ground.)
	float pale = smoothstep(0.3, 0.7, contrast);
	// over 1: pale but not white (sandstone). The same shadow shows less on it than on snow, so it gets more
	float dim = clamp(contrast - 1.0, 0.0, 0.5) * 2.0;
	float2 p = (UV - 0.5) * size + offset;
	float along;
	float extent;
	float d = mark_sdf(p, along, extent);
	float aa = max(fwidth(d), 0.004);                 // metres to a pixel
	float inside = 1.0 - smoothstep(-aa, aa, d);
	// the line: never thinner than a pixel and a half; on pale ground, where it is a dark line and the
	// only strong thing the mark has, nearly twice as stout
	float lw = max(0.075 * (1.0 + 1.5 * pale), aa * (1.6 + 1.2 * pale));
	float line_ = inside * smoothstep(-lw - aa, -lw + aa, d);
	float key = (1.0 - inside) * (1.0 - smoothstep(max(0.06, aa * 1.5), max(0.11, aa * 3.0), d));
#ifdef HG_TUNED
	// (the settings: the rim takes the line and the dark keyline; the fill fades toward the edge by fk, applied
	// after the fill's layers and before the rim's, so the rim is never faded)
	line_ *= circle_rim;
	key *= circle_rim;
	float fk = fill_fade(p);
	float norim = 1.0 - circle_rim;
#endif

	float3 base = color.rgb;
	float3 hot = lerp(base, float3(1.0, 0.97, 0.9), 0.6);
	float3 deep = base * base * 0.32;
	float3 c = ((float3)(0.0));
	float a = 0.0;

	if (look == 1) {
		// ---- announce: a dashed line that turns and closes
		float turn = atan2(p.x, -p.y) / 6.28318 + 0.5;
		float n = shape <= 1 ? max(10.0, floor(6.28318 * radius / 0.75)) : 1.0;
		float s = shape <= 1 ? turn * n + UL_TIME * 0.35 : (p.x + p.y) / 0.75 + UL_TIME * 0.6;
		// (progress under 0: it is not on its way anywhere, an aura's ring or an arena's line: plain and still)
		bool still = progress < 0.0;
		float closed = still ? 0.0 : (shape <= 1 ? step(turn, progress) : step(along, progress));
		float dash = still ? 1.0 : max(step(0.42, frac(s)), closed);
		over(c, a, lerp(base, deep, pale), inside * (0.012 + 0.02 * closed + 0.14 * pale));
#ifdef HG_TUNED
		a *= fk;
#endif
		over(c, a, lerp(lerp(hot, base, 0.4), deep * 0.3, pale), line_ * dash * (still ? 0.75 : 0.5 + 0.4 * closed));
		if (shape == 0 && !still) {
			// a full circle is a rite: a second ring inside it, turning the other way
			float r = length(p);
			float ring2 = 1.0 - smoothstep(0.0, lw * 0.6 + aa, abs(r - radius * 0.72));
			float dash2 = step(0.5, frac(turn * floor(n * 0.5) - UL_TIME * 0.25));
#ifdef HG_TUNED
			over(c, a, lerp(base, deep, pale), ring2 * dash2 * 0.45 * circle_rim);
#else
			over(c, a, lerp(base, deep, pale), ring2 * dash2 * 0.45);
#endif
		}
		over(c, a, ((float3)(0.02)), key * dash * (0.3 + 0.4 * pale));
#ifdef HG_TUNED
		over(c, a, hot, inside * flash * 0.35 * fk);
#else
		over(c, a, hot, inside * flash * 0.35);
#endif
		ALBEDO = c;
#ifdef HG_TUNED
		ALPHA = a * strength * circle_opacity;
#else
		ALPHA = a * strength;
#endif
	} else if (look == 2) {
		// ---- safe: lit ground, a double line, teeth pointing in
		float breath = 0.5 + 0.5 * sin(UL_TIME * 2.4);
		float r = length(p);
		float haven = shape == 1 ? 1.0 - smoothstep(inner - aa, inner + aa, r) : inside;
		float din = shape == 1 ? inner - r : -d;         // metres inside the haven's own edge
		float s = shape <= 1 ? (atan2(p.x, p.y) / 6.28318 + 0.5) * max(8.0, floor(6.28318 * (shape == 1 ? inner : radius) / 0.9)) : (p.x + p.y) / 0.9;
		float teeth = step(0.72, frac(s)) * haven * (1.0 - smoothstep(0.28, 0.42, din)) * step(0.0, din);
		float second = haven * (1.0 - smoothstep(0.0, lw * 0.5 + aa, abs(din - 0.5)));
		float3 lit = lerp(base, ((float3)(1.0)), 0.45);
		over(c, a, lerp(lit, deep, pale), haven * (0.05 + 0.035 * breath + 0.2 * pale));
		over(c, a, lerp(base, deep, pale), inside * (shape == 1 ? 0.5 : 0.0));
#ifdef HG_TUNED
		a *= fk;
		over(c, a, lerp(lit, deep * 0.4, pale), max(teeth * 0.7, second * 0.45) * circle_rim);
#else
		over(c, a, lerp(lit, deep * 0.4, pale), max(teeth * 0.7, second * 0.45));
#endif
		over(c, a, lerp(hot, deep * 0.3, pale), line_ * (0.8 + 0.2 * breath));
		over(c, a, ((float3)(0.02)), key * (0.45 + 0.3 * pale));
#ifdef HG_TUNED
		over(c, a, ((float3)(1.0)), haven * flash * 0.25 * fk);
#else
		over(c, a, ((float3)(1.0)), haven * flash * 0.25);
#endif
		ALBEDO = c;
#ifdef HG_TUNED
		ALPHA = a * strength * circle_opacity;
#else
		ALPHA = a * strength;
#endif
	} else {
		// ---- ground that harms (0), has been harmed (3), or is the player's own (4)
		float2 uv = p * 0.33 + seed;
		float4 n1 = detail > 0.5 ? ULP_NOISE(uv) : ((float4)(0.5));
		float prog = live > 0.5 || look >= 3 ? 2.0 : progress;
		// metres behind the front (positive: it has passed). It wanders a little: it tells the time, not the place
		float m = (prog - along) * extent + (n1.g + n1.a - 1.0) * min(0.45, extent * 0.14) * smoothstep(0.0, 0.12, prog) * (1.0 - smoothstep(0.88, 1.0, prog));
#ifdef HG_TUNED
		// (no rim: what has filled has no edge of its own either: it comes on over half a metre behind the front)
		float filled = lerp(smoothstep(-aa, aa, m), smoothstep(-0.15, 0.6, m), norim) * step(0.001, prog);
#else
		float filled = smoothstep(-aa, aa, m) * step(0.001, prog);
#endif
		float front = filled * exp(-max(m, 0.0) / max(0.06, aa * 1.5)) * step(prog, 1.5);
		float wake = filled * exp(-max(m, 0.0) / 0.4) * step(prog, 1.5);
		float urgent = smoothstep(0.66, 1.0, progress) * (1.0 - live) * step(((float)(look)), 0.5);
#ifdef HG_TUNED
		// (no rim: the burning front and the heat behind it go out as they near the edge, or the front draws the
		// circle there; and the front is a soft glow, a third as bright, not a line)
		float near = norim * smoothstep(0.55, 1.0, clamp(mark_reach(p), 0.0, 1.0));
		front *= (1.0 - near) * lerp(1.0, 0.3, norim);
		wake *= 1.0 - near;
#endif
		float pulse = 0.5 + 0.5 * sin(UL_TIME * 20.0);

		float vein = 0.0;       // thin bright things in the ground
		float haze = 0.0;       // soft things over it
		float glint = 0.0;      // points that come and go
		if (detail > 0.5) {
			bool moving = detail > 1.5;
			if (element == 1) {
				// fire: cracks with the heat showing through, embers
				float cell = ULP_NOISE(uv * 1.7).r;
				vein = 1.0 - smoothstep(0.02, 0.1, cell);
				if (moving) {
					vein *= 0.55 + 0.6 * ULP_NOISE(uv * 0.6 + float2(UL_TIME * 0.13, -UL_TIME * 0.09)).g;
					glint = step(0.8, ULP_NOISE(uv * 2.6 + float2(0.0, UL_TIME * 0.04)).b) * (0.5 + 0.5 * sin(UL_TIME * 7.0 + n1.b * 50.0));
				}
				haze = n1.g * 0.5;
			} else if (element == 2) {
				// cold: ice cracked fine and coarse, rime, glints
				float fine = ULP_NOISE(uv * 2.9).r;
				vein = max(1.0 - smoothstep(0.02, 0.09, fine), 0.6 * (1.0 - smoothstep(0.02, 0.07, ULP_NOISE(uv * 1.1 + 0.37).r)));
				haze = smoothstep(0.35, 0.75, n1.g);
				if (moving) {
					glint = step(0.84, ULP_NOISE(uv * 3.3).b) * (0.5 + 0.5 * sin(UL_TIME * 5.0 + n1.b * 60.0));
				}
			} else if (element == 3) {
				// lightning: arcs that crawl (where two drifting clouds are level with each other)
				float g1 = ULP_NOISE(uv * 1.25 + float2(UL_TIME * 0.21, UL_TIME * 0.05)).g;
				float g2 = ULP_NOISE(uv * 1.6 - float2(UL_TIME * 0.07, UL_TIME * 0.26)).g;
				vein = 1.0 - smoothstep(0.0, 0.035, abs(g1 - g2));
				vein *= moving ? 0.55 + 0.45 * step(0.35, frac(UL_TIME * 11.0 + seed.x * 7.0 + g1 * 3.0)) : 0.8;
				haze = 0.0;
			} else if (element == 4) {
				// chaos: a rift. The ground is gone dark; what is under it shows in the seams
				float cell = ULP_NOISE(uv * 1.05 + float2(0.0, UL_TIME * 0.015)).r;
				vein = (1.0 - smoothstep(0.02, 0.1, cell)) * (0.7 + 0.3 * sin(UL_TIME * 3.0 + n1.b * 12.0));
				haze = moving ? ULP_NOISE(uv * 0.8 + float2(UL_TIME * 0.05, UL_TIME * 0.08)).a : n1.a;
			} else if (element == 5) {
				// toxic: it bubbles
				float cell = ULP_NOISE(uv * 1.5).r;
				float lip = 0.3 + (moving ? 0.07 * sin(UL_TIME * 2.6 + n1.b * 25.0) : 0.0);
				vein = 1.0 - smoothstep(0.0, 0.07, abs(cell - lip));
				haze = smoothstep(lip, lip + 0.25, cell);
			} else if (element == 6) {
				// unholy: rays from the middle, turning slowly, and motes rising through them
				float ang = atan2(p.x, p.y);
				float ray = pow(0.5 + 0.5 * sin(ang * 11.0 + n1.g * 1.6 + (moving ? UL_TIME * 0.35 : 0.0)), 5.0);
				vein = ray * (0.35 + 0.65 * n1.g) * (1.0 - smoothstep(0.2, 1.0, along)) * 0.8;
				if (moving) {
					glint = step(0.86, ULP_NOISE(uv * 3.1 + float2(0.0, -UL_TIME * 0.06)).b) * (0.5 + 0.5 * sin(UL_TIME * 4.0 + n1.b * 40.0));
				}
				haze = n1.g * 0.6;
			} else {
				// physical: scored ground and dust
				float sc = ULP_NOISE(float2(uv.x * 2.4, uv.y * 0.3) + 0.11).g;
				vein = (1.0 - smoothstep(0.0, 0.03, abs(sc - 0.5))) * 0.5 * smoothstep(0.3, 0.6, n1.a);
				haze = moving ? ULP_NOISE(uv * 0.7 + float2(UL_TIME * 0.04, 0.0)).g : n1.g;
			}
		}

		if (look == 3) {
			// a scar: soft-edged, dark, the heat going out of it
			float age = clamp(progress, 0.0, 1.0);
			float soft = 1.0 - smoothstep(-0.3, 0.0, d);
			float cool = (1.0 - age) * (1.0 - age);
			over(c, a, deep * 0.2, soft * (0.34 + 0.12 * haze) * (1.0 - age * age));
			over(c, a, lerp(base, deep, pale), soft * vein * 0.8 * cool * (1.0 - age));
			over(c, a, hot, soft * glint * cool * 0.6);
#ifdef HG_TUNED
			a *= fk;
#endif
			ALBEDO = c;
	#ifdef HG_TUNED
		ALPHA = a * strength * circle_opacity;
#else
		ALPHA = a * strength;
#endif
		} else if (look == 4) {
			// the player's own ground: the pattern and a soft rim
			float soft = 1.0 - smoothstep(-0.25, 0.0, d);
			over(c, a, deep * 0.25, soft * 0.14);
			over(c, a, base, soft * haze * 0.03);
			over(c, a, lerp(base, deep, pale), soft * vein * 0.34);
			over(c, a, hot, soft * glint * 0.4);
#ifdef HG_TUNED
			a *= fk;
			over(c, a, lerp(base, deep, pale), inside * exp(d / 0.2) * 0.22 * circle_rim);
#else
			over(c, a, lerp(base, deep, pale), inside * exp(d / 0.2) * 0.22);
#endif
			ALBEDO = c;
	#ifdef HG_TUNED
		ALPHA = a * strength * circle_opacity;
#else
		ALPHA = a * strength;
#endif
		} else {
			float lit = lerp(0.3, 1.0, filled) * (1.0 - 0.5 * hush);
			// 1. the ground goes dark under it (a rift goes darker)
			// (in linear light it takes most of the ground away before pale ground looks dark: so on snow
			// it is a deep shade of the mark's own colour, laid on thick)
			float under = inside * (0.12 + 0.24 * filled + mute * (0.7 + 0.3 * filled) + pale * (0.12 + 0.08 * filled) + dim * (0.06 + 0.18 * filled) + (element == 4 ? 0.16 * filled : 0.0));
			// (on pale ground a shadow with some of the mark's colour in it, not a coat of paint)
			float3 shade = deep * 0.3;
			shade = lerp(shade, ((float3)(dot(shade, float3(0.3, 0.6, 0.1)))), 0.45);
			over(c, a, lerp(deep * 0.18, shade, pale), under + hush * inside * (0.1 + 0.22 * filled));
			// 2. what hangs over it, barely
			over(c, a, lerp(base, deep, pale), inside * haze * lit * (0.05 + 0.1 * pale));
			// 3. what glows in it
			float glow = inside * lit * (0.7 + 0.5 * urgent * pulse + 0.25 * live + 0.6 * wake);
			over(c, a, lerp(base, deep * 0.1, pale), vein * glow * 0.85);
			over(c, a, lerp(hot, deep * 0.1, pale), glint * glow * 0.9);
			// 4. the front, and the heat behind it
			over(c, a, lerp(base, deep, pale), inside * wake * 0.045);
			over(c, a, lerp(lerp(base, hot, 0.25) * 1.3, deep * 0.1, pale), inside * front * 0.8 * (1.0 - 0.55 * hush));
			// 5. the edge: a glow leaning inward, then the line itself, hotter as it comes due
#ifdef HG_TUNED
			a *= fk;
			over(c, a, lerp(base, deep * 0.15, pale), inside * exp(d / lerp(0.28, 0.45, pale)) * (0.2 + 0.16 * urgent * pulse + 0.1 * live + 0.6 * pale + 0.3 * dim) * circle_rim);
#else
			over(c, a, lerp(base, deep * 0.15, pale), inside * exp(d / lerp(0.28, 0.45, pale)) * (0.2 + 0.16 * urgent * pulse + 0.1 * live + 0.6 * pale + 0.3 * dim));
#endif
			float3 lc = lerp(lerp(base, hot, 0.55 + 0.45 * urgent), deep * 0.07, pale);
			lc = lerp(lc * (1.0 + (0.35 + 0.5 * urgent * pulse) * (1.0 - pale)), base * (0.75 + 0.25 * filled), hush);
			over(c, a, lc, line_ * lerp(0.92 + 0.08 * pulse, 1.0, pale) * (1.0 - 0.3 * hush));
			// 6. the dark line outside it
			over(c, a, float3(0.02, 0.015, 0.015), key * (0.6 + 0.3 * pale));
			// 7. the hit frame: what is in the ground goes white, and the rim with it; the rest only a little
#ifdef HG_TUNED
			over(c, a, lerp(float3(1.0, 0.97, 0.9) * 1.3, base * 1.1, hush), inside * flash * ((0.07 + 0.5 * vein) * fk + 0.35 * exp(d / 0.4) * circle_rim) * (1.0 - 0.5 * hush));
#else
			over(c, a, lerp(float3(1.0, 0.97, 0.9) * 1.3, base * 1.1, hush), inside * flash * (0.07 + 0.5 * vein + 0.35 * exp(d / 0.4)) * (1.0 - 0.5 * hush));
#endif
			ALBEDO = c;
	#ifdef HG_TUNED
		ALPHA = a * strength * circle_opacity;
#else
		ALPHA = a * strength;
#endif
		}
	}
}