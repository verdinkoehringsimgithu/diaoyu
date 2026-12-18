// REEBOO Stylized VFX - one tapered, licking flame tongue per particle (torch, campfire, burning target).
// Use a QuadMesh with its bottom edge on the particle (center_offset.y = half its height). The quad stays upright and
// turns to the camera. Colour goes from base_color to tip_color with height, so tongues that overlap join into one fire.
shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_never, shadows_disabled;

uniform vec4 base_color : source_color = vec4(1.0, 0.6, 0.12, 1.0);
uniform vec4 tip_color : source_color = vec4(0.85, 0.16, 0.03, 1.0);
uniform float emission_energy : hint_range(0.0, 20.0) = 1.6;
uniform sampler2D noise_texture : hint_default_white, filter_linear_mipmap, repeat_enable;
// Upward speed of the licks, in tongue heights per second.
uniform float lick_speed = 1.1;
// How far the tip swings sideways, in tongue widths.
uniform float sway : hint_range(0.0, 1.0) = 0.35;
// How deep the edge is torn, strongest near the tip.
uniform float tear : hint_range(0.0, 2.0) = 0.8;
// Melts the foot of the tongue away over this share of its height, for fire that does not stand on a surface.
uniform float foot_fade : hint_range(0.0, 1.0) = 0.0;
uniform float edge_softness : hint_range(0.01, 0.5) = 0.08;
// Fades the base where it meets geometry, in metres.
uniform float proximity_fade : hint_range(0.0, 2.0) = 0.12;
uniform sampler2D depth_texture : hint_depth_texture;

varying float v_age;
varying float v_seed;

void vertex() {
	v_age = clamp(INSTANCE_CUSTOM.y / max(INSTANCE_CUSTOM.w, 0.0001), 0.0, 1.0);
	v_seed = fract(sin(float(INSTANCE_ID) * 12.9898 + 78.233) * 43758.5453) + INSTANCE_CUSTOM.x;
	// Each tongue shoots up, then stretches a little more while it burns out.
	VERTEX.y *= mix(0.3, 1.0, smoothstep(0.0, 0.35, v_age)) + 0.25 * v_age;
	vec3 pos = MODEL_MATRIX[3].xyz;
	vec3 axis = normalize(MODEL_MATRIX[1].xyz + vec3(0.0, 0.00001, 0.0));
	vec3 side = cross(axis, normalize(CAMERA_POSITION_WORLD - pos));
	side = length(side) > 0.0001 ? normalize(side) : normalize(INV_VIEW_MATRIX[0].xyz);
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(
			vec4(side * length(MODEL_MATRIX[0].xyz), 0.0),
			vec4(axis * length(MODEL_MATRIX[1].xyz), 0.0),
			vec4(cross(side, axis), 0.0),
			vec4(pos, 1.0));
}

void fragment() {
	float h = 1.0 - UV.y;
	float t = TIME * lick_speed;
	vec2 s = vec2(v_seed * 3.17, v_seed * 7.31);
	// Path of the tongue: still at the base, whipping at the tip.
	float path = (texture(noise_texture, vec2(h * 0.22 - t * 0.28, 0.13) + s).r - 0.5) * 2.4 * sway * pow(h, 1.2);
	float x = (UV.x - 0.5) * 2.0 - path;
	// Teardrop outline: round foot, belly low down, long concave tip.
	float w = 1.75 * sqrt(h) * pow(1.0 - h, 1.25);
	float n = texture(noise_texture, vec2(x * 0.2, h * 0.32 - t * 0.4) + s.yx).r;
	float n2 = texture(noise_texture, vec2(x * 0.5, h * 0.7 - t * 0.75) + s).r;
	n = n * 0.65 + n2 * 0.35 - 0.5;
	float d = w - abs(x) + n * tear * (0.12 + 0.75 * h) * smoothstep(0.0, 0.2, h);
	d -= 0.8 * pow(h, 8.0); // Every tip closes to a point before the top edge of the quad.
	// Burning out: the foot lets go first, then holes open from the thin parts.
	float out_age = smoothstep(0.45, 1.0, v_age);
	d -= out_age * (0.75 - 0.35 * h + n * 1.2);
	float m = smoothstep(0.0, edge_softness, d);
	m *= foot_fade > 0.0 ? smoothstep(0.0, foot_fade, h + n * 0.2) : 1.0;
	float heat = clamp(d * 1.3 + 0.55 - h * 0.95 + n * 0.5 - out_age * 0.25, 0.0, 1.0);
	vec4 tint = COLOR;
	ALBEDO = mix(tip_color.rgb, base_color.rgb, smoothstep(0.12, 0.6, heat)) * tint.rgb * emission_energy;
	ALPHA = m * tint.a * smoothstep(0.0, 0.08, 1.0 - abs(UV.x - 0.5) * 2.0);
	if (proximity_fade > 0.0) {
		float depth_tex = textureLod(depth_texture, SCREEN_UV, 0.0).r;
		vec4 ndc = OUTPUT_IS_SRGB ? vec4(vec3(SCREEN_UV, depth_tex) * 2.0 - 1.0, 1.0) : vec4(SCREEN_UV * 2.0 - 1.0, depth_tex, 1.0);
		vec4 view_pos = INV_PROJECTION_MATRIX * ndc;
		ALPHA *= smoothstep(0.0, proximity_fade, VERTEX.z - view_pos.z / view_pos.w);
	}
}
