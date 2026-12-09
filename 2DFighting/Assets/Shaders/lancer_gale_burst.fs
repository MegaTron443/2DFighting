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
    float fade = 1.0 - smoothstep(0.32, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);
    vec2 dir = (r > 0.0001) ? (p / r) : vec2(1.0, 0.0);

    // Expanding supersonic shock-ring
    float ringR = mix(0.18, 0.90, easeOut);
    float ringThick = mix(24.0, 15.0, t);
    float shockRing = exp(-pow((r - ringR) * ringThick, 2.0));

    // Swirling radial wind-shear crescent blades
    float n = noise2D(dir * 3.5 + vec2(r * 4.0 - t * 6.0, u_Time * 2.0));
    float swirl1 = smoothstep(0.38, 0.90, sin(ang * 3.0 - r * 8.0 + u_Time * 12.0 + n * 2.2));
    float swirl2 = smoothstep(0.45, 0.92, cos(ang * 4.0 + r * 6.0 - u_Time * 15.0 - n * 1.6));
    float radialMask = smoothstep(0.10, 0.34, r) * (1.0 - smoothstep(0.55, 0.98, r));
    float blades = (swirl1 * 0.75 + swirl2 * 0.55) * radialMask;

    // White-mint core flash decaying cleanly
    float coreFlash = exp(-pow(r * mix(3.2, 6.0, t), 2.0)) * (1.0 - smoothstep(0.0, 0.45, t));

    // Fine wind wisps spinning outward
    float wisps = smoothstep(0.70, 0.94, noise2D(dir * 6.0 - vec2(t * 7.0))) * smoothstep(0.28, 0.72, r) * (1.0 - smoothstep(0.75, 1.0, r));

    float alpha = clamp((shockRing * 0.95 + blades * 0.85 + coreFlash + wisps * 0.65) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.32, 0.95, 0.66);
    vec3 jadeDeep = accent * vec3(0.22, 0.54, 0.48);
    vec3 whiteHot = mix(accent, vec3(0.95, 1.00, 0.98), 0.86);

    vec3 col = mix(jadeDeep, accent, clamp(blades + wisps * 0.8, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(coreFlash + shockRing * 0.75 + blades * 0.35, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
