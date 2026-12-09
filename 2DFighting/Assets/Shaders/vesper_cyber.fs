#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;

// --- Vesper Gameplay & State Uniforms (linked to Vesper.lua) ---
uniform float u_PartMode;         // 0 = Legs, 1 = Head, 2 = Body, 3 = Bow, 4 = Shotgun
uniform float u_TensionRatio;     // 0.0 to 1.0 (Bow tension & string draw)
uniform float u_PylonActive;      // 0.0 or 1.0 (Locks chest gyro-rings for Concentrated Hyper-Lance)
uniform float u_ChargeIntensity;  // 0.0 to 2.0 (Skill charge flare)
uniform float u_UltState;         // 0.0 or 1.0 (1.0 during Grand Orrery -> Visor & Core overdrive)
uniform float u_ShotgunHolstered; // Optional uniform kept for compatibility

// --- Palette Uniforms ---
uniform vec3 u_PrimaryColor;
uniform vec3 u_SecondaryColor;
uniform vec3 u_GlowColor;
uniform vec3 u_OverwoundColor;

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
    for (int i = 0; i < 3; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.02 + vec2(11.3, 5.9);
        amp *= 0.5;
    }
    return v;
}

float sampleInkLuma(vec2 uv) {
    vec4 s = texture(texture0, clamp(uv, 0.0, 1.0));
    if (s.a < 0.25) return 1.0;
    return dot(s.rgb, vec3(0.299, 0.587, 0.114));
}

float sdSegment(vec2 p, vec2 a, vec2 b) {
    vec2 pa = p - a, ba = b - a;
    float h = clamp(dot(pa, ba) / max(dot(ba, ba), 1e-6), 0.0, 1.0);
    return length(pa - ba * h);
}

// =============================================================================
// TACTICAL CLOTH + BRUSHED CYBER-SILVER SHADING
// =============================================================================
vec3 shadeTacticalFabric(vec2 uv, float tone, float nearInk, vec3 priCol, vec3 secCol, vec3 glowCol, float windSpeed) {
    float warp = sin(uv.x * 160.0 + uv.y * 36.0);
    float weft = sin(uv.y * 160.0 - uv.x * 36.0);
    float weave = (warp * weft) * 0.025;

    float foldHeight = fbm(uv * vec2(7.0, 4.5) + vec2(u_Time * 0.18, -u_Time * 0.10)) * 0.60
                     + (sin(uv.x * 11.0 - u_Time * windSpeed + uv.y * 6.5) * 0.5 + 0.5) * 0.40 * smoothstep(0.25, 0.95, uv.y);

    float dFx = dFdx(foldHeight) * 20.0;
    float dFy = dFdy(foldHeight) * 20.0;
    vec3 N = normalize(vec3(-dFx, -dFy, 1.0));
    vec3 L = normalize(vec3(-0.48, -0.68, 0.85));
    vec3 V = vec3(0.0, 0.0, 1.0);
    vec3 H = normalize(L + V);

    float ndotl = clamp((dot(N, L) + 0.35) / 1.35, 0.0, 1.0);
    float spec = pow(max(dot(N, H), 0.0), 12.0) * 0.14;
    float fresnel = pow(1.0 - max(dot(N, V), 0.0), 2.6) * 0.24;

    float shade = clamp(tone * 0.76 + ndotl * 0.24 + weave + spec, 0.0, 1.0);

    vec3 deepSlate = secCol * 0.72;
    vec3 midCharcoal = mix(secCol, priCol, 0.30);
    vec3 lightSilver = mix(secCol, priCol, 0.84);

    vec3 col = mix(deepSlate, midCharcoal, smoothstep(0.10, 0.46, shade));
    col = mix(col, lightSilver, smoothstep(0.46, 0.86, shade));

    float topRim = smoothstep(0.22, 0.0, uv.y) * (1.0 - nearInk);
    col += glowCol * (fresnel * 0.38 + topRim * 0.20);
    col = mix(col, deepSlate * 0.58, nearInk * 0.32);
    return col;
}

