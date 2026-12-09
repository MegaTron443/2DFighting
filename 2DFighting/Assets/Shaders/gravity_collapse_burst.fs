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
    float easeOut = 1.0 - pow(1.0 - t, 3.0);
    float fade = 1.0 - smoothstep(0.48, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);

    // Implosion-to-explosion black-hole detonation
    float collapseR = (t < 0.22) ? mix(0.45, 0.16, t / 0.22) : mix(0.16, 0.08, (t - 0.22) / 0.78);
    float darkEye = (1.0 - smoothstep(collapseR - 0.03, collapseR + 0.03, r)) * (1.0 - smoothstep(0.55, 0.95, t));
    float accretionRim = exp(-pow((r - collapseR) * 26.0, 2.0));

    // Expanding gravity shockwave ring
    float shockR = mix(0.16, 0.95, easeOut);
    float shockRing = exp(-pow((r - shockR) * 18.0, 2.0));

    // 4-point cross spacetime tear rays + diagonal spikes
    float rayH = exp(-pow(abs(p.y) * 24.0, 2.0)) * (1.0 - smoothstep(0.35, 0.98 * easeOut + 0.12, abs(p.x)));
    float rayV = exp(-pow(abs(p.x) * 24.0, 2.0)) * (1.0 - smoothstep(0.35, 0.98 * easeOut + 0.12, abs(p.y)));
    float crossRays = clamp(rayH + rayV, 0.0, 1.0) * (1.0 - smoothstep(0.25, 0.85, t));

    // Orbiting void shards
    float shardOrbit = smoothstep(0.60, 0.96, sin(ang * 6.0 - r * 10.0 + u_Time * 14.0))
                     * smoothstep(0.20, 0.55, r) * (1.0 - smoothstep(0.70, 0.98, r));

    float haloAlpha = clamp(accretionRim + shockRing + crossRays * 0.95 + shardOrbit * 0.75, 0.0, 1.0);
    float alpha = clamp(max(darkEye * 0.92, haloAlpha) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.62, 0.22, 1.00);
    vec3 abyss    = vec3(0.02, 0.005, 0.07);
    vec3 whiteHot = mix(accent, vec3(1.0), 0.88);

    vec3 col = mix(abyss, accent, clamp(shardOrbit + shockRing * 0.65, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(accretionRim + shockRing * 0.75 + crossRays, 0.0, 1.0));
    col = mix(col, abyss, darkEye * (1.0 - accretionRim * 0.7));

    finalColor = vec4(col, alpha * fragColor.a);
}
