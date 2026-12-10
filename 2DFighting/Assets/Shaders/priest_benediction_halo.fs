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

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);

    // Twin luminous sacred water-light ripple rings
    float r1 = mix(0.18, 0.92, easeOut);
    float r2 = mix(0.10, 0.68, easeOut);
    float ring1 = exp(-pow((r - r1) * 22.0, 2.0));
    float ring2 = exp(-pow((r - r2) * 26.0, 2.0)) * 0.85;

    // 8-fold cathedral stained-glass petal mandala arcs
    float petalSpin = ang + u_Time * 3.5;
    float petals = pow(max(0.0, cos(petalSpin * 4.0)), 2.5);
    float mandalaR = mix(0.22, 0.74, easeOut);
    float mandala = exp(-pow((r - mandalaR) * 14.0, 2.0)) * petals * 0.90;

    // Rising blessing light motes
    vec2 mUV = vec2(p.x * 6.0, p.y * 6.0 + t * 4.5);
    float mRnd = hash21(floor(mUV));
    vec2 mGv = fract(mUV) - 0.5;
    float motes = (mRnd > 0.80) ? smoothstep(0.24, 0.04, length(mGv)) * smoothstep(0.95, 0.25, r) * 0.85 : 0.0;

    float coreGlow = exp(-pow(r * mix(3.4, 6.0, t), 2.0)) * (1.0 - smoothstep(0.0, 0.45, t));

    float alpha = clamp((ring1 + ring2 + mandala + motes + coreGlow) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.96, 0.98, 1.00);
    vec3 paleGold = vec3(1.00, 0.92, 0.64);
    vec3 pureCore = vec3(1.00, 1.00, 1.00);

    vec3 col = mix(paleGold, accent, clamp(ring2 * 0.7 + motes * 0.5, 0.0, 1.0));
    col = mix(col, pureCore, clamp(ring1 * 0.85 + coreGlow + mandala * 0.55, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
