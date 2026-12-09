#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;

// Gameplay & Stance/Ability Uniforms
uniform vec3 u_ArmorColor;      // Primary heavy plate color (Cobalt Blue: vec3(0.08, 0.34, 0.82))
uniform vec3 u_ArmorShadow;     // Deep armor recess/underside color (vec3(0.03, 0.10, 0.30))
uniform vec3 u_TrimColor;       // Metallic silver/steel bevels & hammer head (vec3(0.54, 0.60, 0.68))
uniform vec3 u_EnergyColor;     // Visor, chest core, shield & hammer runes (Cyan: vec3(0.22, 0.88, 1.0))
uniform float u_EnergyPulse;    // Extra surge intensity during skills / crouch guard (0.0 .. 2.0)
uniform float u_DamageWear;     // Subtle battle-scratches & edge wear amount (0.0 .. 1.0, default 0.40)

uniform float u_PartMode;       // 0 = Legs, 1 = Head, 2 = Body, 3 = Hammer, 4 = Shield
uniform float u_ArmorFlash;     // 0.0..1.0 driven by IsHyperArmorActive
uniform float u_CrouchGuard;    // 0.0..1.0 driven by crouch Fortress Anchor brace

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
        p = rot * p * 2.04 + vec2(11.3, 5.7);
        amp *= 0.5;
    }
    return v;
}

float sampleInkLuma(vec2 uv) {
    vec4 s = texture(texture0, clamp(uv, 0.0, 1.0));
    if (s.a < 0.25) return 1.0;
    return dot(s.rgb, vec3(0.299, 0.587, 0.114));
}

// Crisp hexagonal pattern for Fortress Aegis / Crouch Guard shield shimmer
float hexGrid(vec2 uv, float scale) {
    vec2 p = uv * scale;
    const vec2 s = vec2(1.0, 1.7320508);
    vec2 hC = floor(p / s) + 0.5;
    vec2 hC2 = floor((p - s * 0.5) / s) + 0.5;
    vec2 a = p - hC * s;
    vec2 b = p - (hC2 + 0.5) * s;
    vec2 gv = (dot(a, a) < dot(b, b)) ? a : b;
    float edgeDist = 0.5 - max(abs(gv.x), dot(abs(gv), normalize(s)));
    return 1.0 - smoothstep(0.02, 0.10, edgeDist);
}

// --- 1. ENERGIZED CORE / VISOR / RUNES (luma > 0.96) ---
vec3 renderEnergyCore(vec2 uv, float borderProx, vec3 glowCol, float surge, float partMode) {
    float pulse = 0.90 + 0.10 * sin(u_Time * 4.5 + uv.y * 8.0);
    float scan  = 0.95 + 0.05 * sin(uv.y * 55.0 - u_Time * 6.0);
    float plasma = fbm(uv * 10.0 + vec2(0.0, -u_Time * 0.8));

    float coreMask = smoothstep(0.95, 0.10, borderProx);
    vec3 col = mix(glowCol * 0.92, min(glowCol * 1.28 + vec3(0.34), vec3(1.05)), coreMask * (0.60 + 0.40 * plasma));

    // Concentric ripple inside Shield's central fortress reactor
    if (abs(partMode - 4.0) < 0.2 && length(uv - vec2(0.50, 0.50)) < 0.24) {
        float rr = length(uv - vec2(0.50, 0.50));
        float rings = 0.78 + 0.22 * sin(rr * 65.0 - u_Time * 7.5);
        col *= rings;
    }

    // Crisp holo-scanline on Head Y-visor
    if (abs(partMode - 1.0) < 0.2) {
        float holo = 0.92 + 0.10 * sin(uv.y * 85.0 - u_Time * 10.0);
        col *= holo;
    }

    col *= pulse * scan * (1.0 + surge * 0.30);
    return col;
}

