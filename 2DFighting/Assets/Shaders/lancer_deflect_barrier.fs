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
    float fade = 1.0 - smoothstep(0.65, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);

    // Startup snap ring (first 25% of duration)
    float snapT = clamp(t / 0.25, 0.0, 1.0);
    float snapR = mix(0.25, 0.95, 1.0 - pow(1.0 - snapT, 2.0));
    float snapFade = 1.0 - smoothstep(0.3, 1.0, snapT);
    float snapRing = exp(-pow((r - snapR) * 24.0, 2.0)) * snapFade;

    // Counter-rotating broken aerodynamic wind rings
    float aOuter = ang + u_Time * 11.0 + t * 5.0;
    float aInner = ang - u_Time * 14.0 - t * 6.5;

    float outerGap = 0.55 + 0.45 * sin(aOuter * 3.0);
    float innerGap = 0.50 + 0.50 * cos(aInner * 4.0);

    float outerRing = exp(-pow((r - (0.78 + 0.04 * easeOut)) * 26.0, 2.0)) * smoothstep(0.22, 0.72, outerGap);
    float innerRing = exp(-pow((r - 0.58) * 30.0, 2.0)) * smoothstep(0.25, 0.75, innerGap);

    // 8 crisp duelist diamond-rune ticks around perimeter (r ~ 0.70)
    float sector = mod(ang + u_Time * 3.2, 0.785398) - 0.392699; // 8-fold symmetry
    vec2 tickP = vec2(abs(r - 0.69), abs(sector) * 0.69);
    float diamond = 1.0 - smoothstep(0.042, 0.062, tickP.x * 1.1 + tickP.y * 0.95);

    // Translucent jade vortex dome fill
    float domeMask = 1.0 - smoothstep(0.68, 0.80, r);
    float swirlDome = 0.5 + 0.5 * sin(ang * 3.0 - r * 9.0 + u_Time * 12.0);
    float domeFill = domeMask * (0.14 + 0.14 * swirlDome + smoothstep(0.45, 0.78, r) * 0.18);

    float sharp = clamp(snapRing + outerRing + innerRing * 0.9 + diamond * 0.95, 0.0, 1.3);
    float alpha = clamp((domeFill + sharp * 0.92) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.28, 0.94, 0.62);
    vec3 jadeDeep = accent * vec3(0.20, 0.50, 0.44);
    vec3 mintCore = mix(accent, vec3(0.94, 1.00, 0.97), 0.82);

    vec3 col = mix(jadeDeep, accent, clamp(domeFill * 2.2 + innerRing * 0.6, 0.0, 1.0));
    col = mix(col, mintCore, clamp(sharp * 0.82, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
