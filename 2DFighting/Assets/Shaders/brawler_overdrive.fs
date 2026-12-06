#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;
uniform float u_AttackIntensity;
uniform float u_HeatRatio;   // 0.0 .. 1.0 driven by Gauntlet Heat
uniform float u_ArmorFlash;  // 0.0 .. 1.0 active during hyper-armor frames

uniform vec3 u_PrimaryColor;
uniform vec3 u_SecondaryColor;
uniform vec3 u_GlowColor;    // Smoothly lerped liquid RGB from Lua
uniform float u_PartMode;    // 0 = armor/legs, 1 = head, 2 = kinetic gauntlets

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
    for (int i = 0; i < 4; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.04 + vec2(13.1, 7.7);
        amp *= 0.5;
    }
    return v;
}

// Simulates sloshing red/orange liquid plasma inside gem & core cutouts
vec3 renderGemLiquid(vec2 localUV, vec3 liquidCol, float heat, float flare, float seedOffset) {
    // localUV.y: 0.0 = top of gem, 1.0 = bottom of gem
    float speed = 3.2 + heat * 4.5 + flare * 2.0;

    // Multi-harmonic sloshing wave surface
    float wave1 = sin(localUV.x * 9.5 + u_Time * speed + seedOffset) * (0.045 + flare * 0.03);
    float wave2 = cos(localUV.x * 16.0 - u_Time * (speed * 0.75) + seedOffset * 1.7) * 0.025;
    float waveOffset = wave1 + wave2;

    // Fill height rises from 22% (at 0 heat) to 100% (at max heat)
    float fillLevel = clamp(0.22 + heat * 0.82, 0.15, 1.05);
    float surfaceY = (1.0 - fillLevel) + waveOffset;

    // 1.0 = submerged in liquid, 0.0 = empty upper crystal chamber
    float submerged = smoothstep(surfaceY - 0.04, surfaceY + 0.04, localUV.y);

    // Bright surface meniscus line right along the top wave of the liquid
    float meniscus = exp(-pow((localUV.y - surfaceY) * 24.0, 2.0));

    // Internal liquid convection & rising thermal bubbles
    vec2 flowUV = vec2(localUV.x * 5.0 + sin(u_Time * 1.5 + localUV.y * 6.0) * 0.35,
                       localUV.y * 6.0 + u_Time * (1.4 + heat * 2.2) + seedOffset);
    float swirl = fbm(flowUV);
    float bubbles = smoothstep(0.74, 0.90, noise2D(flowUV * 2.2 + vec2(seedOffset, u_Time * 1.8)));

    // Deep crimson/red-orange base pool vs brighter orange-gold convective currents
    vec3 deepRedPool   = mix(liquidCol * 0.72, vec3(0.75, 0.06, 0.03), heat * 0.65);
    vec3 brightCurrent = mix(vec3(1.0, 0.58, 0.14), vec3(1.0, 0.22, 0.06), heat * 0.75);
    vec3 fluidCol = mix(deepRedPool, brightCurrent, smoothstep(0.25, 0.82, swirl));

    // Hot bubbles & surface meniscus highlight
    vec3 meniscusCol = mix(vec3(1.0, 0.85, 0.45), vec3(1.0, 0.42, 0.18), heat * 0.70);
    fluidCol += meniscusCol * (bubbles * 0.42 + meniscus * (0.55 + flare * 0.25));

    // Empty upper crystal facet tint (dark translucent glass reflecting the liquid glow below)
    vec3 emptyCrystal = mix(vec3(0.14, 0.08, 0.10), liquidCol * 0.32, 0.45 + 0.35 * localUV.y);
    float facetSpec = smoothstep(0.35, 0.05, length(localUV - vec2(0.35, 0.28))) * 0.32;
    emptyCrystal += vec3(1.0, 0.92, 0.82) * facetSpec;

    vec3 outCol = mix(emptyCrystal, fluidCol, submerged);
    float pulse = 0.90 + 0.10 * sin(u_Time * (5.0 + heat * 7.0) + seedOffset);
    return outCol * pulse * (1.0 + flare * 0.20);
}