// --- 2. BRUSHED STEEL / SILVER TRIM & HAMMER HEAD (0.58 < luma <= 0.96) ---
vec3 renderSilverTrim(vec2 uv, float luma, float borderProx, vec3 trimCol, vec3 glowCol, float wear, float surge, float partMode) {
    float tone = clamp((luma - 0.58) / 0.38, 0.0, 1.0);

    float brush = noise2D(vec2(uv.x * 32.0 + uv.y * 12.0, uv.y * 64.0));
    float scratch = smoothstep(0.85, 0.96, noise2D(uv * 42.0 + vec2(3.1, 7.4))) * wear;

    vec3 steelDark = trimCol * 0.42 + vec3(0.02, 0.03, 0.05);
    vec3 steelMid  = trimCol * 0.88;
    vec3 steelHi   = min(trimCol * 1.12 + vec3(0.05), vec3(0.90));

    vec3 col = mix(steelDark, steelMid, smoothstep(0.0, 0.55, tone));
    col = mix(col, steelHi, smoothstep(0.55, 1.0, tone));

    float sweepPos = fract(u_Time * 0.26);
    float diag = uv.x * 0.55 + uv.y * 0.45;
    float spec = smoothstep(0.14, 0.0, abs(diag - sweepPos)) * 0.18;

    float topLight = mix(1.06, 0.78, uv.y);
    col *= topLight * (0.93 + 0.12 * brush);
    col += vec3(0.85, 0.90, 0.96) * spec;

    // Kinetic cyan shock-veins surging along Hammer striking faces on attack
    if (abs(partMode - 3.0) < 0.2 && surge > 0.05) {
        float axis = (uv.x + uv.y) * 0.5;
        float vein = smoothstep(0.68, 0.92, sin(axis * 36.0 - u_Time * 14.0 + noise2D(uv * 16.0) * 2.5));
        col += glowCol * vein * clamp(surge, 0.0, 1.5) * 0.38;
    }

    col = mix(col, steelDark * 0.55, scratch * 0.45);
    col = mix(col, steelDark * 0.48, borderProx * 0.56);
    col += glowCol * (1.0 - borderProx) * (0.04 + surge * 0.06);
    return col;
}

// --- 3. PAINTED HEAVY ARMOR PLATE (0.16 <= luma <= 0.58) ---
vec3 renderArmorPlate(vec2 uv, float luma, float borderProx, vec3 primaryCol, vec3 shadowCol, vec3 glowCol, float wear, float partMode, float surge) {
    float tone = clamp((luma - 0.16) / 0.42, 0.0, 1.0);

    vec3 colDeep = shadowCol;
    vec3 colMid  = primaryCol;
    vec3 colHi   = min(primaryCol * 1.38 + vec3(0.04, 0.08, 0.14), vec3(0.94));

    vec3 baseCol = mix(colDeep, colMid, smoothstep(0.0, 0.52, tone));
    baseCol = mix(baseCol, colHi, smoothstep(0.52, 1.0, tone));

    float macro = fbm(uv * 8.0);
    float grain = noise2D(uv * 42.0);
    float surface = mix(0.91, 1.10, macro * 0.75 + grain * 0.25);

    float cylLight = 1.0 - pow((uv.x - 0.5) * 1.45, 2.0) * 0.28;
    float topLight = mix(1.14, 0.76, uv.y);

    float specBand = exp(-pow((uv.y - 0.24) * 8.0, 2.0)) * smoothstep(0.25, 0.85, tone);

    vec3 col = baseCol * surface * cylLight * topLight;
    col += colHi * specBand * 0.22;

    // Subtle steel knee/bevel catch on Legs
    if (partMode < 0.5 && luma > 0.30 && uv.y > 0.26 && uv.y < 0.66) {
        col += colHi * 0.12;
    }

    float chipNoise = noise2D(uv * 54.0 + vec2(17.2, 9.8));
    float edgeChip = smoothstep(0.84, 0.95, chipNoise) * smoothstep(0.15, 0.65, borderProx) * wear;
    col = mix(col, vec3(0.62, 0.68, 0.76), edgeChip * 0.38);

    col = mix(col, colDeep * 0.44, borderProx * 0.60);

    float rim = smoothstep(0.22, 0.0, uv.y) * (1.0 - borderProx);
    col += mix(colHi, glowCol, 0.30) * rim * (0.16 + surge * 0.10);

    return col;
}

