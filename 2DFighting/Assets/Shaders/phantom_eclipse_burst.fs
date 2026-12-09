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
    float fade = 1.0 - smoothstep(0.45, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);

    // Dark Black-Moon eclipse silhouette at center ringed by blazing solar corona
    float moonR = mix(0.26, 0.14, smoothstep(0.15, 0.90, t));
    float darkMoon = (1.0 - smoothstep(moonR - 0.03, moonR + 0.02, r)) * (1.0 - smoothstep(0.55, 0.95, t));
    float solarCorona = exp(-pow((r - moonR) * 22.0, 2.0));

    // Double expanding crimson shockwave rings
    float r1 = mix(0.20, 0.94, easeOut);
    float r2 = mix(0.12, 0.72, easeOut);
    float ring1 = exp(-pow((r - r1) * 18.0, 2.0));
    float ring2 = exp(-pow((r - r2) * 24.0, 2.0)) * 0.80;

    // Jagged expanding blood-shard spikes
    float rayN = noise2D(vec2(ang * 8.0, r * 3.5 - t * 8.0));
    float rays = pow(max(0.0, sin(ang * 11.0 + rayN * 2.5)), 4.0);
    float spikeZone = smoothstep(moonR * 0.8, 0.38, r) * (1.0 - smoothstep(0.42, 0.96 * easeOut + 0.12, r));
    float spikes = rays * spikeZone * 0.95;

    // Scattering dark blood-smoke embers
    vec2 eUV = vec2(ang * 4.5 + t * 2.0, r * 9.0 - t * 6.0);
    float eRnd = hash21(floor(eUV));
    vec2 eGv = fract(eUV) - 0.5;
    float embers = (eRnd > 0.78) ? smoothstep(0.26, 0.04, length(eGv)) * smoothstep(0.22, 0.75, r) * 0.85 : 0.0;

    float halo = clamp(solarCorona + ring1 + ring2 + spikes + embers, 0.0, 1.0);
    float alpha = clamp(max(darkMoon * 0.95, halo) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.75, 0.08, 0.20);
    vec3 abyss    = vec3(0.02, 0.005, 0.015);
    vec3 roseHot  = mix(accent, vec3(1.0, 0.76, 0.82), 0.84);

    vec3 col = mix(abyss, accent, clamp(spikes + ring2 * 0.7 + embers * 0.75, 0.0, 1.0));
    col = mix(col, roseHot, clamp(solarCorona + ring1 * 0.85 + spikes * 0.35, 0.0, 1.0));
    col = mix(col, abyss, darkMoon * (1.0 - solarCorona * 0.65));

    finalColor = vec4(col, alpha * fragColor.a);
}
