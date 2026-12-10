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
    float fade = 1.0 - smoothstep(0.42, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);

    // Crisp magenta-white outer snap ring
    float snapR = mix(0.20, 0.92, easeOut);
    float snapRing = exp(-pow((r - snapR) * 22.0, 2.0));

    // Swirling violet liquid-mirror water-vortex distortion ring
    float swirl = smoothstep(0.30, 0.90, sin(ang * 4.0 - r * 12.0 + u_Time * 14.0));
    float vortexRing = exp(-pow((r - mix(0.14, 0.68, easeOut)) * 16.0, 2.0)) * (0.45 + 0.55 * swirl);

    // 4-point prism-star diamond shards
    float diamondD = abs(p.x) * 0.95 + abs(p.y) * 0.95;
    float shardCross = (exp(-pow(abs(p.y) * 22.0, 2.0)) + exp(-pow(abs(p.x) * 22.0, 2.0)))
                     * smoothstep(0.85, 0.15, diamondD) * (1.0 - smoothstep(0.25, 0.85, t));

    float coreFlash = exp(-pow(r * mix(3.4, 6.5, t), 2.0)) * (1.0 - smoothstep(0.0, 0.42, t));

    float alpha = clamp((snapRing + vortexRing + shardCross * 0.85 + coreFlash) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.75, 0.35, 1.00);
    vec3 abyssViolet = vec3(0.28, 0.08, 0.62);
    vec3 whiteHot = mix(accent, vec3(1.0), 0.86);

    vec3 col = mix(abyssViolet, accent, clamp(vortexRing + shardCross * 0.6, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(snapRing * 0.85 + coreFlash + shardCross * 0.45, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
