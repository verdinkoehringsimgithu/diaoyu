// Oho goggle screen (spatial). `grid` is a 16 x 7 texture, one texel per goggle cell (R = cream cell, G = red
// pupil cell), written by StylizedVfxOho3D from library.json. Draws the brand's rounded cells: cell 0.88, corner 0.17 of the
// pitch. Unshaded: the cells keep their exact colours (they never glow).
shader_type spatial;
render_mode unshaded, blend_mix, cull_back, depth_draw_opaque, shadows_disabled;

uniform sampler2D grid : filter_nearest, repeat_disable;
uniform vec4 cream : source_color = vec4(0.945, 0.933, 0.902, 1.0);
uniform vec4 red : source_color = vec4(1.0, 0.290, 0.239, 1.0);

void fragment() {
	vec2 cu = vec2(UV.x * 16.0, UV.y * 7.0);
	ivec2 cell = ivec2(clamp(floor(cu), vec2(0.0), vec2(15.0, 6.0)));
	vec4 g = texelFetch(grid, cell, 0);
	vec2 l = abs(fract(cu) - 0.5);
	vec2 q = l - vec2(0.44 - 0.17);
	float d = length(max(q, vec2(0.0))) + min(max(q.x, q.y), 0.0) - 0.17;
	float aa = max(fwidth(d), 1e-4);
	float m = 1.0 - smoothstep(-aa, aa, d);
	ALBEDO = mix(cream.rgb, red.rgb, step(0.5, g.g));
	ALPHA = max(g.r, g.g) * m;
}
