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
uniform float u_PartMode;    // 0 = body armor, 1 = head, 2 = kinetic gauntlets, 3 = legs/greaves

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

// Simulates sloshing liquid plasma inside glass-faceted gem & gauntlet cores
vec3 renderGemLiquid(vec2 localUV, vec3 liquidCol, float heat, float flare, float seedOffset) {
    float speed = 3.2 + heat * 4.5 + flare * 2.0;

    float wave1 = sin(localUV.x * 9.5 + u_Time * speed + seedOffset) * (0.045 + flare * 0.03);
    float wave2 = cos(localUV.x * 16.0 - u_Time * (speed * 0.75) + seedOffset * 1.7) * 0.025;
    float fillLevel = clamp(0.24 + heat * 0.80, 0.16, 1.05);
    float surfaceY = (1.0 - fillLevel) + wave1 + wave2;

    float submerged = smoothstep(surfaceY - 0.04, surfaceY + 0.04, localUV.y);
    float meniscus = exp(-pow((localUV.y - surfaceY) * 24.0, 2.0));

    vec2 flowUV = vec2(localUV.x * 5.0 + sin(u_Time * 1.5 + localUV.y * 6.0) * 0.35,
                       localUV.y * 6.0 + u_Time * (1.4 + heat * 2.2) + seedOffset);
    float swirl = fbm(flowUV);
    float bubbles = smoothstep(0.74, 0.90, noise2D(flowUV * 2.2 + vec2(seedOffset, u_Time * 1.8)));

    vec3 deepRedPool   = mix(liquidCol * 0.72, vec3(0.78, 0.07, 0.03), heat * 0.65);
    vec3 brightCurrent = mix(vec3(1.0, 0.62, 0.16), vec3(1.0, 0.24, 0.06), heat * 0.75);
    vec3 fluidCol = mix(deepRedPool, brightCurrent, smoothstep(0.25, 0.82, swirl));

    vec3 meniscusCol = mix(vec3(1.0, 0.88, 0.48), vec3(1.0, 0.45, 0.18), heat * 0.68);
    fluidCol += meniscusCol * (bubbles * 0.45 + meniscus * (0.58 + flare * 0.26));

    vec3 emptyCrystal = mix(vec3(0.14, 0.09, 0.11), liquidCol * 0.34, 0.45 + 0.35 * localUV.y);
    float facetSpec = smoothstep(0.35, 0.05, length(localUV - vec2(0.35, 0.28))) * 0.36;
    emptyCrystal += vec3(1.0, 0.94, 0.85) * facetSpec;

    vec3 outCol = mix(emptyCrystal, fluidCol, submerged);
    float pulse = 0.91 + 0.09 * sin(u_Time * (5.0 + heat * 7.0) + seedOffset);
    return outCol * pulse * (1.0 + flare * 0.20);
}

