#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_Progress;
uniform float u_FlipX;
uniform float u_Reverse;
uniform vec3 u_AccentColor;

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float starField(vec2 uv, float density, float thresh) {
    vec2 id = floor(uv * density);
    vec2 gv = fract(uv * density) - 0.5;
    float r = hash21(id);
    if (r < thresh) return 0.0;
    vec2 off = vec2(hash21(id + 11.3), hash21(id + 37.9)) - 0.5;
    return smoothstep(0.20, 0.0, length(gv - off * 0.5)) * (0.65 + 0.35 * sin(u_Time * 7.0 + r * 30.0));
}

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float easeOut = 1.0 - pow(1.0 - t, 3.0);
    float fade = 1.0 - smoothstep(0.45, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    // Downward slash sweep from top-back (-2.0 rad) over forward (+0 rad) to low-front (+1.65 rad)
    // When flip_y = true (upper slash), ShaderQuadVFXRenderer flips Y automatically for upward cleave!
    vec2 c = p - vec2(-0.14, -0.10);
    float r = length(c);
    if (r > 1.25) discard;

    float ang = atan(c.y, c.x); // -PI..PI

    float startA = -2.05;
    float endA = 1.65;
    float headA = mix(startA + 0.35, endA, easeOut);
    float tailA = startA;

    float inArc = step(tailA - 0.12, ang) * step(ang, headA + 0.16);
    float span = max(0.01, headA - tailA);
    float arcPos = clamp((headA - ang) / span, 0.0, 1.5);

    float headTaper = smoothstep(-0.16, 0.14, headA - ang);
    float tailTaper = smoothstep(tailA - 0.10, tailA + 1.05, ang);
    float arcEnv = inArc * headTaper * tailTaper;

    float targetR = mix(0.66, 0.84, easeOut);
    float bladeW = mix(0.04, 0.18, clamp(headTaper * tailTaper, 0.0, 1.0)) * (1.0 - t * 0.32);

    float band = exp(-pow((r - targetR) / max(0.025, bladeW), 2.0)) * arcEnv;

    // Dark obsidian cosmic-void inner rift inside the blade tear
    float voidMask = smoothstep(0.32, 0.78, band);
    float edgeGlow = exp(-pow((r - (targetR + bladeW * 0.44)) * 32.0, 2.0)) * arcEnv * smoothstep(0.65, 0.0, arcPos);
    float innerRim = exp(-pow((r - (targetR - bladeW * 0.42)) * 30.0, 2.0)) * arcEnv * 0.75;

    // Warped gravity-wake filament behind the leading edge
    float wakeR = targetR - 0.14 - arcPos * 0.08;
    float wake = exp(-pow((r - wakeR) * 28.0, 2.0)) * inArc * smoothstep(0.04, 0.45, arcPos) * tailTaper * 0.70;

    float alpha = clamp((band * 0.96 + edgeGlow + innerRim + wake) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.72, 0.28, 1.00);
    vec3 abyss  = vec3(0.04, 0.01, 0.12);
    vec3 whiteHot = mix(accent, vec3(1.0), 0.85);

    float stars = starField(vec2(ang * 2.5 + u_Time * 0.2, r * 4.0), 14.0, 0.72);
    vec3 voidCol = abyss + accent * 0.28 + vec3(0.95, 0.95, 1.0) * stars * 1.4;

    vec3 col = mix(accent, voidCol, voidMask * 0.85);
    col = mix(col, whiteHot, clamp(edgeGlow * 1.1 + innerRim * 0.55 + (1.0 - voidMask) * band * 0.35, 0.0, 1.0));
    col += accent * wake * 0.65;

    finalColor = vec4(col, alpha * fragColor.a);
}
