#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;
uniform vec3 u_AccentColor; // Bound by ProjectileFactory (e.g., shadow violet or crimson)

float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.23);
    return fract(p.x * p.y);
}

float noise2D(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(
        mix(hash21(i), hash21(i + vec2(1.0, 0.0)), u.x),
        mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), u.x),
        u.y
    );
}

float fbm(vec2 p) {
    float v = 0.0;
    float amp = 0.5;
    mat2 rot = mat2(0.80, 0.60, -0.60, 0.80);
    for (int i = 0; i < 4; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.04 + vec2(11.3, 5.9);
        amp *= 0.5;
    }
    return v;
}

void main() {
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.12) discard;

    float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));
    float outAlpha = tex.a * fragColor.a;

    // Default to shadow-violet if u_AccentColor wasn't passed
    vec3 baseCol = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.56, 0.14, 0.92);
    vec3 hotCol  = mix(baseCol, vec3(1.0, 0.88, 0.95), 0.60);

    // 1. Crisp black ink outlines from Chackram_Projectile.png
    if (luma < 0.08) {
        finalColor = vec4(vec3(0.02, 0.01, 0.03), outAlpha);
        return;
    }

    vec2 centered = fragTexCoord - 0.5;
    float rad = length(centered);
    float ang = atan(centered.y, centered.x);

    // High-speed rotational plasma streaks
    float swirl = fbm(vec2(ang * 3.0 + u_Time * 14.0, rad * 12.0 - u_Time * 5.0));
    float blades = 0.5 + 0.5 * sin(ang * 8.0 - u_Time * 22.0 + swirl * 2.5);
    float pulse = 0.90 + 0.10 * sin(u_Time * 16.0);

    if (luma > 0.78) {
        // Outer razor edge: blazing plasma sawtooth rim
        vec3 rim = mix(baseCol * 1.25, hotCol, 0.35 + 0.55 * blades);
        finalColor = vec4(rim * pulse, outAlpha);
    } else if (luma > 0.28) {
        // Serrated teeth & metallic ring: dark gunmetal with glowing energy channels
        float tone = clamp((luma - 0.28) / 0.50, 0.0, 1.0);
        vec3 metalDark = vec3(0.06, 0.05, 0.09);
        vec3 metalMid  = mix(vec3(0.24, 0.25, 0.32), baseCol * 1.3, 0.65);
        vec3 tooth = mix(metalDark, metalMid, tone);
        tooth += baseCol * swirl * 0.55;
        finalColor = vec4(tooth, outAlpha);
    } else {
        // Inner obsidian core with pulsing energy veins
        vec3 core = mix(vec3(0.03, 0.01, 0.05), baseCol * 0.85, swirl * 0.80);
        finalColor = vec4(core, outAlpha);
    }
}
