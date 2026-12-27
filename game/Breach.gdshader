shader_type spatial;
render_mode ambient_light_disabled, cull_disabled;

uniform bool horde = false;
uniform bool terrain = false;
uniform bool fine = true;
uniform bool contrast = false;
uniform bool alarm = false;
uniform vec4 lamps;
uniform vec4 seal_pool;
uniform vec4 burst_pool;
uniform vec4 wax_pool;
uniform float dusk = 0.0;
uniform float phase = 0.0;
uniform float chapter = 0.0;

varying vec3 relief;
varying vec3 local;

void vertex() {
    local = VERTEX;
    vec3 n = normalize(MODEL_NORMAL_MATRIX * NORMAL);
    float bevel = abs(n.y);
    relief = COLOR.rgb * mix(0.63, 1.0, smoothstep(0.1, 0.93, bevel));
    if (horde) {
        float armor = step(0.5, INSTANCE_CUSTOM.b);
        float wax = 0.88 * step(0.25, INSTANCE_CUSTOM.b - armor * 0.5);
        float beat = INSTANCE_CUSTOM.a;
        // Only the toe edges reach this far forward at ground level.
        if (local.x > 0.19 && local.y < 0.06) {
            float stride = sign(local.z) * beat;
            VERTEX.x += stride * mix(0.105, 0.064, armor);
            // Reach down on the planted side to compensate for body lift.
            VERTEX.y += min(0.0, stride) * mix(0.075, 0.044, armor);
            VERTEX.y += max(0.0, stride) * 0.045;
        }
        if (armor < 0.5) {
            VERTEX.z -= 0.12 * beat * smoothstep(0.2, 0.5, -local.x);
            VERTEX.y *= 1.0 + 0.09 * abs(beat);
        }
        float hit = INSTANCE_CUSTOM.r;
        float seed = INSTANCE_CUSTOM.g;
        // A cool chisel of light separates shoulders in dense groups. Keep the
        // eye whites and the gilt points of heavy helmets free of the tint.
        vec3 pigment = COLOR.rgb * (0.90 + 0.23 * seed);
        float edge = smoothstep(0.27, 0.88, dot(n, vec3(-0.82, 0.35, -0.45)));
        pigment += vec3(0.024, 0.069, 0.115) * edge * dusk * (1.0 - COLOR.a);
        if (contrast) {
            pigment = mix(pigment * 0.38, min(pigment * 1.45, vec3(1.0)), COLOR.a);
        }
        pigment = mix(pigment, vec3(0.75, 0.064, 0.016), wax * (1.0 - COLOR.a));
        vec3 impact = mix(vec3(1.0, 0.38, 0.09), vec3(0.68, 0.85, 1.0), armor);
        relief = mix(pigment, impact, hit * hit * (0.73 - 0.53 * COLOR.a));
    } else {
        relief *= mix(vec3(1.0), vec3(0.48, 0.66, 0.83), dusk * (1.0 - COLOR.a));
        if (!terrain) {
            float edge = smoothstep(0.42, 0.94, dot(n, vec3(-0.82, 0.35, -0.45)));
            relief += vec3(0.046, 0.105, 0.16) * edge * dusk * (1.0 - COLOR.a);
        }
        if (contrast && !terrain) {
            relief *= mix(0.75, 1.28, COLOR.a);
        }
    }
}

// Squared distances give a compact falloff without one hardware light per hit.
float imprint(vec2 p, vec4 pool) {
    vec2 offset = p - pool.xy;
    float attenuation = max(0.0, 1.0 - dot(offset, offset) * pool.z);
    return attenuation * attenuation * pool.w;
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
            // the two physical watch lamps and the gatehouse.
            float beam = cos(0.34 * p.x - 0.24 * p.y + phase * 0.35);
            float shadow_front = smoothstep(0.0, 0.64, dusk - 0.36 * (p.x / 32.0 + 0.5));
            vec3 twilight = mix(vec3(0.75,0.90,1.0),vec3(0.58,0.97,0.98),min(1.0,chapter));
            twilight = mix(twilight,vec3(1.0,0.74,0.92),max(0.0,chapter - 1.0));
            ink *= mix(vec3(1.0), twilight, shadow_front * bank * 0.72);
            float shafts = smoothstep(0.36, 0.79, cos(0.8 * p.x - 0.49 * p.y + 0.25 + phase * 0.29));
            float glow = min(distance(p, lamps.xy), distance(p, lamps.zw));
            float light = 1.0 - smoothstep(0.0, 3.6, glow);
            ink *= 1.0 - 0.15 * border + 0.055 * beam;
            ink += bank * dusk * vec3(0.034, 0.072, 0.119);
            // Repeat the rail lanterns along the bridge. Only the lit deck
            // receives their pools, so the silhouettes stay crisp in crowds.
            if (bank > 0.0 && fine) {
                float x = min(5.1, 2.1 + 3.0 * round((p.x - 2.1) / 3.0));
                if (p.x > 8.0) x = 10.9;
                float width = 1.43 + 1.7 * smoothstep(0.0,7.0,abs(x));
                vec2 delta = vec2(p.x - x, abs(p.y + 1.15 * sin(x * 0.33)) - width);
                float light_cut = max(0.0, 1.0 - 0.27 * dot(delta,delta));
                ink += vec3(0.29,0.105,0.017) * light_cut * light_cut * dusk * bank;
            }
            ink += (0.17 + 0.83 * dusk) * shafts * vec3(0.025, 0.044, 0.067) * (0.34 + 0.66 * bank);
            float ground = 1.0 - smoothstep(0.1, 0.24, abs(local.y));
            ink += vec3(0.24, 0.10, 0.018) * ground * (1.0 - smoothstep(0.2, 3.6, distance(p, vec2(12.0, 0.82))));
            vec3 glow_color = alarm ? vec3(0.37, 0.055, 0.02) : vec3(0.28, 0.14, 0.035);
            ink += glow_color * ground * light * (0.14 + 0.86 * dusk) * (0.56 + 1.35 * light);
            if (seal_pool.w + burst_pool.w + wax_pool.w > 0.0) {
                float stamp = imprint(p, seal_pool);
                float heat = max(imprint(p, burst_pool), 0.68 * imprint(p, wax_pool));
                float influence = max(stamp, heat) * ground;
                // The paper turns copper at contact instead of washing out white.
                vec3 tint = mix(vec3(0.58, 0.12, 0.018), vec3(0.68, 0.30, 0.052), stamp);
                ink += influence * (tint - ink * vec3(0.13, 0.39, 0.59));
            }
        }
        if (alarm && p.x >= lamps.x) {
            ink = mix(ink, vec3(0.82, 0.27, 0.09), bank * 0.32);
        }
    }
    // Gold paper screens and lanterns hold their heat on the cold bank.
    if (terrain) {
        float lantern = smoothstep(0.0, 0.52, dusk - 0.46 * (local.x / 32.0 + 0.5));
        EMISSION = COLOR.a * vec3(0.66,0.27,0.045) * (0.28 + lantern * 0.72);
        float depth = smoothstep(1.5,5.0,-local.y);
        ink = mix(ink, vec3(0.017,0.038,0.070), depth);
        EMISSION += depth * mix(vec3(0.029,0.059,0.091), vec3(0.009,0.021,0.042), dusk);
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
    // Godot packs PI in LIGHT_COLOR for ordinary direct lights.
    DIFFUSE_LIGHT += key * (LIGHT_COLOR / PI) * mix(shadow, vec3(1.0), ATTENUATION);
}
