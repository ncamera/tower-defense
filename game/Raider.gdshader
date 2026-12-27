shader_type spatial;

varying vec3 local_pos;

void vertex() {
    local_pos = VERTEX;
}

void fragment() {
    vec2 face = local_pos.xy;
    bool front = local_pos.z > 0.12;
    bool visor = front && abs(face.y - 0.11) < 0.115;
    bool eyes = visor && abs(abs(face.x) - 0.1) < 0.043 && abs(face.y - 0.11) < 0.065;
    ALBEDO = visor || face.y < -0.21 ? vec3(0.032, 0.012, 0.049) : COLOR.rgb;
    EMISSION = eyes ? vec3(1.0, 0.75, 0.22) : vec3(0.0);
    ROUGHNESS = 0.85;
}
