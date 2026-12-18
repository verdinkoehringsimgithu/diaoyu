// Band of water round a ring, on an open CylinderMesh (top_radius = bottom_radius = 1, height = 1, no caps;
// 1-particle layer, local_coords, no particle angle). The shader sets the radius and height, so one mesh
// does all three shapes. It stands on the layer's origin.
//   Crown   one-shot: a ring of water jumps up round a splash, its top flaring out (flare) and breaking
//           into fingers that fling drops (fingers > 0).
//   Wave    one-shot: the ring runs out (radius_to), swells up and sinks back, foam rolling on its crest.
//   Ribbon  looping: arc < 1 and spin: a ribbon of water flows round and round, tapered at both ends.
//           amount = 2 with fade_in and fade_from, so the two copies cross-fade.
// The inside of the far side is deeper blue, so it reads as a sheet of water from any side.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fx/shared/common.gdshaderinc"

uniform vec4 core : source_color = vec4(0.92, 0.98, 1.0, 1.0); // foam
uniform vec4 body : source_color = vec4(0.16, 0.56, 0.96, 1.0);
uniform vec4 rim : source_color = vec4(0.03, 0.18, 0.48, 1.0); // outline, the inside
uniform vec4 shallow : source_color = vec4(0.3, 0.84, 0.92, 1.0); // lighter water under the crest, streaks
uniform float radius_from = 0.3; // metres
uniform float radius_to = 0.3;
uniform float ease = 2.5; // higher = faster start, slower finish
uniform float height = 0.5; // metres, fingers and drops included
uniform float rise : hint_range(0.0, 1.0) = 0.15; // fraction of the lifetime it needs to jump up (0 = up at once)
uniform float sink_from : hint_range(0.0, 1.0) = 1.0; // from here it sinks back into the ground (1 = never)
uniform float flare = 0.0; // the top opens out: its radius is (1 + flare) times the foot's
uniform float arc : hint_range(0.0, 1.0) = 1.0; // fraction of the ring the water covers (ribbons < 1)
uniform float spin = 0.0; // turns per second the water flows round
uniform float fingers = 0.0; // fingers along the top edge, each flinging a drop (0 = a smooth foam crest)
uniform float waves = 4.0; // bumps along the top edge
uniform float crest : hint_range(0.0, 1.0) = 0.22; // foam band on top, as a fraction of the sheet's height
uniform float lift = 0.0; // ribbons: metres the band rises and falls on its way round
uniform float opacity = 0.92;
uniform float fade_in : hint_range(0.0, 0.5) = 0.0;
uniform float fade_from : hint_range(0.0, 1.0) = 0.7;
uniform float delay : hint_range(0.0, 0.9) = 0.0; // stays hidden for this fraction of the lifetime

varying float t;
varying float live;
varying float u;
varying float v;
varying float tall; // current height in metres
varying float around; // current circumference in metres

void vertex() {
	float age = FX_AGE;
	live = step(delay, age);
	t = clamp((age - delay) / (1.0 - delay), 0.0, 1.0);
	float radius = mix(radius_from, radius_to, 1.0 - pow(1.0 - t, ease));
	float up = (rise > 0.0 ? 1.0 - pow(1.0 - clamp(t / rise, 0.0, 1.0), 2.0) : 1.0) * (1.0 - smoothstep(sink_from, 1.0, t));
	u = UV.x;
	v = VERTEX.y + 0.5; // 0 at the foot, 1 at the top
	tall = height * max(up, 0.001);
	float rr = radius * (1.0 + flare * v);
	around = TAU * rr;
	float bob = lift * sin((u - TIME * spin) * TAU * 2.0);
	VERTEX = vec3(VERTEX.x * rr, v * tall + bob, VERTEX.z * rr);
}

void fragment() {
	float y = v * tall; // metres up the band
	bool ribbon = arc < 0.999;
	float k = fract(u - TIME * spin) / max(arc, 0.001); // 0..1 along the ribbon
	float taper = ribbon ? smoothstep(0.0, 0.25, k) * (1.0 - smoothstep(0.7, 1.0, k)) * step(k, 1.0) : 1.0;
	float bump = 0.5 + 0.5 * sin(u * TAU * waves + TIME * 3.0);
	float top = tall * (fingers > 0.0 ? 0.62 : 1.0) * mix(0.86, 1.0, bump); // the sheet's top edge
	float fu = fract(u * fingers);
	float h = fx_hash(vec2(floor(u * fingers), 3.0));
	float side = (fu - 0.5) * around / max(fingers, 1.0); // metres from the finger's axis
	float reach = tall * 0.3 * mix(0.45, 1.0, h) * step(0.5, fingers);
	float edge = top + reach * pow(max(1.0 - abs(side) / 0.09, 0.0), 1.5);
	float drop = length(vec2(side, y - (top + reach + 0.05 + 0.1 * t))) / (0.05 * step(0.35, h) * step(0.5, fingers) + 0.0001);
	float lo = ribbon ? tall * 0.5 * (1.0 - taper) : 0.0; // a ribbon is a band round half height that narrows to its ends
	float hi = ribbon ? tall * 0.5 * (1.0 + taper) : edge;
	float d = (hi - y) / max(hi - lo, 0.0001); // 0 on the top edge, 1 on the bottom
	float aa = clamp(fwidth(d) * 1.5, 0.001, 0.3); // never 0: smoothstep(e, e, x) is undefined and draws solid boxes in Compatibility
	float shape = smoothstep(0.0, aa, d) * smoothstep(0.0, aa, 1.0 - d) * step(0.0001, taper);
	float a = (u - TIME * spin) * TAU; // streaks drawn round a circle, so they have no seam where u wraps
	float streak = step(0.72, fx_noise(vec2(cos(a), sin(a)) * around * 0.35 + vec2(0.0, y * 9.0 / max(tall, 0.05) - TIME * 2.0)));
	vec3 col = mix(mix(body.rgb, rim.rgb, 0.3), body.rgb, smoothstep(0.85, 0.6, d)); // deeper near the foot
	col = mix(col, shallow.rgb, max(streak * 0.6, smoothstep(0.45, 0.3, d)));
	col = mix(col, core.rgb, step(d, crest) * step(0.0001, crest)); // foam on top
	float line = ribbon ? max(smoothstep(0.1, 0.0, d), smoothstep(0.9, 1.0, d)) : smoothstep(0.035, 0.0, d);
	col = mix(col, rim.rgb, line); // outline
	if (!FRONT_FACING) {
		col = mix(col, rim.rgb, 0.45); // the inside of the far side
	}
	float drops = (1.0 - step(1.0, drop)) * (1.0 - shape);
	col = mix(col, mix(core.rgb, rim.rgb, smoothstep(0.6, 0.8, drop)), drops);
	float window = (fade_in > 0.0 ? smoothstep(0.0, fade_in, t) : 1.0) * (1.0 - smoothstep(fade_from, 1.0, t));
	ALBEDO = col;
	ALPHA = max(shape, drops) * opacity * window * live;
}
