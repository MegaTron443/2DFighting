#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_ScrollSpeed;
uniform vec3 u_AccentColor;

float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.23);
    return fract(p.x * p.y);
}

float sdBox(vec2 p, vec2 b) {
    vec2 d = abs(p) - b;
    return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
}

float sdDiamond(vec2 p, vec2 b) {
    p = abs(p);
    float h = clamp((-2.0 * dot(p, b) + dot(b, b)) / max(dot(b, b), 1e-6), -1.0, 1.0);
    float d = length(p - 0.5 * b * vec2(1.0 - h, 1.0 + h));
    return d * sign(p.x * b.y + p.y * b.x - b.x * b.y);
}

void main() {
    vec2 p = (fragTexCoord - 0.5) * 2.0;

    vec3 glowCol   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.18, 0.78, 1.0);
    vec3 coreHot   = mix(glowCol, vec3(1.0), 0.72);
    vec3 metalDark = vec3(0.09, 0.12, 0.17);
    vec3 metalHi   = vec3(0.68, 0.76, 0.86);
    vec3 inkCol    = vec3(0.02, 0.025, 0.035);

    float pulse = 0.88 + 0.12 * sin(u_Time * 8.0);
    float bob   = sin(u_Time * 4.5) * 0.035;

    // 1. Vertical Holographic Telemetry Beam
    float beamWidth = 0.16 + 0.04 * sin(u_Time * 13.0 - p.y * 10.0);
    float beamMask = smoothstep(beamWidth, 0.0, abs(p.x)) * smoothstep(0.18, -0.98, p.y);
    float scan = 0.68 + 0.32 * sin(p.y * 28.0 + u_Time * 15.0);
    vec3 col = mix(glowCol, coreHot, smoothstep(0.06, 0.0, abs(p.x))) * beamMask * scan * 0.90;
    float alpha = beamMask * 0.74;

    // 2. Ground Anchor Clamp + Brushed Silver Emitter Prongs
    float dBase  = sdBox(p - vec2(0.0, 0.84), vec2(0.76 - max(0.0, 0.84 - p.y) * 0.8, 0.13));
    float dSpike = sdDiamond(p - vec2(0.0, 0.58), vec2(0.32, 0.36));
    float dChassis = min(dBase, dSpike);

    float dProngL = sdBox(p - vec2(-0.34, -0.42 + bob * 0.6), vec2(0.08, 0.22));
    float dProngR = sdBox(p - vec2( 0.34, -0.42 + bob * 0.6), vec2(0.08, 0.22));
    float dMetal = min(dChassis, min(dProngL, dProngR));

    if (dMetal < 0.06) {
        float shade = smoothstep(-0.35, 0.35, -p.x) * 0.65 + 0.35;
        vec3 chassisCol = mix(metalDark, metalHi, shade);
        float slit = smoothstep(0.065, 0.01, abs(p.x)) * step(0.32, p.y) * step(p.y, 0.78);
        chassisCol = mix(chassisCol, coreHot * pulse, slit);
        chassisCol = mix(inkCol, chassisCol, smoothstep(0.04, -0.02, dMetal));
        float mAlpha = smoothstep(0.06, 0.02, dMetal);
        col = mix(col, chassisCol, mAlpha);
        alpha = max(alpha, mAlpha);
    }

    // 3. Orbiting Dual Gyro Rings
    vec2 corePos = p - vec2(0.0, -0.12 + bob);
    float dRingOuter = abs(length(corePos * vec2(1.0, 2.7)) - 0.68) - 0.045;
    float dRingInner = abs(length(corePos * vec2(1.4, 2.2)) - 0.44) - 0.032;
    float dRings = min(dRingOuter, dRingInner);
    if (dRings < 0.05) {
        vec3 ringCol = mix(inkCol, mix(metalHi, glowCol, 0.72), smoothstep(0.04, -0.01, dRings));
        float rAlpha = smoothstep(0.05, 0.01, dRings);
        col = mix(col, ringCol, rAlpha);
        alpha = max(alpha, rAlpha);
    }

    // 4. Crackling Arc Between Top Prongs
    float arcY = -0.42 + bob * 0.6 + sin(p.x * 26.0 + u_Time * 28.0) * 0.045;
    float prongSpan = step(abs(p.x), 0.30);
    float prongArc = smoothstep(0.035, 0.005, abs(p.y - arcY)) * prongSpan;
    col += coreHot * prongArc * 0.85;
    alpha = max(alpha, prongArc * 0.75);

    // 5. Floating Plasma Diamond Core
    float dCore = sdDiamond(corePos, vec2(0.30, 0.24));
    if (dCore < 0.06) {
        float inner = smoothstep(0.0, -0.16, dCore);
        vec3 plasma = mix(glowCol, coreHot, inner) * (1.15 + 0.25 * pulse);
        plasma = mix(inkCol, plasma, smoothstep(0.04, -0.02, dCore));
        float cAlpha = smoothstep(0.06, 0.02, dCore);
        col = mix(col, plasma, cAlpha);
        alpha = max(alpha, cAlpha);
    }

    // 6. Ground Contact Energy Ripple
    float groundWave = fract(u_Time * 1.45);
    float ringDist = length((p - vec2(0.0, 0.90)) * vec2(1.0, 3.2));
    float pulseRing = smoothstep(0.06, 0.0, abs(ringDist - groundWave * 0.95)) * (1.0 - groundWave);
    col += glowCol * pulseRing * 0.95;
    alpha = max(alpha, pulseRing * 0.82);

    if (alpha < 0.02) discard;
    finalColor = vec4(col, clamp(alpha, 0.0, 1.0) * fragColor.a);
}
