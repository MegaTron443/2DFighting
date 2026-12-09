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

    vec2 p = fragTexCoord - vec2(0.18, 0.50);
    float r = length(p);
    float angle = atan(p.y, p.x);

    vec3 accent  = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.00, 0.65, 0.20);
    vec3 hotCore = mix(accent, vec3(1.0, 0.98, 0.82), 0.78);

    // 1. Forward Punch Shock-Cone (+X)
    float coneMask = smoothstep(0.74, 0.10, abs(angle)) * smoothstep(-0.04, 0.05, p.x);
    float reach = 0.20 + 0.64 * easeOut;
    float frontEnv = smoothstep(reach, reach * 0.16, r);
    float streaks = pow(max(0.0, sin(angle * 20.0 + t * 8.0) * 0.5 + 0.5), 2.5);
    float blast = coneMask * frontEnv * (0.45 + 0.55 * streaks);

    // 2. Sonic Pressure Ring at Fist Impact
    float ringR = 0.08 + 0.54 * easeOut;
    float ring = smoothstep(0.055 * (1.15 - t * 0.6), 0.005, abs(r - ringR)) * smoothstep(-0.10, 0.14, p.x);

    // 3. White-Gold Knuckle Flash
    float flash = smoothstep(0.28 * (1.0 - t * 0.55), 0.015, r) * (1.0 - smoothstep(0.05, 0.72, t));

    vec3 col = accent * (blast * 0.95 + ring * 0.95)
             + hotCore * (flash * 1.45 + ring * 0.45);
    float alpha = clamp((blast * 0.85 + ring * 0.90 + flash) * fade, 0.0, 1.0);

    if (alpha < 0.02) discard;
    finalColor = vec4(col * fragColor.rgb, alpha);
}
