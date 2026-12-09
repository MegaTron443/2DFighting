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

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float easeOut = 1.0 - pow(1.0 - t, 3.0);
    float fade = 1.0 - smoothstep(0.45, 1.0, t);

    // Sweeping blunt warhammer shock-arc (flip_y = true handled by ShaderQuadVFXRenderer for upward swing)
    vec2 p = (fragTexCoord - 0.5) * 2.0;
    vec2 c = p - vec2(-0.14, -0.10);
    float r = length(c);
    if (r > 1.25) discard;

    float ang = atan(c.y, c.x);

    float startA = -2.05;
    float endA = 1.65;
    float headA = mix(startA + 0.35, endA, easeOut);
    float tailA = startA;

    float inArc = step(tailA - 0.12, ang) * step(ang, headA + 0.16);
    float span = max(0.01, headA - tailA);
    float arcPos = clamp((headA - ang) / span, 0.0, 1.5);

    float headTaper = smoothstep(-0.16, 0.14, headA - ang);
    float tailTaper = smoothstep(tailA - 0.10, tailA + 1.15, ang);
    float arcEnv = inArc * headTaper * tailTaper;

    // Broad heavy blunt energy wave + jagged tectonic ripple
    float ripple = sin(ang * 10.0 - u_Time * 16.0) * 0.035;
    float targetR = mix(0.64, 0.84, easeOut) + ripple;
    float bladeW = mix(0.06, 0.22, clamp(headTaper * tailTaper, 0.0, 1.0)) * (1.0 - t * 0.30);

    float band = exp(-pow((r - targetR) / max(0.03, bladeW), 2.0)) * arcEnv;
    float impactCrest = exp(-pow((r - (targetR + bladeW * 0.40)) * 28.0, 2.0)) * arcEnv * smoothstep(0.65, 0.0, arcPos);

    // Trailing shock wake + angular sparks
    float wakeR = targetR - 0.16 - arcPos * 0.08;
    float wake = exp(-pow((r - wakeR) * 24.0, 2.0)) * inArc * smoothstep(0.04, 0.45, arcPos) * tailTaper * 0.72;

    vec2 sUV = vec2(ang * 8.0 + t * 12.0, r * 12.0);
    float sRnd = hash21(floor(sUV));
    vec2 sCell = fract(sUV) - 0.5;
    float sparks = (sRnd > 0.82) ? smoothstep(0.28, 0.04, length(sCell)) * band * 0.85 : 0.0;

    float alpha = clamp((band * 0.95 + impactCrest + wake + sparks) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.22, 0.88, 1.00);
    vec3 cobalt   = vec3(0.08, 0.34, 0.86);
    vec3 whiteHot = mix(accent, vec3(1.0), 0.88);

    vec3 col = mix(cobalt, accent, clamp(band + wake * 0.8, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(impactCrest * 1.1 + band * 0.35 + sparks, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
