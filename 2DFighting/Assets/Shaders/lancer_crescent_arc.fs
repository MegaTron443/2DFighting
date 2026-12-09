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

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float noise2D(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(
        mix(hash21(i), hash21(i + vec2(1.0, 0.0)), u.x),
        mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), u.x),
        u.y
    );
}

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float easeOut = 1.0 - pow(1.0 - t, 3.0);
    float fade = 1.0 - smoothstep(0.45, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    // Offset arc center slightly left/down so the crescent sweeps high & forward
    vec2 c = p - vec2(-0.14, 0.14);
    float r = length(c);
    if (r > 1.25) discard;

    float ang = atan(c.y, c.x); // -PI..PI; -PI/2 is up, 0 is forward (+X), +PI/2 is down

    // Sweep ~215 degrees (from low-forward +0.85 rad up over -PI/2 to back-high -2.90 rad)
    float startA = 0.85;
    float endA = -2.90;
    float headA = mix(startA - 0.35, endA, easeOut);
    float tailA = startA;

    // Unwrap angular distance behind head
    float rel = ang - headA;
    float span = startA - endA;
    float arcPos = clamp(rel / max(0.01, (tailA - headA)), 0.0, 1.5);
    float inArc = step(headA - 0.18, ang) * step(ang, tailA + 0.12);

    // Envelope tapers to sharp points at both leading tip and trailing tail
    float headTaper = smoothstep(-0.16, 0.14, rel);
    float tailTaper = smoothstep(tailA + 0.10, tailA - 1.15, ang);
    float arcEnv = inArc * headTaper * tailTaper;

    // Warped organic air-blade radius
    float windNoise = noise2D(vec2(ang * 4.5 + u_Time * 10.0, r * 6.0));
    float targetR = mix(0.66, 0.84, easeOut) + (windNoise - 0.5) * 0.05;
    float bladeWidth = mix(0.04, 0.17, clamp(headTaper * tailTaper, 0.0, 1.0)) * (1.0 - t * 0.35);

    float crescent = exp(-pow((r - targetR) / max(0.025, bladeWidth), 2.0)) * arcEnv;

    // Leading razor-sharp white-mint cutting edge
    float edgeR = targetR + bladeWidth * 0.42;
    float razorEdge = exp(-pow((r - edgeR) * 34.0, 2.0)) * arcEnv * smoothstep(0.65, 0.0, arcPos);

    // Tapered trailing aerodynamic air ribbons
    float ribbonR1 = targetR - 0.14 - arcPos * 0.10;
    float ribbonR2 = targetR + 0.10 - arcPos * 0.06;
    float ribbon1 = exp(-pow((r - ribbonR1) * 28.0, 2.0)) * inArc * smoothstep(-0.02, 0.45, arcPos) * tailTaper * 0.75;
    float ribbon2 = exp(-pow((r - ribbonR2) * 36.0, 2.0)) * inArc * smoothstep(0.05, 0.55, arcPos) * tailTaper * 0.55;

    // Fine wind sparks shedding off the tip and arc perimeter
    vec2 sUV = vec2(ang * 9.0 + t * 14.0, r * 14.0);
    float sRnd = hash21(floor(sUV));
    vec2 sCell = fract(sUV) - 0.5;
    float sparkDot = (sRnd > 0.80) ? smoothstep(0.28, 0.04, length(vec2(sCell.x * 0.5, sCell.y * 1.4))) : 0.0;
    float sparkBand = exp(-pow((r - targetR) * 8.0, 2.0)) * arcEnv;
    float sparks = sparkDot * sparkBand * 0.90;

    float alpha = clamp((crescent * 0.95 + razorEdge * 0.95 + ribbon1 + ribbon2 + sparks) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.28, 0.94, 0.62);
    vec3 deepJade = accent * vec3(0.22, 0.50, 0.46);
    vec3 mintHi   = mix(accent, vec3(0.92, 1.00, 0.96), 0.78);

    vec3 col = mix(deepJade, accent, clamp(crescent + ribbon1 * 0.8 + ribbon2 * 0.7, 0.0, 1.0));
    col = mix(col, mintHi, clamp(razorEdge * 1.15 + crescent * 0.45 + sparks * 0.85, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
