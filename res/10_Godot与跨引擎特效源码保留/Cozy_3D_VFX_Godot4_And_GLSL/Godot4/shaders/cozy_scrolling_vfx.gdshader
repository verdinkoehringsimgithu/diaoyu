shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, unshaded;

// Cozy 3D VFX Toolkit — Godot 4 UV-Scrolling + Alpha Erosion + Fresnel Rim Shader
// Assign any mesh from Meshes_GLB/sm_16..sm_30 + any seamless noise map from Sprites_and_Noise/ns_01..ns_10!
uniform sampler2D noise_tex : source_color, repeat_enable, filter_linear_mipmap;
uniform vec4 color_bottom : source_color = vec4(1.0, 0.85, 0.65, 0.85);
uniform vec4 color_top    : source_color = vec4(1.0, 0.96, 0.88, 0.0);
uniform vec4 rim_color    : source_color = vec4(1.0, 0.98, 0.90, 1.0);
uniform vec2 scroll_speed = vec2(0.05, 0.45);
uniform float erosion     : hint_range(0.0, 0.85) = 0.22;
uniform float rim_power   : hint_range(0.5, 6.0) = 2.2;
uniform float sway_amount : hint_range(0.0, 0.25) = 0.045;

void vertex() {
    float p = TIME * 2.0 + VERTEX.y * 4.5;
    VERTEX.x += sin(p) * sway_amount * max(VERTEX.y, 0.0);
    VERTEX.z += cos(p * 0.85) * sway_amount * 0.65 * max(VERTEX.y, 0.0);
}

void fragment() {
    vec2 uv = UV - TIME * scroll_speed;
    float n = texture(noise_tex, uv).r;
    float erode = smoothstep(erosion, erosion + 0.42, n + 0.16);
    float v_fade = smoothstep(0.0, 0.15, UV.y) * smoothstep(1.0, 0.72, UV.y);
    float fresnel = pow(1.0 - abs(dot(normalize(NORMAL), normalize(VIEW))), rim_power);
    vec4 grad = mix(color_bottom, color_top, clamp(UV.y, 0.0, 1.0));
    ALBEDO = grad.rgb + rim_color.rgb * fresnel * 0.85;
    ALPHA = clamp((erode * 0.78 + fresnel * 0.35) * v_fade * color_bottom.a, 0.0, 1.0);
}
