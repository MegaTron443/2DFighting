#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_ScrollSpeed;
uniform vec3 u_AccentColor; // Bound by ProjectileFactory from color = BLOOD_PRIMARY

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

float fbm(vec2 p) {
    float v = 0.0;
    float amp = 0.5;
    mat2 rot = mat2(0.80, 0.60, -0.60, 0.80);
    for (int i = 0; i < 4; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.04 + vec2(13.1, 7.7);
        amp *= 0.5;
    }
    return v;
}

void main() {
    // Centered coordinates (-1..1). RotateToVelocity aligns +X with flight direction, so -X is the trailing tail.
    vec2 p = (fragTexCoord - 0.5) * 2.0;

    // Shift orb head slightly forward (+X) so there is room behind it (-X) for a blood-plasma wake
    vec2 headPos = p - vec2(0.18, 0.0);
    float r = length(headPos);
    float ang = atan(headPos.y, headPos.x);

    float speed = (u_ScrollSpeed > 0.01) ? u_ScrollSpeed : 1.2;
    vec3 bloodPrim = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.69, 0.07, 0.16);
    vec3 bloodDeep = bloodPrim * 0.25;
    vec3 bloodHot  = min(bloodPrim * 1.45 + vec3(0.32, 0.12, 0.18), vec3(1.0));

    // Swirling plasma turbulence
    float swirl = fbm(vec2(ang * 2.5 - u_Time * 4.5 * speed, r * 7.0 - u_Time * 3.8 * speed));
    float flame = fbm(vec2(p.x * 4.0 - u_Time * 6.0 * speed, p.y * 6.5));

    // 1. Directional Comet / Blood-Wake Trail behind the orb (p.x < 0.18)
    float tailT = clamp((0.18 - p.x) / 1.15, 0.0, 1.0);
    float tailHalfWidth = mix(0.62, 0.04, pow(tailT, 0.85)) + (flame - 0.5) * 0.24;
    float tailMask = (p.x < 0.20)
        ? smoothstep(tailHalfWidth, tailHalfWidth - 0.14, abs(p.y)) * (1.0 - smoothstep(0.55, 1.0, tailT))
        : 0.0;

    // 2. Eclipse Sphere Corona & Dark Abyssal Core
    float coronaRadius = 0.74 + (swirl - 0.5) * 0.14;
    float coronaMask = smoothstep(coronaRadius, coronaRadius - 0.12, r);

    float totalAlpha = max(coronaMask, tailMask * (0.55 + 0.45 * flame));
    if (totalAlpha < 0.02) discard;

    // Color the outer flame / wake
    vec3 col = mix(bloodDeep, bloodPrim, smoothstep(0.15, 0.65, swirl * 0.6 + flame * 0.4));
    col = mix(col, bloodHot, smoothstep(0.65, 0.95, swirl) * 0.70);

    // 3. Dark Eclipse Moon Core + Crisp Ink Outline + Glowing Photon Ring
    float coreRadius = 0.42 + (swirl - 0.5) * 0.03;
    float inkRing = exp(-pow((r - coreRadius) * 28.0, 2.0));
    float photonRing = exp(-pow((r - (coreRadius + 0.06)) * 22.0, 2.0));
    float insideCore = 1.0 - smoothstep(coreRadius - 0.03, coreRadius + 0.02, r);

    // Add hot crimson-rose eclipse rim around the black moon core
    col += bloodHot * photonRing * 1.15;

    // Darken the inner eclipse sphere (with subtle swirling blood veins inside)
    vec3 abyssalCore = mix(vec3(0.03, 0.005, 0.015), bloodDeep * 0.85, swirl * 0.55);
    col = mix(col, abyssalCore, insideCore);

    // Crisp vector ink ring matching your character art style
    col = mix(col, vec3(0.02, 0.0, 0.01), clamp(inkRing * 0.85, 0.0, 1.0));

    finalColor = vec4(col, clamp(totalAlpha, 0.0, 1.0) * fragColor.a);
}
