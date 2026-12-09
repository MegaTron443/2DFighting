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

mat2 rot2D(float a) {
    float c = cos(a), s = sin(a);
    return mat2(c, -s, s, c);
}

float sdHexagon(vec2 p, float r) {
    const vec3 k = vec3(-0.866025404, 0.5, 0.577350269);
    p = abs(p);
    p -= 2.0 * min(dot(k.xy, p), 0.0) * k.xy;
    p -= vec2(clamp(p.x, -k.z * r, k.z * r), r);
    return length(p) * sign(p.y);
}

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float easeOut = 1.0 - pow(1.0 - t, 3.0);
    float fade = 1.0 - smoothstep(0.32, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);

    vec3 glowCol = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.22, 0.82, 1.0);
    vec3 hotCore = mix(glowCol, vec3(1.0), 0.80);

    // 1. Expanding Cyber Hexagon Barrier / Ricochet Glyph
    vec2 rp = rot2D(t * 1.1) * p;
    float hexR = 0.14 + 0.68 * easeOut;
    float hexLine = smoothstep(0.055 * (1.1 - t * 0.5), 0.008, abs(sdHexagon(rp, hexR)));

    // 2. Inner Expanding Shockwave Circle
    float circR = 0.08 + 0.52 * easeOut;
    float circLine = smoothstep(0.04, 0.005, abs(r - circR));

    // 3. Cardinal Tactical Crosshair Ticks
    float crossMask = (smoothstep(0.025, 0.004, abs(p.x)) + smoothstep(0.025, 0.004, abs(p.y)))
                    * smoothstep(hexR + 0.12, hexR - 0.04, r)
                    * smoothstep(0.10, 0.25, r);

    // 4. Sharp Center Spark Flash
    float centerFlash = smoothstep(0.30 * (1.0 - t * 0.65), 0.02, r) * (1.0 - smoothstep(0.0, 0.60, t));

    vec3 col = glowCol * (hexLine * 1.05 + circLine * 0.70 + crossMask * 0.90)
             + hotCore * (centerFlash * 1.45 + hexLine * 0.45);
    float alpha = clamp((hexLine + circLine * 0.75 + crossMask * 0.8 + centerFlash) * fade, 0.0, 1.0);

    if (alpha < 0.02) discard;
    finalColor = vec4(col * fragColor.rgb, alpha);
}
