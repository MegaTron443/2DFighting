#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_Progress;
uniform vec3 u_AccentColor;

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float fade = 1.0 - smoothstep(0.42, 1.0, t);

    vec3 neonPink = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.00, 0.23, 0.60);
    vec3 whiteHot = mix(neonPink, vec3(1.0), 0.85);

    vec2 uv = fragTexCoord;
    // Thrust travels sharply left -> right along X
    float head = 0.16 + 0.82 * (1.0 - pow(1.0 - t, 2.8));
    float forwardMask = smoothstep(0.02, 0.12, uv.x) * smoothstep(head + 0.06, head - 0.14, uv.x);

    float dy = abs(uv.y - 0.50);
    float taperWidth = mix(0.22, 0.014, clamp((uv.x - 0.06) / max(head, 0.1), 0.0, 1.0));
    float coneBody = smoothstep(taperWidth, taperWidth * 0.12, dy) * forwardMask;

    // White-hot central rapier needle tracer
    float needle = smoothstep(0.032 * (1.0 - t * 0.4), 0.004, dy) * smoothstep(0.04, 0.14, uv.x) * smoothstep(head + 0.05, head - 0.06, uv.x);

    // 2 expanding elliptical Mach rings around thrust corridor
    vec2 r1p = vec2((uv.x - mix(0.18, 0.42, t)) * 2.6, (uv.y - 0.50) * 1.1);
    float r1 = smoothstep(0.045, 0.008, abs(length(r1p) - (0.06 + 0.22 * t)));

    vec2 r2p = vec2((uv.x - mix(0.32, 0.72, t)) * 2.8, (uv.y - 0.50) * 1.35);
    float r2 = smoothstep(0.038, 0.006, abs(length(r2p) - (0.04 + 0.16 * t))) * smoothstep(0.10, 0.35, t);

    vec3 col = neonPink * (coneBody * 0.95 + (r1 + r2) * 0.85)
             + whiteHot * (needle * 1.45 + (r1 + r2) * 0.40);

    float alpha = clamp((coneBody * 0.75 + needle + (r1 + r2) * 0.80) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    finalColor = vec4(col * fragColor.rgb, alpha);
}
