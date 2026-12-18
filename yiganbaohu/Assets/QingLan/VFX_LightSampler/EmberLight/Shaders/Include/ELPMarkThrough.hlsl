// The noise texture is read through ELP_NOISE, so the same code runs in the plain shaders and in Shader Graph
#ifndef ELP_NOISE
#define ELP_NOISE(uv) tex2D(noise, uv)
#endif
#ifndef GLSL_MOD_DEFINED
#define GLSL_MOD_DEFINED
float glsl_mod(float x, float y) { return x - y * floor(x / y); }
float2 glsl_mod(float2 x, float2 y) { return x - y * floor(x / y); }
#endif
// The outline of a mark, drawn faintly through whatever stands on it (grass, props, bodies) so the
// shape always reads. Only the line: everything else is thrown away before it costs anything.

// The shapes a mark on the ground can have, as a signed distance in metres (negative inside).
// Shared by the mark itself and by its see-through outline, so both draw the same edge, and that
// edge is where the mark's contains() test says the area ends.
// Local space: x across, y along the mark's forward (+Z of its node).


// "along": 0 at the shape's origin, 1 at its far edge (what the fill grows along).
// "extent": how many metres that 0..1 covers.
float mark_sdf(float2 p, out float along, out float extent) {
	float r = length(p);
	float d = 1.0;
	if (shape == 0) {
		d = r - radius;
		extent = radius;
		along = r / radius;
	} else if (shape == 1) {
		d = max(r - radius, inner - r);
		extent = max(radius - inner, 0.01);
		along = (r - inner) / extent;
	} else if (shape == 2) {
		float ang = abs(atan2(p.x, p.y));
		d = max(r - radius, (ang - radians(arc) * 0.5) * r);
		d = min(d, r - 0.4);        // whoever stands on its point is in it (as contains() counts it)
		extent = radius;
		along = r / radius;
	} else if (shape == 3) {
		d = max(abs(p.x) - width * 0.5, max(-p.y, p.y - len));
		extent = len;
		along = p.y / len;
	} else {
		float a = max(abs(p.x) - width * 0.5, abs(p.y) - len * 0.5);
		float b = max(abs(p.y) - width * 0.5, abs(p.x) - len * 0.5);
		d = min(a, b);
		extent = len * 0.5;
		along = max(abs(p.x), abs(p.y)) / extent;
	}
	for (int i = 0; i < 4; i++) {
		if (holes[i].z > 0.0) {
			d = max(d, holes[i].z - length(p - holes[i].xy));
		}
	}
	return d;
}


void HGMarkThroughFrag(float2 UV, out float3 ALBEDO, out float ELPHA) {
	ALBEDO = (float3)0;
	ELPHA = 0.0;
	// pale ground or not: one or the other. (Half-way between, a mark is a mid-grey thing on mid-grey ground.)
	float pale = smoothstep(0.3, 0.7, contrast);
	float2 p = (UV - 0.5) * size + offset;
	float along;
	float extent;
	float d = mark_sdf(p, along, extent);
	float aa = max(fwidth(d), 0.004);
	float lw = max(0.075 * (1.0 + 1.5 * pale), aa * (1.6 + 1.2 * pale));
	float line_ = (1.0 - smoothstep(-aa, aa, d)) * smoothstep(-lw - aa, -lw + aa, d);
	float a = line_ * 0.24 * strength;
	if (a < 0.004) {
		discard;
	}
	float3 deep = color.rgb * color.rgb * 0.3;
	ALBEDO = lerp(lerp(color.rgb, ((float3)(1.0)), 0.4), deep * 0.4, pale);
	ELPHA = a;
}