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
    float fade = 1.0 - smoothstep(0.45, 1.0, t);

    vec3 neonPink = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.00, 0.23, 0.60);
    vec3 whiteHot = mix(neonPink, vec3(1.0), 0.85);
    vec3 iceViolet = vec3(0.75, 0.82, 1.0);

    vec2 p = fragTexCoord - vec2(0.5);
    float r = length(p);
    float ang = atan(p.y, p.x);

    float ringR = 0.08 + 0.38 * (1.0 - pow(1.0 - t, 2.5));
    float ringBand = smoothstep(0.036 * (1.1 - t * 0.5), 0.004, abs(r - ringR));
    float innerRing = smoothstep(0.022, 0.003, abs(r - ringR * 0.68));

    // 12 crisp temporal clock dial ticks along expanding circle
    float sector = abs(fract((ang / 6.2831853 + 0.5) * 12.0 + t * 0.25) - 0.5);
    float tickRadial = smoothstep(0.09, 0.0, abs(r - ringR * 0.84));
    float ticks = smoothstep(0.10, 0.02, sector) * tickRadial;

    // Rotating hour/minute clock hands crossing center
    float handA = abs(sin(ang + t * 4.5));
    float handB = abs(sin(ang - t * 9.0 + 1.2));
    float hands = (smoothstep(0.045, 0.008, handA) * smoothstep(ringR * 0.66, 0.05, r)
                 + smoothstep(0.035, 0.006, handB) * smoothstep(ringR * 0.92, 0.05, r)) * smoothstep(0.02, 0.08, r);

    float corePulse = smoothstep(0.18 * (1.0 - t * 0.6), 0.01, r) * (1.0 - t);

    vec3 col = mix(neonPink, iceViolet, 0.22 * sin(ang * 4.0 + t * 6.0) + 0.22) * (ringBand + innerRing * 0.75 + ticks * 0.9)
             + whiteHot * (ringBand * 0.50 + ticks * 0.55 + hands * 0.95 + corePulse * 1.2);

    float alpha = clamp((ringBand + innerRing * 0.75 + ticks + hands * 0.85 + corePulse * 0.9) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    finalColor = vec4(col * fragColor.rgb, alpha);
}
