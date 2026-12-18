// Splash of water (1-particle layer): a sheet of water bursts out as a ring, its open middle widening,
// its edge breaking into fingers that fling drops on; white foam along the crest, a glossy blue body,
// a thin teal sheet round the hole and a navy outline (so it reads on light ground too). The first
// frames are a solid white-blue flash. The particle angle turns it and seeds the splash: how many fingers
// (fingers - 1 to fingers + 1), how long each is and where it points, so no two splashes match.
// Camera-facing on a QuadMesh; set billboard = false and use a PlaneMesh a few cm above the floor for
// a splash on the ground.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fx/shared/common.gdshaderinc"

uniform vec4 core : source_color = vec4(0.92, 0.98, 1.0, 1.0); // foam crest, first flash
uniform vec4 body : source_color = vec4(0.16, 0.56, 0.96, 1.0);
uniform vec4 rim : source_color = vec4(0.03, 0.18, 0.48, 1.0); // outline
uniform vec4 shallow : source_color = vec4(0.3, 0.84, 0.92, 1.0); // the thin sheet round the hole
uniform float fingers = 8.0; // each splash gets one more or one less at random
uniform float jag : hint_range(0.0, 0.9) = 0.6; // how much shorter the shortest finger is (0 = even); each splash scales it by 0.65 to 1.4
uniform float hole : hint_range(0.0, 0.95) = 0.72; // how wide the open middle gets, against the sheet
uniform float delay : hint_range(0.0, 0.9) = 0.0; // stays hidden for this fraction of the lifetime
uniform bool billboard = true;
uniform bool flash = true; // a solid white-blue flash on the first frames (off for splashes that keep coming)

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

void fragment() {
	float t = clamp((age - delay) / (1.0 - delay), 0.0, 1.0);
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	vec2 dir = p / max(r, 0.0001);
	float burst = 1.0 - pow(1.0 - clamp(t * 2.2, 0.0, 1.0), 3.0); // out in the first ~45% of its life
	float count = fingers + floor(fx_hash(vec2(seed, 3.0)) * 2.999) - 1.0;
	float jg = min(jag * mix(0.65, 1.4, fx_hash(vec2(seed, 7.0))), 0.9);
	float n = fract(atan(p.y, p.x) / TAU + turn / TAU) * count;
	float sheet = mix(0.22, 0.58, burst) * (1.0 + 0.3 * (fx_noise(dir * 2.7 + vec2(seed, t * 3.0)) - 0.5)); // lumpy, noise round a circle: no seam
	float fly = smoothstep(0.2, 1.0, t);
	float len = 0.0; // how far the fingers reach out past the sheet here
	float drop = 9.0;
	float far = 9.0;
	float glint = 9.0;
	for (int k = -1; k <= 1; k++) { // this finger and its two neighbours: a finger off its axis reaches over the border
		float i = floor(n) + float(k);
		float id = mod(i, count);
		float h = fx_hash(vec2(id, 5.0 + seed));
		float off = n - i - 0.5 - (fx_hash(vec2(id, 19.0 + seed)) - 0.5) * 0.6; // the axis wanders up to 0.3 of a finger width
		float reach = sheet * mix(0.28, 0.5, burst) * mix(1.0 - jg, 1.0, h);
		len = max(len, reach * (1.0 - smoothstep(0.35, 0.85, t)) * pow(max(1.0 - abs(off) * 2.0, 0.0), 2.2)); // fingers break up into drops
		float lateral = off * TAU / count * r; // distance from the finger's axis
		float tip = sheet + reach + 0.05 + fly * 0.22 * (0.5 + h);
		drop = min(drop, length(vec2(r - tip, lateral)) / ((0.055 - 0.025 * fly) * step(0.3, h)));
		far = min(far, length(vec2(r - tip - 0.07 - fly * 0.12, lateral)) / ((0.032 - 0.015 * fly) * step(0.65, h)));
		glint = min(glint, length(vec2(r - tip + 0.02, lateral - 0.015)) / 0.055);
	}
	float edge = sheet + len;
	float hole_r = sheet * hole * smoothstep(0.06, 0.6, t);
	float s = (r - hole_r) / max(edge - hole_r, 0.0001); // 0 at the hole, 1 on the outer edge
	float aa = clamp(fwidth(s) * 1.5, 0.001, 0.3); // never 0: smoothstep(e, e, x) is undefined and draws solid boxes in Compatibility
	float shape = smoothstep(0.0, aa, s) * (1.0 - smoothstep(1.0 - aa, 1.0, s));
	float drops = max(1.0 - step(1.0, drop), 1.0 - step(1.0, far));

	vec3 col = mix(shallow.rgb, body.rgb, smoothstep(0.3 - aa, 0.3, s));
	col = mix(col, core.rgb, smoothstep(0.66 - aa, 0.66, s)); // foam on the crest
	col = mix(col, core.rgb, step(0.4, s) * step(s, 0.52) * step(0.55, dot(dir, vec2(-0.7, 0.7)))); // glossy highlight, upper left
	col = mix(col, rim.rgb, smoothstep(0.86 - aa, 0.86, s));
	col = mix(col, mix(body.rgb, rim.rgb, smoothstep(0.55, 0.75, drop)), drops * (1.0 - shape));
	col = mix(col, core.rgb, drops * (1.0 - shape) * (1.0 - step(0.35, glint)));
	ALBEDO = flash ? mix(core.rgb, col, smoothstep(0.04, 0.14, t)) : col;
	float alpha = max(shape * mix(0.75, 1.0, smoothstep(0.0, 0.3, s)), drops) * step(delay, age) * (1.0 - smoothstep(0.7, 1.0, t));
	if (billboard) {
		alpha *= FX_SOFT;
	}
	ALPHA = alpha;
}
