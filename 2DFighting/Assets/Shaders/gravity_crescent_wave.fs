#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec3 u_AccentColor;
uniform float u_FlipX;
uniform float u_ScrollSpeed;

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
    vec2 uv = fragTexCoord;
    if (u_FlipX > 0.5) uv.x = 1.0 - uv.x;

    // Tall vertical crescent wave advancing toward +X
    vec2 p = (uv - 0.5) * 2.0;
    float y2 = p.y * p.y;
    float curveX = 0.52 - y2 * 0.72; // Curved crescent nose leading forward at y=0

    float distFromFront = curveX - p.x;
    float vertMask = 1.0 - smoothstep(0.68, 0.98, abs(p.y));

    float turb = noise2D(vec2(p.x * 4.0 - u_Time * 8.0, p.y * 5.0 + u_Time * 2.0));
    float thickness = mix(0.55, 0.14, clamp(abs(p.y), 0.0, 1.0)) + (turb - 0.5) * 0.12;

    float body = smoothstep(-0.08, 0.08, distFromFront) * (1.0 - smoothstep(thickness * 0.45, thickness, distFromFront)) * vertMask;
    float leadingEdge = exp(-pow(distFromFront * 13.0, 2.0)) * vertMask;
    float lensHalo = exp(-pow((distFromFront + 0.10) * 9.0, 2.0)) * vertMask * 0.55;

    // Pinpoint stars trapped inside the cosmic tear body
    vec2 stUV = vec2(p.x * 8.0 - u_Time * 3.5, p.y * 12.0);
    float sRnd = hash21(floor(stUV));
    vec2 sGv = fract(stUV) - 0.5;
    float star = (sRnd > 0.80) ? smoothstep(0.24, 0.04, length(sGv)) * body : 0.0;

    // Trailing void sparks
    vec2 spUV = vec2(p.x * 6.0 - u_Time * 11.0, p.y * 9.0);
    float spRnd = hash21(floor(spUV));
    vec2 spGv = fract(spUV) - 0.5;
    float tailSpark = (spRnd > 0.86) ? smoothstep(0.26, 0.04, length(vec2(spGv.x * 0.45, spGv.y * 1.4))) * smoothstep(0.10, 0.65, distFromFront) * vertMask : 0.0;

    float alpha = clamp(body * 0.92 + leadingEdge + lensHalo + tailSpark, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.65, 0.25, 1.00);
    vec3 abyss    = vec3(0.05, 0.015, 0.16);
    vec3 whiteHot = mix(accent, vec3(1.0), 0.86);

    vec3 col = mix(abyss, accent, clamp(lensHalo + tailSpark + (1.0 - body) * 0.35, 0.0, 1.0));
    col += vec3(0.96, 0.92, 1.0) * star * 1.3;
    col = mix(col, whiteHot, clamp(leadingEdge * 0.95 + tailSpark * 0.4, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
