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

float sdHexagon(vec2 p, float r) {
    const vec3 k = vec3(-0.866025404, 0.5, 0.577350269);
    p = abs(p);
    p -= 2.0 * min(dot(k.xy, p), 0.0) * k.xy;
    p -= vec2(clamp(p.x, -k.z * r, k.z * r), r);
    return length(p) * sign(p.y);
}

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float fade = smoothstep(0.0, 0.10, t) * (1.0 - smoothstep(0.55, 1.0, t));

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float ease = 1.0 - pow(1.0 - t, 2.5);

    vec3 accent  = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.00, 0.72, 0.25);
    vec3 hotCore = mix(accent, vec3(1.0, 0.98, 0.80), 0.78);

    // 1. Hexagonal Aegis Guard Plate
    float hexR = 0.26 + 0.58 * ease;
    float dHex = sdHexagon(p, hexR);
    float hexBorder = smoothstep(0.06, 0.008, abs(dHex));
    float hexInnerRing = smoothstep(0.04, 0.006, abs(sdHexagon(p, hexR * 0.62)));

    // 2. Deflective Honeycomb Grid Pulse Inside Shield
    float interior = smoothstep(0.03, -0.04, dHex);
    float facetLines = smoothstep(0.92, 0.99, abs(sin((p.x * 1.732 + p.y) * 9.0))) * interior * 0.45;

    // 3. Initial Guard Flash Core
    float parryFlash = smoothstep(0.40, 0.02, length(p)) * (1.0 - smoothstep(0.0, 0.55, t));

    vec3 col = accent * (hexBorder * 1.0 + hexInnerRing * 0.85 + interior * 0.28 + facetLines)
             + hotCore * (hexBorder * 0.45 + parryFlash * 1.35 + facetLines * 0.5);
    float alpha = clamp((hexBorder + hexInnerRing * 0.80 + interior * 0.24 + facetLines + parryFlash * 0.85) * fade, 0.0, 1.0);

    if (alpha < 0.02) discard;
    finalColor = vec4(col * fragColor.rgb, alpha);
}
