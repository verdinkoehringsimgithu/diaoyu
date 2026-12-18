// REEBOO Stylized VFX (magic set) - particle motion for spirals, vortices and fly-by trails.
// Replaces the ParticleProcessMaterial on a layer: every particle follows a helix described by
// a few numbers, so swirls loop perfectly and need no physics. Use local particles.
// Particle color and size come from the ramp / curve textures, like the regular layers.
shader_type particles;

uniform float amount = 32.0;
// Straight-line component (meteors, projectiles). Birth positions slide along it over the emit window.
uniform vec3 path_start = vec3(0.0);
uniform vec3 path_vel = vec3(0.0);
// true: every particle rides the path with its own age (a projectile). false: a trail left behind.
uniform bool path_follow = false;
// Helix around the Y axis. x = value at birth, y = value at death.
uniform vec2 radius = vec2(1.0, 1.0);
uniform vec2 height = vec2(0.0, 2.0);
uniform float radius_ease = 1.0;
uniform float height_ease = 1.0;
uniform float radius_jitter = 0.2;
uniform float height_jitter = 0.0;
// Angular speed range in radians per second (negative turns the other way).
uniform vec2 spin = vec2(2.0, 3.0);
uniform float wobble = 0.0;
// Constant drift added over the particle's life, and random scatter at birth.
uniform vec3 drift = vec3(0.0);
uniform vec3 scatter = vec3(0.0);
// Particle life in seconds (0 = the layer's lifetime). Keep it at or below the layer's lifetime.
uniform float particle_life = 0.0;
uniform vec2 scale_range = vec2(1.0, 1.0);
uniform float life_random = 0.0;
uniform float random_roll = 0.0;
uniform float roll_speed = 0.0;
// Stretch the quad along the direction of travel (use with the Velocity facing mode).
uniform bool align_velocity = false;
// Tumble speed for mesh particles (leaves, debris), radians per second.
uniform float tumble = 0.0;
uniform sampler2D color_ramp;
uniform sampler2D scale_curve;

uint hash(uint x) {
	x = ((x >> 16u) ^ x) * 73244475u;
	x = ((x >> 16u) ^ x) * 73244475u;
	return (x >> 16u) ^ x;
}

float rnd(uint s) {
	return float(hash(s) & 65535u) / 65535.0;
}

vec3 pos_at(float age, float life, float sd, float birth) {
	uint s = floatBitsToUint(sd);
	float t = clamp(age / life, 0.0, 1.0);
	float jr = 1.0 + (rnd(s + 1u) * 2.0 - 1.0) * radius_jitter;
	float rad = mix(radius.x, radius.y, pow(t, radius_ease)) * jr;
	rad += wobble * sin(age * 3.0 + rnd(s + 5u) * 6.28);
	float w = mix(spin.x, spin.y, rnd(s + 2u));
	float ang = rnd(s + 3u) * 6.28318 + w * age;
	float h = mix(height.x, height.y, pow(t, height_ease)) + (rnd(s + 4u) - 0.5) * height_jitter;
	vec3 p = vec3(cos(ang) * rad, h, sin(ang) * rad);
	vec3 sc = vec3(rnd(s + 8u), rnd(s + 9u), rnd(s + 10u)) - 0.5;
	p += sc * scatter * 2.0;
	p += drift * age;
	p += path_start + path_vel * (path_follow ? age : birth);
	return p;
}

void place(inout vec4 custom, float birth, out mat4 xf, out vec4 col) {
	float age = custom.y;
	float life = max(custom.w, 0.001);
	float sd = custom.z;
	uint s = floatBitsToUint(sd);
	float t = clamp(age / life, 0.0, 1.0);
	vec3 p = pos_at(age, life, sd, birth);
	float sz = mix(scale_range.x, scale_range.y, rnd(s + 6u)) * texture(scale_curve, vec2(t, 0.5)).r;
	vec3 bx = vec3(1.0, 0.0, 0.0);
	vec3 by = vec3(0.0, 1.0, 0.0);
	vec3 bz = vec3(0.0, 0.0, 1.0);
	if (align_velocity) {
		vec3 d = pos_at(age + 0.04, life, sd, birth) - p;
		if (length(d) > 0.00001) {
			by = normalize(d);
			bx = normalize(cross(by, vec3(0.0, 0.0, 1.0)) + vec3(0.0001, 0.0, 0.0));
			bz = cross(bx, by);
		}
	}
	if (tumble > 0.0) {
		vec3 axis = normalize(vec3(rnd(s + 11u), rnd(s + 12u), rnd(s + 13u)) - 0.5 + vec3(0.001));
		float a = rnd(s + 14u) * 6.28 + tumble * age * (rnd(s + 15u) * 2.0 - 1.0);
		float c = cos(a);
		float sn = sin(a);
		mat3 k = mat3(vec3(0.0, axis.z, -axis.y), vec3(-axis.z, 0.0, axis.x), vec3(axis.y, -axis.x, 0.0));
		mat3 rot = mat3(1.0) + sn * k + (1.0 - c) * (k * k);
		bx = rot * bx;
		by = rot * by;
		bz = rot * bz;
	}
	xf = mat4(vec4(bx * sz, 0.0), vec4(by * sz, 0.0), vec4(bz * sz, 0.0), vec4(p, 1.0));
	col = texture(color_ramp, vec2(t, 0.5));
	custom.x = rnd(s + 7u) * 6.28318 * random_roll + roll_speed * age;
}

void start() {
	uint s = hash(NUMBER * 1664525u + RANDOM_SEED + 977u);
	float sd = rnd(s) * 0.99 + 0.005;
	CUSTOM = vec4(0.0, 0.0, sd, (particle_life > 0.0 ? particle_life : LIFETIME) * (1.0 - life_random * rnd(s + 31u)));
	ACTIVE = true;
	VELOCITY = vec3(0.0);
	place(CUSTOM, float(INDEX) / max(amount, 1.0) * LIFETIME, TRANSFORM, COLOR);
}

void process() {
	CUSTOM.y += DELTA;
	if (CUSTOM.y >= CUSTOM.w) {
		ACTIVE = false;
	}
	place(CUSTOM, float(INDEX) / max(amount, 1.0) * LIFETIME, TRANSFORM, COLOR);
}
