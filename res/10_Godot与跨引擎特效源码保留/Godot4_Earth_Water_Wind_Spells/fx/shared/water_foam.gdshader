// Clump of white foam (camera-facing, many-particle layer): a cluster of round bubbles with a pale blue
// shaded side, a white glint and a thin blue outline (so it reads on light ground). It swells in, then
// the bubbles pop one by one until nothing is left. Give the particles a random angle: it is the seed.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fx/shared/common.gdshaderinc"

uniform vec4 core : source_color = vec4(0.97, 1.0, 1.0, 1.0);
uniform vec4 body : source_color = vec4(0.68, 0.86, 0.98, 1.0); // shaded side of each bubble
uniform vec4 rim : source_color = vec4(0.1, 0.38, 0.72, 1.0); // outline
uniform float pop_from : hint_range(0.0, 1.0) = 0.35; // the first bubbles pop here
uniform float delay : hint_range(0.0, 0.9) = 0.0; // stays hidden for this fraction of the lifetime
uniform float opacity = 1.0;

varying float age;
varying float live;
varying flat float seed;

void vertex() {
	live = step(delay, FX_AGE);
	age = clamp((FX_AGE - delay) / (1.0 - delay), 0.0, 1.0);
	seed = INSTANCE_CUSTOM.x * 13.0;
	VERTEX.xy *= mix(0.4, 1.0, 1.0 - pow(1.0 - min(age * 4.0, 1.0), 2.0));
	FX_BILLBOARD_ROT(0.0)
}

void fragment() {
	vec2 p = vec2(UV.x * 2.0 - 1.0, 1.0 - UV.y * 2.0);
	float best = 9.0;
	vec2 at = vec2(0.0);
	float size = 1.0;
	for (int i = 0; i < 7; i++) { // the nearest bubble that is still there
		float fi = float(i);
		vec2 c = (vec2(fx_hash(vec2(fi, seed)), fx_hash(vec2(fi + 11.0, seed))) - 0.5) * (i == 0 ? 0.2 : 1.05);
		float rad = mix(0.16, 0.36, fx_hash(vec2(fi + 23.0, seed))) * (i == 0 ? 1.3 : 1.0);
		float gone = step(i == 0 ? 0.92 : mix(pop_from, 0.95, fx_hash(vec2(fi + 37.0, seed))), age); // the middle one goes last
		float d = length(p - c) / rad;
		if (gone < 0.5 && d < best) {
			best = d;
			at = c;
			size = rad;
		}
	}
	float aa = clamp(fwidth(best) * 1.5, 0.001, 0.4); // never 0: smoothstep(e, e, x) is undefined and draws solid boxes in Compatibility
	vec2 h = (p - at) / size;
	vec3 col = mix(core.rgb, body.rgb, step(0.3, dot(h, vec2(0.6, -0.6))));
	col = mix(col, vec3(1.0), 1.0 - step(0.22, length(h - vec2(-0.35, 0.35))));
	col = mix(col, rim.rgb, smoothstep(0.82 - aa, 0.82, best));
	ALBEDO = col;
	ALPHA = (1.0 - smoothstep(1.0 - aa, 1.0, best)) * opacity * live * (1.0 - smoothstep(0.9, 1.0, age)) * FX_SOFT;
}
