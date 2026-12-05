#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_ScrollSpeed;
uniform float u_Progress;
uniform float u_Seed;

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
    for (int i = 0; i < 3; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.04 + vec2(13.1, 7.7);
        amp *= 0.5;
    }
    return v;
}

void main()
{
    vec2 uv = fragTexCoord;
    float speed = (u_ScrollSpeed > 0.01) ? u_ScrollSpeed : 8.5;
    float seed  = u_Seed;

    float fadeOut = 1.0 - smoothstep(0.78, 1.0, u_Progress);
    if (fadeOut <= 0.01) discard;

    vec3 accent = (length(fragColor.rgb) > 0.05 && fragColor.rgb != vec3(1.0))
        ? fragColor.rgb
        : vec3(0.85, 0.10, 0.34);

    vec3 coreBlack = vec3(0.012, 0.005, 0.024);
    vec3 midVoid   = accent * 0.45;
    vec3 rimGlow   = min(accent * 1.45 + vec3(0.14, 0.0, 0.16), vec3(1.0));
    vec3 hotVein   = mix(accent, vec3(1.0, 0.88, 0.96), 0.78);

    // =========================================================================
    // 1. LEFT SIDE: ELDRITCH DIMENSIONAL RIFT / PORTAL (shifted inward to 0.068)
    // =========================================================================
    float portalX = 0.068;
    float portalOpen = smoothstep(0.0, 0.12, u_Progress) * (1.0 - smoothstep(0.72, 0.98, u_Progress));
    float portalHalfH = 0.48 * portalOpen;

    float riftTurb = fbm(vec2(uv.y * 9.0 + seed * 5.3, u_Time * 4.5));
    float pDy = (uv.y - 0.5) / max(0.01, portalHalfH);

    // Pointed vertical diamond/almond rift tall enough to enclose baseThick = 0.45
    float riftWidth = 0.036 * max(0.0, 1.0 - pDy * pDy) * portalOpen;
    float pDx = abs(uv.x - portalX) + (riftTurb - 0.5) * 0.012 * max(0.0, 1.0 - abs(pDy));

    // Smooth top/bottom & left-edge fade so the portal never clips against uv.x = 0 or uv.y = 0/1
    float leftEdgeSafe = smoothstep(0.0, 0.022, uv.x);
    float vertEdgeSafe = smoothstep(0.0, 0.04, uv.y) * (1.0 - smoothstep(0.96, 1.0, uv.y));
    float portalVertMask = (1.0 - smoothstep(0.72, 1.02, abs(pDy))) * leftEdgeSafe * vertEdgeSafe;

    float portalCore = (1.0 - smoothstep(riftWidth * 0.45, riftWidth + 0.005, pDx)) * portalVertMask;
    float portalRim  = exp(-pow((pDx - riftWidth * 0.75) * 72.0, 2.0)) * portalVertMask * portalOpen;
    float portalAura = exp(-pow(pDx * 30.0, 2.0)) * portalVertMask * portalOpen * 0.55;

    // =========================================================================
    // 2. TENTACLE EXTENSION & SERPENTINE WEAVE (Originates inside portalX)
    // =========================================================================
    float extendT  = smoothstep(0.04, 0.24, u_Progress);
    float retractT = smoothstep(0.68, 1.0, u_Progress);
    float startX   = portalX;
    float reach    = mix(startX + 0.04, 0.99, extendT) * (1.0 - retractT * 0.55);

    float s = clamp((uv.x - startX) / max(0.03, reach - startX), 0.0, 1.0);
    // Soft root fade at s = 0..0.03 so there is no flat vertical cut line inside the portal
    float rootBlend = smoothstep(0.0, 0.03, s) * step(startX - 0.005, uv.x) * step(uv.x, reach);

    float anchor    = smoothstep(0.0, 0.14, s);
    float wavePhase = s * 10.5 - u_Time * (speed * 1.15) + seed * 6.28;
    float mainWeave = sin(wavePhase) * mix(0.07, 0.25, pow(s, 0.80));
    float subWeave  = sin(s * 18.0 - u_Time * (speed * 1.65) + seed * 3.1) * 0.06 * s;
    float twitch    = (fbm(vec2(s * 6.5 - u_Time * (speed * 0.70), seed * 11.3)) - 0.5) * 0.085 * s;
    float centerY   = 0.5 + (mainWeave + subWeave + twitch) * anchor;

    float signedDy = uv.y - centerY;
    float dist     = abs(signedDy);
    float sideSign = (signedDy >= 0.0) ? 1.0 : -1.0;

    // =========================================================================
    // 3. RIGHT SIDE CONVERGENCE INTO RAZOR-SHARP POINT (s -> 1.0)
    // =========================================================================
    float tipPinch  = pow(max(0.0, 1.0 - s), 1.25);
    // Pinch slightly at the very root (s < 0.04) so it emerges from inside the rift throat
    float rootPinch = mix(0.62, 1.0, smoothstep(0.0, 0.045, s));
    float baseThick = 0.45 * tipPinch * rootPinch * (1.0 - retractT * 0.25);

    float barbPhase  = s * 26.0 - u_Time * (speed * 1.35) + sideSign * 2.7 + seed * 17.3;
    float barbRaw    = noise2D(vec2(barbPhase, seed * 5.1 + sideSign * 3.3));
    float thornSpike = pow(smoothstep(0.56, 0.94, barbRaw), 1.5) * 0.085 * sin(s * 3.14159) * tipPinch;

    float pulseBulge = sin(s * 13.0 - u_Time * (speed * 1.8)) * 0.02 * tipPinch;
    float halfThick  = max(0.0, baseThick + thornSpike + pulseBulge);

    float edgeFeather = mix(0.012, 0.002, s);
    float coreMask = (1.0 - smoothstep(max(0.0, halfThick - edgeFeather), halfThick + edgeFeather * 0.5, dist)) * rootBlend;

    float coilWave  = sin(s * 14.0 - u_Time * (speed * 1.55) + seed * 4.1) * (halfThick * 1.30 + 0.03 * tipPinch);
    float coilDist  = abs(signedDy - coilWave);
    float coilThick = 0.084 * sin(s * 3.14159) * tipPinch;
    float coilMask  = (coilThick > 0.0005)
        ? (1.0 - smoothstep(max(0.0, coilThick - 0.005), coilThick + 0.003, coilDist)) * rootBlend * 0.90
        : 0.0;

    vec2 dropUV = vec2(uv.x * 16.0 - u_Time * (speed * 1.15), uv.y * 16.0 + sin(uv.x * 10.0 + u_Time * 6.0) * 0.3);
    vec2 dId = floor(dropUV);
    vec2 dGv = fract(dropUV) - 0.5;
    float dRnd = hash21(dId + seed);
    float dropShape = (dRnd > 0.85) ? smoothstep(0.24, 0.04, length(vec2(dGv.x * 0.45, dGv.y * 1.35))) : 0.0;
    float auraZone  = smoothstep(halfThick, halfThick + 0.02, dist)
                    * (1.0 - smoothstep(halfThick + 0.04, halfThick + 0.16, dist))
                    * tipPinch * rootBlend;
    float voidSparks = dropShape * auraZone * 0.92;

    // =========================================================================
    // 4. COMPOSITE PORTAL + TENTACLE + SHARP GLOWING TIP
    // =========================================================================
    float tentacleAlpha = max(coreMask, coilMask);
    float portalAlpha   = clamp(max(portalCore, portalRim + portalAura), 0.0, 1.0);
    float totalAlpha    = clamp(max(tentacleAlpha, portalAlpha) + voidSparks, 0.0, 1.0);
    if (totalAlpha < 0.02) discard;

    // Tentacle shading
    float fleshNoise = fbm(vec2(s * 12.0 - u_Time * (speed * 0.9), (signedDy / max(0.008, halfThick)) * 2.5 + seed));
    float normDist   = (halfThick > 0.0001) ? clamp(dist / halfThick, 0.0, 1.0) : 1.0;
    float edgeRim    = smoothstep(0.55, 0.95, normDist);

    float veinWave = sin(s * 18.0 - u_Time * (speed * 2.0) + fleshNoise * 3.0);
    float veinMask = (1.0 - smoothstep(0.0, 0.30, normDist)) * smoothstep(0.20, 0.85, veinWave);
    float tipFlare = smoothstep(0.74, 0.98, s);

    vec3 bodyCol = mix(coreBlack, midVoid, fleshNoise * 0.72);
    bodyCol = mix(bodyCol, rimGlow, clamp(edgeRim * 0.95 + tipFlare * 0.65, 0.0, 1.0));
    bodyCol = mix(bodyCol, hotVein, clamp(veinMask * 0.80 + tipFlare * 0.75, 0.0, 1.0));

    vec3 tendrilCol = mix(midVoid, rimGlow, 0.82);
    vec3 tentacleCol = mix(tendrilCol, bodyCol, coreMask);
    tentacleCol = mix(tentacleCol, hotVein, clamp(voidSparks * (1.0 - tentacleAlpha), 0.0, 1.0));

    // High-contrast portal shading (deep abyss center + bright glowing crimson/magenta rim)
    vec3 portalCol = mix(coreBlack, rimGlow, clamp(portalRim * 1.25 + portalAura * 0.65, 0.0, 1.0));
    portalCol = mix(portalCol, hotVein, clamp(pow(portalRim, 1.8) * 0.95, 0.0, 1.0));

    // Composite tentacle emerging out of portal, with the front portal lip & rim drawn OVER the base seam
    vec3 col = mix(portalCol, tentacleCol, clamp(tentacleAlpha + voidSparks, 0.0, 1.0));
    float frontLipMask = clamp(portalRim * 0.90 * (1.0 - smoothstep(0.0, 0.09, s)), 0.0, 1.0);
    col = mix(col, hotVein, frontLipMask);

    finalColor = vec4(col, totalAlpha * fadeOut * fragColor.a);
}
