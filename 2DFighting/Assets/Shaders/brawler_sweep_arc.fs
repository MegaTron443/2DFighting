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

    // Centered low horizontal crescent sweep (-1..1) sweeping forward to +X along bottom
    vec2 p = (fragTexCoord - 0.5) * 2.0;
    vec2 cP = p - vec2(-0.15, -0.35);
    float dist = length(vec2(cP.x * 0.62, cP.y * 1.28));

    float arcRadius = 0.35 + 0.65 * easeOut;
    float arcWidth = 0.22 * (1.0 - t * 0.45);
    float arcRing = exp(-pow((dist - arcRadius) / max(0.04, arcWidth), 2.0));

    // Only keep lower forward crescent sweep (+X, lower Y)
    float lowerForward = smoothstep(-0.35, 0.45, p.x) * smoothstep(-0.15, 0.45, p.y);
    float sweepFront = smoothstep(-0.4 + easeOut * 1.2, 0.2 + easeOut * 1.2, p.x);
    float crescent = arcRing * lowerForward * (1.0 - sweepFront * 0.35);

    // Fiery ground friction sparks along bottom edge
    float sparkWave = pow(max(0.0, sin(p.x * 18.0 - t * 22.0) * 0.5 + 0.5), 4.0);
    float groundBand = smoothstep(0.45, 0.85, p.y) * smoothstep(1.0, 0.88, p.y) * smoothstep(-0.5, 0.6, p.x);
    float sparks = sparkWave * groundBand * 0.75;

    vec3 accent = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.00, 0.65, 0.20);
    vec3 hotGold = mix(accent, vec3(1.0, 0.96, 0.72), 0.78);

    float coreMask = smoothstep(0.45, 0.92, arcRing) * lowerForward;
    vec3 col = accent * (crescent * 0.95 + sparks) + hotGold * (coreMask * 1.35 + sparks * 0.5);
    float alpha = clamp((crescent * 0.92 + sparks * 0.80) * fade, 0.0, 1.0);

    if (alpha < 0.02) discard;
    finalColor = vec4(col * fragColor.rgb, alpha);
}
