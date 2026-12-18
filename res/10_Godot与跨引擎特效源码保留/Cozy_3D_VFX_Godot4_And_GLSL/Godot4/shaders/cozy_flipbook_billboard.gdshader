shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, unshaded;

// Cozy 3D VFX Toolkit — Godot 4 4x4 Animated Flipbook Billboard Shader
// Use with GPUParticles3D + QuadMesh + any PNG from Flipbooks_4x4/ (16 frames)!
uniform sampler2D flipbook_tex : source_color, filter_linear_mipmap;
uniform int h_frames = 4;
uniform int v_frames = 4;
uniform float emission_boost : hint_range(0.5, 3.0) = 1.25;

void vertex() {
    // Camera-facing billboard matrix
    mat4 mat_world = mat4(
        normalize(INV_VIEW_MATRIX[0]),
        normalize(INV_VIEW_MATRIX[1]),
        normalize(INV_VIEW_MATRIX[2]),
        MODEL_MATRIX[3]
    );
    MODELVIEW_MATRIX = VIEW_MATRIX * mat_world;
    float total = float(h_frames * v_frames);
    float frame = floor(clamp(INSTANCE_CUSTOM.y, 0.0, 0.999) * total);
    float col = mod(frame, float(h_frames));
    float row = floor(frame / float(h_frames));
    UV = (UV + vec2(col, row)) / vec2(float(h_frames), float(v_frames));
}

void fragment() {
    vec4 tex = texture(flipbook_tex, UV);
    ALBEDO = tex.rgb * COLOR.rgb * emission_boost;
    ALPHA = tex.a * COLOR.a;
}
