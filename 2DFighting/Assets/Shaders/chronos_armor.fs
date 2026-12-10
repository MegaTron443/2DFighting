#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;

// --- Chronos State & Part Uniforms (linked to chronos.lua) ---
uniform float u_PartMode;         // 0.0 = Legs, 1.0 = Head, 2.0 = Body, 3.0 = Rapier
uniform float u_OverclockMix;     // 0.0 -> 1.0
uniform float u_MaxOverclockMix;  // 0.0 -> 1.0
uniform float u_TiredMix;         // 0.0 -> 1.0
uniform float u_AttackIntensity;  // 0.0 -> 2.0
uniform float u_TimeStopGlow;     // 0.0 -> 1.0

float sampleInkLuma(vec2 uv) {
    vec4 s = texture(texture0, clamp(uv, 0.0, 1.0));
    if (s.a < 0.25) return 1.0;
    vec3 rgb = clamp(s.rgb / max(s.a, 0.001), 0.0, 1.0);
    return dot(rgb, vec3(0.299, 0.587, 0.114));
}

void main() {
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.25) discard;

    vec3 inkCol = vec3(0.03, 0.025, 0.055);
    float oc = clamp(u_OverclockMix, 0.0, 1.0);
    float maxOc = clamp(u_MaxOverclockMix, 0.0, 1.0);
    float tired = clamp(u_TiredMix, 0.0, 1.0);
    float atk = clamp(u_AttackIntensity, 0.0, 2.0);
    float ts = clamp(u_TimeStopGlow, 0.0, 1.0);

    // Snap semi-transparent outer AA fringe to clean ink to prevent white halos
    if (tex.a < 0.85) {
        vec3 aaInk = mix(inkCol, vec3(0.22, 0.04, 0.16), max(oc * 0.35, maxOc * 0.65));
        finalColor = vec4(aaInk, tex.a) * fragColor;
        return;
    }

    vec3 rgb = clamp(tex.rgb / max(tex.a, 0.001), 0.0, 1.0);
    float luma = dot(rgb, vec3(0.299, 0.587, 0.114));

    vec2 texel = 1.0 / max(vec2(textureSize(texture0, 0)), vec2(64.0));
    float lN = sampleInkLuma(fragTexCoord + vec2(0.0, -texel.y));
    float lS = sampleInkLuma(fragTexCoord + vec2(0.0,  texel.y));
    float lE = sampleInkLuma(fragTexCoord + vec2( texel.x, 0.0));
    float lW = sampleInkLuma(fragTexCoord + vec2(-texel.x, 0.0));
    float minNeighbor = min(min(lN, lS), min(lE, lW));
    float nearInk = 1.0 - smoothstep(0.06, 0.20, minNeighbor);

    // Core Neon Pink Palette (#FF3B9A / #FF66B8)
    vec3 neonPink = vec3(1.00, 0.23, 0.60);
    vec3 hotPink  = vec3(1.00, 0.45, 0.76);
    vec3 paleRose = vec3(0.54, 0.44, 0.51);
    vec3 iceEdge  = vec3(0.86, 0.94, 1.00);

    // Active energy state tint & animation wave
    float speedFreq = mix(3.2, 11.5, max(oc, maxOc));
    float pulse = 0.86 + 0.14 * sin(u_Time * speedFreq - fragTexCoord.y * 7.5 + fragTexCoord.x * 4.0);
    float flicker = 0.48 + 0.52 * step(0.28, fract(sin(floor(u_Time * 16.0) * 19.37) * 4375.8));
    float tiredDrop = mix(1.0, 0.42 * flicker + 0.12, tired);

    // Emissive mask (strictly luma > 0.935 so metallic white armor stays crisp!)
    float energyMask = smoothstep(0.935, 0.975, luma);

    // Material classification across sprite gray bands
    float inkMask = 1.0 - smoothstep(0.04, 0.10, luma);
    if (luma < 0.08 && minNeighbor < 0.08) {
        inkMask = 1.0;
    }

    // --- Procedural Metallic Surface Normals & Studio Environment Reflection ---
    // Luminance bevel slope clamped to avoid harsh spikes on outline borders
    float gx = clamp(lW - lE, -0.35, 0.35);
    float gy = clamp(lN - lS, -0.35, 0.35);

    // Cylindrical/spherical part curvature (tighter across X silhouette, gentler across Y)
    vec2 curved = (fragTexCoord - vec2(0.5)) * vec2(1.45, 0.95);
    if (u_PartMode > 2.5) {
        // Rapier blade bevel along its diagonal axis
        float bladeCross = (fragTexCoord.x - fragTexCoord.y);
        curved = vec2(bladeCross * 1.35, (fragTexCoord.y - 0.5) * 0.75);
    }

    // Anisotropic brushed metal micro-grain
    float brushCoord = (u_PartMode > 2.5)
        ? (fragTexCoord.x * 0.707 + fragTexCoord.y * 0.707) * 210.0
        : (fragTexCoord.x * 0.25 + fragTexCoord.y * 0.96) * 175.0;
    float grain = sin(brushCoord) * 0.5 + sin(brushCoord * 2.3 + 1.1) * 0.5;

    vec3 N = normalize(vec3(
        curved.x + gx * 2.8 + grain * 0.08,
        curved.y + gy * 2.8,
        0.86
    ));

    // View & Dual Studio Lights
    vec3 V  = vec3(0.0, 0.0, 1.0);
    vec3 L1 = normalize(vec3(-0.48, -0.58, 0.66)); // Top-left key light
    vec3 L2 = normalize(vec3( 0.68,  0.25, 0.69)); // Right metallic fill/rim
    vec3 H1 = normalize(L1 + V);
    vec3 H2 = normalize(L2 + V);

    float ndotl1 = clamp(dot(N, L1), 0.0, 1.0);
    float ndoth1 = max(dot(N, H1), 0.0);
    float ndoth2 = max(dot(N, H2), 0.0);
    float fresnel = pow(clamp(1.0 - max(N.z, 0.0), 0.0, 1.0), 2.5);

    // Reflected studio horizon coordinate (-1..1) + subtle living chrome sweep
    vec3 R = reflect(-V, N);
    float sweepPhase = sin(u_Time * 0.9) * 0.08;
    float envCoord = clamp(R.y + R.x * 0.22 + sweepPhase, -1.0, 1.0);

    // 3-band crisp studio chrome gradient: cool-steel trough -> satin mid -> bright chrome sky
    float envMidBand = smoothstep(-0.55, 0.05, envCoord);
    float envSkyBand = smoothstep( 0.02, 0.58, envCoord);
    // Sharp metallic horizon band highlight around R.y ~= 0
    float horizonGlint = exp(-pow((envCoord + 0.02) * 5.2, 2.0));

    // Dual Blinn-Phong specular lobes (tired dulls specular sharpness)
    float sharpExp = mix(42.0, 10.0, tired);
    float broadExp = mix(9.0, 4.0, tired);
    float specSharp = pow(ndoth1, sharpExp) * mix(1.0, 0.25, tired);
    float specBroad = pow(ndoth1, broadExp) * mix(1.0, 0.45, tired);
    float specRim   = pow(ndoth2, mix(24.0, 8.0, tired)) * mix(1.0, 0.30, tired);

    // State reflection tint (white/silver -> neon pink in Overclock -> iridescent prism in Max -> pewter in Tired)
    vec3 stateRimTint = mix(iceEdge, neonPink, clamp(0.18 + oc * 0.68 + maxOc * 0.85 + ts * 0.30, 0.0, 1.0));
    if (maxOc > 0.02) {
        float prism = 0.5 + 0.5 * sin(u_Time * 14.0 - fragTexCoord.y * 16.0 + R.x * 4.0);
        stateRimTint = mix(stateRimTint, mix(neonPink, iceEdge, prism), maxOc * 0.85);
    }

    // 1. Dark Gunmetal Visor / Undersuit (luma 0.08..0.24)
    float suitT = smoothstep(0.08, 0.24, luma);
    vec3 suitBase = mix(vec3(0.075, 0.088, 0.135), vec3(0.16, 0.185, 0.27), suitT);
    vec3 undersuit = suitBase * (0.72 + 0.38 * ndotl1)
                   + vec3(0.32, 0.38, 0.52) * specSharp * 0.28
                   + stateRimTint * fresnel * (0.14 + oc * 0.20 + maxOc * 0.32);
    if (u_PartMode > 0.5 && u_PartMode < 1.5) {
        // Visor interior glow bounce from neon-pink eyes
        float eyeDist = length((fragTexCoord - vec2(0.50, 0.56)) * vec2(1.0, 1.45));
        float visorGlow = smoothstep(0.36, 0.04, eyeDist) * (0.28 + oc * 0.32 + maxOc * 0.50 + ts * 0.35) * tiredDrop;
        undersuit += neonPink * visorGlow;
    }

    // 2. Machined Anodized Titanium-Slate Joints / Belt / Grip (luma 0.24..0.44)
    float slateT = smoothstep(0.24, 0.44, luma);
    vec3 jointTrough = vec3(0.086, 0.110, 0.169); // #161C2B
    vec3 jointMid    = vec3(0.200, 0.243, 0.341); // #333E57
    vec3 jointEnv    = mix(jointTrough, jointMid, envMidBand);
    jointEnv = mix(jointEnv, vec3(0.36, 0.42, 0.56), envSkyBand * 0.72);
    vec3 jointSlate = mix(jointEnv, vec3(0.24, 0.28, 0.39), slateT * 0.45)
                    + vec3(0.55, 0.62, 0.78) * (specBroad * 0.16 + specSharp * 0.42 + horizonGlint * 0.10)
                    + stateRimTint * (fresnel * 0.18 + specRim * 0.15) * (0.35 + oc * 0.45 + maxOc * 0.65);

    // 3. Brushed Polished Steel / Metallic Trim / Rapier Silver (luma 0.44..0.72)
    float steelT = smoothstep(0.44, 0.72, luma);
    vec3 steelTrough = vec3(0.180, 0.208, 0.282); // #2E3548
    vec3 steelMid    = vec3(0.463, 0.518, 0.627); // #7684A0
    vec3 steelPeak   = vec3(0.902, 0.933, 0.980); // #E6EEFA
    vec3 steelEnv = mix(steelTrough, steelMid, envMidBand);
    steelEnv = mix(steelEnv, steelPeak, envSkyBand * 0.82);
    steelEnv = mix(steelEnv, steelMid * (0.75 + 0.50 * steelT), 0.28);
    steelEnv += grain * 0.025;

    float steelRazor = pow(ndoth1, mix(56.0, 14.0, tired)) * mix(1.0, 0.22, tired);
    float sheenSweep = smoothstep(0.08, 0.0, abs((fragTexCoord.x * 0.55 + fragTexCoord.y * 0.45) - fract(u_Time * 0.48)));
    vec3 steelCol = steelEnv * (0.72 + 0.38 * ndotl1)
                  + vec3(0.94, 0.97, 1.00) * (steelRazor * 0.75 + specBroad * 0.22 + horizonGlint * 0.22)
                  + mix(iceEdge, neonPink, 0.38 + maxOc * 0.42) * sheenSweep * (0.32 + oc * 0.28 + maxOc * 0.45) * mix(1.0, 0.25, tired)
                  + stateRimTint * (fresnel * 0.26 + specRim * 0.25);

    // 4. White-Titanium / Pearl-Chrome Metallic Plate Armor (luma 0.72..0.935)
    float plateT = smoothstep(0.72, 0.92, luma);
    vec3 plateTrough = vec3(0.455, 0.510, 0.620); // #74829E cool steel shadow reflection
    vec3 plateMid    = vec3(0.776, 0.820, 0.894); // #C6D1E4 crisp satin titanium
    vec3 plateLit    = vec3(0.957, 0.973, 1.000); // #F4F8FF bright pearl chrome
    vec3 platePure   = vec3(1.000, 1.000, 1.000); // #FFFFFF white specular blade

    // High-contrast metallic environment curve keeping bright white futuristic armor readability
    vec3 plateEnv = mix(plateTrough, plateMid, clamp(envMidBand * 0.88 + plateT * 0.28, 0.0, 1.0));
    plateEnv = mix(plateEnv, plateLit, clamp(envSkyBand * 0.86 + ndotl1 * 0.30, 0.0, 1.0));
    plateEnv += grain * 0.014;

    vec3 metallicPlate = plateEnv
                       + platePure * (specSharp * 0.58 + specBroad * 0.26 + horizonGlint * 0.18)
                       + mix(iceEdge, hotPink, clamp(0.15 + oc * 0.55 + maxOc * 0.70, 0.0, 0.90))
                         * sheenSweep * (0.16 + oc * 0.22 + maxOc * 0.34) * mix(1.0, 0.20, tired);

    // Metallic Fresnel & neon-pink bevel reflection during active combat states
    float platePinkRim = (fresnel * 0.75 + specRim * 0.55) * (1.0 - nearInk * 0.55)
                       * (0.16 + oc * 0.45 + maxOc * 0.65 + atk * 0.22 + ts * 0.30);
    metallicPlate = mix(metallicPlate, mix(iceEdge, hotPink, clamp(0.35 + oc * 0.45 + maxOc * 0.55, 0.0, 1.0)),
                        clamp(platePinkRim * 0.42, 0.0, 0.52));

    // Maximum Overclock iridescent prism sheen across metallic plates
    if (maxOc > 0.02) {
        float prism = 0.5 + 0.5 * sin(u_Time * 14.0 - fragTexCoord.y * 16.0 + R.y * 5.0);
        metallicPlate += mix(neonPink, iceEdge, prism) * maxOc * (0.12 + 0.16 * (1.0 - nearInk) + 0.12 * fresnel);
    }

    // 5. Combine shaded non-emissive zones
    vec3 shaded = undersuit;
    shaded = mix(shaded, jointSlate,    step(0.24, luma));
    shaded = mix(shaded, steelCol,      step(0.44, luma));
    shaded = mix(shaded, metallicPlate, step(0.72, luma));

    // Oxidized pewter dulling when Tired
    if (tired > 0.01) {
        float lumS = dot(shaded, vec3(0.299, 0.587, 0.114));
        vec3 tiredPewter = mix(shaded, vec3(lumS) * vec3(0.74, 0.71, 0.77), 0.62);
        shaded = mix(shaded, tiredPewter, tired);
    }

    // 6. Neon-Pink Temporal Energy Accents (Eyes, Hourglass Core, Armor Vents, Rapier Core)
    vec3 energyBase = mix(neonPink, hotPink, clamp(0.25 + oc * 0.45 + atk * 0.25, 0.0, 1.0));
    vec3 energyHot  = mix(energyBase, vec3(1.0), clamp(0.18 + maxOc * 0.65 + oc * 0.22 + ts * 0.30, 0.0, 0.85));

    // Rapier gets traveling blade current along diagonal shaft
    if (u_PartMode > 2.5) {
        float bladeDiag = clamp((fragTexCoord.x + fragTexCoord.y) * 0.5, 0.0, 1.0);
        float surge = smoothstep(0.16, 0.0, abs(bladeDiag - fract(u_Time * mix(0.85, 2.6, max(oc, maxOc)))));
        energyHot = mix(energyHot, vec3(1.0), surge * (0.45 + oc * 0.35 + maxOc * 0.45));
    }

    vec3 energyCol = mix(energyBase, energyHot, pulse * 0.55 + maxOc * 0.35)
                   * (1.05 + oc * 0.35 + maxOc * 0.55 + atk * 0.20 + ts * 0.25);
    energyCol = mix(energyCol, paleRose * (0.55 + 0.45 * flicker), tired);
    energyCol *= tiredDrop + (1.0 - tired) * (1.0 - tiredDrop);

    vec3 finalCol = mix(shaded, clamp(energyCol, 0.0, 1.35), energyMask);

    // Apply crisp ink outlines last (keep thin glowing seams clean)
    float seamKeep = 1.0 - smoothstep(0.45, 0.85, energyMask);
    vec3 outlineTint = mix(inkCol, vec3(0.24, 0.04, 0.18), max(oc * 0.25, maxOc * 0.50));
    finalCol = mix(finalCol, outlineTint, inkMask * seamKeep);

    // Subtle ambient occlusion near interior ink seams on metallic armor
    finalCol = mix(finalCol, finalCol * 0.78, nearInk * step(0.44, luma) * seamKeep * 0.58);

    finalColor = vec4(clamp(finalCol, 0.0, 1.0), tex.a) * fragColor;
}
