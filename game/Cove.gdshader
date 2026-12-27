shader_type spatial;
render_mode unshaded;

uniform float dusk = 0.0;
uniform float phase = 0.0;
uniform float brightness = 1.0;

void fragment() {
    vec2 p = (UV - 0.5) * 52.0;
    float bend = p.x + 0.38 * sin(p.y * 1.7 + phase * 0.28)
                   + 0.095 * sin(p.y * 4.6 + p.x * 1.6);
    float strokes = smoothstep(0.5, 0.95, sin(bend * 17.0 + phase * 0.3));
    float grooves = sin(bend * 5.0 + 0.85 * sin(p.y * 2.0 - phase * 0.4));
    vec3 base = mix(vec3(0.008, 0.013, 0.023), vec3(0.022, 0.046, 0.071), 0.48 + 0.41 * grooves);
    ALBEDO = base * (1.0 - strokes * 0.21) * (1.0 - dusk * 0.35) * brightness;
}
