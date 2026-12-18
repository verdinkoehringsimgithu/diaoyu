// REEBOO Stylized VFX - shiny gold coin for mesh particles (thin cylinder lying along Z, see coin_mesh()).
// Embossed rim, a flat face, warm-to-dark metal shading and a hot specular glint that flashes as the coin spins.
// Unshaded (its own light), so it reads in the dark.
shader_type spatial;
render_mode unshaded, cull_back, depth_draw_opaque, shadows_disabled;

uniform vec4 color : source_color = vec4(1.0, 0.76, 0.2, 1.0);
uniform vec4 rim_color : source_color = vec4(1.0, 0.92, 0.55, 1.0);
uniform vec4 shadow_color : source_color = vec4(0.42, 0.17, 0.01, 1.0);
uniform vec4 spec_color : source_color = vec4(1.0, 0.94, 0.72, 1.0);
uniform float emission_energy : hint_range(0.0, 8.0) = 1.3;
uniform float spec_energy : hint_range(0.0, 8.0) = 1.8;
uniform float spec_power : hint_range(2.0, 128.0) = 12.0;
uniform float radius = 0.12;
uniform vec3 light_dir = vec3(0.35, 0.8, 0.5);

varying vec3 v_local;

void vertex() {
	v_local = VERTEX;
}

void fragment() {
	float r = length(v_local.xy) / radius;
	float rim = smoothstep(0.78, 0.86, r);
	float groove = smoothstep(0.66, 0.7, r) * (1.0 - smoothstep(0.7, 0.76, r));
	vec3 n = normalize(NORMAL);
	vec3 l = normalize((VIEW_MATRIX * vec4(normalize(light_dir), 0.0)).xyz);
	// Polished metal: colour comes from a fake sky/ground reflection, so it flashes light and dark as it spins.
	vec3 refl = reflect(-VIEW, n);
	float up = (INV_VIEW_MATRIX * vec4(refl, 0.0)).y;
	float sky = smoothstep(-0.25, 0.65, up);
	float horizon = exp(-(up - 0.15) * (up - 0.15) * 22.0);
	vec3 base = mix(color.rgb, rim_color.rgb, rim);
	vec3 col = mix(shadow_color.rgb, base, sky) + rim_color.rgb * horizon * 0.5;
	col *= 1.0 - groove * 0.5;
	float spec = pow(clamp(dot(refl, l), 0.0, 1.0), spec_power);
	ALBEDO = col * emission_energy + spec_color.rgb * spec * spec_energy;
}
