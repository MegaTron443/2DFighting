#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_Progress;
uniform vec3 u_AccentColor;

const float PI = 3.14159265;

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    vec2 p = fragTexCoord - vec2(0.5);
    float r = length(p);

    // Soft circular edge mask so quad corners never appear
    float edgeMask = smoothstep(0.50, 0.43, r);
    if (edgeMask <= 0.001) discard;

    vec3 neonPink = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.00, 0.23, 0.60);
    vec3 hotPink  = mix(neonPink, vec3(1.00, 0.55, 0.82), 0.5);
    vec3 whiteHot = mix(neonPink, vec3(1.0), 0.88);

    float rayGlow = 0.0;
    float rayCore = 0.0;

    // N = 8 temporal rays / blade projectiles pulled violently INWARD into hitbox center
    const int N_RAYS = 8;
    for (int i = 0; i < N_RAYS; i++) {
        float fi = float(i);
        float stagger = fract(sin(fi * 12.9898) * 43758.5453) * 0.14;
        float lt = clamp((t - stagger) / 0.58, 0.0, 1.0);
        if (lt <= 0.0 || lt >= 1.0) {
            // Brief linger right as it punctures center
            if (lt < 1.0) continue;
        }

        // Accelerating pull-in toward center
        float easeIn = lt * lt * (0.35 + 0.65 * lt);
        float headR = mix(0.46, 0.012, easeIn);
        float tailLen = mix(0.18, 0.11, easeIn);

        float angJitter = (fract(sin((fi + 3.7) * 78.233) * 19341.12) - 0.5) * 0.12;
        float theta = (fi / float(N_RAYS)) * (2.0 * PI) + angJitter + 0.18 * (1.0 - easeIn);

        vec2 dir   = vec2(cos(theta), sin(theta)); // outward radial direction
        vec2 ortho = vec2(-dir.y, dir.x);

        float along = dot(p, dir);
        float perp  = abs(dot(p, ortho));

        // Ray spans [headR .. headR + tailLen] pointing inward toward headR
        float u = (along - headR) / max(tailLen, 0.001);
        float inSpan = smoothstep(-0.08, 0.05, u) * smoothstep(1.05, 0.72, u);
        if (inSpan > 0.001) {
            // Taper sharply at front arrowhead tip (u ~= 0) and feather at outer tail (u ~= 1)
            float widthEnvelope = mix(0.024, 0.003, clamp(u, 0.0, 1.0)) * (0.75 + 0.45 * smoothstep(0.0, 0.18, u));
            float lifeFade = smoothstep(0.0, 0.12, lt) * (1.0 - smoothstep(0.86, 1.0, lt));

            float body = smoothstep(widthEnvelope * 2.2, widthEnvelope * 0.25, perp) * inSpan * lifeFade;
            float needle = smoothstep(widthEnvelope * 0.75, 0.0015, perp) * smoothstep(0.55, 0.0, u) * inSpan * lifeFade;

            rayGlow += body * 0.85;
            rayCore += needle * 1.15;
        }
    }

    // Contracting temporal collapse ring pulling inward from perimeter (r = 0.44 -> 0.04)
    float ringT = clamp(t / 0.62, 0.0, 1.0);
    float ringEase = ringT * ringT * (0.4 + 0.6 * ringT);
    float ringR = mix(0.44, 0.035, ringEase);
    float ringFade = smoothstep(0.0, 0.10, ringT) * (1.0 - smoothstep(0.80, 1.0, ringT));
    float ringBand = smoothstep(0.022, 0.003, abs(r - ringR)) * ringFade;

    // Subtle 8-tick clock notches riding inward on the collapse ring
    float a = atan(p.y, p.x);
    float tickWave = smoothstep(0.75, 0.98, cos(a * 8.0));
    float ringTicks = smoothstep(0.035, 0.005, abs(r - ringR)) * tickWave * ringFade * 0.65;

    // Center implosion starburst & diamond flash on impact (t = 0.50 -> 1.0)
    float burstT = clamp((t - 0.50) / 0.50, 0.0, 1.0);
    float burstRise = smoothstep(0.0, 0.26, burstT);
    float burstFall = 1.0 - smoothstep(0.28, 1.0, burstT);
    float burstEnv = burstRise * burstFall;

    // Diagonal + cardinal razor cross-cut slashes at (0.5, 0.5)
    float d1 = abs(p.x + p.y) * 0.7071;
    float d2 = abs(p.x - p.y) * 0.7071;
    float starSpan = mix(0.08, 0.36, smoothstep(0.0, 0.45, burstT));
    float crossSlash = (smoothstep(0.018 * (1.0 - burstT * 0.65), 0.002, d1)
                      + smoothstep(0.018 * (1.0 - burstT * 0.65), 0.002, d2))
                     * smoothstep(starSpan, 0.02, r) * burstEnv;

    // Crisp center implosion diamond & shockwave halo
    float diamondDist = abs(p.x) + abs(p.y);
    float diamondCore = smoothstep(mix(0.14, 0.03, burstT), 0.005, diamondDist) * burstEnv;
    float blastRing = smoothstep(0.024, 0.003, abs(r - mix(0.02, 0.28, burstT))) * burstEnv * 0.85;

    vec3 col = neonPink * (rayGlow * 1.05 + (ringBand + ringTicks) * 0.90 + blastRing * 0.95)
             + hotPink  * (crossSlash * 0.95)
             + whiteHot * (rayCore * 1.25 + diamondCore * 1.50 + crossSlash * 0.90 + ringBand * 0.35);

    float alpha = clamp((rayGlow + rayCore * 0.8 + ringBand + ringTicks + crossSlash + diamondCore + blastRing) * edgeMask, 0.0, 1.0);
    if (alpha < 0.015) discard;

    finalColor = vec4(col * fragColor.rgb, alpha * fragColor.a);
}
