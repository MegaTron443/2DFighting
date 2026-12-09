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
    float easeIn = t * t;
    float fade = 1.0 - smoothstep(0.55, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);

    // Inward-imploding kinetic suction rings (communicates Vacuum Clap pull)
    float rOuter = mix(0.95, 0.16, t);
    float rInner = mix(0.68, 0.06, easeIn);
    float ring1 = exp(-pow((r - rOuter) * 20.0, 2.0));
    float ring2 = exp(-pow((r - rInner) * 24.0, 2.0)) * 0.85;

    // Twin opposing sonic clap pressure arcs snapping inward along +/-X
    float xArcDist = abs(abs(p.x) - mix(0.75, 0.08, t));
    float yGate = 1.0 - smoothstep(0.35, 0.90, abs(p.y));
    float clapArcs = exp(-pow(xArcDist * 14.0, 2.0)) * yGate * (1.0 - smoothstep(0.65, 1.0, t));

    // Inward streaming suction filaments
    float pullLines = smoothstep(0.45, 0.92, sin(ang * 8.0 + r * 6.0 - u_Time * 16.0))
                    * smoothstep(0.14, 0.45, r) * (1.0 - smoothstep(0.75, 1.0, r)) * 0.70;

    // Central implosion pinch flash
    float pinchFlash = exp(-pow(r * mix(6.5, 2.8, t), 2.0)) * smoothstep(0.15, 0.70, t);

    float alpha = clamp((ring1 + ring2 + clapArcs + pullLines + pinchFlash) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.22, 0.88, 1.00);
    vec3 cobalt   = vec3(0.08, 0.34, 0.86);
    vec3 whiteHot = mix(accent, vec3(1.0), 0.88);

    vec3 col = mix(cobalt, accent, clamp(pullLines + ring2 * 0.7 + clapArcs * 0.6, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(ring1 * 0.85 + pinchFlash + clapArcs * 0.5, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
