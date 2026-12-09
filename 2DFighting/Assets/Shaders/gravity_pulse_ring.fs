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

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float easeOut = 1.0 - pow(1.0 - t, 3.0);
    float fade = 1.0 - smoothstep(0.42, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);

    // Expanding double event-horizon distortion rings
    float r1 = mix(0.18, 0.92, easeOut);
    float r2 = mix(0.10, 0.68, easeOut);
    float ring1 = exp(-pow((r - r1) * 22.0, 2.0));
    float ring2 = exp(-pow((r - r2) * 26.0, 2.0)) * 0.82;

    // Spinning cosmic rune arcs between the rings
    float runeSpin = ang + u_Time * 9.0 + t * 4.5;
    float runeArcs = smoothstep(0.30, 0.85, sin(runeSpin * 6.0)) * exp(-pow((r - mix(0.24, 0.78, easeOut)) * 14.0, 2.0));

    // Subtle star-speckled gravity ripple shell
    vec2 sUV = vec2(ang * 5.0 + t * 3.0, r * 10.0);
    float sRnd = hash21(floor(sUV));
    vec2 sGv = fract(sUV) - 0.5;
    float stars = (sRnd > 0.80) ? smoothstep(0.24, 0.04, length(sGv)) * smoothstep(0.25, 0.85, r) * 0.85 : 0.0;

    float coreFlash = exp(-pow(r * mix(3.4, 6.2, t), 2.0)) * (1.0 - smoothstep(0.0, 0.45, t));

    float alpha = clamp((ring1 + ring2 + runeArcs * 0.75 + stars + coreFlash) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.58, 0.48, 1.00);
    vec3 abyss    = accent * vec3(0.22, 0.16, 0.48);
    vec3 whiteHot = mix(accent, vec3(1.0), 0.86);

    vec3 col = mix(abyss, accent, clamp(runeArcs + ring2 * 0.75 + stars * 0.5, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(ring1 * 0.90 + coreFlash + stars * 0.65, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
