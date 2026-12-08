#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;
uniform vec3 u_AccentColor; // Bound from color = BLOOD_PRIMARY

float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.23);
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

float fbm(vec2 p) {
    float v = 0.0;
    float amp = 0.5;
    mat2 rot = mat2(0.80, 0.60, -0.60, 0.80);
    for (int i = 0; i < 4; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.05 + vec2(9.2, 13.7);
        amp *= 0.5;
    }
    return v;
}

void main() {
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.01) discard;

    // Use BLOOD_PRIMARY from u_AccentColor, fallback to deep crimson
    vec3 bloodPrimary = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.86, 0.05, 0.16);
    vec3 bloodDark    = vec3(0.18, 0.01, 0.04);
    vec3 bloodHot     = vec3(1.00, 0.68, 0.72);

    // Remap UV so x is [-1, 1] and y is [-1, 1]
    // Note: if your engine flips UV.x when facing left, the crescent automatically faces travel direction!
    vec2 uv = fragTexCoord * 2.0 - 1.0;

    // Turbulent fluid distortion for boiling blood-energy edges
    float turb = fbm(vec2(uv.x * 3.5 - u_Time * 9.0, uv.y * 4.5 + u_Time * 2.5));
    float fineStreaks = fbm(vec2(uv.x * 8.0 - u_Time * 16.0, uv.y * 12.0));

    // Crescent arc math: bowed forward at uv.y = 0, tapering off at top/bottom tips
    float arcCurve = 0.52 * (1.0 - uv.y * uv.y);
    float frontEdge = arcCurve + 0.34;
    float backEdge  = arcCurve - 0.42 - (turb - 0.5) * 0.48;

    // Vertical taper so top & bottom tips come to a sharp point
    float yMask = smoothstep(1.0, 0.72, abs(uv.y));

    // Signed distance inside the crescent blade
    float distFromFront = frontEdge - uv.x;
    float distFromBack  = uv.x - backEdge;

    float frontAlpha = smoothstep(0.0, 0.08, distFromFront);
    float backAlpha  = smoothstep(0.0, 0.38, distFromBack);
    float waveAlpha  = frontAlpha * backAlpha * yMask;

    if (waveAlpha < 0.03) discard;

    // Color gradient from boiling dark crimson tail -> bright blood core -> white-hot razor front
    float frontRazor = smoothstep(0.22, 0.0, distFromFront) * frontAlpha;
    float coreEnergy = smoothstep(0.0, 0.55, distFromBack) * (0.65 + 0.55 * turb);

    vec3 col = mix(bloodDark, bloodPrimary * 1.25, clamp(coreEnergy + fineStreaks * 0.3, 0.0, 1.0));
    col = mix(col, bloodHot, pow(frontRazor, 1.6) * 0.90);

    // Subtle dark ink rim right along the very front edge for crisp 2D fighter readability
    float inkLip = smoothstep(0.04, 0.0, distFromFront);
    col = mix(col, vec3(0.08, 0.01, 0.02), inkLip * 0.55);

    float finalAlpha = clamp(waveAlpha * 1.25, 0.0, 1.0) * tex.a * fragColor.a;
    finalColor = vec4(col, finalAlpha);
}
