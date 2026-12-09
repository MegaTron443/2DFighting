#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec3 u_AccentColor;
uniform float u_FlipX;
uniform float u_ScrollSpeed;

void main() {
    vec2 uv = fragTexCoord;
    if (u_FlipX > 0.5) uv.x = 1.0 - uv.x;

    // Centered coords; +X aligned with travel direction (downward drop or pull bolt)
    vec2 p = (uv - 0.5) * 2.0;
    vec2 coreP = p - vec2(0.14, 0.0);

    // Compressed astral gravity-anchor crystal diamond / singularity spike
    float diamondD = abs(coreP.x * 0.85) + abs(coreP.y * 1.30);
    float crystal = 1.0 - smoothstep(0.32, 0.44, diamondD);
    float innerCore = 1.0 - smoothstep(0.12, 0.22, diamondD);

    // Concentric gravitational pressure shock-rings around the anchor
    float r = length(coreP * vec2(1.25, 0.92));
    float ring1 = exp(-pow((r - 0.48) * 18.0, 2.0));
    float ring2 = exp(-pow((r - 0.68) * 16.0, 2.0)) * 0.75;

    // High-speed directional comet slipstream wake toward -X
    float wakeMask = smoothstep(0.28, -0.92, p.x) * (1.0 - smoothstep(0.08, 0.62, abs(p.y)));
    float streakWave = 0.55 + 0.45 * sin(p.y * 20.0 + p.x * 12.0 - u_Time * 18.0);
    float cometTail = wakeMask * streakWave * 0.85;

    float alpha = clamp(crystal + ring1 + ring2 + cometTail, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.52, 0.88, 1.00);
    vec3 abyss    = vec3(0.04, 0.12, 0.28);
    vec3 whiteHot = mix(accent, vec3(1.0), 0.88);

    vec3 col = mix(abyss, accent, clamp(crystal * 0.85 + cometTail + ring2 * 0.6, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(innerCore + ring1 * 0.80, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
