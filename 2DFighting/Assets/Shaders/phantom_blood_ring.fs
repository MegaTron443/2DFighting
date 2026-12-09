#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_Progress;
uniform float u_FlipX;
uniform float u_Reverse;
uniform vec3 u_AccentColor;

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

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float easeOut = 1.0 - pow(1.0 - t, 3.0);
    float fade = 1.0 - smoothstep(0.36, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);
    float n = noise2D(vec2(ang * 5.0 + u_Time * 3.0, r * 6.0 - t * 5.0));

    // Double jagged crimson-obsidian blood shock-rings
    float rOuter = mix(0.20, 0.92, easeOut) + (n - 0.5) * 0.06;
    float rInner = mix(0.12, 0.68, easeOut) - (n - 0.5) * 0.04;
    float ring1 = exp(-pow((r - rOuter) * 22.0, 2.0));
    float ring2 = exp(-pow((r - rInner) * 26.0, 2.0)) * 0.78;

    // Dark ink-rimmed plasma splash wisps
    float slashBreak = smoothstep(0.25, 0.85, sin(ang * 4.0 - u_Time * 10.0 + n * 2.8));
    float splashZone = smoothstep(0.18, 0.45, r) * (1.0 - smoothstep(0.55, 0.96, r));
    float wisps = slashBreak * splashZone * 0.72;

    float coreFlash = exp(-pow(r * mix(3.4, 6.0, t), 2.0)) * (1.0 - smoothstep(0.0, 0.42, t));

    float alpha = clamp((ring1 + ring2 + wisps + coreFlash) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.75, 0.08, 0.20);
    vec3 abyss    = vec3(0.06, 0.01, 0.03);
    vec3 whiteHot = mix(accent, vec3(1.0, 0.80, 0.86), 0.84);

    vec3 col = mix(abyss, accent, clamp(wisps + ring2 * 0.8, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(coreFlash + ring1 * 0.85, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