vec3 shadeBrushedTitanium(vec2 uv, float tone, float nearInk, vec3 priCol, vec3 secCol, vec3 glowCol, float tension) {
    vec3 gunmetal = vec3(0.17, 0.21, 0.28);
    vec3 titaniumMid = mix(secCol, priCol, 0.58);
    vec3 titaniumHi = mix(priCol, vec3(0.95, 0.98, 1.0), 0.35);

    vec3 col = mix(gunmetal, titaniumMid, smoothstep(0.06, 0.44, tone));
    col = mix(col, titaniumHi, smoothstep(0.44, 0.82, tone));

    // Directional top-left brushed metal anisotropy
    float brush = sin((uv.x * 0.7 + uv.y * 0.7) * 180.0) * 0.018;
    col += brush;

    // Traveling cyan cyber sheen sweep
    float sheenPos = fract(u_Time * 0.38);
    float diag = uv.x * 0.62 + uv.y * 0.38;
    float sheen = smoothstep(0.08, 0.0, abs(diag - sheenPos)) * 0.35 * (1.0 - nearInk);
    col += mix(priCol, glowCol, 0.55) * sheen * (0.45 + 0.35 * tension);

    col = mix(col, gunmetal * 0.65, nearInk * 0.30);
    return col;
}

// =============================================================================
// SHADOWED HOOD + GLOWING CYBER V-VISOR (Head.png)
// =============================================================================
vec3 renderShadowedFace(vec2 uv, vec3 baseGlow, vec3 hotGlow, float ult, float flare, float tension) {
    vec2 p = uv - vec2(0.50, 0.46);
    float hoodDepth = length(p * vec2(1.15, 0.90));
    vec3 shadowVoid = mix(vec3(0.015, 0.022, 0.038), vec3(0.045, 0.068, 0.115), smoothstep(0.14, 0.56, hoodDepth));
    shadowVoid += baseGlow * (0.06 + ult * 0.16 + flare * 0.07) * smoothstep(0.46, 0.08, hoodDepth);

    // Aggressive cyber V-visor matching reference art
    vec2 vp = uv - vec2(0.50, 0.41);
    float vx = abs(vp.x);
    float vCurve = vp.y - (0.042 - vx * 0.28);
    float slitMask = smoothstep(0.27, 0.23, vx);

    float coreLine = smoothstep(0.016, 0.0025, abs(vCurve)) * slitMask;
    float outerBloom = smoothstep(0.070, 0.0, abs(vCurve)) * smoothstep(0.30, 0.18, vx);

    float intensity = mix(1.15 + tension * 0.30, 2.25, max(ult, clamp(flare * 0.65, 0.0, 1.0)));
    vec3 visorCol = mix(baseGlow, hotGlow, clamp(ult * 0.72 + flare * 0.35 + tension * 0.15, 0.0, 1.0));
    vec3 whiteHot = mix(visorCol, vec3(1.0), 0.78);

    vec3 glow = visorCol * outerBloom * 0.62 * intensity
              + whiteHot * coreLine * 1.25 * intensity;

    if (ult > 0.05 || flare > 0.35) {
        float hStreak = smoothstep(0.012, 0.0, abs(vp.y - 0.032)) * smoothstep(0.38, 0.0, vx);
        glow += visorCol * hStreak * max(ult, flare * 0.55) * 1.05;
    }

    return shadowVoid + glow;
}

