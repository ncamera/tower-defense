shader_type spatial;
render_mode unshaded;

uniform float dusk = 0.0;
uniform float phase = 0.0;
uniform float brightness = 1.0;

varying vec2 plane;

void vertex() {
    plane = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

void fragment() {
    vec2 p = plane;
    float t = phase * 0.32;
    // Feathered horizontal cuts, broken where the tide runs across the grain.
    float swell = sin(p.x * 0.93 + t + p.y * 1.3) + sin(p.x * 1.73 - t + p.y * 1.23);
    float brush = p.y + 0.053 * swell + 0.013 * sin(6.3 * p.x + p.y + t);
    float stripe = sin(brush * 28.0 + t);
    float glint = smoothstep(0.78, 0.99, stripe) * smoothstep(0.34, 0.95,
        sin(p.x * 3.1 + p.y * 3.3 - t) * sin(brush * 7.0 + t));
    float tide = clamp(0.53 + 0.23 * swell + 0.14 * sin(brush * 11.0), 0.0, 1.0);
    vec3 teal = mix(vec3(0.008,0.052,0.056), vec3(0.036,0.155,0.148), tide);
    teal += glint * vec3(0.138,0.182,0.141);
    teal *= mix(vec3(1.0),vec3(0.34,0.47,0.61),dusk);
    // Reflections from the watch lamps and the copper moon.
    float watch = 1.0 - smoothstep(0.0, 1.1, abs(p.x - 7.0 + 0.24 * swell));
    float moon = 1.0 - smoothstep(0.2, 2.3, abs(p.x + 9.1 + 0.31 * swell));
    teal += vec3(0.47,0.19,0.041) * (watch + moon * 0.51)
        * (0.035 + glint + 0.28 * smoothstep(0.85,0.995,stripe)) * (0.56 + 0.44 * dusk);
    float shore = 1.0 - 0.42 * smoothstep(5.2,8.3,abs(p.y + 0.9));
    float shade = smoothstep(0.25,0.94,sin(p.x * 1.37 + swell * 0.41) * sin(p.x*4.2 + brush));
    teal *= shore * (1.0 - 0.24 * shade);
    ALBEDO = teal * brightness;
}
