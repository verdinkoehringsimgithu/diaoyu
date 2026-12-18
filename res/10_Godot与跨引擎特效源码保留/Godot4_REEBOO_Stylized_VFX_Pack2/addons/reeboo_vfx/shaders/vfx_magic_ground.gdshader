// REEBOO Stylized VFX (magic set) - ground patch for a PlaneMesh lying on the floor.
// Drawn by a one-particle GPUParticles3D: it spreads out, holds, then fades over that life.
// Styles: Frost (icy cracks), Puddle (bubbling goo), Scorch (dark ground with glowing cracks).
shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_never, shadows_disabled;

uniform int style : hint_enum("Frost", "Puddle", "Scorch") = 0;
uniform vec4 fill_color : source_color = vec4(0.5, 0.8, 1.0, 1.0);
uniform vec4 line_color : source_color = vec4(0.9, 0.98, 1.0, 1.0);
uniform float fill_alpha : hint_range(0.0, 1.0) = 0.45;
uniform float fill_energy : hint_range(0.0, 10.0) = 1.0;
uniform float line_energy : hint_range(0.0, 20.0) = 3.0;
uniform sampler2D noise_texture : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform sampler2D cell_texture : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform float grow_time : hint_range(0.01, 1.0) = 0.2;
uniform float fade_start : hint_range(0.0, 1.0) = 0.7;
uniform float edge_noise : hint_range(0.0, 0.5) = 0.15;
uniform float cell_scale = 2.0;
uniform float margin : hint_range(1.0, 1.5) = 1.0; // >1 keeps the noisy edge inside the quad (no straight cut)
uniform float settle : hint_range(0.0, 1.0) = 0.0; // dims the glow this much after the first burst
uniform bool looping = false;

varying float v_age;

void vertex() {
	v_age = looping ? 0.5 : clamp(INSTANCE_CUSTOM.y / max(INSTANCE_CUSTOM.w, 0.0001), 0.0, 1.0);
}

float band(float x, float c, float w) {
	return 1.0 - smoothstep(0.0, w, abs(x - c));
}

void fragment() {
	float grow = 1.0 - pow(1.0 - smoothstep(0.0, grow_time, v_age), 3.0);
	float fade = 1.0 - smoothstep(fade_start, 1.0, v_age);
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p) * margin / max(grow, 0.001);
	float n = texture(noise_texture, UV * 2.0).r;
	float c = texture(cell_texture, UV * cell_scale).r;
	float c2 = texture(cell_texture, UV * cell_scale * 2.3 + 0.41).r;
	float edge = r + (n - 0.5) * edge_noise * 2.0;
	float disc = 1.0 - smoothstep(0.9, 1.0, edge);
	float rim = band(edge, 0.93, 0.07);
	vec3 col;
	float a;
	if (style == 0) {
		// Frost: pale sheet, bright crack lines, sparkle in the facets.
		float cracks = smoothstep(0.52, 0.72, c) + smoothstep(0.6, 0.8, c2) * 0.5;
		float facet = 0.6 + 0.8 * n;
		col = fill_color.rgb * fill_energy * facet + line_color.rgb * line_energy * (cracks * 0.55 + rim * 0.8);
		a = fill_alpha * (0.55 + 0.6 * n) * (1.0 - smoothstep(0.3, 1.0, edge) * 0.5) + cracks * 0.45 + rim * 0.6;
	} else if (style == 1) {
		// Puddle: opaque goo, bright wet rim, bubble rings sliding over it.
		float b = band(c, 0.22 + 0.12 * sin(TIME * 2.5 + n * 25.0), 0.04);
		float shine = smoothstep(0.35, 0.8, n);
		col = fill_color.rgb * fill_energy * (0.7 + 0.5 * shine) + line_color.rgb * line_energy * (rim * 0.9 + b * 0.5);
		a = fill_alpha * (0.85 + 0.15 * shine) + rim * 0.5 + b * 0.3;
	} else {
		// Scorch: charred ground, glowing cracks and a hot rim that cool down over the life.
		float cracks = smoothstep(0.5, 0.72, c);
		float heat = 1.0 - smoothstep(0.0, 0.9, v_age * 1.2);
		float pulse = 0.85 + 0.15 * sin(TIME * 6.0 + n * 10.0);
		col = fill_color.rgb * fill_energy + line_color.rgb * line_energy * (cracks * 0.8 + rim * 1.0) * heat * pulse;
		a = fill_alpha * (0.7 + 0.4 * n) + (cracks * 0.7 + rim * 0.5) * heat;
	}
	col *= 1.0 - settle * smoothstep(0.08, 0.24, v_age);
	ALBEDO = col;
	ALPHA = clamp(a * disc * fade, 0.0, 1.0);
}
