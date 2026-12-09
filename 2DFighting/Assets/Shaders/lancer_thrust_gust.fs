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
    if (u_FlipX > 0.5) {
        uv.x = 1.0 - uv.x;
    }

    // Centered coords: +X is leading forward tip (+1.0), -X is trailing slipstream (-1.0)
    vec2 p = (uv - 0.5) * 2.0;
    float absY = abs(p.y);
    float speed = (u_ScrollSpeed > 0.01) ? u_ScrollSpeed : 1.6;
    float flow = u_Time * speed * 9.0;

    // 1. Razor-sharp aerodynamic Mach wind-cone / lance-tip spearhead
    float noseT = clamp((0.92 - p.x) / 1.72, 0.0, 1.0);
    float coneHalfW = mix(0.02, 0.72, pow(noseT, 0.78));
    float coneWakeFade = smoothstep(-0.98, -0.35, p.x) * smoothstep(0.96, 0.72, p.x);

    float turb = noise2D(vec2(p.x * 5.0 - flow, absY * 6.5));
    float coneEdge = coneHalfW + (turb - 0.5) * 0.14 * noseT;
    float coneShell = exp(-pow((absY - coneEdge * 0.78) * 9.5, 2.0)) * coneWakeFade;

    // Swept shock-cone chevron + inner wake
    float chevron = smoothstep(0.06, -0.10, absY - coneEdge * 0.85) * smoothstep(0.95, 0.45, p.x) * smoothstep(-0.85, 0.15, p.x);

    // 2. Twin swept aerodynamic shock-fins
    float finBand = exp(-pow((absY - (0.36 + noseT * 0.34)) * 16.0, 2.0))
                  * smoothstep(0.45, -0.25, p.x) * smoothstep(-0.95, -0.45, p.x);

    // 3. Glowing white-mint central piercing needle
    float needle = exp(-pow(absY * 14.0, 2.0)) * smoothstep(0.98, 0.55, p.x) * smoothstep(-0.92, 0.10, p.x);
    float tipSpark = exp(-pow(length(p - vec2(0.76, 0.0)) * 5.5, 2.0));

    // 4. Trailing high-speed slipstream wind filaments
    float slipNoise = noise2D(vec2(p.x * 7.5 - flow * 1.4, p.y * 12.0));
    float slipMask = smoothstep(0.35, -0.92, p.x) * (1.0 - smoothstep(0.35, 0.92, absY));
    float filaments = smoothstep(0.58, 0.90, slipNoise) * slipMask * 0.85;

    float alpha = clamp(coneShell * 0.92 + chevron * 0.48 + finBand * 0.85 + needle + tipSpark + filaments, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.35, 0.96, 0.66);
    vec3 jadeDeep = accent * vec3(0.22, 0.54, 0.48);
    vec3 mintCore = mix(accent, vec3(0.95, 1.00, 0.97), 0.88);

    vec3 col = mix(jadeDeep, accent, clamp(chevron * 0.85 + coneShell * 0.75 + finBand * 0.8 + filaments, 0.0, 1.0));
    col = mix(col, mintCore, clamp(needle * 0.95 + tipSpark + coneShell * 0.55, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
