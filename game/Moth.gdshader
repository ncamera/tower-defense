shader_type spatial;
render_mode unshaded, cull_disabled;

uniform float phase;
uniform float brightness;
varying vec3 dust;

void vertex() {
    float cycle = INSTANCE_CUSTOM.x * 6.283185 + phase * (10.0 + 5.0 * INSTANCE_CUSTOM.x);
    float angle = 0.54 + 0.74 * sin(cycle);
    float arm = VERTEX.x;
    VERTEX.x = cos(angle) * arm;
    VERTEX.z += abs(arm) * sin(angle);
    dust = mix(COLOR.rgb, COLOR.bgr * vec3(0.64, 1.22, 1.1), INSTANCE_CUSTOM.y * 0.69);
}

void fragment() {
    ALBEDO = dust * brightness;
}
