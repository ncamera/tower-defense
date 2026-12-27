shader_type spatial;
render_mode ambient_light_disabled, cull_disabled;

uniform bool horde = false;
uniform bool terrain = false;
uniform bool fine = true;
uniform bool contrast = false;
uniform bool alarm = false;
uniform vec4 lamps;
uniform float dusk = 0.0;

varying vec3 relief;
varying vec3 local;

void vertex() {
    local = VERTEX;
    vec3 n = normalize(MODEL_NORMAL_MATRIX * NORMAL);
    float bevel = abs(n.y);
    relief = COLOR.rgb * mix(0.63, 1.0, smoothstep(0.1, 0.93, bevel));
    if (horde) {
        // Each imp squashes slightly at footfall. Baked details stay attached.
        float beat = INSTANCE_CUSTOM.a;
        VERTEX.y *= 1.0 + 0.13 * beat;
        VERTEX.z *= 1.0 - 0.08 * beat;
        float hit = INSTANCE_CUSTOM.r;
        float seed = INSTANCE_CUSTOM.g;
        float wax = INSTANCE_CUSTOM.b;
        vec3 pigment = COLOR.rgb * (0.90 + 0.23 * seed);
        if (contrast) {
            pigment = mix(pigment * 0.38, min(pigment * 1.45, vec3(1.0)), COLOR.a);
        }
        pigment = mix(pigment, vec3(0.75, 0.064, 0.016), wax * (1.0 - COLOR.a));
        relief = mix(pigment, vec3(1.0, 0.57, 0.15), hit * hit);
    } else {
        relief *= mix(vec3(1.0), vec3(0.52, 0.67, 0.87), dusk * (1.0 - COLOR.a));
        if (contrast && !terrain) {
            relief *= mix(0.75, 1.28, COLOR.a);
        }
    }
}

void fragment() {
    vec3 ink = relief;
    if (!horde && fine) {
        // Short cross-grain marks catch the same ink even while a tool recoils.
        vec2 p = local.xz + local.y * vec2(0.4, 0.65);
        vec2 cell = floor(p * vec2(19.0, 28.0));
        float grit = fract(52.982 * fract(dot(cell, vec2(0.06711, 0.005837))));
        float wood = sin(p.y * 68.0 + sin(p.x * 2.1 + p.y) * 2.2 + grit * 1.7);
        ink *= 0.98 + 0.054 * grit - 0.047 * max(wood, 0.0);
        ink += 0.009 * step(0.991, grit);
    }
    if (terrain) {
        vec2 p = local.xz;
        float border = smoothstep(3.5, 8.1, abs(p.y));
        float path = 1.0 - smoothstep(0.00, 0.028, abs(local.y - 0.044));
        float bank = smoothstep(0.0, 0.33, ink.r) * path;
        if (contrast) {
            ink = mix(ink * 0.63, vec3(0.95, 0.89, 0.73), bank);
        } else {
            // Cool moonlight through a narrow window, with warm pools at
            // the two physical watch lamps and the ink well.
            float beam = cos(0.34 * p.x - 0.24 * p.y);
            float glow = min(distance(p, lamps.xy), distance(p, lamps.zw));
            float light = 1.0 - smoothstep(0.0, 3.6, glow);
            ink *= 1.0 - 0.21 * border + 0.055 * beam;
            ink += bank * dusk * vec3(0.025, 0.047, 0.115);
            float ground = 1.0 - smoothstep(0.1, 0.24, local.y);
            ink += vec3(0.09, 0.05, 0.018) * ground * (1.0 - smoothstep(0.2, 3.6, distance(p, vec2(12.0, 0.82))));
            vec3 glow_color = alarm ? vec3(0.37, 0.055, 0.02) : vec3(0.28, 0.14, 0.035);
            ink += glow_color * ground * light * (0.14 + 0.86 * dusk);
        }
        if (alarm && p.x >= lamps.x) {
            ink = mix(ink, vec3(0.82, 0.27, 0.09), bank * 0.32);
        }
    }
    ALBEDO = ink;
}

void light() {
    // Both faces of folded paper receive key light. A blue bounce holds
    // shadow detail without an extra light or a screen-space postpass.
    float facing = dot(NORMAL, VIEW) < 0.0 ? -1.0 : 1.0;
    float diffuse = max(0.0, dot(NORMAL * facing, LIGHT));
    float cut = smoothstep(0.09, 0.77, diffuse);
    vec3 key = mix(vec3(0.54, 0.59, 0.68), vec3(1.04, 1.01, 0.96), cut);
    vec3 shadow = contrast ? vec3(0.74, 0.79, 0.86) : vec3(0.44, 0.53, 0.68);
    DIFFUSE_LIGHT = key * mix(shadow, vec3(1.0), ATTENUATION);
}