// =============================================================================
// CONCENTRIC CHEST ARC-REACTOR CORE (strictly inside Body.png's painted circle)
// =============================================================================
vec3 renderChestReactor(vec2 p, vec3 baseCol, vec3 baseGlow, vec3 hotGlow, float pylon, float tension, float ult) {
    float r = length(p);
    float a = atan(p.y, p.x);

    vec3 activeGlow = mix(baseGlow, hotGlow, max(pylon, ult * 0.75));
    float lockBlend = smoothstep(0.0, 1.0, pylon);

    float rotOuter = mix(u_Time * 1.3, 0.0, lockBlend);
    float segOuter = smoothstep(0.16, 0.28, abs(sin((a + rotOuter) * 1.5)));
    float ringOuter = smoothstep(0.007, 0.0015, abs(r - 0.044)) * segOuter;

    float rotInner = mix(-u_Time * 2.4 + 0.6, 0.0, lockBlend);
    float segInner = smoothstep(0.20, 0.32, abs(cos((a + rotInner) * 2.0)));
    float ringInner = smoothstep(0.006, 0.0015, abs(r - 0.028)) * segInner;

    float corePulse = 0.90 + 0.10 * sin(u_Time * (6.0 + pylon * 10.0));
    float centerNode = smoothstep(0.018, 0.003, r);

    float alignCross = (smoothstep(0.0035, 0.0008, abs(p.x)) + smoothstep(0.0035, 0.0008, abs(p.y)))
                     * smoothstep(0.052, 0.014, r) * lockBlend;

    float energy = (ringOuter * 0.95 + ringInner * 1.15 + centerNode * 1.45 + alignCross * 1.15)
                 * corePulse * (0.95 + tension * 0.30 + pylon * 0.50 + ult * 0.60);

    vec3 housing = mix(vec3(0.08, 0.11, 0.16), baseCol * 0.35, smoothstep(0.055, 0.022, r));
    vec3 coreCol = mix(activeGlow, vec3(1.0), clamp(centerNode * 0.72 + lockBlend * 0.22, 0.0, 0.92));

    return housing + coreCol * energy;
}

