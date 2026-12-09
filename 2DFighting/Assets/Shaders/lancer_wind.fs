#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;
uniform float u_AttackIntensity;
uniform float u_WindSpeed;
uniform float u_ArmorFlash;

uniform vec3 u_PrimaryColor;
uniform vec3 u_SecondaryColor;
uniform vec3 u_GlowColor;
uniform float u_PartMode; // 0 = Legs, 1 = Head, 2 = Body 50/50, 3 = Hair, 4 = Lance, 5 = Arms, 6 = Cape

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

float sampleInkLuma(vec2 uv) {
    vec4 s = texture(texture0, clamp(uv, 0.0, 1.0));
    if (s.a < 0.25) return 1.0;
    return dot(s.rgb, vec3(0.299, 0.587, 0.114));
}

vec3 applyArmorAndWindOverlay(vec3 col, vec2 uv, float nearInkBorder, vec3 colGlow, float flare, float armor) {
    // Subtle emerald-mint wind rim light along silhouette/inner borders when attacking
    float rim = clamp(nearInkBorder * 0.65 + (1.0 - smoothstep(0.0, 0.35, abs(uv.x - 0.5) * 2.0)) * 0.15, 0.0, 1.0);
    float windSweep = 0.65 + 0.35 * sin(uv.y * 10.0 - u_Time * 7.5 + uv.x * 4.0);
    col += colGlow * (clamp(flare, 0.0, 1.5) * 0.14 * rim * windSweep);

    // Hyper-armor sheen during Dragoon Dive
    if (armor > 0.01) {
        float diag = fract((uv.x * 0.85 - uv.y * 0.65) - u_Time * 2.4);
        float glint = exp(-pow((diag - 0.5) * 9.0, 2.0));
        float pulse = 0.65 + 0.35 * sin(u_Time * 18.0);
        vec3 armorTint = mix(colGlow, vec3(0.88, 0.96, 0.58), 0.45);
        col = mix(col, armorTint, clamp(armor * (0.20 * pulse + 0.32 * nearInkBorder), 0.0, 0.65));
        col += armorTint * (armor * glint * 0.42);
    }

    return col;
}

