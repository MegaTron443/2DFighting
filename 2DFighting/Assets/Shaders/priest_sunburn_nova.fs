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
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);

    // Expanding solar scorch shockwave ring
    float shockR = mix(0.18, 0.94, easeOut);
    float shockRing = exp(-pow((r - shockR) * 19.0, 2.0));

    // Jagged crimson-orange solar corona spikes
    float cN = noise2D(vec2(ang * 7.0, r * 3.5 - t * 8.0));
    float spikes = pow(max(0.0, sin(ang * 10.0 + cN * 2.5)), 4.0)
                 * smoothstep(0.08, 0.34, r) * (1.0 - smoothstep(0.42, 0.96 * easeOut + 0.14, r));

    // Blazing white-gold sun core
    float sunCore = exp(-pow(r * mix(2.4, 5.4, t), 2.0)) * (1.0 - smoothstep(0.0, 0.55, t));

    // Scattering fiery embers
    vec2 eUV = vec2(ang * 5.0 + t * 1.5, r * 9.0 - t * 8.0);
    float eRnd = hash21(floor(eUV));
    vec2 eGv = fract(eUV) - 0.5;
    float embers = (eRnd > 0.78) ? smoothstep(0.24, 0.04, length(eGv)) * smoothstep(0.22, 0.80, r) * 0.92 : 0.0;

    float alpha = clamp((shockRing + spikes + sunCore + embers) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 crimson  = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.00, 0.35, 0.10);
    vec3 rimRed   = vec3(0.84, 0.10, 0.04);
    vec3 solarGold = vec3(1.00, 0.86, 0.22);
    vec3 whiteHot  = vec3(1.00, 0.98, 0.86);

    vec3 col = mix(rimRed, crimson, clamp(spikes + embers * 0.8, 0.0, 1.0));
    col = mix(col, solarGold, clamp(shockRing * 0.8 + spikes * 0.45, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(sunCore + shockRing * 0.55, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
