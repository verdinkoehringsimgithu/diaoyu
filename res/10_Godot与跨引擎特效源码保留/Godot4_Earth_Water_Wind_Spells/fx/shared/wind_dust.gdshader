// Wind dust: a soft, see-through smear of blown dust, streaked along the way it travels. Not a lumpy cloud
// (puff.gdshader reads as earth and Pack 1's landing dust): thin at the edges, gone in wisps as it ages.
// A pale tone and a darker grey-green one, so it shows on dark and on light ground.
// Many-particle layer, CPUParticles3D with particle_flag_align_y (VEL): the quad's height lies along the velocity,
// so a quad wider than tall makes a front of dust, a tall one a streak. Give the particles a random angle: it seeds the streaks.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fx/shared/common.gdshaderinc"

uniform vec4 light : source_color = vec4(0.9, 0.92, 0.86, 1.0);
uniform vec4 dark : source_color = vec4(0.5, 0.56, 0.52, 1.0);
uniform float opacity : hint_range(0.0, 1.0) = 0.6;
uniform float streaks = 4.0; // across the smear: more = finer streaks

varying float age;
varying flat float seed;

void vertex() {
	age = FX_AGE;
	seed = INSTANCE_CUSTOM.x * 13.0;
	VERTEX.xy *= mix(0.55, 1.15, 1.0 - pow(1.0 - age, 2.0)); // spreads out as it drifts
	FX_ALIGN_VELOCITY
}

void fragment() {
	vec2 p = vec2(UV.x * 2.0 - 1.0, 1.0 - UV.y * 2.0); // +y = the front, where it is heading
	float n = fx_fbm(vec2(p.x * streaks + seed, p.y * 0.8 - age * 2.0 + seed)); // streaks along the travel
	float body = 1.0 - length(vec2(p.x, p.y * (p.y > 0.0 ? 1.2 : 0.85))); // a blunt front, a longer thinning back
	float dens = smoothstep(0.0, 0.6, body) * (0.25 + n) - 0.55 * age; // thins into wisps as it ages
	vec3 col = mix(dark.rgb, light.rgb, smoothstep(0.35, 0.65, n + 0.2 * p.y));
	ALBEDO = col;
	ALPHA = clamp(dens * 1.6, 0.0, 1.0) * opacity * smoothstep(0.0, 0.06, age) * (1.0 - smoothstep(0.75, 1.0, age)) * FX_SOFT;
}
