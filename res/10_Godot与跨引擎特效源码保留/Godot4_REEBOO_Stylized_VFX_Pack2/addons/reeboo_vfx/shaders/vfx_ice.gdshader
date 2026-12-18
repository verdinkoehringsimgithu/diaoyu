// REEBOO Stylized VFX - solid ice shards for mesh particles (PrismMesh works well).
// Opaque, with bright facet edges; shrink shards away with the particle scale curve.
shader_type spatial;
render_mode unshaded, cull_back, shadows_disabled;

uniform vec4 deep_color : source_color = vec4(0.08, 0.38, 0.75, 1.0);
uniform vec4 edge_color : source_color = vec4(0.8, 0.97, 1.0, 1.0);
uniform float emission_energy : hint_range(0.0, 10.0) = 1.6;
uniform float rim_power : hint_range(0.2, 8.0) = 1.8;
// Flat-shade each face so smooth cones read as cut crystal (off = smooth normals).
uniform bool faceted = false;
// Brightens the tip end (UV.y = 0 on cylinder/cone meshes) toward edge_color; 0 = off.
uniform float tip_glow : hint_range(0.0, 1.0) = 0.0;

void fragment() {
	vec3 n = NORMAL;
	if (faceted) {
		n = normalize(cross(dFdx(VERTEX), dFdy(VERTEX)));
		n = dot(n, VIEW) < 0.0 ? -n : n;
	}
	float rim = pow(1.0 - clamp(dot(n, VIEW), 0.0, 1.0), rim_power);
	float facet = 0.55 + 0.45 * clamp(dot(n, normalize(vec3(0.3, 0.8, 0.5))), 0.0, 1.0);
	vec3 col = mix(deep_color.rgb, edge_color.rgb, rim);
	col = mix(col, edge_color.rgb, tip_glow * pow(1.0 - clamp(UV.y, 0.0, 1.0), 3.0));
	col *= mix(1.0, 0.55 + 0.45 * (1.0 - UV.y), tip_glow);
	ALBEDO = col * facet * emission_energy;
}
