// Oho toon (spatial): the v2 smooth-toon look with brand-exact colours.
// Unshaded on purpose: a fixed key light in view space (camera-left, above, like the v2 studio key) picks one of
// three flat steps (shadow / mid / lit) of a brand colour, plus a rim on the upper-right silhouette. Scene lights do
// not change the colours, so Oho looks the same in every pack demo. Steps of INK, CREAM and RED only.
shader_type spatial;
render_mode unshaded;

uniform vec4 shadow_col : source_color = vec4(0.086, 0.094, 0.118, 1.0);
uniform vec4 mid_col : source_color = vec4(0.129, 0.141, 0.173, 1.0);
uniform vec4 lit_col : source_color = vec4(0.184, 0.2, 0.243, 1.0);
uniform vec4 rim_col : source_color = vec4(0.635, 0.62, 0.588, 1.0);
uniform float rim_amount : hint_range(0.0, 1.0) = 0.6;
uniform vec3 key_dir = vec3(-0.62, 0.62, 0.55);
uniform float t1 = 0.07;
uniform float t2 = 0.40;

void fragment() {
	float l = clamp(dot(NORMAL, normalize(key_dir)), 0.0, 1.0);
	vec3 c = mix(shadow_col.rgb, mid_col.rgb, smoothstep(t1 - 0.02, t1 + 0.02, l));
	c = mix(c, lit_col.rgb, smoothstep(t2 - 0.04, t2 + 0.04, l));
	float facing = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	float side = dot(NORMAL, normalize(vec3(0.5, 0.86, 0.0)));
	float rim = smoothstep(0.84, 0.9, facing) * smoothstep(0.1, 0.4, side) * rim_amount;
	ALBEDO = mix(c, rim_col.rgb, rim);
}
