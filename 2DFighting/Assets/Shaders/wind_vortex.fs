#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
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

float fbm(vec2 p) {
    float v = 0.0;
    float amp = 0.5;
    mat2 rot = mat2(0.80, 0.60, -0.60, 0.80);
    for (int i = 0; i < 3; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.03 + vec2(7.1, 13.7);
        amp *= 0.5;
    }
    return v;
}

void main()
{
    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float r = length(p);
    if (r > 1.0) discard;

    float speed = (u_ScrollSpeed > 0.01) ? u_ScrollSpeed : 8.0;
    float angle = atan(p.y, p.x);

    // Seamless polar coordinates (cos/sin avoids the -PI/+PI seam in noise)
    vec2 dir = (r > 0.0001) ? (p / r) : vec2(1.0, 0.0);
    float swirlAngle = angle - r * 4.5 + u_Time * (speed * 0.45);
    vec2 swirlDir = vec2(cos(swirlAngle), sin(swirlAngle));

    // Domain-warped FBM for organic wind currents (no uniform pinwheel look)
    float warp = fbm(swirlDir * 2.4 + vec2(r * 4.0 - u_Time * (speed * 0.35), u_Time * 0.6));
    float turb = fbm(swirlDir * 4.5 - vec2(r * 7.0 - u_Time * (speed * 0.65), warp * 2.2));

    // Tapered, razor-sharp wind slash ribbons (varying thickness + broken arcs)
    float ribbon1 = sin(angle * 2.0 - r * 12.0 + u_Time * speed + warp * 3.2);
    float ribbon2 = sin(angle * 3.0 - r * 19.0 + u_Time * (speed * 1.4) - warp * 2.4);

    // Modulate ribbon width along the arc so tails taper to a sharp point
    float arcTaper1 = 0.5 + 0.5 * sin(angle * 1.0 + r * 5.0 - u_Time * (speed * 0.6));
    float arcTaper2 = 0.5 + 0.5 * cos(angle * 2.0 - r * 7.0 + u_Time * (speed * 0.8));

    float blade1 = smoothstep(0.55 - arcTaper1 * 0.35, 0.92, ribbon1) * arcTaper1;
    float blade2 = smoothstep(0.62 - arcTaper2 * 0.30, 0.95, ribbon2) * arcTaper2 * 0.75;

    // Fine high-speed outer air streaks / wind particles
    float fineStreaks = smoothstep(0.74, 0.92, turb) * smoothstep(0.35, 0.85, r);

    // Hollow vortex eye with a crisp inner pressure ring
    float eyeCut = smoothstep(0.12, 0.32, r);
    float innerRing = exp(-pow((r - 0.26) * 16.0, 2.0)) * (0.55 + 0.45 * turb);
    float outerFade = 1.0 - smoothstep(0.68, 1.0, r);

    // Soft atmospheric body + sharp leading wind blades
    float mistBody = turb * 0.32 * eyeCut * outerFade;
    float sharpBlades = clamp(blade1 + blade2 + fineStreaks * 0.65 + innerRing * 0.70, 0.0, 1.35) * eyeCut * outerFade;

    float alpha = clamp(mistBody + sharpBlades, 0.0, 1.0);
    if (alpha < 0.025) discard;

    // 3-tone cel-shaded wind palette (deep teal shadow -> vibrant wind -> white-hot cutting edge)
    vec3 baseCol = (length(fragColor.rgb) > 0.01) ? fragColor.rgb : vec3(0.24, 0.88, 0.58);
    vec3 shadowCol = baseCol * vec3(0.28, 0.48, 0.55);
    vec3 midCol    = baseCol * 1.15;
    vec3 edgeCol   = mix(baseCol, vec3(0.95, 1.0, 0.98), 0.82);

    vec3 col = mix(shadowCol, midCol, smoothstep(0.15, 0.65, turb + blade1 * 0.5));
    col = mix(col, edgeCol, smoothstep(0.45, 1.05, sharpBlades));

    finalColor = vec4(col, alpha * fragColor.a);
}
