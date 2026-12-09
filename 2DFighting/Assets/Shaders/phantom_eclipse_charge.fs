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

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float fade = smoothstep(0.0, 0.14, t) * (1.0 - smoothstep(0.72, 1.0, t));

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);

    // Shrinking outer crimson-black charge ring pulling inward into the Blood Moon
    float implR = mix(0.92, 0.24, t);
    float implRing = exp(-pow((r - implR) * 22.0, 2.0));

    // Counter-rotating eclipse rune arcs around middle radius
    float runeSpin1 = sin((ang + u_Time * 8.0) * 6.0);
    float runeSpin2 = cos((ang - u_Time * 11.0) * 8.0);
    float runeBand = exp(-pow((r - 0.58) * 16.0, 2.0)) * smoothstep(0.25, 0.85, runeSpin1);
    float runeInner = exp(-pow((r - 0.40) * 20.0, 2.0)) * smoothstep(0.30, 0.88, runeSpin2);

    // Inward-spiraling dark blood-plasma filaments
    float spiral = smoothstep(0.35, 0.90, sin(ang * 4.0 + r * 12.0 - u_Time * 15.0));
    float spiralZone = smoothstep(0.16, 0.35, r) * (1.0 - smoothstep(0.65, 0.96, r));
    float tendrils = spiral * spiralZone * 0.80;

    // Dark Blood Moon core & surging rose-crimson corona rim
    float moonR = mix(0.16, 0.24, t);
    float darkMoon = 1.0 - smoothstep(moonR - 0.02, moonR + 0.02, r);
    float corona = exp(-pow((r - moonR) * 26.0, 2.0)) * (0.75 + 0.45 * sin(t * 18.0));

    float halo = clamp(implRing + runeBand * 0.85 + runeInner * 0.75 + tendrils + corona, 0.0, 1.0);
    float alpha = clamp(max(darkMoon * 0.90, halo) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.75, 0.08, 0.20);
    vec3 abyss    = vec3(0.03, 0.005, 0.015);
    vec3 roseCore = mix(accent, vec3(1.0, 0.75, 0.80), 0.78);

    vec3 col = mix(abyss, accent, clamp(tendrils + runeBand * 0.8 + runeInner * 0.7, 0.0, 1.0));
    col = mix(col, roseCore, clamp(corona + implRing * 0.85, 0.0, 1.0));
    col = mix(col, abyss, darkMoon * (1.0 - corona * 0.7));

    finalColor = vec4(col, alpha * fragColor.a);
}
