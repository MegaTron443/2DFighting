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
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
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
    float fade = 1.0 - smoothstep(0.45, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    // Slight vertical squash for grounded crater perspective while preserving crisp upper vortex flare
    vec2 ellP = vec2(p.x * 0.95, p.y * 1.25 + 0.10);
    float r = length(ellP);
    if (r > 1.25) discard;

    float ang = atan(ellP.y, ellP.x);
    vec2 dir = (r > 0.0001) ? (ellP / r) : vec2(1.0, 0.0);

    // Double expanding cyclone shock-rings
    float r1 = mix(0.22, 0.94, easeOut);
    float r2 = mix(0.12, 0.72, easeOut);
    float ring1 = exp(-pow((r - r1) * 18.0, 2.0));
    float ring2 = exp(-pow((r - r2) * 24.0, 2.0)) * 0.85;

    // Jagged radial wind-shear spikes erupting outward
    float rayNoise = noise2D(vec2(ang * 7.0, r * 3.0 - t * 8.0));
    float rays = pow(max(0.0, sin(ang * 10.0 + rayNoise * 2.4)), 4.0);
    float spikeZone = smoothstep(0.08, 0.35, r) * (1.0 - smoothstep(0.45, 0.95 * easeOut + 0.15, r));
    float windSpikes = rays * spikeZone * 0.95;

    // Swirling low ground vortex eddies
    float vortexNoise = noise2D(dir * 4.5 + vec2(r * 5.0 - u_Time * 9.0, ang * 2.0));
    float swirlEddy = smoothstep(0.32, 0.88, sin(ang * 4.0 - r * 11.0 + u_Time * 14.0 + vortexNoise * 2.5));
    float eddyMask = smoothstep(0.15, 0.42, r) * (1.0 - smoothstep(0.65, 1.05, r));
    float eddies = swirlEddy * eddyMask * 0.75;

    // Bright white-mint impact core flash
    float coreFlash = exp(-pow(r * mix(2.6, 5.5, t), 2.0)) * (1.0 - smoothstep(0.0, 0.55, t));

    float alpha = clamp((ring1 + ring2 + windSpikes + eddies + coreFlash) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.30, 0.96, 0.64);
    vec3 jadeDark = accent * vec3(0.20, 0.50, 0.44);
    vec3 whiteHot = mix(accent, vec3(0.95, 1.00, 0.97), 0.88);

    vec3 col = mix(jadeDark, accent, clamp(eddies + windSpikes * 0.7 + ring2 * 0.5, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(coreFlash + ring1 * 0.80 + windSpikes * 0.35, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
