#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;
uniform float u_AttackIntensity;
uniform float u_Disarmed; // 0.0 = Armed (crimson blood aura), 1.0 = Disarmed (shadow violet aura)

uniform vec3 u_PrimaryColor;
uniform vec3 u_SecondaryColor;
uniform vec3 u_GlowColor;
uniform vec3 u_AccentColor; // Bound by ProjectileFactory
uniform float u_PartMode;   // 0 = Suit/Trousers, 1 = Head, 2 = Body, 3 = Standing Chakram

// --- Noise & Domain-Warped Smoke Simulation ---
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

float fbm(vec2 p) {
    float v = 0.0;
    float amp = 0.5;
    mat2 rot = mat2(0.80, 0.60, -0.60, 0.80);
    for (int i = 0; i < 5; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.03 + vec2(11.3, 5.9);
        amp *= 0.5;
    }
    return v;
}

// Domain-warped fluid smoke field (rising, curling tendrils)
float smokeSim(vec2 uv, float t) {
    vec2 p = uv * vec2(3.2, 4.0);
    p.y += t * 1.35;

    vec2 q = vec2(
        fbm(p + vec2(0.0, t * 0.4)),
        fbm(p + vec2(5.2, 1.3 - t * 0.35))
    );

    vec2 r = vec2(
        fbm(p + 3.6 * q + vec2(1.7, 9.2) + t * 0.55),
        fbm(p + 3.6 * q + vec2(8.3, 2.8) - t * 0.45)
    );

    return fbm(p + 3.2 * r);
}

