#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec3 u_AccentColor;

void main() {
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.20) discard;

    vec3 neonPink = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.00, 0.23, 0.60);
    vec3 hotPink  = mix(neonPink, vec3(1.00, 0.68, 0.88), 0.55);
    vec3 inkCol   = vec3(0.03, 0.02, 0.05);

    if (tex.a < 0.82) {
        finalColor = vec4(inkCol, tex.a) * fragColor;
        return;
    }

    vec3 rgb = clamp(tex.rgb / max(tex.a, 0.001), 0.0, 1.0);
    float luma = dot(rgb, vec3(0.299, 0.587, 0.114));

    vec2 centered = fragTexCoord - vec2(0.5);
    float r = length(centered);
    float ang = atan(centered.y, centered.x);

    float pulse = 0.84 + 0.16 * sin(u_Time * 7.5 - r * 14.0);
    float spinHighlight = 0.5 + 0.5 * sin(ang * 2.0 + u_Time * 4.2);

    // Ink outlines (luma < 0.08)
    float inkMask = 1.0 - smoothstep(0.04, 0.09, luma);

    // Deep rift bevel shadow (luma 0.08..0.44)
    vec3 deepVoid = mix(vec3(0.07, 0.04, 0.12), vec3(0.22, 0.08, 0.24), smoothstep(0.08, 0.44, luma));
    deepVoid += neonPink * smoothstep(0.26, 0.05, r) * 0.24 * pulse;

    // Outer futuristic segmented titanium clock rings (luma 0.44..0.90)
    float ringT = smoothstep(0.44, 0.86, luma);
    vec3 metalRing = mix(vec3(0.38, 0.42, 0.52), vec3(0.84, 0.88, 0.96), ringT);
    metalRing += mix(neonPink, hotPink, spinHighlight) * spinHighlight * 0.26;

    // Pure white temporal core, hands, and 4 cardinal diamonds (luma > 0.92)
    float energyMask = smoothstep(0.91, 0.96, luma);
    float swirl = 0.5 + 0.5 * sin(r * 24.0 - u_Time * 11.0 + ang * 2.0);
    vec3 riftCore = mix(neonPink, vec3(1.0), 0.36 + 0.42 * swirl) * (1.05 + 0.22 * pulse);

    vec3 col = deepVoid;
    col = mix(col, metalRing, step(0.44, luma));
    col = mix(col, clamp(riftCore, 0.0, 1.0), energyMask);
    col = mix(col, inkCol, inkMask * (1.0 - energyMask * 0.85));

    // Soft ambient temporal glow inside silhouette
    float alpha = tex.a * (0.94 + 0.06 * sin(u_Time * 6.0));
    finalColor = vec4(col, alpha) * fragColor;
}
