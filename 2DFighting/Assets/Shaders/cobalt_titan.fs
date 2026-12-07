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
uniform float u_EnergyPulse;    // Extra surge intensity during shield bash / hammer slam / crouch guard (0.0 .. 2.0)
uniform float u_DamageWear;     // Subtle battle-scratches & edge wear amount (0.0 .. 1.0, default 0.40)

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

// --- 1. ENERGIZED CORE / VISOR / RUNES (Strict pure white: luma > 0.96) ---
vec3 renderEnergyCore(vec2 uv, float borderProx, vec3 glowCol, float surge) {
    float pulse = 0.90 + 0.10 * sin(u_Time * 4.5 + uv.y * 8.0);
    float scan = 0.95 + 0.05 * sin(uv.y * 55.0 - u_Time * 6.0);
    float plasma = fbm(uv * 10.0 + vec2(0.0, -u_Time * 0.8));

    float coreMask = smoothstep(0.95, 0.10, borderProx);
    vec3 col = mix(glowCol * 0.92, min(glowCol * 1.25 + vec3(0.32), vec3(1.05)), coreMask * (0.60 + 0.40 * plasma));
    col *= pulse * scan * (1.0 + surge * 0.30);

    return col;
}

// --- 2. BRUSHED STEEL / SILVER TRIM & HAMMER HEAD (0.58 < luma <= 0.96) ---
vec3 renderSilverTrim(vec2 uv, float luma, float borderProx, vec3 trimCol, vec3 glowCol, float wear) {
    float tone = clamp((luma - 0.58) / 0.38, 0.0, 1.0);

    // Brushed metallic grain + subtle battle scratches
    float brush = noise2D(vec2(uv.x * 32.0 + uv.y * 12.0, uv.y * 64.0));
    float scratch = smoothstep(0.85, 0.96, noise2D(uv * 42.0 + vec2(3.1, 7.4))) * wear;

    // Controlled steel value range so hammer heads & shoulders stay shaded steel instead of blown-out white
    vec3 steelDark = trimCol * 0.42 + vec3(0.02, 0.03, 0.05);
    vec3 steelMid  = trimCol * 0.86;
    vec3 steelHi   = min(trimCol * 1.08 + vec3(0.05), vec3(0.88));

    vec3 col = mix(steelDark, steelMid, smoothstep(0.0, 0.55, tone));
    col = mix(col, steelHi, smoothstep(0.55, 1.0, tone));

    // Subtle anisotropic highlight sweep across bevels
    float sweepPos = fract(u_Time * 0.25);
    float diag = uv.x * 0.55 + uv.y * 0.45;
    float spec = smoothstep(0.14, 0.0, abs(diag - sweepPos)) * 0.16;

    float topLight = mix(1.06, 0.78, uv.y);
    col *= topLight * (0.93 + 0.12 * brush);
    col += vec3(0.85, 0.90, 0.96) * spec;

    // Darken micro-scratches & ink crease ambient occlusion
    col = mix(col, steelDark * 0.55, scratch * 0.50);
    col = mix(col, steelDark * 0.48, borderProx * 0.62);

    // Faint energy bounce reflection
    col += glowCol * (1.0 - borderProx) * 0.03;
    return col;
}

// --- 3. PAINTED HEAVY ARMOR PLATE (0.18 <= luma <= 0.58) ---
vec3 renderArmorPlate(vec2 uv, float luma, float borderProx, vec3 primaryCol, vec3 shadowCol, vec3 glowCol, float wear) {
    float tone = clamp((luma - 0.18) / 0.40, 0.0, 1.0);

    vec3 colDeep = shadowCol;
    vec3 colMid  = primaryCol;
    vec3 colHi   = min(primaryCol * 1.36 + vec3(0.04, 0.08, 0.13), vec3(0.92));

    vec3 baseCol = mix(colDeep, colMid, smoothstep(0.0, 0.52, tone));
    baseCol = mix(baseCol, colHi, smoothstep(0.52, 1.0, tone));

    // Metallic clear-coat variation + fine paint grain
    float macro = fbm(uv * 8.0);
    float grain = noise2D(uv * 46.0);
    float surface = mix(0.89, 1.12, macro * 0.75 + grain * 0.25);

    // Cylindrical shoulder/torso volume + overhead directional light
    float cylLight = 1.0 - pow((uv.x - 0.5) * 1.45, 2.0) * 0.30;
    float topLight = mix(1.14, 0.74, uv.y);

    // Controlled specular band on upper curved surfaces
    float specBand = exp(-pow((uv.y - 0.24) * 8.0, 2.0)) * smoothstep(0.25, 0.85, tone);

    vec3 col = baseCol * surface * cylLight * topLight;
    col += colHi * specBand * 0.20;

    // Battle-worn steel edge chips near panel seams
    float chipNoise = noise2D(uv * 54.0 + vec2(17.2, 9.8));
    float edgeChip = smoothstep(0.82, 0.94, chipNoise) * smoothstep(0.15, 0.65, borderProx) * wear;
    col = mix(col, vec3(0.62, 0.68, 0.76), edgeChip * 0.45);

    // Ambient occlusion right against black ink borders
    col = mix(col, colDeep * 0.42, borderProx * 0.68);

    // Subtle top rim catchlight
    float rim = smoothstep(0.20, 0.0, uv.y) * (1.0 - borderProx);
    col += mix(colHi, glowCol, 0.25) * rim * 0.14;

    return col;
}

