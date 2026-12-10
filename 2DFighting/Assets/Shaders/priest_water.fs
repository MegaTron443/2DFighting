#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;

// Dynamic Water Vector (modified in Lua by skill usage)
uniform vec3 u_WaterColor;     // Water tint (0..1)

// Static Clothing & Metal Colors
uniform vec3 u_ClothColor1;    // Clerical indigo/dark trim
uniform vec3 u_ClothColor2;    // Secondary ivory/cream cloth
uniform vec3 u_MetalColor;     // Metallic steel / silver prongs

// Fixed Potion Bottle Region (enabled on Body.png only)
uniform float u_HasPotion;     // 1.0 on body, 0.0 on other parts
uniform vec2 u_PotionUV;       // Center of bottle in Body.png UV
uniform vec2 u_PotionSize;     // Half-width / half-height in UV
uniform vec3 u_PotionColor;    // Fixed potion liquid color

uniform float u_PartMode;        // 0 = Legs, 1 = Head, 2 = Body, 3 = Hat, 4 = Staff
uniform float u_AttackIntensity; // 0.0..2.0 spellcast surge
uniform float u_BenedictionGlow; // 0.0..1.0 active HoT angelic shimmer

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
    for (int i = 0; i < 3; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.02 + vec2(11.3, 5.7);
        amp *= 0.5;
    }
    return v;
}

float sampleInkLuma(vec2 uv) {
    vec4 s = texture(texture0, clamp(uv, 0.0, 1.0));
    if (s.a < 0.25) return 1.0;
    return dot(s.rgb, vec3(0.299, 0.587, 0.114));
}

// Sleek stylized water (clean depth gradient + crisp caustic streaks + inner rim)
vec3 renderColoredWater(vec2 uv, vec3 waterTint, bool isSecondary80, float borderProx, float flare) {
    float flowRate = 1.0 + flare * 0.45;
    vec2 flowUV = uv * 5.2 + vec2(u_Time * 0.18 * flowRate, -u_Time * 0.42 * flowRate);
    float w1 = fbm(flowUV);
    float w2 = fbm(flowUV * 1.4 - vec2(u_Time * 0.26, u_Time * 0.24) + w1 * 0.6);

    float caustic = smoothstep(0.74, 0.93, 1.0 - abs(w2 * 2.0 - 1.0));
    float waveBar = smoothstep(0.82, 0.98, 0.5 + 0.5 * sin(uv.y * 22.0 - u_Time * 4.0 + w1 * 3.5));

    vec3 baseCol = isSecondary80 ? (waterTint * 0.64 + vec3(0.02, 0.04, 0.08)) : waterTint;
    vec3 col = mix(baseCol * 1.10, baseCol * 0.54, uv.y);

    col = mix(col, min(baseCol * 1.38 + vec3(0.26), vec3(1.0)), caustic * (isSecondary80 ? 0.34 : 0.52));
    col += vec3(0.92, 0.98, 1.0) * waveBar * (isSecondary80 ? 0.18 : 0.34);

    // Chromatic inner rim glow along ink lines & cast boost
    float rim = smoothstep(0.10, 0.85, borderProx);
    col += mix(waterTint, vec3(0.95, 0.98, 1.0), 0.35) * rim * (0.20 + flare * 0.24);
    col *= (1.0 + flare * 0.16);

    return col;
}

// Fixed-color glass potion with sloshing liquid & rising bubbles
vec3 renderPotionBottle(vec2 localUV, vec3 potionCol) {
    float wave = sin(localUV.x * 5.5 + u_Time * 4.0) * 0.08;
    float fillLine = -0.05 + wave;

    if (localUV.y < fillLine) {
        vec3 glass = vec3(0.76, 0.84, 0.90) * 0.72;
        float spec = smoothstep(0.18, 0.0, abs(localUV.x + 0.42));
        return mix(glass, vec3(1.0), spec * 0.45);
    }

    float depthT = clamp((localUV.y - fillLine) / 1.05, 0.0, 1.0);
    vec3 liq = mix(potionCol * 1.28, potionCol * 0.55, depthT);

    float surface = exp(-abs(localUV.y - fillLine) * 24.0);
    liq += vec3(0.9, 1.0, 0.95) * surface * 0.55;

    vec2 bUV = vec2(localUV.x * 3.5, localUV.y * 3.5 + u_Time * 1.4);
    vec2 bId = floor(bUV);
    vec2 bGv = fract(bUV) - 0.5;
    float bRnd = hash21(bId);
    if (bRnd > 0.72) {
        float b = smoothstep(0.24, 0.10, length(bGv));
        liq = mix(liq, vec3(1.0), b * 0.62);
    }

    return liq;
}

