// Wind wisp: a speed line of air that flies head first. A thin brush stroke with a rounded head and a long
// tail that bends a little, white along its middle, pale mint, with a dark teal edge so it reads on light
// ground too. Its tail shoots out behind the head, then whips in after it (it is gone when they meet).
// Many-particle layer on a tall thin QuadMesh, CPUParticles3D with particle_flag_align_y (like spark.gdshader):
// width = the head, height = the full length. Give the particles a random angle: it seeds the bend.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://fx/shared/common.gdshaderinc"

uniform vec4 core : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform vec4 body : source_color = vec4(0.8, 1.0, 0.93, 1.0);
uniform vec4 rim : source_color = vec4(0.1, 0.5, 0.46, 1.0);
uniform float bend : hint_range(0.0, 0.6) = 0.25; // how far the tail curves off to one side, in quad half-widths
uniform float grow : hint_range(0.01, 1.0) = 0.25; // fraction of the lifetime the tail needs to shoot out
uniform float catch_from : hint_range(0.0, 1.0) = 0.5; // fraction of the lifetime where the tail starts to whip in
uniform float opacity : hint_range(0.0, 1.0) = 0.9;
uniform float appear_at : hint_range(0.0, 0.9) = 0.0; // hidden until this fraction of the lifetime

varying float age;
varying flat float seed;

void vertex() {
	age = FX_AGE;
	seed = INSTANCE_CUSTOM.x * 13.0;
	FX_ALIGN_VELOCITY
}

void fragment() {
	float x = UV.x * 2.0 - 1.0;
	float y = UV.y; // 0 at the leading end, 1 at the far end of the quad
	float len = smoothstep(0.0, grow, age);
	float back = 0.9 * smoothstep(catch_from, 1.0, age); // the tail end runs up to the head
	float t = (y - 0.04) / max(len - back, 0.001); // 0 at the head, 1 at the tail
	float bow = bend * sin(seed) * t * t; // the tail curls off to one side
	float w = t < 0.0 ? 0.0 : (t < 0.08 ? sqrt(t / 0.08) : pow(max(1.0 - (t - 0.08) / 0.92, 0.0), 0.9));
	w *= 0.9 * (1.0 - 0.4 * age);
	float d = abs(x - bow) / max(w, 0.0001);
	float aa = clamp(fwidth(d) * 1.5, 0.001, 0.5);
	vec3 col = mix(core.rgb, body.rgb, smoothstep(0.32 - aa, 0.32, d + 0.5 * t));
	col = mix(col, rim.rgb, smoothstep(0.7 - aa, 0.7, d));
	ALBEDO = col;
	ALPHA = (1.0 - smoothstep(1.0 - aa, 1.0, d)) * step(t, 1.0) * opacity * (1.0 - smoothstep(0.85, 1.0, age)) * step(appear_at, age) * FX_SOFT;
}
