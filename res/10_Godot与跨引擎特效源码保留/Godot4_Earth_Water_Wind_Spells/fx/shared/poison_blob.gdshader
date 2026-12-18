// Glossy blob of goo in flat bands: outline, body, a shaded side and a hard white highlight. Many-particle,
// camera-facing layer; give the particles a random angle, it is only used as a seed (no angle: every blob
// is the same, so a looping layer of 2 can stand in for one steady blob). Three things it can be:
//   Blob     (default) a wobbling ball. shrink / fade_from end it; grow swells it in.
//   Bubble   bubble = 1: see-through film with outline and highlight. pop_at < 1: at that fraction of its
//            life it bursts in a bright ring and a spray of drops (the blob then only fills 60% of the quad).
//   Droplet  along_velocity = true: a teardrop, head first along its flight (CPUParticles3D with
//            particle_flag_align_y, like spark.gdshader). Use a tall QuadMesh: width = the head, height = the length.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform;
#include "res://fx/shared/common.gdshaderinc"

uniform vec4 core : source_color = vec4(0.93, 1.0, 0.62, 1.0); // highlight, pop flash
uniform vec4 body : source_color = vec4(0.42, 0.95, 0.1, 1.0);
uniform vec4 rim : source_color = vec4(0.06, 0.4, 0.1, 1.0); // outline and shaded side
uniform float bubble : hint_range(0.0, 1.0) = 0.0; // 0 = solid goo, 1 = see-through bubble
uniform float wobble = 0.12; // how much the outline wobbles
uniform float grow : hint_range(0.0, 1.0) = 0.0; // swells in over this fraction of its life before the pop (0 = full size at once)
uniform float shrink = 1.0; // size at the end of life (blobs that don't pop)
uniform float pop_at : hint_range(0.0, 1.0) = 1.0; // fraction of the lifetime where it pops (1 = never)
uniform float pop_jitter : hint_range(0.0, 1.0) = 0.0; // each particle pops up to this much earlier
uniform float fade_from : hint_range(0.0, 1.0) = 1.0; // fades out from this fraction of the lifetime (1 = no fade)
uniform float delay : hint_range(0.0, 0.9) = 0.0; // stays hidden for this fraction of the lifetime
uniform float opacity = 1.0;
uniform bool along_velocity = false;

varying float age;
varying float live;
varying flat float seed;
varying float aspect;

void vertex() {
	live = step(delay, FX_AGE);
	age = clamp((FX_AGE - delay) / (1.0 - delay), 0.0, 1.0);
	seed = INSTANCE_CUSTOM.x * 13.0;
	aspect = abs(VERTEX.y) / max(abs(VERTEX.x), 0.0001);
	if (along_velocity) {
		FX_ALIGN_VELOCITY
	} else {
		FX_BILLBOARD_ROT(0.0)
	}
	VERTEX = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	NORMAL = vec3(0.0, 0.0, 1.0);
}

void fragment() {
	vec2 p = vec2(UV.x * 2.0 - 1.0, (1.0 - UV.y * 2.0) * aspect); // x = -1..1 over the width; +y = up, or the heading
	float pop = pop_at * (1.0 - pop_jitter * fx_hash(vec2(seed, 7.0)));
	bool pops = pop < 1.0;
	float k = pops ? clamp((age - pop) / max(1.0 - pop, 0.001), 0.0, 1.0) : 0.0; // 0..1 through the pop
	float pre = pops ? clamp(age / max(pop, 0.001), 0.0, 1.0) : age;
	float size = grow > 0.0 ? mix(0.3, 1.0, 1.0 - pow(1.0 - clamp(pre / grow, 0.0, 1.0), 2.0)) : 1.0;
	if (!pops) {
		size *= mix(1.0, shrink, age);
	}
	float radius = (pops ? 0.6 : 0.8) * size; // closes before the quad's border; a pop needs room for its spray
	vec2 c = along_velocity ? vec2(0.0, aspect - 1.0) : vec2(0.0);
	vec2 q = p - c;
	if (along_velocity && q.y < 0.0) { // behind the head: a tail that tapers to a point and wags
		float tail = clamp(-q.y / max(2.0 * aspect - 1.05, 0.001), 0.0, 1.0);
		q.x += sin(tail * 5.0 - TIME * 12.0 + seed) * 0.3 * radius * tail;
		q = vec2(q.x / max(pow(1.0 - tail, 0.75), 0.001), 0.0);
	}
	float r = length(q);
	float n = fx_noise(q / max(r, 0.001) * 1.6 + seed + TIME * 2.5) - 0.5;
	float d = r / max(radius * (1.0 + wobble * 2.0 * n), 0.001);
	float aa = min(fwidth(d) * 1.5, 0.5);

	vec2 h = (p - c) / max(radius, 0.001); // the blob is the unit disc
	float shade = step(0.8, length(h - vec2(-0.2, 0.22))); // crescent of shadow, lower right
	float shine = max(1.0 - step(0.21, length((h - vec2(-0.34, 0.36)) * vec2(1.0, 1.3))), 1.0 - step(0.075, length(h - vec2(0.3, -0.42))));
	float edge = mix(0.78, 0.85, bubble);
	float outline = smoothstep(edge - aa, edge, d);
	vec3 col = mix(body.rgb, mix(body.rgb, rim.rgb, 0.45), shade);
	col = mix(col, core.rgb, shine);
	col = mix(col, rim.rgb, outline);
	float alpha = (1.0 - smoothstep(1.0 - aa, 1.0, d)) * mix(1.0, max(max(shine, outline), 0.22 + 0.3 * shade), bubble);

	if (k > 0.0) { // the pop: the film flashes, then a ring and 7 drops fly out
		float turn = seed * 3.7;
		vec2 pr = vec2(p.x * cos(turn) - p.y * sin(turn), p.x * sin(turn) + p.y * cos(turn));
		float lp = length(p);
		float burst = step(radius * 0.7, lp) * (1.0 - step(radius * 1.22, lp)) * (1.0 - step(0.2, k)); // the film tears: a thick bright ring
		float slot = (atan(pr.y, pr.x) / TAU + 0.5) * 7.0;
		float ca = (floor(slot) + 0.5) / 7.0 * TAU - PI;
		float reach = mix(radius * 0.9, 0.86, 1.0 - pow(1.0 - k, 2.0)) * mix(0.7, 1.0, fx_hash(vec2(floor(slot), seed)));
		float drop = 1.0 - step(0.13 * (1.0 - k) + 0.02, length(pr - vec2(cos(ca), sin(ca)) * reach));
		float ring = (1.0 - step(0.06 * (1.0 - k) + 0.012, abs(lp - mix(radius, 0.85, 1.0 - pow(1.0 - k, 3.0))))) * step(0.2, k);
		col = mix(body.rgb, core.rgb, max(burst, ring));
		alpha = max(burst, max(drop, ring)) * (1.0 - smoothstep(0.7, 1.0, k));
	}
	if (fade_from < 1.0) {
		alpha *= 1.0 - smoothstep(fade_from, 1.0, age);
	}
	ALBEDO = col;
	ALPHA = alpha * opacity * live * FX_SOFT;
}
