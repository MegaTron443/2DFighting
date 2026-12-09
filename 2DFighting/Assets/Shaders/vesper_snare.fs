#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_ScrollSpeed;
uniform vec3 u_AccentColor;

mat2 rot2D(float a) {
    float c = cos(a), s = sin(a);
    return mat2(c, -s, s, c);
}

float sdSegment(vec2 p, vec2 a, vec2 b) {
    vec2 pa = p - a, ba = b - a;
    float h = clamp(dot(pa, ba) / max(dot(ba, ba), 1e-6), 0.0, 1.0);
    return length(pa - ba * h);
}

float sdHexagon(vec2 p, float r) {
    const vec3 k = vec3(-0.866025404, 0.5, 0.577350269);
    p = abs(p);
    p -= 2.0 * min(dot(k.xy, p), 0.0) * k.xy;
    p -= vec2(clamp(p.x, -k.z * r, k.z * r), r);
    return length(p) * sign(p.y);
}

void main() {
    vec2 p = (fragTexCoord - 0.5) * 2.0;

    vec3 glowCol   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.18, 0.78, 1.0);
    vec3 hotCore   = mix(glowCol, vec3(1.0), 0.78);
    vec3 silverMetal = vec3(0.68, 0.76, 0.86);
    vec3 darkMetal   = vec3(0.10, 0.13, 0.19);
    vec3 inkCol      = vec3(0.02, 0.025, 0.035);

    float spin = u_Time * (12.0 + u_ScrollSpeed * 2.0);
    vec2 rp = rot2D(spin) * p;

    // 1. Rotating Holographic Hexagonal Stasis Ring
    vec2 hp = rot2D(-u_Time * 4.5) * p;
    float dHex = abs(sdHexagon(hp, 0.72)) - 0.032;
    float hexRing = smoothstep(0.04, 0.0, dHex);
    float hexGlow = smoothstep(0.14, 0.0, abs(sdHexagon(hp, 0.72))) * 0.45;

    // 2. Crackling Magnetic Tether Arc Linking Orbiting Bola Weights
    vec2 wA = vec2(-0.56, 0.0);
    vec2 wB = vec2( 0.56, 0.0);
    float arcJitter = sin(rp.x * 16.0 + u_Time * 36.0) * 0.09 * smoothstep(0.58, 0.25, abs(rp.x));
    float dTether = sdSegment(vec2(rp.x, rp.y - arcJitter), wA, wB);
    float tetherCore = smoothstep(0.042, 0.006, dTether);
    float tetherHalo = smoothstep(0.16, 0.015, dTether) * 0.75;

    vec3 col = glowCol * (hexGlow + tetherHalo) + hotCore * (hexRing * 0.85 + tetherCore * 1.25);
    float alpha = clamp(hexGlow + hexRing * 0.85 + tetherHalo + tetherCore, 0.0, 1.0);

    // 3. Orbiting Gunmetal / Silver Magnetic Bola Nodes
    float dNodeA = length(rp - wA) - 0.21;
    float dNodeB = length(rp - wB) - 0.21;
    float dNodes = min(dNodeA, dNodeB);
    if (dNodes < 0.05) {
        float shade = clamp(0.5 - (rp.y * 1.8), 0.0, 1.0);
        vec3 metal = mix(darkMetal, silverMetal, shade);
        float eye = smoothstep(-0.06, -0.14, dNodes);
        metal = mix(metal, hotCore * 1.25, eye);
        metal = mix(inkCol, metal, smoothstep(0.035, -0.02, dNodes));
        float nAlpha = smoothstep(0.05, 0.01, dNodes);
        col = mix(col, metal, nAlpha);
        alpha = max(alpha, nAlpha);
    }

    // 4. Center Magnetic Singularity Spark
    float centerGlow = smoothstep(0.24, 0.02, length(p));
    col += hotCore * centerGlow * 0.70;
    alpha = max(alpha, centerGlow * 0.65);

    if (alpha < 0.02) discard;
    finalColor = vec4(col, clamp(alpha, 0.0, 1.0) * fragColor.a);
}
