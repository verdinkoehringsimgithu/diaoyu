// Puddle of acid on the ground: a wobbling blob-edged sheet with a dark edge and lighter patches drifting
// over it, fizzing with small bubbles that swell and pop. It spreads out, lingers, then dries up from the
// edge in. Put it on a horizontal PlaneMesh a few cm above the floor (1-particle layer, local_coords; no
// depth fade, it is meant to lie on geometry). Looping: amount = 2, spread = 0, set fade_in.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fx/shared/common.gdshaderinc"

uniform vec4 core : source_color = vec4(0.93, 1.0, 0.62, 1.0); // glints and pop rings
uniform vec4 body : source_color = vec4(0.3, 0.8, 0.08, 1.0);
uniform vec4 sheen : source_color = vec4(0.55, 0.98, 0.2, 1.0); // lighter patches, bubbles
uniform vec4 rim : source_color = vec4(0.06, 0.4, 0.1, 1.0); // edge, bubble outlines
uniform float bubbles = 7.0; // bubble cells across the plane (0 = none)
uniform float fizz = 1.8; // bubble cycles per second
uniform float spread : hint_range(0.0, 1.0) = 0.15; // fraction of the lifetime it needs to spread out (0 = full size at once)
uniform float fade_from : hint_range(0.0, 1.0) = 0.65; // fraction of the lifetime where it starts to dry up
uniform float fade_in : hint_range(0.0, 0.5) = 0.0; // fades in over this fraction (looping layers cross-fade)
uniform float delay : hint_range(0.0, 0.9) = 0.0; // stays hidden for this fraction of the lifetime
uniform float opacity = 1.0;

varying float age;
varying flat float seed;

void vertex() {
	age = FX_AGE;
	seed = floor(INSTANCE_CUSTOM.x * 10.0);
}

void fragment() {
	float t = clamp((age - delay) / (1.0 - delay), 0.0, 1.0);
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	vec2 dir = p / max(r, 0.001);
	float grow = spread > 0.0 ? 1.0 - pow(1.0 - clamp(t / spread, 0.0, 1.0), 2.5) : 1.0;
	float dry = smoothstep(fade_from, 1.0, t);
	float lumps = fx_noise(dir * 1.8 + seed) + 0.35 * fx_noise(dir * 4.5 - seed + TIME * 0.6);
	float d = r / max(0.92 * mix(0.25, 1.0, grow) * (0.62 + 0.28 * lumps) * (1.0 - 0.5 * dry), 0.0001);
	float aa = min(fwidth(d) * 1.5, 0.5);
	vec3 col = mix(body.rgb, sheen.rgb, step(0.56, fx_fbm(p * 3.0 + seed + vec2(TIME * 0.25, -TIME * 0.15))));

	vec2 g = p * bubbles * 0.5 + seed * 0.37;
	vec2 cell = floor(g);
	float h1 = fx_hash(cell), h2 = fx_hash(cell + 17.0);
	float cycle = TIME * fizz * (0.6 + 0.8 * h2) + h1 * 7.0;
	float ph = fract(cycle);
	float on = step(0.4, fx_hash(cell + 31.0 + floor(cycle))) * step(d, 0.72) * step(0.5, bubbles); // not every cell, not on the edge
	float full = 0.2 * mix(0.5, 1.0, h1);
	float br = full * smoothstep(0.0, 0.7, ph);
	vec2 bp = fract(g) - 0.5 - (vec2(h1, h2) - 0.5) * 0.24;
	float bd = length(bp);
	float swell = step(ph, 0.8) * on;
	float fill = (1.0 - step(br, bd)) * swell;
	float glint = (1.0 - step(br * 0.25, length(bp + vec2(0.3, 0.3) * br))) * swell;
	float pk = clamp((ph - 0.8) / 0.2, 0.0, 1.0);
	float ring = (1.0 - step(0.035, abs(bd - full * (1.0 + 0.9 * pk)))) * step(0.8, ph) * (1.0 - pk) * on;
	col = mix(col, sheen.rgb, fill);
	col = mix(col, rim.rgb, fill * step(br * 0.72, bd));
	col = mix(col, core.rgb, max(glint, ring));
	col = mix(col, rim.rgb, smoothstep(0.86 - aa, 0.86, d));

	float alpha = (1.0 - smoothstep(1.0 - aa, 1.0, d)) * step(delay, age) * (1.0 - smoothstep(mix(fade_from, 1.0, 0.6), 1.0, t)) * opacity;
	if (fade_in > 0.0) {
		alpha *= smoothstep(0.0, fade_in, t);
	}
	ALBEDO = col;
	ALPHA = alpha;
}
