#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec3 u_AccentColor;
uniform float u_FlipX;
uniform float u_ScrollSpeed;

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
    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);
    float horizonR = 0.24;

    // Pitch-black event horizon core + blazing photon ring
    float coreBlack = 1.0 - smoothstep(horizonR - 0.03, horizonR + 0.02, r);
    float photonRing = exp(-pow((r - horizonR) * 24.0, 2.0));

    // Tilted spinning accretion disk ellipse
    float ca = cos(0.32), sa = sin(0.32);
    vec2 tp = mat2(ca, -sa, sa, ca) * p;
    float diskR = length(vec2(tp.x * 0.85, tp.y * 3.1));
    float diskBand = exp(-pow((diskR - 0.44) * 8.5, 2.0)) * smoothstep(horizonR * 0.9, horizonR + 0.08, r);

    // Inward-spiraling gravitational suction tendrils
    float swirl = ang - (2.4 / max(r, 0.14)) - u_Time * 7.5;
    float spiralN = noise2D(vec2(sin(swirl) * 2.5, cos(swirl) * 2.5 + r * 5.0));
    float tendrils = smoothstep(0.38, 0.88, sin(ang * 3.0 + r * 12.0 + u_Time * 9.0 + spiralN * 2.0))
                   * smoothstep(horizonR, 0.45, r) * (1.0 - smoothstep(0.65, 0.98, r));

    // Outer lensing shimmer ring
    float outerLens = exp(-pow((r - 0.64) * 14.0, 2.0)) * 0.45;

    float haloAlpha = clamp(photonRing + diskBand * 0.95 + tendrils * 0.82 + outerLens, 0.0, 1.0);
    float alpha = clamp(max(coreBlack, haloAlpha), 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.45, 0.85, 1.00);
    vec3 abyss    = vec3(0.01, 0.01, 0.04);
    vec3 whiteHot = mix(accent, vec3(1.0), 0.86);

    vec3 plasma = mix(accent * 0.45, accent * 1.15, clamp(tendrils + diskBand * 0.6, 0.0, 1.0));
    plasma = mix(plasma, whiteHot, clamp(photonRing * 1.1 + diskBand * 0.55, 0.0, 1.0));

    // Preserve dark void inside event horizon except photon ring rim
    vec3 col = mix(plasma, abyss, coreBlack * (1.0 - photonRing * 0.75));
    col += whiteHot * photonRing * 0.55;

    finalColor = vec4(col, alpha * fragColor.a);
}
