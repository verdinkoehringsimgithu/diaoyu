// Wind swirl: curved gust strokes round a centre, each a comet of air (fat rounded head, long tapering tail)
// with a white core, a pale mint body and a dark teal edge, so it reads on dark and light ground. The strokes
// spiral outward (a burst) or inward (a charge) and spin as they go; their tails grow in, then catch up.
// 1-particle layer; the particle angle turns it.
//   Camera-facing (billboard = true, QuadMesh): a cast's gather, an impact's burst.
//   Flat on the ground (PlaneMesh, local_coords, a few cm above the floor): an area burst, an aura's ground swirl
//   (looping: amount = 2, set fade_in and fade_from).
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fx/shared/common.gdshaderinc"

uniform vec4 core : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform vec4 body : source_color = vec4(0.8, 1.0, 0.93, 1.0);
uniform vec4 rim : source_color = vec4(0.1, 0.5, 0.46, 1.0);
uniform float arms = 6.0; // strokes (up to 12)
uniform float reach_from : hint_range(0.0, 1.0) = 0.25; // radius of the stroke heads at the start, in quad half-widths
uniform float reach_to : hint_range(0.0, 1.0) = 0.9; // and at the end
uniform float ease = 2.5; // > 0: fast start that slows down (a burst); < 0: slow start that speeds up (a charge)
uniform float turns = 0.4; // turns the strokes spin over the lifetime (follows the same ease; < 0 spins the other way)
uniform float span = 1.6; // length of a stroke round the centre, in radians
uniform float drift = 0.15; // how far its tail sits inside the head (> 0: a spiral running outward; < 0: inward)
uniform float thickness = 0.07; // at the head, in quad half-widths
uniform float grow : hint_range(0.01, 1.0) = 0.2; // fraction of the lifetime the tails need to grow in
uniform float catch_from : hint_range(0.0, 1.0) = 0.6; // fraction of the lifetime where the tails start to catch up
uniform float pop : hint_range(0.0, 0.5) = 0.1; // all white for this first fraction of the lifetime
uniform float fade_in : hint_range(0.0, 0.5) = 0.0;
uniform float fade_from : hint_range(0.0, 1.0) = 1.0; // fades out from this fraction of the lifetime (1 = never)
uniform float opacity : hint_range(0.0, 1.0) = 0.9;
uniform bool billboard = false;

varying float age;
varying flat float seed;
varying float turn;

void vertex() {
	age = FX_AGE;
	seed = floor(INSTANCE_CUSTOM.x * 10.0);
	turn = INSTANCE_CUSTOM.x;
	if (billboard) {
		FX_BILLBOARD_ROT(0.0)
	}
}

float curve(float t) {
	return ease > 0.0 ? 1.0 - pow(1.0 - t, ease) : pow(t, -ease);
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float a = atan(p.y, p.x);
	float k = curve(age);
	float spin = turn + turns * TAU * k;
	float tail = span * smoothstep(0.0, grow, age) * (1.0 - smoothstep(catch_from, 1.0, age)); // the stroke's length now
	float pop_now = 1.0 - smoothstep(0.0, max(pop, 0.001), age);
	float best = 0.0;
	vec3 col = body.rgb;
	for (int i = 0; i < 12; i++) {
		if (float(i) >= arms) {
			break;
		}
		float h1 = fx_hash(vec2(float(i), 3.0 + seed));
		float h2 = fx_hash(vec2(float(i), 9.0 + seed));
		float head_r = mix(reach_from, reach_to, k) * mix(0.78, 1.05, h1);
		float head_a = spin + (float(i) + 0.35 * h2) * TAU / arms;
		float len = tail * mix(0.65, 1.0, h2);
		float phi = mod(sign(turns + 1e-4) * (head_a - a), TAU); // radians behind the head, along the spin
		float s = phi / max(len, 0.001); // 0 at the head, 1 at the tip of the tail
		float rc = head_r - drift * phi; // the stroke's centre line
		float w = thickness * mix(0.7, 1.15, h1) * (1.0 - 0.5 * age) * (1.0 + 0.4 * pop_now);
		w *= s < 0.0 ? 0.0 : (s < 0.1 ? sqrt(s / 0.1) : pow(max(1.0 - (s - 0.1) / 0.9, 0.0), 1.3)); // round head, long taper
		float d = abs(r - rc) / max(w, 0.0001); // 0 on the centre line, 1 on the edge
		float aa = clamp(fwidth(d) * 1.5, 0.001, 0.5);
		float in_s = (1.0 - smoothstep(1.0 - aa, 1.0, d)) * step(s, 1.0);
		if (in_s > best) {
			best = in_s;
			vec3 c = mix(core.rgb, body.rgb, smoothstep(0.3 + 0.3 * pop_now - aa, 0.3 + 0.3 * pop_now, d + 0.4 * s));
			col = mix(c, rim.rgb, smoothstep(0.66 - aa, 0.66, d) * (1.0 - pop_now));
		}
	}
	float alpha = best * opacity;
	if (fade_from < 1.0) {
		alpha *= 1.0 - smoothstep(fade_from, 1.0, age);
	}
	if (fade_in > 0.0) {
		alpha *= smoothstep(0.0, fade_in, age);
	}
	if (billboard) {
		alpha *= FX_SOFT;
	}
	ALBEDO = col;
	ALPHA = alpha;
}
