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

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float easeOut = 1.0 - pow(1.0 - t, 3.0);
    float fade = 1.0 - smoothstep(0.32, 1.0, t);

    // Rising vertical uppercut flame crescent (-Y is up)
    vec2 p = (fragTexCoord - 0.5) * 2.0;
    vec2 cP = p - vec2(-0.38, 0.12);
    float r = length(vec2(cP.x * 1.22, cP.y * 0.64));

    float radius = 0.36 + 0.58 * easeOut;
    float arcRing = exp(-pow((r - radius) / max(0.04, 0.24 * (1.0 - t * 0.45)), 2.0));

    // Keep right & upward rising flame sweep
    float sweepMask = smoothstep(-0.40, 0.35, p.x) * smoothstep(0.75, -0.85, p.y);
    float riseHead = smoothstep(0.85 - easeOut * 1.65, 0.45 - easeOut * 1.65, p.y);

    float crescent = arcRing * sweepMask * (0.40 + 0.60 * riseHead);
    float flameCore = smoothstep(0.50, 0.94, arcRing) * sweepMask;

    // Rising vertical flame streaks & embers
    float spiral = pow(max(0.0, sin(p.y * 16.0 + u_Time * 22.0 + p.x * 8.0) * 0.5 + 0.5), 3.0);
    float innerTail = smoothstep(0.55, 0.05, abs(p.x - 0.10)) * smoothstep(0.85, -0.75, p.y) * spiral * 0.55;

    vec3 accent  = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.00, 0.62, 0.18);
    vec3 hotCore = mix(accent, vec3(1.0, 0.98, 0.80), 0.80);

    vec3 col = accent * (crescent * 1.0 + innerTail) + hotCore * (flameCore * 1.40 + innerTail * 0.35);
    float alpha = clamp((crescent * 0.92 + innerTail * 0.72) * fade, 0.0, 1.0);

    if (alpha < 0.02) discard;
    finalColor = vec4(col * fragColor.rgb, alpha);
}