vec3 applyHyperArmorFlash(vec3 col, float armor) {
    if (armor <= 0.01) return col;
    float pulseArmor = 0.62 + 0.38 * sin(u_Time * 28.0);
    return mix(col, vec3(1.0, 0.92, 0.56), armor * pulseArmor * 0.62);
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

    // 1. Crisp Dark Ink Outlines, Shoulder Exhaust Vents & Internal Gauntlet Seams
    if (luma < 0.14) {
        // Body shoulder exhaust vents (top left & top right recessed thrusters)
        if (abs(u_PartMode - 0.0) < 0.2 && minAlpha > 0.75) {
            bool inShoulderVent = fragTexCoord.y > 0.04 && fragTexCoord.y < 0.18 &&
                                  (abs(fragTexCoord.x - 0.15) < 0.095 || abs(fragTexCoord.x - 0.85) < 0.095);
            if (inShoulderVent) {
                float ventDrive = clamp((heat - 0.18) * 1.15 + flare * 0.42, 0.0, 1.25);
                float ventPulse = 0.68 + 0.32 * sin(u_Time * 14.0 + fragTexCoord.x * 16.0);
                vec3 ventCol = mix(vec3(0.05, 0.04, 0.06), mix(colGlow, vec3(1.0, 0.35, 0.10), 0.35), clamp(ventDrive * ventPulse, 0.0, 1.0));
                finalColor = vec4(ventCol, tex.a) * fragColor;
                return;
            }
        }

        // Gauntlet heated seam glow at elevated Heat
        if (abs(u_PartMode - 2.0) < 0.2 && heat > 0.30 && minAlpha > 0.82) {
            float seamPulse = 0.55 + 0.45 * sin(u_Time * 11.0 + (fragTexCoord.x + fragTexCoord.y) * 16.0);
            vec3 seamCol = mix(vec3(0.04, 0.04, 0.06), colGlow * 0.55, (heat - 0.30) * seamPulse);
            finalColor = vec4(seamCol, tex.a) * fragColor;
            return;
        }

        finalColor = vec4(vec3(0.035, 0.035, 0.05), tex.a) * fragColor;
        return;
    }

    // 2. HEAD MODE (head.png, u_PartMode == 1.0)
    if (abs(u_PartMode - 1.0) < 0.2) {
        // Forehead center diamond -> Molten Heat Reservoir
        if (luma > 0.94 && abs(fragTexCoord.x - 0.5) < 0.11 && fragTexCoord.y < 0.43) {
            vec2 gemUV = vec2(
                clamp((fragTexCoord.x - 0.42) / 0.16, 0.0, 1.0),
                clamp((fragTexCoord.y - 0.06) / 0.30, 0.0, 1.0)
            );
            vec3 gemCol = renderGemLiquid(gemUV, colGlow, heat, flare, 1.3);
            finalColor = vec4(applyHyperArmorFlash(gemCol, armor), tex.a) * fragColor;
            return;
        }

        // Floating top sparkles
        if (fragTexCoord.y < 0.27 && abs(fragTexCoord.x - 0.5) > 0.15 && minAlpha < 0.55) {
            float sparklePulse = 0.78 + 0.22 * sin(u_Time * 9.5 + fragTexCoord.x * 22.0);
            vec3 spCol = mix(colGlow, vec3(1.0, 0.95, 0.72), 0.35 + heat * 0.30) * sparklePulse * (0.90 + heat * 0.35);
            finalColor = vec4(spCol, tex.a) * fragColor;
            return;
        }

        // Warm skin tone (preserve eyes, brows, nose & grin crispness)
        if (luma > 0.66) {
            vec3 skinHi   = vec3(0.96, 0.78, 0.62);
            vec3 skinBase = vec3(0.89, 0.68, 0.50);
            vec3 skinShad = vec3(0.75, 0.52, 0.36);
            float grad = smoothstep(0.85, 0.18, fragTexCoord.y);
            vec3 skin = mix(skinBase, skinHi, grad);
            float edgeShade = smoothstep(0.78, 0.66, luma);
            skin = mix(skin, skinShad, edgeShade * 0.65);
            skin += colGlow * ((heat * 0.14 + flare * 0.06) * smoothstep(0.45, 0.88, fragTexCoord.y));
            finalColor = vec4(applyHyperArmorFlash(skin, armor), tex.a) * fragColor;
            return;
        }

        // Metallic Headband with glowing kinetic circuit grooves
        float tone = clamp((luma - 0.14) / 0.52, 0.0, 1.0);
        vec3 band = mix(vec3(0.20, 0.22, 0.29), vec3(0.54, 0.58, 0.68), tone);
        if (luma < 0.44 && fragTexCoord.y > 0.23 && fragTexCoord.y < 0.44) {
            float circuitWave = 0.65 + 0.35 * sin(u_Time * 8.0 + fragTexCoord.x * 18.0);
            band = mix(band, colGlow * circuitWave, clamp(0.18 + heat * 0.65 + flare * 0.22, 0.0, 0.90));
        }
        finalColor = vec4(applyHyperArmorFlash(band, armor), tex.a) * fragColor;
        return;
    }

    // 3. KINETIC GAUNTLETS MODE (left_gauntlet.png & right_gauntlet.png, u_PartMode == 2.0)
    if (abs(u_PartMode - 2.0) < 0.2) {
        // Map forearm diamond and hand diamond individually so each liquid surface sits cleanly without tiling seams
        if (luma > 0.92) {
            vec2 coreUV;
            float seed;
            if (fragTexCoord.x < 0.36) {
                coreUV = clamp((fragTexCoord - vec2(0.14, 0.14)) / vec2(0.16, 0.16), 0.0, 1.0);
                seed = 3.2;
            } else {
                coreUV = clamp((fragTexCoord - vec2(0.42, 0.45)) / vec2(0.16, 0.16), 0.0, 1.0);
                seed = 6.4;
            }
            vec3 coreCol = renderGemLiquid(coreUV, colGlow, heat, flare, seed);
            finalColor = vec4(applyHyperArmorFlash(coreCol, armor), tex.a) * fragColor;
            return;
        }

        // Knuckles lie toward bottom-right (+X, +Y) while forearm cuff is top-left (0, 0)
        float knuckleAxis = clamp((fragTexCoord.x + fragTexCoord.y) * 0.5, 0.0, 1.0);
        float strikeTip = smoothstep(0.42, 0.92, knuckleAxis);

        // Brushed Titanium Trim & Knuckle Guards
        if (luma > 0.76) {
            float trimTone = clamp((luma - 0.76) / 0.16, 0.0, 1.0);
            vec3 trimCol = mix(vec3(0.42, 0.46, 0.56), vec3(0.68, 0.74, 0.84), trimTone);
            trimCol += colGlow * (heat * 0.42 * strikeTip + flare * 0.28 * strikeTip);
            finalColor = vec4(applyHyperArmorFlash(trimCol, armor), tex.a) * fragColor;
            return;
        }

        // Heavy Forged Gauntlet Casing
        float tone = clamp((luma - 0.14) / 0.62, 0.0, 1.0);
        vec3 metalHi = min(colPrim * 1.40 + vec3(0.06), vec3(1.0));
        vec3 casing = mix(colSec, colPrim, smoothstep(0.0, 0.52, tone));
        casing = mix(casing, metalHi, smoothstep(0.52, 1.0, tone));

        float grain = mix(0.94, 1.08, fbm(fragTexCoord * 14.0) * 0.65 + noise2D(fragTexCoord * 46.0) * 0.35);
        float sheenPos = fract(u_Time * 0.35);
        float diagSheen = smoothstep(0.10, 0.0, abs(knuckleAxis - sheenPos)) * 0.16;
        casing = casing * grain + vec3(0.95, 0.92, 0.88) * diagSheen;

        float magma = smoothstep(0.56, 0.84, fbm(fragTexCoord * 10.0 - vec2(u_Time * 1.4, u_Time * 0.6)));
        casing += colGlow * (magma * heat * 0.74 + strikeTip * (heat * 0.32 + flare * 0.32));

        if (heat > 0.58 && minAlpha < 0.65) {
            casing += mix(colGlow, vec3(1.0, 0.32, 0.10), 0.42) * ((heat - 0.58) * 1.55);
        }

        finalColor = vec4(applyHyperArmorFlash(casing, armor), tex.a) * fragColor;
        return;
    }

    // 4. LEGS & GREAVES MODE (left_leg.png & right_leg.png, u_PartMode == 3.0)
    if (abs(u_PartMode - 3.0) < 0.2) {
        // Bright silver thigh & knee bevel trim
        if (luma > 0.74) {
            float trimT = clamp((luma - 0.74) / 0.24, 0.0, 1.0);
            vec3 steel = mix(vec3(0.54, 0.60, 0.70), vec3(0.82, 0.87, 0.95), trimT);
            steel += colGlow * (heat * 0.16 + flare * 0.14);
            finalColor = vec4(applyHyperArmorFlash(steel, armor), tex.a) * fragColor;
            return;
        }

        // Brushed knee armor plate vs dark slate greaves & boots
        float legTone = clamp((luma - 0.14) / 0.60, 0.0, 1.0);
        float isKneePlate = smoothstep(0.48, 0.68, legTone) * step(fragTexCoord.y, 0.62);
        vec3 slateCloth = mix(vec3(0.11, 0.13, 0.18), vec3(0.26, 0.29, 0.38), legTone);
        vec3 kneeSteel  = mix(vec3(0.32, 0.36, 0.46), vec3(0.64, 0.70, 0.80), legTone);
        vec3 legCol = mix(slateCloth, kneeSteel, isKneePlate);

        float topRim = smoothstep(0.24, 0.0, fragTexCoord.y) * 0.12;
        legCol += colGlow * (topRim * (0.25 + heat * 0.55) + smoothstep(0.55, 0.95, fragTexCoord.y) * heat * 0.14);
        finalColor = vec4(applyHyperArmorFlash(legCol, armor), tex.a) * fragColor;
        return;
    }

    // 5. BODY ARMOR MODE (body.png, u_PartMode == 0.0)
    if (luma > 0.94) {
        vec2 chestUV = vec2(
            clamp((fragTexCoord.x - 0.34) / 0.32, 0.0, 1.0),
            clamp((fragTexCoord.y - 0.25) / 0.45, 0.0, 1.0)
        );
        vec3 coreHot = renderGemLiquid(chestUV, colGlow, heat, flare, 7.7);
        finalColor = vec4(applyHyperArmorFlash(coreHot, armor), tex.a) * fragColor;
        return;
    }

    if (luma > 0.76) {
        float trimTone = clamp((luma - 0.76) / 0.18, 0.0, 1.0);
        vec3 trimBase = mix(vec3(0.42, 0.46, 0.56), vec3(0.66, 0.72, 0.82), trimTone);
        trimBase += colGlow * (heat * 0.14 + flare * 0.10);
        finalColor = vec4(applyHyperArmorFlash(trimBase, armor), tex.a) * fragColor;
        return;
    }

    float tone = clamp((luma - 0.14) / 0.62, 0.0, 1.0);
    vec3 metalHi = min(colPrim * 1.34 + vec3(0.05), vec3(1.0));
    vec3 outArmor = mix(colSec, colPrim, smoothstep(0.0, 0.55, tone));
    outArmor = mix(outArmor, metalHi, smoothstep(0.55, 1.0, tone));

    float grain = mix(0.92, 1.10, fbm(fragTexCoord * 11.0) * 0.70 + noise2D(fragTexCoord * 42.0) * 0.30);
    float cylLight = 1.0 - pow((fragTexCoord.x - 0.5) * 1.30, 2.0) * 0.22;
    float topLight = mix(1.12, 0.80, fragTexCoord.y);
    outArmor = outArmor * grain * cylLight * topLight;

    float topRim = smoothstep(0.22, 0.0, fragTexCoord.y) * smoothstep(0.14, 0.30, luma);
    outArmor += colGlow * (topRim * (0.08 + heat * 0.18) + flare * 0.12 * tone);

    finalColor = vec4(applyHyperArmorFlash(outArmor, armor), tex.a) * fragColor;
}
