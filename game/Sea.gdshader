shader_type spatial;
render_mode unshaded;

void fragment() {
    vec2 p = (UV - 0.5) * 64.0;
    float ripple = sin(p.y * 9.0 + sin(p.x * 1.8 + TIME) + TIME * 1.6)
                 + sin(p.y * 15.0 + p.x * 0.7 - TIME);
    float depth = smoothstep(4.0, 12.0, length(p * vec2(0.56, 1.0)));
    vec3 lagoon = mix(vec3(0.028, 0.42, 0.43), vec3(0.009, 0.057, 0.12), depth);
    ALBEDO = lagoon * (1.0 + ripple * 0.035) + smoothstep(1.91, 1.99, ripple) * 0.095;
}
