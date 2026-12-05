#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_Progress;    // 0.0 -> 1.0 over tornado lifetime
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
        p = rot * p * 2.03 + vec2(9.2, 14.3);
        amp *= 0.5;
    }
    return v;
}

void main()
{
    vec2 uv = fragTexCoord;
    float speed = (u_ScrollSpeed > 0.01) ? u_ScrollSpeed : 12.0;

    // Height factor: 0.0 at ground base, 1.0 at top crown
    float h = 1.0 - uv.y;

    // Lifetime punch: drills upward quickly, holds, then pinches inward as it dissipates
    float spawnT = smoothstep(0.0, 0.16, u_Progress);
    float endPinch = 1.0 - smoothstep(0.72, 1.0, u_Progress) * 0.55;
    float visibleTop = mix(0.15, 1.0, spawnT);
    if (h > visibleTop) discard;

    // Organic whipping S-curve sway (stronger near the top crown)
    float sway = (sin(h * 6.5 - u_Time * speed * 0.55) * 0.055 +
                  cos(h * 11.0 - u_Time * speed * 0.85) * 0.022) * pow(h, 0.85);

    // Serrated, tiered funnel silhouette (breaks up the flat geometric triangle)
    float tierWave = sin(h * 18.0 - u_Time * speed * 1.2) * 0.028 * h
                   + (fbm(vec2(h * 6.0 - u_Time * (speed * 0.45), u_Time * 0.5)) - 0.5) * 0.07 * h;

    float baseHalfW = mix(0.075, 0.36, pow(h, 0.72)) * endPinch + tierWave;
    float dx = (uv.x - 0.5) - sway;
    float absDx = abs(dx);

    // Main funnel body mask (crisp inner core, slightly feathered outer edge)
    float funnelMask = 1.0 - smoothstep(baseHalfW - 0.025, baseHalfW + 0.015, absDx);

    // True 3D cylindrical wrap coordinate (-PI/2 .. +PI/2 across the front face)
    float normX = clamp(dx / max(0.015, baseHalfW), -1.0, 1.0);
    float cylAngle = asin(normX);
    float depthShade = cos(cylAngle); // 1.0 dead center, 0.0 at wrapping edges

    // Domain-warped FBM along the 3D wrapped surface
    vec2 cylUV = vec2(cylAngle * 1.6 - u_Time * (speed * 0.85) + h * 4.5, h * 5.5 - u_Time * (speed * 0.55));
    float warp = fbm(cylUV);
    float turb = fbm(cylUV * 1.9 + vec2(warp * 2.2, -u_Time * 0.7));

    // Tapered, overlapping spiral wind blades wrapping around the 3D funnel
    float helix1 = sin(cylAngle * 2.0 + h * 15.0 - u_Time * (speed * 1.35) + warp * 2.6);
    float helix2 = sin(cylAngle * 3.0 + h * 24.0 - u_Time * (speed * 1.85) - warp * 1.9);

    // Modulate thickness so each wind band tapers into a sharp point instead of infinite stripes
    float taper1 = 0.5 + 0.5 * sin(cylAngle * 1.0 - h * 6.0 + u_Time * (speed * 0.65));
    float taper2 = 0.5 + 0.5 * cos(cylAngle * 2.0 + h * 9.0 - u_Time * (speed * 0.90));

    float blade1 = smoothstep(0.45 - taper1 * 0.35, 0.90, helix1) * taper1;
    float blade2 = smoothstep(0.55 - taper2 * 0.30, 0.94, helix2) * taper2 * 0.80;

    // Detached exterior orbiting wind slash tendrils whipping around the outside of the funnel
    float orbitRadius = baseHalfW * (1.12 + 0.16 * sin(h * 10.0 - u_Time * speed));
    float orbitBand = exp(-pow((absDx - orbitRadius) * 42.0, 2.0));
    float orbitArc = smoothstep(0.35, 0.88, sin(h * 14.0 - u_Time * (speed * 1.5) + sign(dx) * 1.5 + warp * 2.0));
    float outerTendrils = orbitBand * orbitArc * smoothstep(0.08, 0.88, h) * endPinch;

    // Ground-level suction vortex ring at the base (h < 0.14)
    float baseRingH = exp(-pow((h - 0.045) * 26.0, 2.0));
    float baseRingW = 1.0 - smoothstep(0.14, 0.34 * endPinch, absDx);
    float baseSwirl = smoothstep(0.25, 0.85, sin(dx * 28.0 - u_Time * speed * 1.6 + warp * 3.0));
    float groundVortex = baseRingH * baseRingW * (0.45 + 0.55 * baseSwirl);

    // Top crown dissipation + bottom anchor
    float crownFade = 1.0 - smoothstep(visibleTop - 0.16, visibleTop, h);
    float bottomAnchor = smoothstep(0.0, 0.04, h);

    float coreBody = funnelMask * bottomAnchor * crownFade * (0.35 + 0.65 * turb);
    float sharpWind = clamp((blade1 + blade2) * funnelMask * bottomAnchor * crownFade + outerTendrils * 0.95 + groundVortex, 0.0, 1.4);

    float fadeOut = 1.0 - smoothstep(0.74, 1.0, u_Progress);
    float alpha = clamp(coreBody * 0.62 + sharpWind * 0.88, 0.0, 1.0) * fadeOut;
    if (alpha < 0.025) discard;

    // 3-tone stylized fighting-game wind palette + 3D cylindrical edge rim
    vec3 baseCol   = (length(fragColor.rgb) > 0.01) ? fragColor.rgb : vec3(0.24, 0.90, 0.58);
    vec3 shadowCol = baseCol * vec3(0.24, 0.42, 0.50);
    vec3 midCol    = baseCol * 1.15;
    vec3 edgeCol   = mix(baseCol, vec3(0.95, 1.0, 0.98), 0.85);

    // Darken inner core slightly for volume, brighten wrapping edges + sharp wind blades
    float edgeRim = (1.0 - depthShade) * funnelMask * 0.55;
    vec3 col = mix(shadowCol, midCol, smoothstep(0.15, 0.70, turb * 0.7 + depthShade * 0.3));
    col = mix(col, edgeCol, clamp(smoothstep(0.35, 1.05, sharpWind) + edgeRim * 0.5, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