void main() {
    vec4 tex = texture(texture0, fragTexCoord);
    vec2 texel = 1.0 / vec2(textureSize(texture0, 0));
    float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));

    vec3 priCol   = (length(u_PrimaryColor)   > 0.01) ? u_PrimaryColor   : vec3(0.92, 0.96, 1.00);
    vec3 secCol   = (length(u_SecondaryColor) > 0.01) ? u_SecondaryColor : vec3(0.16, 0.19, 0.25);
    vec3 baseGlow = (length(u_GlowColor)      > 0.01) ? u_GlowColor      : vec3(0.18, 0.78, 1.00);
    vec3 hotGlow  = (length(u_OverwoundColor) > 0.01) ? u_OverwoundColor : vec3(0.74, 0.97, 1.00);

    float tension = clamp(u_TensionRatio, 0.0, 1.0);
    float pylon   = clamp(u_PylonActive, 0.0, 1.0);
    float flare   = clamp(u_ChargeIntensity, 0.0, 2.0);
    float ult     = clamp(u_UltState, 0.0, 1.0);

    vec3 activeGlow = mix(baseGlow, hotGlow, max(smoothstep(0.75, 1.0, tension), max(pylon * 0.85, ult * 0.75)));

    // =========================================================================
    // PROCEDURAL LASER BOWSTRING & KNOCKED PLASMA ARROW (Bow.png, u_PartMode == 3.0)
    // =========================================================================
    if (abs(u_PartMode - 3.0) < 0.2 && tex.a < 0.20) {
        vec2 tipA = vec2(0.055, 0.845);
        vec2 tipB = vec2(0.845, 0.055);
        vec2 midTip = (tipA + tipB) * 0.5;

        // Pull toward (-1, -1) which rotates to straight backward at -45 deg bow angle
        float drawPull = 0.02 + tension * 0.13 + clamp(flare * 0.05, 0.0, 0.08);
        vec2 pullDir = normalize(vec2(-1.0, -1.0));
        vec2 nockPoint = midTip + pullDir * drawPull;

        float dUpper = sdSegment(fragTexCoord, tipA, nockPoint);
        float dLower = sdSegment(fragTexCoord, nockPoint, tipB);
        float dString = min(dUpper, dLower);

        float laserCore = smoothstep(0.0042, 0.0009, dString);
        float laserHalo = smoothstep(0.0210, 0.0020, dString);
        float flicker = 0.92 + 0.08 * sin(u_Time * 26.0 + (fragTexCoord.x - fragTexCoord.y) * 42.0);

        vec3 outCol = activeGlow * laserHalo * (0.72 + tension * 0.45)
                    + vec3(1.0) * laserCore * 1.45 * flicker;
        float outAlpha = clamp(laserHalo * 0.76 + laserCore, 0.0, 1.0);

        // Energy crackle arcs near limb tips at high tension or active charge
        float arcPower = max(smoothstep(0.45, 1.0, tension), clamp(flare * 0.65, 0.0, 1.0));
        if (arcPower > 0.05) {
            float dTipA = length(fragTexCoord - tipA);
            float dTipB = length(fragTexCoord - tipB);
            float dTipMin = min(dTipA, dTipB);
            float arcWave = sin((fragTexCoord.x - fragTexCoord.y) * 55.0 + u_Time * 34.0);
            float arcMask = smoothstep(0.095, 0.0, dTipMin) * smoothstep(0.60, 0.95, abs(arcWave));
            outCol += activeGlow * arcMask * arcPower * 0.95;
            outAlpha = max(outAlpha, arcMask * arcPower * 0.65);
        }

        // Knocked energy arrow pointing forward along (+1, +1) when winding or charging
        float arrowShow = max(smoothstep(0.18, 0.45, tension), clamp(flare, 0.0, 1.0));
        if (arrowShow > 0.02) {
            vec2 fwd = normalize(vec2(1.0, 1.0));
            vec2 arrowTip = nockPoint + fwd * (0.30 + tension * 0.14);
            float dShaft = sdSegment(fragTexCoord, nockPoint, arrowTip);
            float shaftGlow = smoothstep(0.016, 0.002, dShaft);
            float shaftCore = smoothstep(0.0048, 0.001, dShaft);
            float tipFlare = smoothstep(0.036, 0.004, length(fragTexCoord - arrowTip));
            outCol += (activeGlow * (shaftGlow * 0.85 + tipFlare * 1.15)
                     + vec3(1.0) * (shaftCore * 1.35 + tipFlare * 0.75)) * arrowShow;
            outAlpha = max(outAlpha, clamp((shaftGlow * 0.75 + shaftCore + tipFlare * 0.85) * arrowShow, 0.0, 1.0));
        }

        if (outAlpha > 0.02) {
            finalColor = vec4(outCol, outAlpha) * fragColor;
            return;
        }
        discard;
    }

    if (tex.a < 0.20) discard;

    // Soft outer AA edge + crisp interior black outline preservation (no destructive dilation)
    if (tex.a < 0.82 || luma < 0.14) {
        finalColor = vec4(0.02, 0.024, 0.035, tex.a) * fragColor;
        return;
    }

    float nL = sampleInkLuma(fragTexCoord + vec2(-texel.x, 0.0));
    float nR = sampleInkLuma(fragTexCoord + vec2( texel.x, 0.0));
    float nU = sampleInkLuma(fragTexCoord + vec2(0.0, -texel.y));
    float nD = sampleInkLuma(fragTexCoord + vec2(0.0,  texel.y));
    float nearInk = clamp(1.0 - smoothstep(0.06, 0.36, (nL + nR + nU + nD) * 0.25), 0.0, 1.0);

    // =========================================================================
    // 1. HEAD MODE (Head.png, u_PartMode == 1.0)
    // =========================================================================
    if (abs(u_PartMode - 1.0) < 0.2) {
        if (luma > 0.86) {
            vec3 face = renderShadowedFace(fragTexCoord, baseGlow, hotGlow, ult, flare, tension);
            finalColor = vec4(face, tex.a) * fragColor;
        } else {
            float hoodTone = clamp((luma - 0.16) / 0.56, 0.0, 1.0);
            vec3 hood = shadeTacticalFabric(fragTexCoord, hoodTone * 0.65, nearInk, priCol, secCol, activeGlow, 2.2);
            // Darken lower inner hood brim slightly for reference contrast while preserving seam lines
            float brimDepth = smoothstep(0.42, 0.16, length((fragTexCoord - vec2(0.50, 0.50)) * vec2(1.1, 0.85)));
            hood *= (1.0 - brimDepth * 0.34);
            finalColor = vec4(hood, tex.a) * fragColor;
        }
        return;
    }

    // =========================================================================
    // 2. BODY MODE (Body.png, u_PartMode == 2.0)
    // =========================================================================
    if (abs(u_PartMode - 2.0) < 0.2) {
        // A. Concentric Arc Reactor inside the chest ring (preserving black border & white outer ring)
        vec2 coreP = (fragTexCoord - vec2(0.67, 0.355)) * vec2(0.60, 1.0);
        if (length(coreP) < 0.056 && luma < 0.72) {
            vec3 reactor = renderChestReactor(coreP, priCol, baseGlow, hotGlow, pylon, tension, ult);
            finalColor = vec4(reactor, tex.a) * fragColor;
            return;
        }

        // B. Lower Coat Slit inner armor / tactical trousers (Body.png gray fill inside lower white trim)
        if (fragTexCoord.y > 0.48 && fragTexCoord.x > 0.44 && fragTexCoord.x < 0.67 && luma > 0.58 && luma <= 0.88) {
            vec3 innerArmor = shadeBrushedTitanium(fragTexCoord, clamp((luma - 0.35) / 0.55, 0.0, 1.0), nearInk, priCol, secCol, activeGlow, tension);
            finalColor = vec4(innerArmor, tex.a) * fragColor;
            return;
        }

        // C. White Cyber Piping, Chest Ring Halo, and Upper-Right HUD Micro-Glyphs (luma > 0.88)
        if (luma > 0.88) {
            float isHudBar = step(0.54, fragTexCoord.x) * step(fragTexCoord.y, 0.29);
            float isLowerTrim = step(0.50, fragTexCoord.y) * step(0.42, fragTexCoord.x) * step(fragTexCoord.x, 0.68);
            float flow = fract(fragTexCoord.y * 2.4 - u_Time * (1.4 + tension * 2.4));
            float pulse = smoothstep(0.24, 0.0, abs(flow - 0.5)) * (0.45 + 0.55 * tension);
            float hudFlicker = 0.82 + 0.18 * sin(u_Time * 11.0 + fragTexCoord.x * 45.0);

            vec3 conduit = mix(activeGlow, vec3(1.0), 0.26);
            float boost = (0.95 + pulse * 0.75 + pylon * 0.45 + ult * 0.55) * mix(1.0, hudFlicker * 1.15, isHudBar);
            // Keep lower slit trim crisp silver-white with cyan edge glow
            vec3 slitTrim = mix(priCol, activeGlow, 0.50) * (1.0 + flare * 0.35);
            vec3 outEmit = mix(conduit * boost, slitTrim, isLowerTrim);
            finalColor = vec4(outEmit, tex.a) * fragColor;
            return;
        }

        // D. Armored Trenchcoat, High Collar & Clasps
        float clothTone = clamp((luma - 0.18) / 0.58, 0.0, 1.0);
        // Dark circular lapel clasps (luma < 0.32 near collar base)
        if (luma < 0.32 && fragTexCoord.y < 0.24) {
            vec3 clasp = shadeBrushedTitanium(fragTexCoord, 0.22, nearInk, priCol, secCol, activeGlow, tension);
            finalColor = vec4(clasp, tex.a) * fragColor;
            return;
        }

        float collarSilver = smoothstep(0.22, 0.05, fragTexCoord.y) * 0.22;
        vec3 coat = shadeTacticalFabric(fragTexCoord, clamp(clothTone * 0.78 + collarSilver, 0.0, 1.0), nearInk, priCol, secCol, activeGlow, 3.6);
        finalColor = vec4(coat, tex.a) * fragColor;
        return;
    }

    // =========================================================================
    // 3. RAIL-BOW (Bow.png, 3.0) & CYBER-SHOTGUN (Shotgun.png, 4.0)
    // =========================================================================
    if (abs(u_PartMode - 3.0) < 0.2 || abs(u_PartMode - 4.0) < 0.2) {
        bool isBow = abs(u_PartMode - 3.0) < 0.2;

        // Crisp glowing cyber glyphs, prong emitters & shotgun top rail (luma > 0.86)
        if (luma > 0.86) {
            float wave = 0.85 + 0.15 * sin(u_Time * 12.0 + (fragTexCoord.x + fragTexCoord.y) * 20.0);
            float boost = isBow ? (1.05 + tension * 0.65 + flare * 0.45) : (1.05 + flare * 0.60);
            vec3 emitter = mix(activeGlow, vec3(1.0), 0.38) * wave * boost;
            finalColor = vec4(emitter, tex.a) * fragColor;
            return;
        }

        float tone = clamp((luma - 0.16) / 0.62, 0.0, 1.0);
        vec3 metalCol = shadeBrushedTitanium(fragTexCoord, tone, nearInk, priCol, secCol, activeGlow, tension);

        // Bow limb recessed dark plates & grip: subtle glowing blue internal vents
        if (isBow && tone < 0.24 && nearInk < 0.45) {
            float energyCell = 0.25 + 0.20 * sin(u_Time * 8.0 + (fragTexCoord.x - fragTexCoord.y) * 14.0);
            metalCol += activeGlow * energyCell * (0.55 + tension * 0.75);
        }

        finalColor = vec4(metalCol, tex.a) * fragColor;
        return;
    }

    // =========================================================================
    // 4. LEGS / GREAVES MODE (Left_leg.png & Right_leg.png, u_PartMode == 0.0)
    // =========================================================================
    // Glowing white vertical shin strips (luma > 0.88)
    if (luma > 0.88) {
        float flow = 0.82 + 0.18 * sin(u_Time * 10.0 - fragTexCoord.y * 16.0);
        vec3 strip = mix(activeGlow, vec3(1.0), 0.34) * flow * (1.05 + tension * 0.35 + ult * 0.50);
        finalColor = vec4(strip, tex.a) * fragColor;
        return;
    }

    // Circular knee actuator node (center ~ (0.50, 0.43), dark interior circle)
    vec2 kneeP = (fragTexCoord - vec2(0.50, 0.43)) * vec2(0.76, 1.0);
    float distKnee = length(kneeP);
    if (luma < 0.40 && distKnee < 0.145) {
        float ring = smoothstep(0.032, 0.008, abs(distKnee - 0.088));
        float dotCore = smoothstep(0.045, 0.010, distKnee);
        float pulse = 0.88 + 0.12 * sin(u_Time * 6.5);
        vec3 kneeNode = vec3(0.06, 0.09, 0.14) + mix(activeGlow, vec3(1.0), 0.35) * (ring * 1.15 + dotCore * 0.90) * pulse * (1.0 + tension * 0.35 + ult * 0.45);
        finalColor = vec4(kneeNode, tex.a) * fragColor;
        return;
    }

    // Brushed titanium upper armor plates + dark slate tactical boots/straps
    float legTone = clamp((luma - 0.16) / 0.62, 0.0, 1.0);
    float isArmorPlate = smoothstep(0.42, 0.64, legTone) * step(fragTexCoord.y, 0.84);
    vec3 clothPart = shadeTacticalFabric(fragTexCoord, legTone * 0.72, nearInk, priCol, secCol, activeGlow, 2.8);
    vec3 armorPart = shadeBrushedTitanium(fragTexCoord, legTone, nearInk, priCol, secCol, activeGlow, tension);
    vec3 legCol = mix(clothPart, armorPart, isArmorPlate);

    finalColor = vec4(legCol, tex.a) * fragColor;
}
