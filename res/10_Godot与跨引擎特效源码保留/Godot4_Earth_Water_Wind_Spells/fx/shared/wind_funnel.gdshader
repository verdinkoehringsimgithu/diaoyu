// Wind funnel: bands of air spiralling round and up a cone or a cylinder (CylinderMesh without caps, ~24 radial
// segments and a few rings; set `height` to the mesh's). The bands run round at `spin` turns a second; the far
// side shows through, dimmer, so it reads as a spinning column from every side. `dust` colours its foot.
// One-shot: it rises from the ground over `grow`, sways, and from `unwind_from` it opens out and fades.
// Looping (amount = 2, set fade = 0.5): the two particles cross-fade, so it keeps turning until stop().
// 1-particle layer, local_coords, placed so the mesh's foot is on the ground (layer at y = height / 2).
//   tornado: a cone (top_radius > bottom_radius).  aura, hasted: a cylinder of short streaks (dashes > 0).
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fx/shared/common.gdshaderinc"

uniform vec4 core : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform vec4 body : source_color = vec4(0.8, 1.0, 0.93, 1.0);
uniform vec4 rim : source_color = vec4(0.1, 0.5, 0.46, 1.0);
uniform vec4 dust : source_color = vec4(0.72, 0.7, 0.62, 0.0); // tints the foot; alpha = how much
uniform float height = 3.0; // the mesh's height
uniform float bands = 3.0; // strands round the funnel
uniform float twist = 1.0; // turns a strand makes from the foot to the top
uniform float spin = 1.5; // turns a second (< 0: the other way)
uniform float width : hint_range(0.05, 1.0) = 0.35; // of a band, against the gap between bands
uniform float dashes = 0.0; // breaks each band into this many streaks from the foot to the top (0 = unbroken; needs twist > 0)
uniform float veil : hint_range(0.0, 1.0) = 0.1; // faint fill between the bands
uniform float sway = 0.12; // metres the top snakes about
uniform float grow : hint_range(0.0, 1.0) = 0.0; // fraction of the lifetime it needs to rise from the ground (0 = at once)
uniform float unwind_from : hint_range(0.0, 1.0) = 1.0; // fraction of the lifetime where it opens out and fades (1 = never)
uniform float fade : hint_range(0.0, 0.5) = 0.0; // fades in and out over this fraction of the lifetime (looping layers cross-fade)
uniform float opacity : hint_range(0.0, 1.0) = 0.9;
uniform float back_dim : hint_range(0.0, 1.0) = 0.45; // the far side's opacity against the near side's

varying float h; // 0 at the foot, 1 at the top
varying float age;
varying float open;

void vertex() {
	age = FX_AGE;
	h = VERTEX.y / height + 0.5;
	float rise = grow > 0.0 ? 1.0 - pow(1.0 - clamp(age / grow, 0.0, 1.0), 2.0) : 1.0;
	open = unwind_from < 1.0 ? smoothstep(unwind_from, 1.0, age) : 0.0;
	VERTEX.xz *= mix(0.35, 1.0, rise) * (1.0 + open * (0.3 + 0.9 * h));
	VERTEX.y = (h * rise * (1.0 + 0.25 * open) - 0.5) * height;
	VERTEX.xz += sway * h * h * vec2(sin(TIME * 2.3 + h * 2.0), cos(TIME * 1.7 + h * 2.6));
}

void fragment() {
	float q = (UV.x - twist * h + TIME * spin) * bands; // across the bands
	float id = mod(floor(q), bands);
	float lateral = abs(fract(q) - 0.5) * 2.0; // 0 in the middle of a band, 1 halfway to the next
	float w = width * (1.0 - 0.6 * open);
	if (dashes > 0.0) {
		float g = fract(h * dashes + fx_hash(vec2(id, 5.0))); // along the band (it spins round, so the streaks do): 0 at the head
		w *= g < 0.65 ? (g < 0.06 ? sqrt(g / 0.06) : 1.0 - (g - 0.06) / 0.59) : 0.0;
	}
	float d = lateral / max(w, 0.0001); // 0 in the middle of a band, 1 on its edge
	float aa = clamp(fwidth(d) * 1.5, 0.001, 0.5);
	float band = 1.0 - smoothstep(1.0 - aa, 1.0, d);
	vec3 col = mix(core.rgb, body.rgb, smoothstep(0.3 - aa, 0.3, d));
	col = mix(col, rim.rgb, smoothstep(0.68 - aa, 0.68, d));
	col = mix(body.rgb, col, band);
	col = mix(col, dust.rgb, dust.a * (1.0 - smoothstep(0.0, 0.4, h)));
	float a = max(band, veil);
	if (!FRONT_FACING) {
		a *= back_dim;
		col = mix(col, rim.rgb, 0.35);
	}
	a *= smoothstep(0.0, 0.05, h) * (1.0 - smoothstep(0.8, 1.0, h)) * (1.0 - open) * opacity;
	if (fade > 0.0) {
		a *= smoothstep(0.0, fade, age) * (1.0 - smoothstep(1.0 - fade, 1.0, age));
	}
	ALBEDO = col;
	ALPHA = a;
}
