// REEBOO Stylized VFX (magic set) - swirling energy column for an open CylinderMesh (no caps) or a
// SphereMesh. Bands of noise spiral around it and rise; tapering the radius makes a tornado or funnel.
// Always on: put it on a plain MeshInstance3D. Additive.
shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled;

uniform vec4 bottom_color : source_color = vec4(1.0, 0.45, 0.1, 1.0);
uniform vec4 top_color : source_color = vec4(0.8, 0.15, 0.05, 1.0);
uniform vec4 hot_color : source_color = vec4(1.0, 0.9, 0.6, 1.0);
uniform float emission_energy : hint_range(0.0, 20.0) = 2.0;
uniform sampler2D noise_texture : hint_default_white, filter_linear_mipmap, repeat_enable;
// Mesh height, so the shader knows where the bottom and top are.
uniform float height = 4.0;
// Radius multiplier at the bottom and top (1 = the mesh radius).
uniform vec2 radius_scale = vec2(0.3, 1.0);
uniform float radius_curve : hint_range(0.2, 4.0) = 1.0;
uniform float tiles = 4.0;
uniform float twist = 1.5;
uniform float spin_speed = 0.6;
uniform float rise_speed = 1.2;
uniform float vertical_tiles = 2.0;
uniform float edge_power : hint_range(0.2, 8.0) = 1.2;
uniform float bottom_fade : hint_range(0.0, 1.0) = 0.15;
uniform float top_fade : hint_range(0.0, 1.0) = 0.4;
uniform float contrast : hint_range(0.1, 4.0) = 1.0;
uniform float sway = 0.0;

varying float v_h;

void vertex() {
	v_h = clamp(VERTEX.y / height + 0.5, 0.0, 1.0);
	float k = mix(radius_scale.x, radius_scale.y, pow(v_h, radius_curve));
	VERTEX.xz *= k;
	VERTEX.xz += sway * v_h * v_h * vec2(sin(TIME * 1.3), cos(TIME * 0.9));
}

void fragment() {
	vec2 uv = vec2(UV.x * tiles + v_h * twist + TIME * spin_speed, v_h * vertical_tiles - TIME * rise_speed);
	float n = texture(noise_texture, uv).r;
	float n2 = texture(noise_texture, uv * vec2(2.0, 1.7) + vec2(0.37, -TIME * 0.3)).r;
	float bands = smoothstep(0.3, 0.75, n * 0.55 + n2 * 0.65);
	float edge = pow(clamp(1.0 - abs(dot(NORMAL, VIEW)), 0.0, 1.0), edge_power);
	float vertical = smoothstep(0.0, max(bottom_fade, 0.001), v_h) * (1.0 - smoothstep(1.0 - top_fade, 1.0, v_h));
	float m = (0.12 + 0.88 * pow(bands, contrast)) * mix(0.35, 1.0, edge) * vertical;
	vec3 col = mix(bottom_color.rgb, top_color.rgb, v_h);
	col = mix(col, hot_color.rgb, bands * bands * (1.0 - v_h) * 0.7);
	ALBEDO = col * emission_energy;
	ALPHA = clamp(m * bottom_color.a, 0.0, 1.0);
}
