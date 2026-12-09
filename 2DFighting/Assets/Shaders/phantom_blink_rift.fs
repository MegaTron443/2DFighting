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

float fbm(vec2 p) {
    float v = 0.0;
    float amp = 0.5;
    mat2 rot = mat2(0.80, 0.60, -0.60, 0.80);
    for (int i = 0; i < 4; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.02 + vec2(11.3, 7.1);
        amp *= 0.5;
    }
    return v;
}

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float easeOut = 1.0 - pow(1.0 - t, 3.0);
    float fade = 1.0 - smoothstep(0.45, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;

    // Vertical shadow-assassin spatial rift opening then snapping shut
    float slitWidth = mix(0.32, 0.04, smoothstep(0.15, 1.0, t));
    float yMask = 1.0 - smoothstep(0.55, 0.96, abs(p.y));
    float warp = (fbm(vec2(p.x * 4.0, p.y * 5.0 - u_Time * 7.5)) - 0.5) * 0.18;
    float slitDist = abs(p.x + warp * 0.45);

    float slitCore = exp(-pow(slitDist / max(0.03, slitWidth * 0.45), 2.0)) * yMask;
    float darkTear = (1.0 - smoothstep(slitWidth * 0.4, slitWidth * 1.4, slitDist)) * yMask;

    // Curling abyssal shadow smoke wisps drifting upward
    float smoke = fbm(vec2(p.x * 3.5, p.y * 3.0 + t * 2.8));
    float smokeMask = smoothstep(0.88, 0.15, length(vec2(p.x * 1.45, p.y * 0.85)));
    float smokeWisps = smoothstep(0.36, 0.78, smoke) * smokeMask * 0.75;

    // Expanding shadow pulse ring on appear/vanish
    float ringR = mix(0.12, 0.85, easeOut);
    float ring = exp(-pow((length(p) - ringR) * 20.0, 2.0)) * 0.70;

    // Scattering crimson/violet shadow embers
    vec2 eUV = vec2(p.x * 7.0, p.y * 7.0 + t * 5.0);
    float eRnd = hash21(floor(eUV));
    vec2 eGv = fract(eUV) - 0.5;
    float embers = (eRnd > 0.84) ? smoothstep(0.24, 0.04, length(eGv)) * smokeMask * 0.90 : 0.0;

    float alpha = clamp(max(darkTear * 0.85, slitCore + smokeWisps + ring + embers) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.45, 0.14, 0.78);
    vec3 abyss    = vec3(0.03, 0.01, 0.06);
    vec3 whiteHot = mix(accent, vec3(1.0), 0.84);

    vec3 col = mix(abyss, accent, clamp(smokeWisps * 0.75 + ring + embers, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(slitCore * 0.90 + ring * 0.45, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
