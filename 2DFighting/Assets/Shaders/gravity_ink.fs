#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;

// Custom Gameplay & Parallax Uniforms
uniform vec2 u_CharacterPos;
uniform vec2 u_CameraPos;
uniform vec2 u_CharacterVelocity;
uniform float u_ParallaxStrength;
uniform float u_SpaceScrollSpeed;
uniform float u_AttackIntensity;
uniform vec2 u_SingularityUV;
uniform float u_SingularityScale;
uniform float u_SingularityAngle;
uniform vec3 u_GlowColor;      // Driven by SetStance (Violet in Heavy, Cyan in Light)
uniform vec3 u_PrimaryColor;   // Main armor/cloth color per part
uniform vec3 u_SecondaryColor; // Shadow/recess color per part

uniform float u_PartMode;      // 0 = Legs, 1 = Head, 2 = Body, 3 = Hat, 4 = Sword1, 5 = Sword2
uniform float u_Stance;        // 0.0 = Heavy Void-Violet, 1.0 = Lightweight Astral-Cyan
uniform float u_ArmorFlash;    // 0.0..1.0 driven by IsHyperArmorActive

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float noise2D(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

float fbm(vec2 p) {
    float v = 0.0;
    float amp = 0.5;
    mat2 rot = mat2(0.80, 0.60, -0.60, 0.80);
    for (int i = 0; i < 4; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.04 + vec2(13.1, 7.7);
        amp *= 0.5;
    }
    return v;
}

float sampleInkLuma(vec2 uv) {
    vec4 s = texture(texture0, clamp(uv, 0.0, 1.0));
    if (s.a < 0.25) return 1.0;
    return dot(s.rgb, vec3(0.299, 0.587, 0.114));
}

float starLayer(vec2 uv, float density, float threshold, float size) {
    vec2 id = floor(uv * density);
    vec2 gv = fract(uv * density) - 0.5;
    float rnd = hash21(id);
    if (rnd < threshold) return 0.0;

    vec2 offset = vec2(hash21(id + 13.7), hash21(id + 29.3)) - 0.5;
    float d = length(gv - offset * 0.55);
    float star = smoothstep(size, 0.0, d);
    float twinkle = 0.65 + 0.35 * sin(u_Time * 5.2 + rnd * 40.0);
    return star * twinkle;
}

// --- 1. STANCE-AWARE "WINDOW TO COSMOS" ---
vec3 renderCosmosWindow(vec2 uv, vec2 screenUV, float borderProximity, vec3 accentGlow, float stance, float flare, float boost) {
    vec2 res = (u_Resolution.x > 0.0) ? u_Resolution : vec2(800.0, 600.0);
    float aspect = res.x / res.y;

    float pFactor = (u_ParallaxStrength > 0.001) ? u_ParallaxStrength : 0.15;
    vec2 camShift = (u_CameraPos / res) * pFactor;
    vec2 velShift = (u_CharacterVelocity / res) * (pFactor * 0.35);
    float driftMult = 1.0 + flare * 0.35;
    vec2 timeDrift = vec2(u_Time * u_SpaceScrollSpeed * driftMult, u_Time * u_SpaceScrollSpeed * 0.45);

    vec2 cosmosUV = (screenUV - 0.5) * vec2(aspect, 1.0) + camShift - velShift + timeDrift;

    float n1 = fbm(cosmosUV * 8.0 + vec2(2.1, -1.4));
    float n2 = fbm(cosmosUV * 16.0 - vec2(4.3, 3.2) + n1 * 0.85);

    vec3 colAbyss  = (stance < 0.5) ? vec3(0.05, 0.015, 0.14) : vec3(0.015, 0.06, 0.16);
    vec3 colNebA   = (stance < 0.5) ? vec3(0.42, 0.12, 0.68)  : vec3(0.08, 0.42, 0.72);
    vec3 colNebB   = (stance < 0.5) ? vec3(0.78, 0.32, 0.96)  : vec3(0.28, 0.84, 1.00);
    vec3 colRimTie = (stance < 0.5) ? vec3(0.95, 0.74, 0.42)  : vec3(0.84, 0.98, 1.00);

    vec3 col = colAbyss;
    col = mix(col, mix(colNebA, accentGlow * 0.75, 0.45), smoothstep(0.22, 0.72, n1));
    col = mix(col, colNebB, smoothstep(0.42, 0.84, n1 * n2 * 2.0) * (0.85 + flare * 0.25));

    // Crisp 3-layer pinpoint starlight
    float s1 = starLayer(cosmosUV, 36.0, 0.82, 0.14);
    float s2 = starLayer(cosmosUV + vec2(0.37, 0.19), 64.0, 0.86, 0.12);
    float s3 = starLayer(cosmosUV * 1.45 - vec2(0.11, 0.43), 92.0, 0.90, 0.10);
    float starGain = 1.0 + flare * 0.35 + boost * 0.35;
    col += mix(vec3(0.96, 0.94, 1.0), colRimTie, 0.22) * (s1 * 1.35 + s2 * 0.90 + s3 * 0.70) * starGain;

    float rimGlow = smoothstep(0.08, 0.88, borderProximity);
    col += mix(accentGlow, colRimTie, 0.40) * rimGlow * (0.82 + flare * 0.28);

    return col;
}

// --- 2. STANCE-AWARE GARGANTUA GRAVITATIONALLY LENSED BLACK HOLE ---
vec3 renderBlackHole(vec2 uv, float flare, vec3 accentGlow, float stance) {
    vec2 center = (length(u_SingularityUV) > 0.001) ? u_SingularityUV : vec2(0.5, 0.5);
    float scale = (u_SingularityScale > 0.01) ? u_SingularityScale : 1.0;

    vec2 texSize = vec2(textureSize(texture0, 0));
    float texAspect = texSize.x / max(1.0, texSize.y);
    vec2 d = (uv - center);
    d.x *= texAspect;
    d /= scale;

    float ca = cos(u_SingularityAngle);
    float sa = sin(u_SingularityAngle);
    d = mat2(ca, -sa, sa, ca) * d;

    float r = length(d);
    float safeR = max(r, 0.03);
    float lensStrength = 0.055 * (1.0 + flare * 0.25);
    vec2 warpedD = d * (1.0 - (lensStrength / safeR));

    float swirlAngle = atan(warpedD.y, warpedD.x) + (1.2 / (safeR + 0.15)) - (u_Time * (2.4 + flare * 1.8));
    float plasmaNoise = fbm(vec2(swirlAngle * 2.5, r * 14.0 - u_Time * 1.6));

    vec2 diskCoord = vec2(d.x * 0.80, d.y * 4.2);
    float diskR = length(diskCoord);
    float diskBand = exp(-pow((diskR - 0.32) * 7.5, 2.0)) * smoothstep(0.13, 0.22, r);

    float lensedRing = exp(-pow((r - 0.24) * 14.0, 2.0));
    float archMask = 0.55 + 0.45 * abs(d.y / safeR);
    float totalPlasma = (diskBand * 1.2 + lensedRing * archMask * 0.95) * (0.68 + 0.65 * plasmaNoise);
    totalPlasma *= (1.0 + flare * 0.55);

    vec3 colOuter = (stance < 0.5) ? mix(accentGlow * 0.82, vec3(0.52, 0.18, 0.88), 0.40)
                                   : mix(accentGlow * 0.82, vec3(0.18, 0.65, 1.00), 0.45);
    vec3 colMid   = (stance < 0.5) ? vec3(0.98, 0.56, 0.22) : vec3(0.32, 0.90, 1.00);
    vec3 colHot   = (stance < 0.5) ? vec3(1.00, 0.95, 0.86) : vec3(0.92, 0.99, 1.00);

    vec3 plasmaCol = mix(colOuter, colMid, smoothstep(0.15, 0.65, totalPlasma));
    plasmaCol = mix(plasmaCol, colHot, smoothstep(0.60, 1.15, totalPlasma));

    float horizonRadius = 0.17;
    float eventHorizon = smoothstep(horizonRadius - 0.015, horizonRadius + 0.015, r);

    float photonEdge = exp(-pow((r - horizonRadius) * 32.0, 2.0)) * (0.85 + flare * 0.4);
    plasmaCol += colHot * photonEdge;

    return plasmaCol * eventHorizon;
}

vec3 applyHyperArmorOverlay(vec3 col, vec2 uv, float nearInkBorder, vec3 accentGlow, float stance, float armor) {
    if (armor <= 0.01) return col;
    float diag = fract((uv.x * 0.80 - uv.y * 0.65) - u_Time * 2.5);
    float glint = exp(-pow((diag - 0.5) * 9.0, 2.0));
    float pulse = 0.65 + 0.35 * sin(u_Time * 18.0);
    vec3 goldTint = (stance < 0.5) ? mix(accentGlow, vec3(1.00, 0.82, 0.38), 0.55)
                                   : mix(accentGlow, vec3(0.82, 0.98, 1.00), 0.55);
    col = mix(col, goldTint, clamp(armor * (0.20 * pulse + 0.35 * nearInkBorder), 0.0, 0.68));
    col += goldTint * (armor * glint * 0.46);
    return col;
}

void main()
{
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.25) discard;

    vec3 inkColor = vec3(0.02, 0.008, 0.045);

    // Clean semi-transparent outer sprite anti-aliasing to ink color
    if (tex.a < 0.85) {
        finalColor = vec4(inkColor, tex.a) * fragColor;
        return;
    }

    float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));

    // Crisp interior ink outlines (removed minNeighborLuma dilation that blackened sword_1 blade)
    if (luma < 0.16) {
        finalColor = vec4(inkColor, tex.a) * fragColor;
        return;
    }
    float outlineBlend = smoothstep(0.14, 0.23, luma);

    vec2 texel = 1.0 / vec2(textureSize(texture0, 0));
    vec2 res = (u_Resolution.x > 0.0) ? u_Resolution : vec2(800.0, 600.0);
    vec2 screenUV = gl_FragCoord.xy / res;

    // 2px opaque neighbor check for inner cosmos rim glow & contact shading
    float nL2 = sampleInkLuma(fragTexCoord + vec2(-texel.x * 2.0, 0.0));
    float nR2 = sampleInkLuma(fragTexCoord + vec2( texel.x * 2.0, 0.0));
    float nU2 = sampleInkLuma(fragTexCoord + vec2(0.0, -texel.y * 2.0));
    float nD2 = sampleInkLuma(fragTexCoord + vec2(0.0,  texel.y * 2.0));
    float avgLuma2 = (nL2 + nR2 + nU2 + nD2) * 0.25;
    float nearInkBorder = clamp(1.0 - smoothstep(0.05, 0.45, avgLuma2), 0.0, 1.0);

    float flare  = clamp(u_AttackIntensity, 0.0, 2.0);
    float stance = (u_Stance >= 0.5) ? 1.0 : 0.0;
    float armor  = clamp(u_ArmorFlash, 0.0, 1.0);

    vec3 defaultGlow = (stance < 0.5) ? vec3(0.76, 0.43, 1.00) : vec3(0.48, 0.88, 1.00);
    vec3 accentGlow  = (length(u_GlowColor) > 0.01) ? u_GlowColor : defaultGlow;
    vec3 outCol;

    // --- 1. COSMOS WINDOWS (White regions, luma > 0.85) ---
    if (luma > 0.85) {
        float isSword2 = step(4.8, u_PartMode) * step(u_PartMode, 5.2);
        outCol = renderCosmosWindow(fragTexCoord, screenUV, nearInkBorder, accentGlow, stance, flare, isSword2);

        // Head void face: subtle center concentration + glowing twin starlight eye glints
        if (abs(u_PartMode - 1.0) < 0.2) {
            float centerFocus = exp(-pow(length((fragTexCoord - vec2(0.56, 0.50)) * vec2(1.4, 2.0)) * 2.2, 2.0));
            outCol += accentGlow * centerFocus * (0.22 + flare * 0.25);

            // Twin crisp horizontal cosmic eye glints (forward-biased)
            vec2 eL = (fragTexCoord - vec2(0.45, 0.50)) * vec2(1.0, 2.5);
            vec2 eR = (fragTexCoord - vec2(0.72, 0.50)) * vec2(1.0, 2.5);
            float eyeL = exp(-dot(eL, eL) * 280.0);
            float eyeR = exp(-dot(eR, eR) * 280.0);
            float eyePulse = 0.85 + 0.15 * sin(u_Time * 6.0);
            vec3 eyeCol = mix(accentGlow, vec3(1.0), 0.65);
            outCol += eyeCol * (eyeL + eyeR) * eyePulse * (1.25 + flare * 0.55 + armor * 0.55);
        }

        // Sword 2: surging cosmic plasma cutting edge
        if (isSword2 > 0.5) {
            float edgeGlow = clamp(nearInkBorder * (0.45 + flare * 0.55), 0.0, 1.0);
            outCol += mix(accentGlow, vec3(1.0), 0.55) * edgeGlow;
        }
    }
    // --- 2. GARGANTUA BLACK HOLE REGIONS (Medium-bright neutral, 0.63 < luma <= 0.85) ---
    else if (luma > 0.63) {
        outCol = renderBlackHole(fragTexCoord, flare, accentGlow, stance);
    }
    // --- 3. SAMURAI OBSIDIAN / HAORI / KASA / KATANA / GREAVES ---
    else {
        float tone = clamp((luma - 0.16) / 0.47, 0.0, 1.0);

        vec3 colDark = (length(u_SecondaryColor) > 0.01) ? u_SecondaryColor : vec3(0.08, 0.09, 0.15);
        vec3 colMid  = (length(u_PrimaryColor) > 0.01)   ? u_PrimaryColor   : vec3(0.22, 0.24, 0.38);
        vec3 colHi   = min(colMid * 1.48 + vec3(0.05), vec3(1.0));

        // Shift cloth/armor accent slightly cooler in Lightweight stance
        if (stance >= 0.5) {
            colMid = mix(colMid, vec3(0.16, 0.30, 0.44), 0.35);
            colHi  = mix(colHi,  vec3(0.42, 0.72, 0.90), 0.30);
        }

        if (abs(u_PartMode - 4.0) < 0.2) {
            // SWORD 1: Forged obsidian-steel katana blade with crisp bevel glint
            float axis = (fragTexCoord.x + fragTexCoord.y) * 0.5;
            vec3 bladeDark = vec3(0.12, 0.14, 0.20);
            vec3 bladeMid  = vec3(0.38, 0.42, 0.52);
            vec3 bladeEdge = mix(vec3(0.76, 0.82, 0.92), accentGlow, 0.28 + flare * 0.25);

            outCol = mix(bladeDark, bladeMid, smoothstep(0.10, 0.65, tone));
            // Specular edge bevel along blade length
            float glintSweep = exp(-pow((fract(axis * 1.8 - u_Time * 0.65) - 0.5) * 9.5, 2.0));
            outCol = mix(outCol, bladeEdge, smoothstep(0.32, 0.95, axis) * (0.35 + glintSweep * 0.45 + flare * 0.30));
            outCol = mix(outCol, bladeDark * 0.60, nearInkBorder * 0.42);
        } else if (abs(u_PartMode - 3.0) < 0.2) {
            // HAT: Lacquered iron samurai kasa dome with concentric rim sheen
            vec3 baseCol = mix(colDark, colMid, smoothstep(0.0, 0.55, tone));
            baseCol = mix(baseCol, colHi, smoothstep(0.55, 1.0, tone));
            float radial = 1.0 - pow((fragTexCoord.x - 0.5) * 1.65, 2.0) * 0.28;
            float lacquerSheen = exp(-pow((fragTexCoord.y - 0.54) * 9.0, 2.0)) * 0.26;
            outCol = baseCol * radial + accentGlow * lacquerSheen * (0.45 + flare * 0.35);
            outCol = mix(outCol, colDark * 0.45, nearInkBorder * 0.55);
        } else {
            // BODY (2.0) & LEGS (0.0)
            vec3 baseCol = mix(colDark, colMid, smoothstep(0.0, 0.55, tone));
            baseCol = mix(baseCol, colHi, smoothstep(0.55, 1.0, tone));

            float macroNoise = fbm(fragTexCoord * 8.5);
            float microGrain = noise2D(fragTexCoord * 42.0);
            float texPattern = mix(0.88, 1.14, macroNoise * 0.72 + microGrain * 0.28);

            float cylLight = 1.0 - pow((fragTexCoord.x - 0.5) * 1.45, 2.0) * 0.28;
            float topLight = mix(1.14, 0.76, fragTexCoord.y);

            outCol = baseCol * texPattern * cylLight * topLight;
            outCol = mix(outCol, colDark * 0.48, nearInkBorder * 0.55);

            // Stance-tinted diamond crest glints on legs & body bevel highlights
            if (u_PartMode < 0.5 && luma > 0.44) {
                float gemPulse = 0.78 + 0.22 * sin(u_Time * 5.5 + fragTexCoord.y * 8.0);
                outCol = mix(outCol, mix(accentGlow, vec3(1.0), 0.35), 0.70 * gemPulse);
            }

            float rimHighlight = smoothstep(0.28, 0.0, fragTexCoord.y) * (1.0 - nearInkBorder);
            outCol += accentGlow * rimHighlight * (0.28 + flare * 0.16);
        }
    }

    outCol = applyHyperArmorOverlay(outCol, fragTexCoord, nearInkBorder, accentGlow, stance, armor);
    finalColor = vec4(mix(inkColor, outCol, outlineBlend), tex.a) * fragColor;
}
