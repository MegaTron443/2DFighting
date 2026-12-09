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

float hexGrid(vec2 uv, float scale) {
    vec2 p = uv * scale;
    const vec2 s = vec2(1.0, 1.7320508);
    vec2 hC = floor(p / s) + 0.5;
    vec2 hC2 = floor((p - s * 0.5) / s) + 0.5;
    vec2 a = p - hC * s;
    vec2 b = p - (hC2 + 0.5) * s;
    vec2 gv = (dot(a, a) < dot(b, b)) ? a : b;
    float edgeDist = 0.5 - max(abs(gv.x), dot(abs(gv), normalize(s)));
    return 1.0 - smoothstep(0.02, 0.10, edgeDist);
}

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float easeOut = 1.0 - pow(1.0 - t, 3.0);
    float fade = 1.0 - smoothstep(0.62, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);

    // Expanding twin kinetic lock-rings
    float r1 = mix(0.24, 0.90, easeOut);
    float r2 = mix(0.14, 0.68, easeOut);
    float ring1 = exp(-pow((r - r1) * 22.0, 2.0));
    float ring2 = exp(-pow((r - r2) * 24.0, 2.0)) * 0.85;

    // Hexagonal Aegis dome fill
    float domeMask = 1.0 - smoothstep(r1 - 0.14, r1 + 0.02, r);
    float hex = hexGrid(p * 0.5 + 0.5, 11.0);
    float domeGlow = domeMask * (0.16 + 0.45 * hex + smoothstep(0.35, 0.90, r / max(0.2, r1)) * 0.22);

    // 6-fold shield fortress rune ticks
    float sector = mod(ang + u_Time * 2.4, 1.047198) - 0.523599;
    float tick = exp(-pow((r - 0.62) * 24.0, 2.0)) * smoothstep(0.16, 0.04, abs(sector));

    float coreFlash = exp(-pow(r * mix(3.2, 6.2, t), 2.0)) * (1.0 - smoothstep(0.0, 0.40, t));

    float alpha = clamp((domeGlow + ring1 + ring2 + tick + coreFlash) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.22, 0.88, 1.00);
    vec3 cobalt   = vec3(0.08, 0.34, 0.86);
    vec3 whiteHot = mix(accent, vec3(1.0), 0.88);

    vec3 col = mix(cobalt, accent, clamp(domeGlow * 1.6 + ring2 * 0.7 + tick, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(ring1 * 0.88 + coreFlash + hex * domeMask * 0.35, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
