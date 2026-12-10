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
    float fade = 1.0 - smoothstep(0.35, 1.0, t);

    vec3 neonPink = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.00, 0.23, 0.60);
    vec3 whiteHot = mix(neonPink, vec3(1.0), 0.82);

    vec2 p = fragTexCoord - vec2(0.5);

    // Twin razor-thin spatial-slice ribbons
    float ribbonA = smoothstep(0.042 * (1.0 - t * 0.5), 0.004, abs(p.y - 0.045 * sin(p.x * 8.0 + t * 10.0)))
                  * smoothstep(0.49, 0.14, abs(p.x));
    float ribbonB = smoothstep(0.028 * (1.0 - t * 0.5), 0.003, abs(p.y + 0.095 - 0.03 * cos(p.x * 11.0 - t * 12.0)))
                  * smoothstep(0.46, 0.10, abs(p.x));
    float ribbonC = smoothstep(0.026 * (1.0 - t * 0.5), 0.003, abs(p.y - 0.105 + 0.03 * cos(p.x * 10.0 + t * 9.0)))
                  * smoothstep(0.44, 0.10, abs(p.x));

    // Crisp spatial diamond shards bursting outward
    vec2 sp1 = abs(p - vec2(0.12 + 0.24 * t, -0.06 - 0.10 * t));
    float shard1 = smoothstep(0.055, 0.012, sp1.x * 0.8 + sp1.y * 1.4);
    vec2 sp2 = abs(p - vec2(-0.10 - 0.22 * t, 0.07 + 0.11 * t));
    float shard2 = smoothstep(0.050, 0.010, sp2.x * 0.8 + sp2.y * 1.4);

    float streaks = ribbonA + ribbonB * 0.80 + ribbonC * 0.80;
    float shards = (shard1 + shard2) * (1.0 - t * 0.5);

    vec3 col = neonPink * (streaks * 0.90 + shards * 0.85)
             + whiteHot * (ribbonA * 0.65 + shards * 0.55);

    float alpha = clamp((streaks + shards) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    finalColor = vec4(col * fragColor.rgb, alpha);
}