void main() {
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.12) discard;

    float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));

    vec2 texel = 1.0 / vec2(textureSize(texture0, 0));
    vec4 tR = texture(texture0, fragTexCoord + vec2( texel.x,  0.0));
    vec4 tL = texture(texture0, fragTexCoord + vec2(-texel.x,  0.0));
    vec4 tU = texture(texture0, fragTexCoord + vec2( 0.0,  texel.y));
    vec4 tD = texture(texture0, fragTexCoord + vec2( 0.0, -texel.y));
    float minAlpha = min(min(tR.a, tL.a), min(tU.a, tD.a));

    vec3 colPrim = (length(u_PrimaryColor) > 0.01)   ? u_PrimaryColor   : vec3(0.72, 0.20, 0.19);
    vec3 colSec  = (length(u_SecondaryColor) > 0.01) ? u_SecondaryColor : vec3(0.26, 0.08, 0.10);
    vec3 colGlow = (length(u_GlowColor) > 0.01)      ? u_GlowColor      : vec3(1.00, 0.65, 0.18);
    float flare  = clamp(u_AttackIntensity, 0.0, 2.0);
    float heat   = clamp(u_HeatRatio, 0.0, 1.0);
    float armor  = clamp(u_ArmorFlash, 0.0, 1.0);

    // 1. Crisp Dark Ink Outlines & Deep Vents
    if (luma < 0.14) {
        if (abs(u_PartMode - 2.0) < 0.2 && heat > 0.35 && minAlpha > 0.8) {
            float ventPulse = 0.5 + 0.5 * sin(u_Time * 10.0 + fragTexCoord.x * 18.0);
            vec3 ventCol = mix(vec3(0.04, 0.04, 0.06), colGlow * 0.50, (heat - 0.35) * ventPulse);
            finalColor = vec4(ventCol, tex.a) * fragColor;
            return;
        }
        finalColor = vec4(vec3(0.04, 0.04, 0.06), tex.a) * fragColor;
        return;
    }

    // 2. HEAD MODE (u_PartMode == 1.0)
    if (abs(u_PartMode - 1.0) < 0.2) {
        // Forehead center diamond gem -> Liquid Heat Reservoir
        if (luma > 0.94 && abs(fragTexCoord.x - 0.5) < 0.10 && fragTexCoord.y < 0.42) {
            // Normalize local UV across the forehead gem region
            vec2 gemUV = vec2(
                clamp((fragTexCoord.x - 0.42) / 0.16, 0.0, 1.0),
                clamp((fragTexCoord.y - 0.12) / 0.26, 0.0, 1.0)
            );
            vec3 gemCol = renderGemLiquid(gemUV, colGlow, heat, flare, 1.3);
            finalColor = vec4(gemCol, tex.a) * fragColor;
            return;
        }

        // Upper-left/right floating sparkles
        if (fragTexCoord.y < 0.25 && abs(fragTexCoord.x - 0.5) > 0.16 && minAlpha < 0.5) {
            if (luma > 0.85) {
                float sparklePulse = 0.80 + 0.20 * sin(u_Time * 9.0 + fragTexCoord.x * 20.0);
                finalColor = vec4(colGlow * sparklePulse, tex.a) * fragColor;
            } else {
                finalColor = vec4(vec3(0.05, 0.05, 0.07), tex.a) * fragColor;
            }
            return;
        }

        // Skin tone
        if (luma > 0.66) {
            vec3 skinHi   = vec3(0.95, 0.77, 0.60);
            vec3 skinBase = vec3(0.89, 0.68, 0.50);
            vec3 skinShad = vec3(0.76, 0.53, 0.37);
            float grad = smoothstep(0.85, 0.18, fragTexCoord.y);
            vec3 skin = mix(skinBase, skinHi, grad);
            float edgeShade = smoothstep(0.78, 0.66, luma);
            skin = mix(skin, skinShad, edgeShade * 0.65);
            skin += colGlow * (heat * 0.12 * smoothstep(0.45, 0.85, fragTexCoord.y));
            finalColor = vec4(skin, tex.a) * fragColor;
            return;
        }

        float tone = clamp((luma - 0.14) / 0.52, 0.0, 1.0);
        vec3 band = mix(vec3(0.20, 0.22, 0.28), vec3(0.50, 0.54, 0.64), tone);
        finalColor = vec4(band, tex.a) * fragColor;
        return;
    }

    // 3. KINETIC GAUNTLETS MODE (u_PartMode == 2.0)
    if (abs(u_PartMode - 2.0) < 0.2) {
        // Gauntlet Diamond Cores -> Liquid Plasma Conduits
        if (luma > 0.92) {
            vec2 coreUV = fract(fragTexCoord * 2.2);
            vec3 coreCol = renderGemLiquid(coreUV, colGlow, heat, flare, 4.1);
            finalColor = vec4(coreCol, tex.a) * fragColor;
            return;
        }

        // Brushed Titanium Trim & Knuckle Guards
        if (luma > 0.76) {
            float trimTone = clamp((luma - 0.76) / 0.16, 0.0, 1.0);
            vec3 trimCol = mix(vec3(0.42, 0.46, 0.56), vec3(0.66, 0.72, 0.82), trimTone);
            float knuckleEdge = smoothstep(0.35, 0.95, fragTexCoord.x);
            trimCol += colGlow * (heat * 0.38 * knuckleEdge + flare * 0.25 * knuckleEdge);
            if (armor > 0.01) {
                float pulseArmor = 0.60 + 0.40 * sin(u_Time * 30.0);
                trimCol = mix(trimCol, vec3(1.0, 0.92, 0.55), armor * pulseArmor * 0.65);
            }
            finalColor = vec4(trimCol, tex.a) * fragColor;
            return;
        }

        // Heavy Forged Gauntlet Casing
        float tone = clamp((luma - 0.14) / 0.62, 0.0, 1.0);
        vec3 metalHi = min(colPrim * 1.38 + vec3(0.06), vec3(1.0));
        vec3 casing = mix(colSec, colPrim, smoothstep(0.0, 0.52, tone));
        casing = mix(casing, metalHi, smoothstep(0.52, 1.0, tone));

        float grain = mix(0.93, 1.09, fbm(fragTexCoord * 14.0) * 0.65 + noise2D(fragTexCoord * 48.0) * 0.35);
        float topLight = mix(1.15, 0.78, fragTexCoord.y);
        casing *= grain * topLight;

        float magma = smoothstep(0.56, 0.84, fbm(fragTexCoord * 10.0 - vec2(u_Time * 1.4, u_Time * 0.6)));
        float strikeTip = smoothstep(0.45, 1.0, fragTexCoord.x);
        casing += colGlow * (magma * heat * 0.72 + strikeTip * (heat * 0.26 + flare * 0.28));

        if (heat > 0.60 && minAlpha < 0.65) {
            casing += mix(colGlow, vec3(1.0, 0.32, 0.12), 0.45) * ((heat - 0.60) * 1.6);
        }

        if (armor > 0.01) {
            float pulseArmor = 0.60 + 0.40 * sin(u_Time * 30.0);
            casing = mix(casing, vec3(1.0, 0.92, 0.55), armor * pulseArmor * 0.65);
        }

        finalColor = vec4(casing, tex.a) * fragColor;
        return;
    }

    // 4. ARMOR & LEGS MODE (u_PartMode == 0.0)
    if (luma > 0.94) {
        // Chest Hex Core -> Liquid Heat Reservoir
        vec2 chestUV = vec2(
            clamp((fragTexCoord.x - 0.34) / 0.32, 0.0, 1.0),
            clamp((fragTexCoord.y - 0.25) / 0.45, 0.0, 1.0)
        );
        vec3 coreHot = renderGemLiquid(chestUV, colGlow, heat, flare, 7.7);
        finalColor = vec4(coreHot, tex.a) * fragColor;
        return;
    }

    if (luma > 0.76) {
        float trimTone = clamp((luma - 0.76) / 0.18, 0.0, 1.0);
        vec3 trimBase = mix(vec3(0.36, 0.40, 0.48), vec3(0.54, 0.58, 0.66), trimTone);
        trimBase += colGlow * (heat * 0.12);
        if (armor > 0.01) {
            float pulseArmor = 0.65 + 0.35 * sin(u_Time * 28.0);
            trimBase = mix(trimBase, vec3(1.0, 0.90, 0.60), armor * pulseArmor * 0.60);
        }
        finalColor = vec4(trimBase, tex.a) * fragColor;
        return;
    }

    float tone = clamp((luma - 0.14) / 0.62, 0.0, 1.0);
    vec3 metalHi = min(colPrim * 1.32 + vec3(0.05), vec3(1.0));
    vec3 outArmor = mix(colSec, colPrim, smoothstep(0.0, 0.55, tone));
    outArmor = mix(outArmor, metalHi, smoothstep(0.55, 1.0, tone));

    float grain = mix(0.92, 1.10, fbm(fragTexCoord * 11.0) * 0.70 + noise2D(fragTexCoord * 42.0) * 0.30);
    float cylLight = 1.0 - pow((fragTexCoord.x - 0.5) * 1.30, 2.0) * 0.22;
    float topLight = mix(1.12, 0.80, fragTexCoord.y);
    outArmor = outArmor * grain * cylLight * topLight;

    float topRim = smoothstep(0.22, 0.0, fragTexCoord.y) * smoothstep(0.14, 0.30, luma);
    outArmor += colGlow * (topRim * (0.08 + heat * 0.15) + flare * 0.12 * tone);

    if (armor > 0.01) {
        float pulseArmor = 0.65 + 0.35 * sin(u_Time * 28.0);
        outArmor = mix(outArmor, vec3(1.0, 0.90, 0.60), armor * pulseArmor * 0.60);
    }

    finalColor = vec4(outArmor, tex.a) * fragColor;
}
