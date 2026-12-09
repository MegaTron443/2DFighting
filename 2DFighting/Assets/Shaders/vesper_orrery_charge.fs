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
    float fade = smoothstep(0.0, 0.15, t) * (1.0 - smoothstep(0.65, 1.0, t));

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    float a = atan(p.y, p.x);

    vec3 glowCol = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.40, 0.90, 1.0);
    vec3 hotCore = mix(glowCol, vec3(1.0), 0.85);

    // 1. Inward-Converging Gyroscope Targeting Rings
    float rOuter = mix(0.92, 0.24, t);
    float segOuter = smoothstep(0.18, 0.30, abs(sin((a + t * 2.8) * 2.0)));
    float ringOuter = smoothstep(0.045, 0.006, abs(r - rOuter)) * segOuter;

    float rInner = mix(0.66, 0.12, t);
    float segInner = smoothstep(0.22, 0.35, abs(cos((a - t * 4.2) * 1.5)));
    float ringInner = smoothstep(0.040, 0.006, abs(r - rInner)) * segInner;

    // 2. Converging Energy Filaments Toward Center Focus Point
    float rays = pow(max(0.0, abs(sin(a * 4.0 + u_Time * 8.0))), 8.0) * smoothstep(0.95, 0.08, r);

    // 3. White-Hot Core Singularity Building With Progress
    float coreSize = mix(0.14, 0.26, t);
    float coreFlash = smoothstep(coreSize, 0.015, r) * (0.65 + 0.75 * t);

    vec3 col = glowCol * (ringOuter * 0.95 + ringInner * 1.05 + rays * 0.80)
             + hotCore * (coreFlash * 1.45 + ringInner * 0.35);
    float alpha = clamp((ringOuter + ringInner + rays * 0.70 + coreFlash) * fade, 0.0, 1.0);

    if (alpha < 0.02) discard;
    finalColor = vec4(col * fragColor.rgb, alpha);
}
