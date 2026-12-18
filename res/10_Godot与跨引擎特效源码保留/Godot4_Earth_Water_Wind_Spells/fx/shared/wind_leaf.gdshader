// Leaf caught in the wind: a pointed leaf with a stem in flat tones (a lit half, a shaded half, a dark midrib
// and outline) that tumbles: it flips over and over, showing its paler underside. Many-particle,
// camera-facing layer; give the particles a random angle and spin (angular velocity): the spin turns the leaf
// and drives the tumble. anim_offset 0..1 picks each leaf's shade between `light` and `light2`.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fx/shared/common.gdshaderinc"

uniform vec4 light : source_color = vec4(0.58, 0.86, 0.3, 1.0);
uniform vec4 light2 : source_color = vec4(0.86, 0.9, 0.36, 1.0); // the other end of the range of shades
uniform vec4 dark : source_color = vec4(0.25, 0.56, 0.2, 1.0);
uniform vec4 under : source_color = vec4(0.78, 0.92, 0.55, 1.0); // the underside
uniform vec4 edge : source_color = vec4(0.07, 0.28, 0.12, 1.0);
uniform float tumble = 1.6; // flips per radian of spin
uniform float shrink_from : hint_range(0.0, 1.0) = 0.75; // shrinks away from this fraction of the lifetime
uniform float appear_at : hint_range(0.0, 0.9) = 0.0; // hidden until this fraction of the lifetime

varying float age;
varying float shade;
varying float flip;

void vertex() {
	age = FX_AGE;
	shade = INSTANCE_CUSTOM.z;
	float c = cos(INSTANCE_CUSTOM.x * tumble + shade * 40.0);
	flip = c;
	VERTEX.x *= sign(c) * max(abs(c), 0.15); // seen edge-on, then from the back
	VERTEX.xy *= 1.0 - smoothstep(shrink_from, 1.0, age);
	FX_BILLBOARD
}

void fragment() {
	vec2 p = vec2(UV.x * 2.0 - 1.0, 1.0 - UV.y * 2.0); // +y = the tip
	float v = (p.y + 0.7) / 1.65; // 0 at the foot of the blade, 1 at the tip
	float hw = 0.62 * pow(max(sin(PI * clamp(v, 0.0, 1.0)), 0.0), 0.7) * (1.0 - 0.3 * v) * step(0.0, v) * step(v, 1.0);
	float d = abs(p.x) / max(hw, 0.0001); // 0 on the midrib, 1 on the edge
	float aa = clamp(fwidth(d) * 1.5, 0.001, 0.5);
	float blade = 1.0 - smoothstep(1.0 - aa, 1.0, d);
	float stem = (1.0 - smoothstep(0.05, 0.08, abs(p.x))) * step(-0.98, p.y) * step(p.y, -0.6);
	vec3 col = flip > 0.0 ? mix(mix(light.rgb, light2.rgb, shade), dark.rgb, step(0.0, p.x)) : under.rgb;
	col = mix(col, edge.rgb, (1.0 - smoothstep(0.035, 0.07, abs(p.x))) * step(0.0, flip) * 0.8); // midrib, on the top side
	col = mix(col, edge.rgb, smoothstep(0.72 - aa, 0.72, d));
	col = mix(col, edge.rgb, stem * (1.0 - blade));
	ALBEDO = col;
	ALPHA = max(blade, stem) * step(appear_at, age) * FX_SOFT;
}