void main() {
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.25) discard;

    vec3 inkColor = vec3(0.05, 0.06, 0.08);

    // Clean outer alpha fringe
    if (tex.a < 0.85) {
        finalColor = vec4(inkColor, tex.a) * fragColor;
        return;
    }

    float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));
    bool isGreenMask = (tex.g > tex.r * 1.45) && (tex.g > tex.b * 1.45);

    // Crisp interior ink outlines (no destructive minNeighborLuma erosion)
    if (!isGreenMask && luma < 0.16 && tex.g < 0.22) {
        finalColor = vec4(inkColor, tex.a) * fragColor;
        return;
    }
    float outlineBlend = isGreenMask ? 1.0 : smoothstep(0.14, 0.24, luma);

    // 2px neighbor luminance check for gentle contact/border shading
    vec2 texel2 = (1.0 / vec2(textureSize(texture0, 0))) * 2.0;
    float nL2 = sampleInkLuma(fragTexCoord + vec2( texel2.x,  0.0));
    float nR2 = sampleInkLuma(fragTexCoord + vec2(-texel2.x,  0.0));
    float nU2 = sampleInkLuma(fragTexCoord + vec2( 0.0,  texel2.y));
    float nD2 = sampleInkLuma(fragTexCoord + vec2( 0.0, -texel2.y));
    float avgLuma2 = (nL2 + nR2 + nU2 + nD2) * 0.25;
    float nearInkBorder = clamp(1.0 - smoothstep(0.06, 0.48, avgLuma2), 0.0, 1.0);

    vec3 colPrim = (length(u_PrimaryColor) > 0.01)   ? u_PrimaryColor   : vec3(0.68, 0.73, 0.80);
    vec3 colSec  = (length(u_SecondaryColor) > 0.01) ? u_SecondaryColor : vec3(0.22, 0.25, 0.31);
    vec3 colGlow = (length(u_GlowColor) > 0.01)      ? u_GlowColor      : vec3(0.26, 0.90, 0.56);

    float flare     = clamp(u_AttackIntensity, 0.0, 2.0);
    float windSpeed = clamp(u_WindSpeed, 0.0, 2.0);
    float armor     = clamp(u_ArmorFlash, 0.0, 1.0);
    float windRate  = 4.5 + windSpeed * 4.5;

    // 1. GREEN-MASKED EMERALD CLOTH (Cape, Scarf, Belt)
    if (isGreenMask) {
        float foldShade = clamp((tex.g - 0.32) / 0.68, 0.0, 1.0);

        if (abs(u_PartMode - 6.0) < 0.2) {
            // Royal Emerald Silk Cape
            float billow = sin(fragTexCoord.y * 10.5 - u_Time * windRate + fragTexCoord.x * 5.0) * (0.07 + windSpeed * 0.04);
            float billow2 = cos(fragTexCoord.x * 9.0 - u_Time * (windRate * 0.7)) * 0.04;
            float silkWeave = fbm(vec2(fragTexCoord.x * 16.0, fragTexCoord.y * 12.0 - u_Time * 0.8)) * 0.14;
            float t = clamp(foldShade + billow + billow2 + (silkWeave - 0.07), 0.0, 1.0);

            vec3 capeDeep = vec3(0.04, 0.22, 0.13);
            vec3 capeMid  = vec3(0.11, 0.52, 0.30);
            vec3 capeHi   = vec3(0.24, 0.76, 0.46);

            vec3 cloth = mix(capeDeep, capeMid, smoothstep(0.0, 0.58, t));
            cloth = mix(cloth, capeHi, smoothstep(0.58, 1.0, t));

            // Crisp upper mantle highlight
            float mantleMask = 1.0 - smoothstep(0.14, 0.28, fragTexCoord.y);
            cloth = mix(cloth, vec3(0.30, 0.84, 0.54), mantleMask * 0.35);

            // Luminous mint-emerald wind-trim accent along lower hem
            float hemTrim = smoothstep(0.76, 0.93, fragTexCoord.y) * (1.0 - smoothstep(0.95, 1.0, fragTexCoord.y));
            float hemWave = 0.72 + 0.28 * sin(fragTexCoord.x * 18.0 - u_Time * (windRate * 1.2));
            cloth = mix(cloth, mix(colGlow, vec3(0.72, 1.0, 0.86), 0.45), hemTrim * (0.38 + flare * 0.28) * hemWave);

            cloth = mix(cloth, capeDeep * 0.65, nearInkBorder * 0.45);
            cloth = applyArmorAndWindOverlay(cloth, fragTexCoord, nearInkBorder, colGlow, flare, armor);
            finalColor = vec4(mix(inkColor, cloth, outlineBlend), tex.a) * fragColor;
            return;
        }

        // Scarf & Belt cloth
        float windRipple = sin(fragTexCoord.y * 12.0 - u_Time * windRate + fragTexCoord.x * 4.5) * (0.06 + windSpeed * 0.03);
        float weave = fbm(fragTexCoord * 14.0) * 0.12;
        float t = clamp(foldShade + windRipple * foldShade + (weave - 0.06), 0.0, 1.0);

        vec3 emeraldDark = vec3(0.06, 0.28, 0.16);
        vec3 emeraldMid  = vec3(0.13, 0.58, 0.34);
        vec3 emeraldHi   = vec3(0.28, 0.80, 0.48);

        vec3 cloth = mix(emeraldDark, emeraldMid, smoothstep(0.0, 0.60, t));
        cloth = mix(cloth, emeraldHi, smoothstep(0.60, 1.0, t));
        cloth = mix(cloth, emeraldDark * 0.65, nearInkBorder * 0.45);
        cloth += colGlow * (flare * 0.14 * foldShade);
        cloth = applyArmorAndWindOverlay(cloth, fragTexCoord, nearInkBorder, colGlow, flare, armor);

        finalColor = vec4(cloth, tex.a) * fragColor;
        return;
    }

    // 2. HEAD MODE (u_PartMode == 1.0)
    if (abs(u_PartMode - 1.0) < 0.2) {
        vec3 col;
        if (luma <= 0.80 && fragTexCoord.y > 0.76) {
            // Deep cool teal-charcoal cast shadow beneath the green scarf
            col = mix(vec3(0.07, 0.13, 0.13), vec3(0.12, 0.21, 0.20), smoothstep(0.20, 0.75, luma));
        } else {
            vec3 skinHi   = vec3(0.96, 0.77, 0.61);
            vec3 skinBase = vec3(0.90, 0.69, 0.52);
            vec3 skinShad = vec3(0.73, 0.50, 0.35);
            col = mix(skinBase, skinHi, smoothstep(0.74, 0.28, fragTexCoord.y));
            if (luma < 0.82) {
                col = mix(col, skinShad, 0.42);
            }
            col = mix(col, skinShad, nearInkBorder * 0.45);
        }
        col = applyArmorAndWindOverlay(col, fragTexCoord, nearInkBorder, colGlow, flare * 0.55, armor);
        finalColor = vec4(mix(inkColor, col, outlineBlend), tex.a) * fragColor;
        return;
    }

    // 3. HAIR MODE (u_PartMode == 3.0): Windswept silver-platinum silk strands
    if (abs(u_PartMode - 3.0) < 0.2) {
        vec3 hairCrown = vec3(0.96, 0.98, 1.00);
        vec3 hairMid   = vec3(0.86, 0.90, 0.96);
        vec3 hairUnder = vec3(0.68, 0.75, 0.85);

        float grad = clamp(fragTexCoord.y, 0.0, 1.0);
        vec3 hair = mix(hairCrown, hairMid, smoothstep(0.15, 0.60, grad));
        hair = mix(hair, hairUnder, smoothstep(0.60, 0.98, grad));

        // Flowing directional hair-strand silk sheen
        float strandCoord = fragTexCoord.y * 28.0 + sin(fragTexCoord.x * 7.0) * 1.4;
        float silkBand = exp(-pow((fragTexCoord.y - 0.34 - sin(fragTexCoord.x * 6.0 - u_Time * windRate * 0.6) * 0.04) * 7.5, 2.0));
        float flowGloss = 0.55 + 0.45 * sin(fragTexCoord.x * 11.0 + u_Time * (windRate * 0.9) + strandCoord * 0.2);
        hair += vec3(0.08, 0.11, 0.14) * silkBand * flowGloss;

        // Soft emerald wind bounce light on rear/tip edges
        float windTip = smoothstep(0.45, 0.05, fragTexCoord.x);
        hair = mix(hair, mix(hair, colGlow, 0.42), windTip * (0.14 + flare * 0.22));
        hair = mix(hair, hairUnder * 0.80, nearInkBorder * 0.42);
        hair = applyArmorAndWindOverlay(hair, fragTexCoord, nearInkBorder, colGlow, flare * 0.70, armor);

        finalColor = vec4(mix(inkColor, hair, outlineBlend), tex.a) * fragColor;
        return;
    }

    // 4. LANCE MODE (u_PartMode == 4.0): Spearhead top-right? Wait: butt (0,0) -> tip (1,1)
    if (abs(u_PartMode - 4.0) < 0.2) {
        float axis = (fragTexCoord.x + fragTexCoord.y) * 0.5;
        float perp = abs(fragTexCoord.x - fragTexCoord.y);
        vec3 col;

        if (luma > 0.85 && perp > 0.055 && axis > 0.42 && axis < 0.78) {
            // Two floating wind-ribbon plumes flanking the lower-mid shaft
            float plumeFlow = 0.5 + 0.5 * sin(axis * 26.0 - u_Time * (10.0 + windSpeed * 6.0) + perp * 18.0);
            vec3 plumeDeep = vec3(0.14, 0.70, 0.44);
            vec3 plumeMint = vec3(0.42, 0.96, 0.68);
            vec3 plumeCore = vec3(0.86, 1.00, 0.93);
            col = mix(plumeDeep, plumeMint, smoothstep(0.15, 0.75, plumeFlow));
            col = mix(col, plumeCore, clamp((1.0 - nearInkBorder) * 0.55 + flare * 0.28, 0.0, 0.95));
        } else if (luma > 0.84 && perp <= 0.055 && axis < 0.72) {
            // Two shaft diamond wind-gems
            float facet = 0.6 + 0.4 * sin((fragTexCoord.x - fragTexCoord.y) * 55.0 + axis * 30.0 - u_Time * 4.5);
            float gemPulse = 0.78 + 0.22 * sin(u_Time * 6.0 + axis * 9.0);
            vec3 gemEdge = vec3(0.08, 0.46, 0.28);
            vec3 gemBody = vec3(0.22, 0.84, 0.50);
            vec3 gemCore = mix(vec3(0.55, 1.00, 0.76), vec3(0.92, 1.00, 0.96), clamp(flare * 0.55, 0.0, 1.0));
            col = mix(gemEdge, gemBody, facet);
            col = mix(col, gemCore, clamp((1.0 - nearInkBorder) * 0.75 * gemPulse + flare * 0.25, 0.0, 1.0));
        } else if (luma > 0.85 && axis >= 0.72) {
            // Spearhead inner cutout wind-mint energy core
            float spearSurge = 0.7 + 0.3 * sin(axis * 34.0 - u_Time * 11.0);
            vec3 coreMint  = vec3(0.32, 0.92, 0.62);
            vec3 coreWhite = vec3(0.86, 1.00, 0.94);
            col = mix(coreMint, coreWhite, clamp(spearSurge * 0.48 + flare * 0.42, 0.0, 1.0));
        } else if (axis >= 0.68) {
            // Spearhead polished duelist silver-steel blade
            float tone = clamp((luma - 0.16) / 0.68, 0.0, 1.0);
            vec3 bladeDark = vec3(0.36, 0.42, 0.50);
            vec3 bladeMid  = vec3(0.78, 0.84, 0.92);
            vec3 bladeHi   = vec3(0.95, 0.98, 1.00);
            col = mix(bladeDark, bladeMid, smoothstep(0.15, 0.65, tone));
            col = mix(col, bladeHi, smoothstep(0.65, 1.0, tone));

            float bevelSweep = exp(-pow((fract(axis * 2.2 - u_Time * 0.75) - 0.5) * 10.0, 2.0));
            col += vec3(0.18, 0.22, 0.26) * bevelSweep;
            col += colGlow * (flare * 0.22 * (1.0 - nearInkBorder * 0.5));
            col = mix(col, bladeDark * 0.65, nearInkBorder * 0.42);
        } else {
            // Forged gunmetal-steel shaft & collars
            float tone = clamp((luma - 0.16) / 0.68, 0.0, 1.0);
            vec3 shaftDark = vec3(0.20, 0.23, 0.29);
            vec3 shaftMid  = vec3(0.46, 0.51, 0.59);
            vec3 shaftSpec = vec3(0.76, 0.82, 0.90);
            col = mix(shaftDark, shaftMid, smoothstep(0.05, 0.75, tone));
            float centerLine = exp(-perp * perp * 520.0);
            col = mix(col, shaftSpec, centerLine * 0.42);
            col = mix(col, shaftDark * 0.55, nearInkBorder * 0.48);
        }

        col = applyArmorAndWindOverlay(col, fragTexCoord, nearInkBorder, colGlow, flare * 0.65, armor);
        finalColor = vec4(mix(inkColor, col, outlineBlend), tex.a) * fragColor;
        return;
    }

    // 5. BODY 50/50 SPLIT MODE (u_PartMode == 2.0): Left silver armor, Right dark charcoal tunic
    if (abs(u_PartMode - 2.0) < 0.2) {
        float tone = clamp((luma - 0.16) / 0.72, 0.0, 1.0);
        vec3 col;
        if (fragTexCoord.x < 0.48) {
            vec3 armDark = vec3(0.34, 0.40, 0.48);
            vec3 armMid  = vec3(0.70, 0.76, 0.84);
            vec3 armHi   = vec3(0.92, 0.96, 1.00);
            col = mix(armDark, armMid, smoothstep(0.0, 0.55, tone));
            col = mix(col, armHi, smoothstep(0.55, 1.0, tone));
            // Shoulder crest directional sheen
            float shoulderSheen = (1.0 - smoothstep(0.05, 0.42, fragTexCoord.y)) * 0.14;
            col += vec3(shoulderSheen);
            // Subtle emerald bounce near lower belt sash
            float sashBounce = smoothstep(0.66, 0.88, fragTexCoord.y) * 0.14;
            col = mix(col, colGlow * 0.75, sashBounce);
            col = mix(col, armDark * 0.52, nearInkBorder * 0.48);
        } else {
            if (luma > 0.88) {
                col = mix(vec3(0.92, 0.95, 0.98), vec3(0.70, 0.76, 0.84), nearInkBorder * 0.45);
            } else {
                vec3 tunDark = vec3(0.13, 0.15, 0.20);
                vec3 tunMid  = vec3(0.25, 0.29, 0.36);
                float weave = (fbm(fragTexCoord * 22.0) - 0.5) * 0.08;
                col = mix(tunDark, tunMid, clamp(smoothstep(0.0, 0.72, tone) + weave, 0.0, 1.0));
                col = mix(col, tunDark * 0.52, nearInkBorder * 0.48);
            }
        }
        col = applyArmorAndWindOverlay(col, fragTexCoord, nearInkBorder, colGlow, flare, armor);
        finalColor = vec4(mix(inkColor, col, outlineBlend), tex.a) * fragColor;
        return;
    }

    // 6. ARMS MODE (u_PartMode == 5.0): Steel pauldron/bracer plates + warm tan skin
    if (abs(u_PartMode - 5.0) < 0.2) {
        vec3 col;
        if (luma > 0.88) {
            col = mix(vec3(0.90, 0.69, 0.52), vec3(0.72, 0.49, 0.34), nearInkBorder * 0.50);
        } else {
            float tone = clamp((luma - 0.16) / 0.72, 0.0, 1.0);
            vec3 metalHi = min(colPrim * 1.32 + vec3(0.06), vec3(1.0));
            col = mix(colSec, colPrim, smoothstep(0.0, 0.55, tone));
            col = mix(col, metalHi, smoothstep(0.55, 1.0, tone));
            float cylHi = 1.0 - pow((fragTexCoord.x - 0.5) * 1.45, 2.0) * 0.25;
            col *= cylHi;
            col = mix(col, colSec * 0.50, nearInkBorder * 0.48);
        }
        col = applyArmorAndWindOverlay(col, fragTexCoord, nearInkBorder, colGlow, flare, armor);
        finalColor = vec4(mix(inkColor, col, outlineBlend), tex.a) * fragColor;
        return;
    }

    // 7. LEGS MODE (u_PartMode == 0.0): Knee diamond wind-gem + sabaton toe trim + greave armor
    vec3 col;
    if (luma > 0.88 && fragTexCoord.y > 0.22 && fragTexCoord.y < 0.56) {
        // Glowing emerald diamond knee emblem
        float facet = 0.65 + 0.35 * sin((fragTexCoord.x - 0.5) * 20.0 + fragTexCoord.y * 14.0 - u_Time * 4.0);
        vec3 gemDark = vec3(0.08, 0.46, 0.28);
        vec3 gemBright = mix(vec3(0.32, 0.92, 0.58), vec3(0.82, 1.00, 0.90), clamp((1.0 - nearInkBorder) * 0.5 + flare * 0.35, 0.0, 1.0));
        col = mix(gemDark, gemBright, facet);
    } else if (luma > 0.88) {
        // Sabaton silver toe cap & boot trim
        col = mix(vec3(0.90, 0.94, 0.98), vec3(0.58, 0.64, 0.72), nearInkBorder * 0.48);
    } else {
        float tone = clamp((luma - 0.16) / 0.72, 0.0, 1.0);
        vec3 metalHi = min(colPrim * 1.30 + vec3(0.05), vec3(1.0));
        col = mix(colSec, colPrim, smoothstep(0.0, 0.56, tone));
        col = mix(col, metalHi, smoothstep(0.56, 1.0, tone));
        float cylLight = 1.0 - pow((fragTexCoord.x - 0.5) * 1.35, 2.0) * 0.22;
        col *= cylLight;
        col = mix(col, colSec * 0.50, nearInkBorder * 0.50);
    }

    col = applyArmorAndWindOverlay(col, fragTexCoord, nearInkBorder, colGlow, flare, armor);
    finalColor = vec4(mix(inkColor, col, outlineBlend), tex.a) * fragColor;
}