void main()
{
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.25) discard;

    vec3 inkCol = vec3(0.02, 0.02, 0.04);

    // Clean outer sprite anti-aliasing
    if (tex.a < 0.85) {
        finalColor = vec4(inkCol, tex.a) * fragColor;
        return;
    }

    float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));

    // Crisp interior ink outlines (no minNeighborLuma bloat on small Head/Legs panels)
    if (luma < 0.16) {
        finalColor = vec4(inkCol, tex.a) * fragColor;
        return;
    }
    float outlineBlend = smoothstep(0.14, 0.22, luma);

    // 2px ambient occlusion / edge proximity check
    vec2 texel2 = (1.0 / vec2(textureSize(texture0, 0))) * 2.0;
    float nL2 = sampleInkLuma(fragTexCoord + vec2(-texel2.x, 0.0));
    float nR2 = sampleInkLuma(fragTexCoord + vec2( texel2.x, 0.0));
    float nU2 = sampleInkLuma(fragTexCoord + vec2(0.0, -texel2.y));
    float nD2 = sampleInkLuma(fragTexCoord + vec2(0.0,  texel2.y));
    float avgLuma2 = (nL2 + nR2 + nU2 + nD2) * 0.25;
    float nearInkBorder = clamp(1.0 - smoothstep(0.05, 0.45, avgLuma2), 0.0, 1.0);

    vec3 armorCol  = (length(u_ArmorColor)  > 0.01) ? u_ArmorColor  : vec3(0.08, 0.34, 0.82);
    vec3 shadowCol = (length(u_ArmorShadow) > 0.01) ? u_ArmorShadow : vec3(0.03, 0.10, 0.30);
    vec3 trimCol   = (length(u_TrimColor)   > 0.01) ? u_TrimColor   : vec3(0.54, 0.60, 0.68);
    vec3 glowCol   = (length(u_EnergyColor) > 0.01) ? u_EnergyColor : vec3(0.22, 0.88, 1.00);

    float surge  = clamp(u_EnergyPulse, 0.0, 2.0);
    float wear   = clamp(u_DamageWear,  0.0, 1.0);
    float armor  = clamp(u_ArmorFlash,  0.0, 1.0);
    float guard  = clamp(u_CrouchGuard, 0.0, 1.0);

    vec3 outCol;
    if (luma > 0.96) {
        outCol = renderEnergyCore(fragTexCoord, nearInkBorder, glowCol, surge, u_PartMode);
    } else if (luma > 0.58) {
        outCol = renderSilverTrim(fragTexCoord, luma, nearInkBorder, trimCol, glowCol, wear, surge, u_PartMode);
    } else {
        outCol = renderArmorPlate(fragTexCoord, luma, nearInkBorder, armorCol, shadowCol, glowCol, wear, u_PartMode, surge);
    }

    // Fortress Shield hexagonal energy-field shimmer during Crouch Guard / Fortress Aegis
    if (abs(u_PartMode - 4.0) < 0.2) {
        float shieldField = max(guard, smoothstep(0.6, 1.4, surge) * 0.75);
        if (shieldField > 0.01) {
            float hex = hexGrid(fragTexCoord, 9.0);
            float hexWave = 0.65 + 0.35 * sin(length(fragTexCoord - 0.5) * 20.0 - u_Time * 8.0);
            outCol += glowCol * hex * hexWave * shieldField * 0.42;
        }
    }

    // Hyper-armor fortress-aegis shimmer overlay
    if (armor > 0.01) {
        float diag = fract((fragTexCoord.x * 0.80 - fragTexCoord.y * 0.60) - u_Time * 2.5);
        float glint = exp(-pow((diag - 0.5) * 9.0, 2.0));
        float pulse = 0.68 + 0.32 * sin(u_Time * 18.0);
        vec3 armorTint = mix(glowCol, vec3(0.92, 0.98, 1.00), 0.45);
        outCol = mix(outCol, armorTint, clamp(armor * (0.20 * pulse + 0.32 * nearInkBorder), 0.0, 0.65));
        outCol += armorTint * (armor * glint * 0.44);
    }

    finalColor = vec4(mix(inkCol, outCol, outlineBlend), tex.a) * fragColor;
}