void main()
{
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.25) discard;

    vec3 inkCol = vec3(0.03, 0.02, 0.05);

    if (tex.a < 0.85) {
        finalColor = vec4(inkCol, tex.a) * fragColor;
        return;
    }

    float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));

    // Crisp ink outlines (removed minNeighborLuma bloat on delicate Head eyes & Staff)
    if (luma < 0.16) {
        finalColor = vec4(inkCol, tex.a) * fragColor;
        return;
    }
    float outlineBlend = smoothstep(0.14, 0.22, luma);

    vec2 texel2 = (1.0 / vec2(textureSize(texture0, 0))) * 2.0;
    float nL2 = sampleInkLuma(fragTexCoord + vec2(-texel2.x, 0.0));
    float nR2 = sampleInkLuma(fragTexCoord + vec2( texel2.x, 0.0));
    float nU2 = sampleInkLuma(fragTexCoord + vec2(0.0, -texel2.y));
    float nD2 = sampleInkLuma(fragTexCoord + vec2(0.0,  texel2.y));
    float avgLuma2 = (nL2 + nR2 + nU2 + nD2) * 0.25;
    float borderProx = clamp(1.0 - smoothstep(0.05, 0.45, avgLuma2), 0.0, 1.0);

    vec3 waterCol  = (length(u_WaterColor)  > 0.01) ? u_WaterColor  : vec3(0.28, 0.76, 1.00);
    vec3 cloth1    = (length(u_ClothColor1) > 0.01) ? u_ClothColor1 : vec3(0.16, 0.17, 0.26);
    vec3 cloth2    = (length(u_ClothColor2) > 0.01) ? u_ClothColor2 : vec3(0.87, 0.89, 0.93);
    vec3 metalCol  = (length(u_MetalColor)  > 0.01) ? u_MetalColor  : vec3(0.51, 0.56, 0.65);
    vec3 potionCol = (length(u_PotionColor) > 0.01) ? u_PotionColor : vec3(0.18, 0.92, 0.48);

    float flare = clamp(u_AttackIntensity, 0.0, 2.0);
    float benGlow = clamp(u_BenedictionGlow, 0.0, 1.0);
    vec3 outCol;

    // 1. HEAD MODE (u_PartMode == 1.0): Smooth pearlescent porcelain mask
    if (abs(u_PartMode - 1.0) < 0.2) {
        vec2 c = fragTexCoord - vec2(0.5, 0.44);
        float radial = 1.0 - smoothstep(0.08, 0.56, length(c)) * 0.16;
        float chinShade = mix(1.04, 0.84, smoothstep(0.50, 0.95, fragTexCoord.y));
        outCol = cloth2 * radial * chinShade;
        outCol = mix(outCol, cloth2 * 0.72, borderProx * 0.35);
        outCol += waterCol * (borderProx * 0.12 + flare * 0.08);
    }
    // 2. BODY MODE (u_PartMode == 2.0): Alchemy potion + Compass medallion + Tabard + Flowing water coat
    else if (abs(u_PartMode - 2.0) < 0.2) {
        if (u_HasPotion > 0.5 && luma > 0.75 && luma < 0.93) {
            vec2 pSize = max(u_PotionSize, vec2(0.05));
            vec2 local = (fragTexCoord - u_PotionUV) / pSize;
            if (abs(local.x) <= 1.0 && abs(local.y) <= 1.0) {
                outCol = renderPotionBottle(local, potionCol);
            } else if (fragTexCoord.x > 0.60 && fragTexCoord.y < 0.42) {
                // Compass Medallion outer crystal ring
                float shimmer = 0.90 + 0.14 * sin(u_Time * 5.0 + fragTexCoord.x * 20.0);
                outCol = mix(renderColoredWater(fragTexCoord, waterCol, false, borderProx, flare), vec3(0.95, 0.98, 1.0), 0.35) * shimmer;
            } else {
                outCol = renderColoredWater(fragTexCoord, waterCol, true, borderProx, flare);
            }
        } else if (fragTexCoord.x > 0.60 && fragTexCoord.y < 0.42 && luma < 0.55) {
            // Compass Medallion gilded clerical 4-point star
            vec3 gold = mix(vec3(0.86, 0.78, 0.52), waterCol, 0.22);
            float glint = 0.88 + 0.16 * cos(u_Time * 4.5 + fragTexCoord.y * 24.0);
            outCol = gold * glint;
        } else if (luma < 0.55) {
            float weave = mix(0.94, 1.06, noise2D(fragTexCoord * vec2(48.0, 24.0)));
            float cyl = 1.0 - pow((fragTexCoord.x - 0.5) * 1.4, 2.0) * 0.22;
            float softGrad = mix(1.06, 0.84, fragTexCoord.y);
            outCol = cloth1 * softGrad * cyl * weave;
            outCol += waterCol * (borderProx * 0.14 + flare * 0.08);
        } else if (luma < 0.76) {
            outCol = cloth2 * mix(1.05, 0.88, fragTexCoord.y);
        } else if (luma < 0.92) {
            outCol = renderColoredWater(fragTexCoord, waterCol, true, borderProx, flare);
        } else {
            outCol = renderColoredWater(fragTexCoord, waterCol, false, borderProx, flare);
        }
    }
    // 3. HAT MODE (u_PartMode == 3.0): Clerical velvet hat, silver-gold crest, luminous water plume
    else if (abs(u_PartMode - 3.0) < 0.2) {
        if (luma < 0.55) {
            float weave = mix(0.94, 1.06, noise2D(fragTexCoord * 36.0));
            float drape = mix(1.08, 0.84, fragTexCoord.y) * (1.0 - pow((fragTexCoord.x - 0.5) * 1.4, 2.0) * 0.22);
            outCol = cloth1 * drape * weave;
            outCol += waterCol * (borderProx * 0.12 + flare * 0.08);
        } else if (luma < 0.78) {
            // Pale silver-gold front triangle emblem
            vec3 emblem = mix(vec3(0.84, 0.84, 0.88), vec3(0.95, 0.90, 0.72), 0.35);
            outCol = emblem * mix(1.08, 0.90, fragTexCoord.y);
        } else {
            outCol = renderColoredWater(fragTexCoord, waterCol, false, borderProx, flare);
        }
    }
    // 4. STAFF MODE (u_PartMode == 4.0): Vortex orb at bottom, silver prongs, lacquered shaft + water ribbon
    else if (abs(u_PartMode - 4.0) < 0.2) {
        if (fragTexCoord.y > 0.80) {
            if (luma > 0.90) {
                outCol = min(renderColoredWater(fragTexCoord, waterCol, false, borderProx, flare + 0.45) + vec3(0.18), vec3(1.0));
            } else {
                // Chromatic vortex core inside the floating octagonal orb
                vec2 orbC = (fragTexCoord - vec2(0.50, 0.90)) * vec2(1.0, 4.5);
                float r = length(orbC);
                float ang = atan(orbC.y, orbC.x);
                float swirl = 0.5 + 0.5 * sin(ang * 3.0 - r * 14.0 + u_Time * (7.0 + flare * 5.0));
                outCol = mix(waterCol * 0.65, min(waterCol * 1.35 + vec3(0.28), vec3(1.0)), swirl) * (1.0 + flare * 0.25);
            }
        } else if (luma < 0.35) {
            float sheenPos = fract(u_Time * 0.35);
            float diag = (fragTexCoord.x * 0.6 + fragTexCoord.y * 0.4);
            float spec = smoothstep(0.14, 0.0, abs(diag - sheenPos)) * 0.55;
            float cyl  = 0.82 + 0.28 * (1.0 - abs(fragTexCoord.x - 0.5) * 2.0);
            outCol = metalCol * cyl + mix(vec3(0.85, 0.92, 1.0), waterCol, 0.25) * spec;
        } else if (luma < 0.55) {
            // Glossy dark lacquered wood shaft
            float cyl = 0.85 + 0.30 * (1.0 - abs(fragTexCoord.x - 0.5) * 2.0);
            outCol = vec3(0.14, 0.13, 0.18) * cyl;
        } else if (luma < 0.92) {
            outCol = renderColoredWater(fragTexCoord, waterCol, true, borderProx, flare);
        } else {
            outCol = renderColoredWater(fragTexCoord, waterCol, false, borderProx, flare);
        }
    }
    // 5. LEGS MODE (u_PartMode == 0.0): Ivory trousers, indigo knee patch, water boot tips
    else {
        if (luma < 0.55) {
            outCol = cloth1 * mix(1.04, 0.86, fragTexCoord.y);
        } else if (luma < 0.92) {
            outCol = cloth2 * mix(1.05, 0.86, fragTexCoord.y);
        } else {
            outCol = renderColoredWater(fragTexCoord, waterCol, false, borderProx, flare);
        }
    }

    // Active Benediction HoT angelic white-gold halo shimmer across robes, hat, & boots
    if (benGlow > 0.01 && abs(u_PartMode - 1.0) >= 0.2) {
        float haloWave = 0.55 + 0.45 * sin(fragTexCoord.y * 12.0 + u_Time * 6.5);
        vec3 goldHalo = vec3(0.98, 0.96, 0.84);
        outCol += goldHalo * benGlow * (borderProx * 0.28 + haloWave * 0.12);
    }

    finalColor = vec4(mix(inkCol, outCol, outlineBlend), tex.a) * fragColor;
}
