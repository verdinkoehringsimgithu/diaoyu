// REEBOO Stylized VFX - lightning bolt on a tall QuadMesh whose bottom sits at the node's origin.
// The quad turns around its own Y axis to face the camera, and the bolt re-forks
// `flicker_rate` times a second. Drawn by a one-particle GPUParticles3D for its fade-out.
shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled;

uniform vec4 color : source_color = vec4(0.55, 0.7, 1.0, 1.0);
uniform vec4 core_color : source_color = vec4(1.0);
uniform float emission_energy : hint_range(0.0, 30.0) = 6.0;
uniform sampler2D noise_texture : hint_default_white, filter_linear, repeat_enable;
// Sideways wander, in quad widths.
uniform float jaggedness : hint_range(0.0, 1.0) = 0.3;
uniform float core_width : hint_range(0.001, 0.2) = 0.025;
uniform float glow_width : hint_range(0.01, 0.5) = 0.09;
uniform float flicker_rate = 16.0;
uniform float branch_amount : hint_range(0.0, 1.0) = 0.7;
// Give each bolt layer its own seed so stacked bolts fork differently.
uniform float seed = 0.0;
// Fades the bottom (UV.y = 1) end over this share of the quad; 0 = bolt runs right to the end (ground strikes).
uniform float end_fade : hint_range(0.0, 0.5) = 0.0;
// Fades the bolt where it nears a surface (floor, wall) over this many metres; 0 = off (bolts that strike the ground).
uniform float proximity_fade : hint_range(0.0, 2.0) = 0.0;
// Share of the bolt's life after which it has settled from the wide white contact flash to a thin, dimmer bolt
// (0 = keep the contact width for the whole life).
uniform float settle : hint_range(0.0, 1.0) = 0.0;
uniform sampler2D depth_texture : hint_depth_texture;

varying float v_age;
varying float v_seed;

void vertex() {
	v_age = clamp(INSTANCE_CUSTOM.y / max(INSTANCE_CUSTOM.w, 0.0001), 0.0, 1.0);
	v_seed = fract(sin(float(INSTANCE_ID) * 12.9898 + 78.233) * 43758.5453);
	vec3 pos = MODEL_MATRIX[3].xyz;
	vec3 axis = MODEL_MATRIX[1].xyz;
	float axis_len = length(axis);
	axis = axis_len > 0.00001 ? axis / axis_len : vec3(0.0, 1.0, 0.0);
	vec3 side = cross(axis, normalize(CAMERA_POSITION_WORLD - pos));
	side = length(side) > 0.0001 ? normalize(side) : normalize(INV_VIEW_MATRIX[0].xyz);
	vec3 fwd = cross(side, axis);
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(
			vec4(side * length(MODEL_MATRIX[0].xyz), 0.0),
			vec4(axis * axis_len, 0.0),
			vec4(fwd * length(MODEL_MATRIX[2].xyz), 0.0),
			vec4(pos, 1.0));
	MODELVIEW_NORMAL_MATRIX = mat3(MODELVIEW_MATRIX);
}

// Sideways offset of the bolt at height y (0 = top, 1 = ground), pinned at the strike point.
float bolt_path(float y, float sd) {
	float o = 0.0;
	float amp = 1.0;
	float freq = 1.3;
	for (int i = 0; i < 5; i++) {
		o += (texture(noise_texture, vec2(y * freq, sd * 0.173 + float(i) * 0.31)).r - 0.5) * amp;
		freq *= 2.2;
		amp *= 0.5;
	}
	return o * (1.0 - pow(y, 4.0));
}

void fragment() {
	float s = floor(TIME * flicker_rate) + v_seed * 61.0 + seed * 7.13;
	float y = UV.y;
	float x = UV.x - 0.5;
	float off = bolt_path(y, s) * jaggedness;
	float d = abs(x - off);
	float k = settle > 0.0 ? smoothstep(settle * 0.35, settle, v_age) : 0.0;
	float cw = core_width * mix(1.0, 0.6, k);
	float gw = glow_width * mix(1.0, 0.35, k);
	float core = 1.0 - smoothstep(cw * 0.5, cw, d);
	float glow = exp(-d / gw) * 0.55;

	// One fork leaves the main bolt part way down and dies out before the ground.
	float t = clamp((y - 0.3) / 0.4, 0.0, 1.0);
	float side_sign = fract(s * 0.618) > 0.5 ? 1.0 : -1.0;
	float b_off = off + (bolt_path(y, s + 17.0) * 0.5 + side_sign * 0.22) * t * jaggedness * 2.0;
	float bd = abs(x - b_off);
	float fork = (1.0 - smoothstep(core_width * 0.3, core_width * 0.7, bd)) + exp(-bd / (glow_width * 0.6)) * 0.3;
	fork *= step(0.3, y) * (1.0 - smoothstep(0.55, 0.72, y)) * branch_amount;

	float top_fade = smoothstep(0.0, 0.2, y);
	float life = 1.0 - smoothstep(0.45, 1.0, v_age);
	float strobe = mix(0.35, 1.0, step(0.3, fract(sin(s * 91.7) * 4375.5)));
	// Feather the sides so the glow never shows the quad's straight edges.
	float side_fade = 1.0 - smoothstep(0.34, 0.5, abs(x));
	float end = end_fade > 0.0 ? 1.0 - smoothstep(1.0 - end_fade, 1.0, y) : 1.0;
	float m = (core + glow + fork) * top_fade * side_fade * end * life * strobe;
	ALBEDO = mix(color.rgb, core_color.rgb, clamp(core + fork * 0.5, 0.0, 1.0)) * emission_energy * mix(1.0, 0.55, k);
	ALPHA = clamp(m * color.a * COLOR.a, 0.0, 1.0);
	if (proximity_fade > 0.0) {
		float depth_tex = textureLod(depth_texture, SCREEN_UV, 0.0).r;
		vec4 ndc = OUTPUT_IS_SRGB ? vec4(vec3(SCREEN_UV, depth_tex) * 2.0 - 1.0, 1.0) : vec4(SCREEN_UV * 2.0 - 1.0, depth_tex, 1.0);
		vec4 view_pos = INV_PROJECTION_MATRIX * ndc;
		view_pos.xyz /= view_pos.w;
		float gap = VERTEX.z - view_pos.z;
		// Height above the surface behind, along its normal, so a low camera still gets a soft edge.
		vec3 ray = normalize(VERTEX);
		vec3 n = normalize(cross(dFdx(view_pos.xyz), dFdy(view_pos.xyz)));
		float height = gap / max(abs(ray.z), 0.001) * max(abs(dot(ray, n)), 0.12);
		ALPHA *= smoothstep(0.0, proximity_fade, height) * step(0.0, gap);
	}
}
