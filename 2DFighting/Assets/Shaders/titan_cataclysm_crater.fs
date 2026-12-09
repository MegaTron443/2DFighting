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
    float fade = 1.0 - smoothstep(0.46, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float ang = atan(p.y, p.x);

    // Double expanding cobalt tectonic shock-rings
    float r1 = mix(0.20, 0.94, easeOut);
    float r2 = mix(0.12, 0.72, easeOut);
    float ring1 = exp(-pow((r - r1) * 18.0, 2.0));
    float ring2 = exp(-pow((r - r2) * 22.0, 2.0)) * 0.85;

    // Radial glowing cyan seismic fissure cracks erupting outward
    float crN = noise2D(vec2(ang * 8.0, r * 3.0));
    float fissures = pow(max(0.0, sin(ang * 9.0 + crN * 2.6)), 5.0)
                   * smoothstep(0.06, 0.30, r) * (1.0 - smoothstep(0.45, 0.96 * easeOut + 0.14, r));

    // White-hot epicenter flash
    float coreFlash = exp(-pow(r * mix(2.6, 5.8, t), 2.0)) * (1.0 - smoothstep(0.0, 0.50, t));

    // Flying angular rock & energy shards
    vec2 shUV = vec2(ang * 5.0 + t * 1.5, r * 8.0 - t * 7.0);
    float shRnd = hash21(floor(shUV));
    vec2 shGv = abs(fract(shUV) - 0.5);
    float shard = (shRnd > 0.76) ? (1.0 - smoothstep(0.12, 0.24, shGv.x + shGv.y)) * smoothstep(0.20, 0.75, r) * 0.90 : 0.0;

    float alpha = clamp((ring1 + ring2 + fissures + coreFlash + shard) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.22, 0.88, 1.00);
    vec3 cobalt   = vec3(0.08, 0.34, 0.86);
    vec3 rockDark = vec3(0.12, 0.13, 0.16);
    vec3 whiteHot = mix(accent, vec3(1.0), 0.88);

    vec3 col = mix(cobalt, accent, clamp(fissures + ring2 * 0.75, 0.0, 1.0));
    col = mix(col, mix(rockDark, accent, 0.55), clamp(shard * 0.75, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(coreFlash + ring1 * 0.85 + fissures * 0.55, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
