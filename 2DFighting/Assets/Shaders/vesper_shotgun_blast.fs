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
    float fade = 1.0 - smoothstep(0.35, 1.0, t);

    // ShaderQuadVFXRenderer mirrors texCoord.x automatically when FacingRight == false
    vec2 p = fragTexCoord - vec2(0.18, 0.50);
    float r = length(p);
    float angle = atan(p.y, p.x);

    vec3 glowCol = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.25, 0.85, 1.0);
    vec3 hotCore = mix(glowCol, vec3(1.0), 0.82);

    // 1. Expanding Blast Cone Forward (+X)
    float spreadLimit = 0.68;
    float coneMask = smoothstep(spreadLimit, 0.12, abs(angle)) * smoothstep(-0.04, 0.04, p.x);
    float reach = 0.22 + 0.62 * (1.0 - pow(1.0 - t, 3.0));
    float frontEdge = smoothstep(reach, reach * 0.18, r);

    // Radial plasma tracer rays inside blast cone
    float rays = pow(max(0.0, sin(angle * 22.0 + t * 10.0) * 0.5 + 0.5), 3.0);
    float blastCone = coneMask * frontEdge * (0.45 + 0.55 * rays);

    // 2. Crisp Expanding Muzzle Shock Ring
    float ringR = 0.08 + 0.56 * (1.0 - pow(1.0 - t, 2.5));
    float ring = smoothstep(0.045 * (1.1 - t * 0.6), 0.004, abs(r - ringR)) * smoothstep(-0.08, 0.12, p.x);

    // 3. Bright White-Hot Chamber Flash at Muzzle
    float coreFlash = smoothstep(0.26 * (1.0 - t * 0.55), 0.01, r) * (1.0 - smoothstep(0.10, 0.75, t));

    vec3 col = glowCol * (blastCone * 0.95 + ring * 0.90)
             + hotCore * (coreFlash * 1.45 + ring * 0.45);
    float alpha = clamp((blastCone * 0.85 + ring * 0.90 + coreFlash) * fade, 0.0, 1.0);

    if (alpha < 0.02) discard;
    finalColor = vec4(col * fragColor.rgb, alpha);
}
