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
uniform float u_PartMode;   // 0 = Suit/Trousers (or default), 1 = Head, 2 = Body, 3 = Standing Chakram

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
    p.y += t * 1.35; // Rising smoke flow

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
    vec3 hotCore = mix(vec3(1.0, 0.55, 0.62), vec3(0.82, 0.58, 1.0), disarmed);
    float flare  = clamp(u_AttackIntensity, 0.0, 2.0);

    // =========================================================================
    // 1. HEAD MODE (u_PartMode == 1.0): FULL TURBULENT SMOKE SIMULATION + GLOWING VISOR
    // =========================================================================
    if (abs(u_PartMode - 1.0) < 0.2) {
        vec2 uv = fragTexCoord;
        vec2 centered = uv - vec2(0.5, 0.52);
        float dist = length(centered * vec2(1.05, 0.95));

        // Swirling fluid smoke simulation across the entire head silhouette
        float smoke = smokeSim(uv, u_Time * (1.1 + flare * 0.4));
        float fineWisps = fbm(uv * 11.0 + vec2(0.0, u_Time * 2.4));

        // Dissolve the top crown (hair zone) into turbulent rising smoke tendrils
        float crownMask = smoothstep(0.45, 0.12, uv.y);
        float edgeErode = smoothstep(0.34, 0.50, dist + (smoke - 0.5) * 0.24 * crownMask);
        float smokeAlpha = outAlpha * (1.0 - edgeErode * 0.85);
        if (smokeAlpha < 0.05) discard;

        // Deep obsidian smoke core -> ghostly silver-ash midtones -> hot aura embers
        vec3 deepSmoke  = vec3(0.03, 0.03, 0.05);
        vec3 ashSmoke   = mix(vec3(0.22, 0.24, 0.30), vec3(0.65, 0.70, 0.80), smoothstep(0.35, 0.78, smoke));
        vec3 smokeColor = mix(deepSmoke, ashSmoke, smoothstep(0.18, 0.72, smoke));

        // Internal ember veins & rim glow inside the smoke
        float emberVein = smoothstep(0.68, 0.92, smoke * 0.7 + fineWisps * 0.5);
        smokeColor += auraCol * emberVein * (0.75 + flare * 0.45);
        smokeColor += hotCore * smoothstep(0.84, 0.98, smoke) * 0.55;

        // Keep dark visor eyes piercing menacingly through the smoke
        bool isVisor = (luma < 0.26 && uv.y > 0.36 && uv.y < 0.62);
        if (isVisor) {
            // Glowing menacing eye slits inside the dark visor
            float eyeSlit = smoothstep(0.14, 0.02, abs(uv.y - 0.49)) * smoothstep(0.03, 0.12, abs(uv.x - 0.5));
            float scan = 0.85 + 0.15 * sin(u_Time * 10.0 + uv.x * 18.0);
            vec3 visorCol = mix(vec3(0.02, 0.02, 0.03), auraCol * 1.4, eyeSlit * scan);
            visorCol += hotCore * pow(eyeSlit, 3.0) * 0.9;
            finalColor = vec4(visorCol, outAlpha);
            return;
        }

        // Subtle smoky outline on the lower mask so the silhouette stays readable in combat
        float jawOutline = smoothstep(0.35, 0.85, uv.y) * (1.0 - step(0.08, luma));
        smokeColor = mix(smokeColor, deepSmoke, jawOutline * 0.75);

        finalColor = vec4(smokeColor, smokeAlpha);
        return;
    }

    // =========================================================================
    // 2. CHAKRAM MODE (Standing u_PartMode == 3 OR Projectile when u_PartMode <= 0.1 & u_AccentColor set)
    // =========================================================================
    // NOTE: In image_5e8253.png, the thrown chakram had u_PartMode == 0.0 while u_AccentColor was bound!
    // Checking (abs(u_PartMode - 0.0) < 0.1 && length(u_AccentColor) > 0.01) catches the projectile cleanly
    // without touching Body (2.0) or Head (1.0).
    bool isProjectile = (abs(u_PartMode) < 0.1 && length(u_AccentColor) > 0.01);
    if (abs(u_PartMode - 3.0) < 0.2 || isProjectile) {
        if (luma < 0.08) {
            finalColor = vec4(vec3(0.02, 0.01, 0.02), outAlpha);
            return;
        }

        vec3 bladeTint = isProjectile ? u_AccentColor : auraCol;
        vec3 bladeHot  = mix(bladeTint, vec3(1.0, 0.85, 0.90), 0.55);

        vec2 centered = fragTexCoord - 0.5;
        float rad = length(centered);
        float ang = atan(centered.y, centered.x);

        // High-speed radial energy streaks + turbulent plasma
        float spinSpeed = isProjectile ? 14.0 : 4.5;
        float streaks = fbm(vec2(ang * 4.0 + u_Time * spinSpeed, rad * 14.0 - u_Time * 4.0));
        float slashWave = 0.5 + 0.5 * sin(ang * 6.0 - u_Time * spinSpeed * 1.5 + streaks * 3.0);

        if (luma > 0.78) {
            // Razor outer edge: White-hot plasma core with saturated crimson/violet rim
            vec3 rim = mix(bladeTint * 1.2, bladeHot, 0.45 + 0.45 * slashWave);
            rim *= (1.05 + flare * 0.35);
            finalColor = vec4(rim, outAlpha);
        } else if (luma > 0.28) {
            // Serrated teeth & metallic bevel: Dark gunmetal steel with glowing blood channels
            float tone = clamp((luma - 0.28) / 0.50, 0.0, 1.0);
            vec3 metalDark = vec3(0.08, 0.07, 0.10);
            vec3 metalHi   = mix(vec3(0.32, 0.34, 0.40), bladeTint * 1.35, 0.65);
            vec3 tooth = mix(metalDark, metalHi, tone);
            tooth += bladeTint * streaks * 0.45;
            tooth = mix(tooth, metalDark * 0.4, nearInk * 0.5);
            finalColor = vec4(tooth, outAlpha);
        } else {
            // Inner dark obsidian ring with pulsing energy veins
            vec3 inner = mix(vec3(0.03, 0.02, 0.04), bladeTint * 0.75, streaks * 0.75);
            finalColor = vec4(inner, outAlpha);
        }
        return;
    }

    // Crisp black vector ink outlines for Body & Legs
    if (luma < 0.08) {
        finalColor = vec4(vec3(0.02, 0.02, 0.03), outAlpha);
        return;
    }

    // =========================================================================
    // 3. BODY SUIT MODE (u_PartMode == 2.0): Obsidian Cyber-Suit, Glowing Chest Reactor & Rim Light
    // =========================================================================
    if (abs(u_PartMode - 2.0) < 0.2) {
        float distCore = length((fragTexCoord - vec2(0.49, 0.26)) * vec2(1.0, 1.25));

        // Chest Core Reactor & Pocket Square
        if (luma > 0.88) {
            if (distCore < 0.17) {
                float swirl = smokeSim(fragTexCoord * 3.0, u_Time * 1.8);
                float pulse = 0.85 + 0.20 * sin(u_Time * 7.0);
                vec3 core = mix(auraCol * 0.5, auraCol * 1.5, smoothstep(0.2, 0.7, swirl));
                core = mix(core, hotCore, smoothstep(0.68, 0.92, swirl));
                finalColor = vec4(core * pulse * (1.0 + flare * 0.3), outAlpha);
            } else {
                // Crisp glowing pocket square accent
                finalColor = vec4(mix(vec3(0.92, 0.94, 0.98), hotCore, 0.25), outAlpha);
            }
            return;
        }

        // Crimson/Violet Silk Tie
        if (fragTexCoord.x > 0.36 && fragTexCoord.x < 0.60 && fragTexCoord.y < 0.44 && luma > 0.38) {
            float tieTone = clamp((luma - 0.38) / 0.50, 0.0, 1.0);
            vec3 tieCol = mix(auraCol * 0.35, auraCol * 1.15, tieTone);
            finalColor = vec4(tieCol, outAlpha);
            return;
        }

        // Tailored Charcoal-Obsidian Suit with sharp cel-shaded rim lighting
        float tone = clamp((luma - 0.08) / 0.78, 0.0, 1.0);
        vec3 suitShadow = vec3(0.04, 0.04, 0.06);
        vec3 suitBase   = vec3(0.11, 0.12, 0.16);
        vec3 suitTrim   = vec3(0.30, 0.33, 0.42); // Shoulder & lapel trim

        // Quantized cel-shading steps for crisp anime/fighter readability
        float cel1 = smoothstep(0.18, 0.24, tone);
        float cel2 = smoothstep(0.48, 0.54, tone);
        vec3 suit = mix(suitShadow, suitBase, cel1);
        suit = mix(suit, suitTrim, cel2);

        // Subtle carbon-fiber micro-weave
        float weave = mix(0.94, 1.06, noise2D(fragTexCoord * vec2(90.0, 30.0)));
        suit *= weave;
        suit = mix(suit, suitShadow * 0.5, nearInk * 0.6);

        // Top-down & edge rim light tinted by Armed/Disarmed aura
        float topRim = smoothstep(0.28, 0.0, fragTexCoord.y) * (1.0 - nearInk);
        float edgeRim = smoothstep(0.38, 0.49, abs(fragTexCoord.x - 0.5)) * (1.0 - nearInk);
        suit += auraCol * (topRim * 0.35 + edgeRim * 0.28 + flare * 0.22 * cel2);

        finalColor = vec4(suit, outAlpha);
        return;
    }

    // =========================================================================
    // 4. TROUSERS / LEGS (u_PartMode == 0.0 when u_AccentColor is zero)
    // =========================================================================
    float tone = clamp((luma - 0.08) / 0.78, 0.0, 1.0);
    float cel = smoothstep(0.25, 0.32, tone);
    vec3 legDark = vec3(0.04, 0.04, 0.06);
    vec3 legMid  = vec3(0.12, 0.13, 0.17);
    vec3 legCol  = mix(legDark, legMid, cel);

    // Subtle edge rim light down the outer leg seams
    float legRim = smoothstep(0.30, 0.46, abs(fragTexCoord.x - 0.5)) * (1.0 - nearInk);
    legCol += auraCol * (legRim * 0.22 + flare * 0.15 * cel);
    legCol = mix(legCol, legDark * 0.5, nearInk * 0.6);

    finalColor = vec4(legCol, outAlpha);
}