void main()
{
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.25) discard;

    // Keep outer sprite anti-aliasing clean and dark
    if (tex.a < 0.85) {
        finalColor = vec4(0.02, 0.02, 0.04, tex.a) * fragColor;
        return;
    }

    vec2 texel = 1.0 / vec2(textureSize(texture0, 0));
    float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));

    // Protect black ink outlines from anti-aliasing halos
    float nL = sampleInkLuma(fragTexCoord + vec2(-texel.x, 0.0));
    float nR = sampleInkLuma(fragTexCoord + vec2( texel.x, 0.0));
    float nU = sampleInkLuma(fragTexCoord + vec2(0.0, -texel.y));
    float nD = sampleInkLuma(fragTexCoord + vec2(0.0,  texel.y));
    float minNeighborLuma = min(min(nL, nR), min(nU, nD));

    if (luma < 0.18 || (luma < 0.90 && minNeighborLuma < 0.12)) {
        finalColor = vec4(0.02, 0.02, 0.04, tex.a) * fragColor;
        return;
    }

    // 2px ambient occlusion / edge proximity check
    float nL2 = sampleInkLuma(fragTexCoord + vec2(-texel.x * 2.0, 0.0));
    float nR2 = sampleInkLuma(fragTexCoord + vec2( texel.x * 2.0, 0.0));
    float nU2 = sampleInkLuma(fragTexCoord + vec2(0.0, -texel.y * 2.0));
    float nD2 = sampleInkLuma(fragTexCoord + vec2(0.0,  texel.y * 2.0));
    float avgLuma2 = (nL2 + nR2 + nU2 + nD2) * 0.25;
    float nearInkBorder = clamp(1.0 - smoothstep(0.05, 0.45, avgLuma2), 0.0, 1.0);

    vec3 armorCol  = (length(u_ArmorColor)  > 0.01) ? u_ArmorColor  : vec3(0.08, 0.34, 0.82);
    vec3 shadowCol = (length(u_ArmorShadow) > 0.01) ? u_ArmorShadow : vec3(0.03, 0.10, 0.30);
    vec3 trimCol   = (length(u_TrimColor)   > 0.01) ? u_TrimColor   : vec3(0.54, 0.60, 0.68);
    vec3 glowCol   = (length(u_EnergyColor) > 0.01) ? u_EnergyColor : vec3(0.22, 0.88, 1.00);
    float surge    = clamp(u_EnergyPulse, 0.0, 2.0);
    float wear     = clamp(u_DamageWear,  0.0, 1.0);

    vec3 outCol;

    // 1. Strict Pure White (#FFFFFF) -> Glowing Visor, Chest Diamonds, Belt/Shield Cores, Hammer Runes
    if (luma > 0.96) {
        outCol = renderEnergyCore(fragTexCoord, nearInkBorder, glowCol, surge);
    }
    // 2. Light Silver-Grey (0.58..0.96) -> Brushed Steel Shoulder Pads, Shield Bevels, Hammer Head
    else if (luma > 0.58) {
        outCol = renderSilverTrim(fragTexCoord, luma, nearInkBorder, trimCol, glowCol, wear);
    }
    // 3. Mid-to-Dark Grey (0.18..0.58) -> Painted Heavy Armor Plates, Helmet Shell, Legs, Shield Body
    else {
        outCol = renderArmorPlate(fragTexCoord, luma, nearInkBorder, armorCol, shadowCol, glowCol, wear);
    }

    finalColor = vec4(outCol, tex.a) * fragColor;
}
