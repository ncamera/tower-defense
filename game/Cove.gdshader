shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled;

uniform sampler2D panorama : source_color, filter_linear_mipmap, repeat_disable;
uniform float phase = 0.0;
uniform float brightness = 1.0;
uniform float dusk = 0.0;
uniform float chapter = 0.0;
uniform float echo = 0.0;
uniform bool fine = true;
uniform bool contrast = false;

// The matte stays rigid. Independent mist, runoff and moving light occupy
// the air between the remote valley and the suspended crossing.
float grain(vec2 p) {
    vec3 v = fract(vec3(p.xyx) * vec3(0.1031, 0.11369, 0.13787));
    v += dot(v, v.yzx + 19.19);
    return fract((v.x + v.y) * v.z);
}

float cloud(vec2 p) {
    vec2 u = fract(p);
    vec2 i = floor(p);
    u = u * u * (3.0 - 2.0 * u);
    return mix(mix(grain(i), grain(i + vec2(1,0)), u.x),
               mix(grain(i + vec2(0,1)), grain(i + vec2(1,1)), u.x), u.y);
}

void fragment() {
    vec2 uv = SCREEN_UV;
    vec3 stone = texture(panorama, uv).rgb;
    float t = phase;
    // Twilight advances across the ravine from the breach.
    float night = smoothstep(0.0, 0.64, dusk - 0.36 * uv.x);
    vec3 nocturne = mix(vec3(0.34,0.57,0.90), vec3(0.25,0.78,0.82), min(1.0, chapter));
    nocturne = mix(nocturne, vec3(0.82,0.37,0.82), max(0.0,chapter - 1.0));
    vec3 paint = stone * mix(vec3(0.83,0.87,0.94), nocturne * 0.64, night);
    float warmth = smoothstep(0.06,0.5,stone.r - stone.b);
    float pulse = sin(2.6*t + uv.y*54.0 + uv.x*118.0);
    paint += warmth * vec3(0.17,0.044,0.005) * (0.20 + night * (0.88 + 0.12 * pulse));

    // Streaming highlights follow the actual spillway on the upper cliff.
    float cascade = smoothstep(0.075,0.091,uv.y) * (1.0 - smoothstep(0.23,0.55,uv.y));
    float lip = abs(uv.x - 0.347 - 0.033 * uv.y);
    float water = cascade * (1.0 - smoothstep(0.019,0.043,lip));
    float runoff = cloud(vec2(uv.x * 235.0, (uv.y - t * 0.27) * 17.0));
    paint += water * smoothstep(0.4,0.92,runoff) * vec3(0.093,0.168,0.19) *
        (0.15 + smoothstep(0.055,0.23,stone.b));

    vec2 drift = vec2(uv.x * 5.0 - t * 0.064, uv.y * 9.0 + t * 0.083);
    float mist = cloud(drift);
    if (fine) mist = 0.67 * mist + 0.33 * cloud(drift * 2.4 + vec2(t * 0.14,0));
    float valley = smoothstep(0.08,0.37,uv.y) * (1.0 - smoothstep(0.64,0.95,uv.y));
    float fog = smoothstep(0.28,0.87,mist);
    vec3 vapor = mix(vec3(0.14,0.28,0.32), nocturne * 0.23, night);
    paint = mix(paint, vapor, fog * (0.055 + 0.29 * valley));
    if (fine) {
        float beam = cloud(vec2((uv.x + 0.34 * uv.y) * 16.0 - t * 0.085, 7.0));
        paint += smoothstep(0.54,0.97,beam) * (1.0 - uv.y) * (0.10 + 0.90 * mist)
            * mix(vec3(0.071,0.055,0.021),vec3(0.013,0.033,0.069),night);
    }
    // Darken only the socket belt. Keep the amber nave and the river far below.
    float lane = abs(uv.y - 0.5 + 0.053 * sin((uv.x - 0.5) * 10.56));
    paint *= mix(0.38,0.94,smoothstep(0.125,0.33,lane));
    float bell = distance((uv - vec2(0.799,0.185)) * vec2(1.778,1.0),vec2(0.0));
    paint += echo * vec3(0.40,0.19,0.046) * (1.0 - smoothstep(0.0,0.17,bell));
    ALBEDO = paint * brightness * (contrast ? 0.32 : 1.0);
}
