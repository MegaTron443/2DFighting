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
    float fade = 1.0 - smoothstep(0.35, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    // Crisp expanding sacred halo ring
    float ringR = mix(0.18, 0.90, easeOut);
    float haloRing = exp(-pow((r - ringR) * 24.0, 2.0));

    // Liturgical 4-point cross-star lance flash
    float rayLen = mix(0.25, 0.98, easeOut);
    float hLance = exp(-pow(abs(p.y) * 24.0, 2.0)) * (1.0 - smoothstep(0.10, rayLen, abs(p.x)));
    float vLance = exp(-pow(abs(p.x) * 28.0, 2.0)) * (1.0 - smoothstep(0.10, rayLen * 0.78, abs(p.y)));
    float starFlash = clamp(hLance + vLance, 0.0, 1.0) * (1.0 - smoothstep(0.18, 0.85, t));

    // Blinding pure center orb
    float core = exp(-pow(r * mix(2.8, 6.2, t), 2.0)) * (1.0 - smoothstep(0.0, 0.50, t));

    float alpha = clamp((haloRing * 0.88 + starFlash + core) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.0, 0.98, 0.92);
    vec3 paleGold = vec3(1.00, 0.92, 0.65);
    vec3 whiteHot = vec3(1.00, 1.00, 0.98);

    vec3 col = mix(paleGold, accent, clamp(haloRing * 0.6 + starFlash * 0.4, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(core + starFlash * 0.75 + haloRing * 0.45, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
