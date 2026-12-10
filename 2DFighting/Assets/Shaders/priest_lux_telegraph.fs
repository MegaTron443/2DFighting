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

vec3 hsv2rgb(vec3 c) {
    vec3 p = abs(fract(c.xxx + vec3(1.0, 2.0/3.0, 1.0/3.0)) * 6.0 - 3.0);
    return c.z * mix(vec3(1.0), clamp(p - 1.0, 0.0, 1.0), c.y);
}

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float fade = smoothstep(0.0, 0.12, t) * (1.0 - smoothstep(0.70, 1.0, t));

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);

    // Spinning rainbow cathedral mandala seal locking in overhead
    float outerR = mix(0.88, 0.68, t);
    float innerR = mix(0.42, 0.34, t);
    float outerRing = exp(-pow((r - outerR) * 24.0, 2.0));
    float innerRing = exp(-pow((r - innerR) * 26.0, 2.0)) * 0.90;

    // 12 chromatic converging light rays
    float rays12 = pow(max(0.0, cos((ang + u_Time * 4.5) * 6.0)), 6.0);
    float rayMask = smoothstep(0.08, 0.32, r) * (1.0 - smoothstep(0.65, 0.96, r));
    float prismaticRays = rays12 * rayMask * 0.95;

    // Blinding converging white center flash right before the rainbow beam drops
    float centerCore = exp(-pow(r * mix(4.2, 2.5, t), 2.0)) * (0.65 + 0.55 * t);

    float alpha = clamp((outerRing + innerRing + prismaticRays + centerCore) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    float hue = fract((ang / 6.283185) + u_Time * 0.85 + r * 0.25);
    vec3 rainbow = hsv2rgb(vec3(hue, 0.82, 1.0));
    vec3 pureWhite = vec3(1.0, 1.0, 1.0);

    vec3 col = mix(rainbow, pureWhite, clamp(centerCore + outerRing * 0.55 + innerRing * 0.45, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