void main() {
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.12) discard;

    float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));
    float outAlpha = tex.a * fragColor.a;

    // Alpha-aware neighbor luma for crisp ink borders without white/black edge artifacts
    vec2 texel = 1.5 / vec2(textureSize(texture0, 0));
    vec4 sR = texture(texture0, fragTexCoord + vec2( texel.x,  0.0));
    vec4 sL = texture(texture0, fragTexCoord + vec2(-texel.x,  0.0));
    vec4 sU = texture(texture0, fragTexCoord + vec2( 0.0,  texel.y));
    vec4 sD = texture(texture0, fragTexCoord + vec2( 0.0, -texel.y));

    float nLuma = 0.0;
    nLuma += (sR.a < 0.2) ? luma : dot(sR.rgb, vec3(0.299, 0.587, 0.114));
    nLuma += (sL.a < 0.2) ? luma : dot(sL.rgb, vec3(0.299, 0.587, 0.114));
    nLuma += (sU.a < 0.2) ? luma : dot(sU.rgb, vec3(0.299, 0.587, 0.114));
    nLuma += (sD.a < 0.2) ? luma : dot(sD.rgb, vec3(0.299, 0.587, 0.114));
    nLuma *= 0.25;
    float nearInk = clamp(1.0 - smoothstep(0.05, 0.42, nLuma), 0.0, 1.0);

    // Core palette: Armed = Crimson Blood, Disarmed = Abyssal Violet
    vec3 crimson = vec3(0.88, 0.06, 0.18);
    vec3 violet  = vec3(0.56, 0.14, 0.92);
    float disarmed = clamp(u_Disarmed, 0.0, 1.0);
    vec3 auraCol = mix(crimson, violet, disarmed);
    vec3 hotCore = mix(vec3(1.0, 0.58, 0.66), vec3(0.84, 0.62, 1.0), disarmed);
    float flare  = clamp(u_AttackIntensity, 0.0, 2.0);
    vec3 inkCol  = vec3(0.02, 0.02, 0.03);

    // =========================================================================
    // 1. HEAD MODE (u_PartMode == 1.0): CROWN SMOKE + CRISP TACTICAL ASSASSIN MASK
    // =========================================================================
    if (abs(u_PartMode - 1.0) < 0.2) {
        vec2 uv = fragTexCoord;

        // Crisp dark ink outlines preserved intact
        if (luma < 0.08) {
            finalColor = vec4(inkCol * fragColor.rgb, outAlpha);
            return;
        }

        // Upper white spectral hair crown: rising domain-warped smoke tendrils
        if (luma > 0.86 && uv.y < 0.42) {
            vec2 centered = uv - vec2(0.5, 0.44);
            float dist = length(centered * vec2(1.05, 1.10));

            float smoke = smokeSim(uv, u_Time * (1.15 + flare * 0.4));
            float fineWisps = fbm(uv * 11.0 + vec2(0.0, u_Time * 2.4));

            float crownFade = smoothstep(0.38, 0.10, uv.y);
            float edgeErode = smoothstep(0.36, 0.52, dist + (smoke - 0.5) * 0.22 * crownFade);
            float smokeAlpha = outAlpha * (1.0 - edgeErode * 0.85);
            if (smokeAlpha < 0.05) discard;

            vec3 deepSmoke  = vec3(0.03, 0.03, 0.05);
            vec3 ashSmoke   = mix(vec3(0.24, 0.26, 0.34), vec3(0.68, 0.72, 0.82), smoothstep(0.35, 0.78, smoke));
            vec3 smokeColor = mix(deepSmoke, ashSmoke, smoothstep(0.18, 0.72, smoke));

            float emberVein = smoothstep(0.66, 0.92, smoke * 0.7 + fineWisps * 0.5);
            smokeColor += auraCol * emberVein * (0.85 + flare * 0.45);
            smokeColor += hotCore * smoothstep(0.84, 0.98, smoke) * 0.55;

            finalColor = vec4(smokeColor * fragColor.rgb, smokeAlpha);
            return;
        }

        // Twin dark visor shades: glossy obsidian-chrome visor + glowing eye slits + sweep glint
        if (luma < 0.28 && uv.y > 0.38 && uv.y < 0.63) {
            float eyeSlit = smoothstep(0.11, 0.02, abs(uv.y - 0.50)) * smoothstep(0.04, 0.13, abs(uv.x - 0.5));
            float scan = 0.86 + 0.14 * sin(u_Time * 11.0 + uv.x * 18.0);
            float sweep = exp(-pow((fract(uv.x * 1.4 - uv.y * 0.8 - u_Time * 0.75) - 0.5) * 9.0, 2.0));

            vec3 visorCol = mix(vec3(0.03, 0.03, 0.05), vec3(0.16, 0.18, 0.24), sweep * 0.65);
            visorCol = mix(visorCol, auraCol * (1.35 + flare * 0.35), eyeSlit * scan);
            visorCol += hotCore * pow(eyeSlit, 2.8) * (0.75 + flare * 0.45);
            finalColor = vec4(visorCol * fragColor.rgb, outAlpha);
            return;
        }

        // Twin lower jaw cheek vents & nose vent: glowing energy vents
        if (luma > 0.86 && uv.y >= 0.48) {
            float ventPulse = 0.85 + 0.15 * sin(u_Time * 7.5 + uv.x * 8.0);
            vec3 ventCol = mix(auraCol * 1.25, hotCore, clamp(0.45 + flare * 0.35, 0.0, 1.0)) * ventPulse;
            ventCol = mix(ventCol, auraCol * 0.55, nearInk * 0.45);
            finalColor = vec4(ventCol * fragColor.rgb, outAlpha);
            return;
        }

        // Armored helmet brow, cheek plates, & central diamond respirator
        float tone = clamp((luma - 0.28) / 0.58, 0.0, 1.0);
        vec3 plateDark = vec3(0.14, 0.15, 0.20);
        vec3 plateMid  = vec3(0.42, 0.46, 0.55);
        vec3 plateHi   = vec3(0.74, 0.79, 0.88);

        vec3 maskCol = mix(plateDark, plateMid, smoothstep(0.0, 0.55, tone));
        maskCol = mix(maskCol, plateHi, smoothstep(0.55, 1.0, tone));
        // Clean top-down helmet specular + darker central respirator diamond contrast
        maskCol *= mix(1.12, 0.84, smoothstep(0.35, 0.90, uv.y));
        if (luma < 0.50) {
            maskCol = mix(maskCol, vec3(0.10, 0.11, 0.15), 0.45);
        }
        float outerRim = smoothstep(0.30, 0.48, abs(uv.x - 0.5)) * (1.0 - nearInk);
        maskCol += auraCol * (outerRim * 0.28 + flare * 0.16 * (1.0 - nearInk));
        maskCol = mix(maskCol, plateDark * 0.55, nearInk * 0.55);

        finalColor = vec4(maskCol * fragColor.rgb, outAlpha);
        return;
    }

    // =========================================================================
    // 2. CHAKRAM MODE (Standing u_PartMode == 3 OR Projectile when u_PartMode <= 0.1 & u_AccentColor set)
    // =========================================================================
    bool isProjectile = (abs(u_PartMode) < 0.1 && length(u_AccentColor) > 0.01);
    if (abs(u_PartMode - 3.0) < 0.2 || isProjectile) {
        if (luma < 0.08) {
            finalColor = vec4(vec3(0.02, 0.01, 0.02) * fragColor.rgb, outAlpha);
            return;
        }

        vec3 bladeTint = isProjectile ? u_AccentColor : auraCol;
        vec3 bladeHot  = mix(bladeTint, vec3(1.0, 0.85, 0.90), 0.55);

        vec2 centered = fragTexCoord - 0.5;
        float rad = length(centered);
        float ang = atan(centered.y, centered.x);

        float spinSpeed = isProjectile ? 14.0 : 4.5;
        float streaks = fbm(vec2(ang * 4.0 + u_Time * spinSpeed, rad * 14.0 - u_Time * 4.0));
        float slashWave = 0.5 + 0.5 * sin(ang * 6.0 - u_Time * spinSpeed * 1.5 + streaks * 3.0);

        vec3 col;
        if (luma > 0.78) {
            vec3 rim = mix(bladeTint * 1.2, bladeHot, 0.45 + 0.45 * slashWave);
            col = rim * (1.05 + flare * 0.35);
        } else if (luma > 0.28) {
            float tone = clamp((luma - 0.28) / 0.50, 0.0, 1.0);
            vec3 metalDark = vec3(0.08, 0.07, 0.10);
            vec3 metalHi   = mix(vec3(0.32, 0.34, 0.40), bladeTint * 1.35, 0.65);
            col = mix(metalDark, metalHi, tone);
            col += bladeTint * streaks * 0.45;
            col = mix(col, metalDark * 0.4, nearInk * 0.5);
        } else {
            col = mix(vec3(0.03, 0.02, 0.04), bladeTint * 0.75, streaks * 0.75);
        }
        finalColor = vec4(col * fragColor.rgb, outAlpha);
        return;
    }

    // Crisp black vector ink outlines for Body & Legs
    if (luma < 0.08) {
        finalColor = vec4(inkCol * fragColor.rgb, outAlpha);
        return;
    }

    // =========================================================================
    // 3. BODY SUIT MODE (u_PartMode == 2.0): Obsidian Cyber-Suit, Kunai, Tie & Chest Reactor
    // =========================================================================
    if (abs(u_PartMode - 2.0) < 0.2) {
        float distCore = length((fragTexCoord - vec2(0.49, 0.26)) * vec2(1.0, 1.25));

        // Chest Core Reactor & Pocket Square
        if (luma > 0.88) {
            vec3 col;
            if (distCore < 0.17) {
                float swirl = smokeSim(fragTexCoord * 3.0, u_Time * 1.8);
                float pulse = 0.85 + 0.20 * sin(u_Time * 7.0);
                vec3 core = mix(auraCol * 0.55, auraCol * 1.5, smoothstep(0.2, 0.7, swirl));
                core = mix(core, hotCore, smoothstep(0.68, 0.92, swirl));
                col = core * pulse * (1.0 + flare * 0.32);
            } else {
                col = mix(vec3(0.92, 0.94, 0.98), hotCore, 0.25);
            }
            finalColor = vec4(col * fragColor.rgb, outAlpha);
            return;
        }

        // 3 Holstered Mini-Kunai on Left Chest: forged steel blades + subtle aura glint
        if (fragTexCoord.x < 0.40 && fragTexCoord.y > 0.36 && fragTexCoord.y < 0.62 && luma > 0.52) {
            float glint = 0.85 + 0.15 * sin(u_Time * 6.0 + fragTexCoord.x * 24.0);
            vec3 steel = mix(vec3(0.55, 0.60, 0.70), vec3(0.92, 0.95, 1.00), smoothstep(0.52, 0.85, luma));
            steel += auraCol * (0.20 + flare * 0.25);
            finalColor = vec4(steel * glint * fragColor.rgb, outAlpha);
            return;
        }

        // Striped Silk Tie
        if (fragTexCoord.x > 0.36 && fragTexCoord.x < 0.60 && fragTexCoord.y < 0.46 && luma > 0.36) {
            float tieTone = clamp((luma - 0.36) / 0.52, 0.0, 1.0);
            vec3 tieCol = mix(auraCol * 0.32, auraCol * 1.20, tieTone);
            finalColor = vec4(tieCol * fragColor.rgb, outAlpha);
            return;
        }

        // Armored Shoulder Yoke & Lapel Trim
        if (fragTexCoord.y < 0.26 && luma > 0.46) {
            float yokeTone = clamp((luma - 0.46) / 0.40, 0.0, 1.0);
            vec3 yoke = mix(vec3(0.24, 0.27, 0.35), vec3(0.54, 0.59, 0.70), yokeTone);
            yoke += auraCol * (0.16 + flare * 0.22);
            yoke = mix(yoke, vec3(0.10, 0.11, 0.15), nearInk * 0.55);
            finalColor = vec4(yoke * fragColor.rgb, outAlpha);
            return;
        }

        // Tailored Charcoal-Obsidian Suit with sharp cel-shaded rim lighting
        float tone = clamp((luma - 0.08) / 0.78, 0.0, 1.0);
        vec3 suitShadow = vec3(0.04, 0.04, 0.06);
        vec3 suitBase   = vec3(0.11, 0.12, 0.16);
        vec3 suitTrim   = vec3(0.28, 0.31, 0.40);

        float cel1 = smoothstep(0.18, 0.24, tone);
        float cel2 = smoothstep(0.48, 0.54, tone);
        vec3 suit = mix(suitShadow, suitBase, cel1);
        suit = mix(suit, suitTrim, cel2);

        float weave = mix(0.95, 1.05, noise2D(fragTexCoord * vec2(90.0, 30.0)));
        suit *= weave;
        suit = mix(suit, suitShadow * 0.5, nearInk * 0.6);

        float topRim  = smoothstep(0.28, 0.0, fragTexCoord.y) * (1.0 - nearInk);
        float edgeRim = smoothstep(0.38, 0.49, abs(fragTexCoord.x - 0.5)) * (1.0 - nearInk);
        suit += auraCol * (topRim * 0.35 + edgeRim * 0.28 + flare * 0.22 * cel2);

        finalColor = vec4(suit * fragColor.rgb, outAlpha);
        return;
    }

    // =========================================================================
    // 4. TROUSERS / LEGS (u_PartMode == 0.0 when u_AccentColor is zero)
    // =========================================================================
    float tone = clamp((luma - 0.08) / 0.78, 0.0, 1.0);
    float cel = smoothstep(0.25, 0.32, tone);
    vec3 legDark = vec3(0.04, 0.04, 0.06);
    vec3 legMid  = vec3(0.13, 0.14, 0.18);
    vec3 legCol  = mix(legDark, legMid, cel);

    // Subtle darker polished dress-boot cuff below y > 0.82
    if (fragTexCoord.y > 0.82) {
        float bootSheen = exp(-pow((fragTexCoord.x - 0.45) * 3.5, 2.0)) * 0.12;
        legCol = vec3(0.05, 0.05, 0.07) + vec3(bootSheen);
    }

    float legRim = smoothstep(0.30, 0.46, abs(fragTexCoord.x - 0.5)) * (1.0 - nearInk);
    legCol += auraCol * (legRim * 0.24 + flare * 0.16 * cel);
    legCol = mix(legCol, legDark * 0.5, nearInk * 0.6);

    finalColor = vec4(legCol * fragColor.rgb, outAlpha);
}
