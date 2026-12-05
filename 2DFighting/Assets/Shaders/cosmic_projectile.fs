#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;

// Optional overrides (falls back to projectile's fragColor if not set)
uniform vec3 u_AccentColor;
uniform float u_FlipX;       // Set 1.0 if facing left (if not already flipped via srcRect)
uniform float u_ScrollSpeed; // Star/nebula drift speed (default 1.2)

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float noise2D(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

float fbm(vec2 p) {
    float v = 0.0;
    float amp = 0.5;
    mat2 rot = mat2(0.80, 0.60, -0.60, 0.80);
    for (int i = 0; i < 3; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.04 + vec2(13.1, 7.7);
        amp *= 0.5;
    }
    return v;
}

float starField(vec2 uv, float density, float threshold) {
    vec2 id = floor(uv * density);
    vec2 gv = fract(uv * density) - 0.5;
    float rnd = hash21(id);
    if (rnd < threshold) return 0.0;

    vec2 off = vec2(hash21(id + 11.3), hash21(id + 27.1)) - 0.5;
    float d = length(gv - off * 0.55);
    float twinkle = 0.70 + 0.30 * sin(u_Time * 7.0 + rnd * 35.0);
    return smoothstep(0.15, 0.0, d) * twinkle;
}

void main()
{
    vec2 uv = fragTexCoord;
    if (u_FlipX > 0.5) uv.x = 1.0 - uv.x;

    vec2 p = (uv - 0.5) * 2.0;
    float absY = abs(p.y);
    float y2 = p.y * p.y;
    if (y2 > 0.98) discard;

    float speed = (u_ScrollSpeed > 0.001) ? u_ScrollSpeed : 1.5;

    // 1. Aerodynamic Crescent Geometry (swept-back razor tips + energetic pulse)
    float pulse = sin(u_Time * 20.0) * 0.015;
    float outerX = (0.86 + pulse) - 1.28 * pow(absY, 1.85);

    // Taper thickness sharply to zero at top & bottom tips (absY -> 0.98)
    float tipTaper = pow(max(0.0, 1.0 - (y2 / 0.96)), 0.85);
    float baseThickness = 0.68 * tipTaper;

    // Turbulent plasma tearing off the trailing back edge (innerX)
    vec2 wakeFlow = vec2(p.x * 3.5 - u_Time * (speed * 6.5), p.y * 5.0);
    float wakeTurb = fbm(wakeFlow);
    float wakeRipples = (wakeTurb - 0.45) * 0.28 * tipTaper;

    float innerX = outerX - baseThickness + wakeRipples;
    float actualThickness = max(0.001, outerX - innerX);

    // Crisp leading cutting edge, tearing turbulent trailing edge
    float outerCut = 1.0 - smoothstep(outerX - 0.022, outerX + 0.014, p.x);
    float innerCut = smoothstep(innerX - 0.14 * tipTaper, innerX + 0.03, p.x);
    float bodyShape = outerCut * innerCut;

    // Subtle forward bow-shock pressure wave just ahead of the leading blade edge
    float distAhead = p.x - outerX;
    float bowShock = exp(-pow((distAhead - 0.045) * 38.0, 2.0)) * tipTaper * 0.42;

    // Detached cosmic sparks peeling off behind the trailing edge
    vec2 sparkUV = vec2(p.x * 10.0 - u_Time * (speed * 9.0), p.y * 10.0);
    vec2 sId = floor(sparkUV);
    vec2 sGv = fract(sparkUV) - 0.5;
    float sRnd = hash21(sId);
    float sparkStreak = (sRnd > 0.86) ? smoothstep(0.22, 0.03, length(vec2(sGv.x * 0.4, sGv.y * 1.5))) : 0.0;
    float wakeZone = smoothstep(innerX + 0.05, innerX - 0.35, p.x) * (1.0 - smoothstep(0.55, 0.92, absY));
    float trailingSparks = sparkStreak * wakeZone * (1.0 - bodyShape) * 0.85;

    float totalAlpha = clamp(bodyShape + bowShock + trailingSparks, 0.0, 1.0);
    if (totalAlpha < 0.02) discard;

    // Normalized position from trailing edge (0.0) to razor leading edge (1.0)
    float edgeT = clamp((p.x - innerX) / actualThickness, 0.0, 1.0);

    vec3 accent = (length(u_AccentColor) > 0.01)
        ? u_AccentColor
        : (length(fragColor.rgb) > 0.01 ? fragColor.rgb : vec3(0.72, 0.25, 1.0));

    // 2. Curved Cosmic Interior (warped along the crescent arc so stars flow with the blade)
    vec2 curvedUV = vec2((p.x - outerX) * 1.35 - u_Time * (speed * 0.45), p.y * 0.95 + (p.x * p.y) * 0.25);
    float neb = fbm(curvedUV * 4.5 + vec2(wakeTurb * 0.6, u_Time * 0.15));
    float stars = starField(curvedUV, 20.0, 0.82) + starField(curvedUV + 0.37, 38.0, 0.86) * 0.75;

    // High-speed longitudinal energy streaks shooting backward from the cutting edge
    float streakNoise = noise2D(vec2((p.x - outerX) * 2.5 - u_Time * (speed * 8.0), p.y * 18.0));
    float speedLines = smoothstep(0.68, 0.94, streakNoise) * smoothstep(0.25, 0.92, edgeT);

    vec3 darkSky = mix(vec3(0.02, 0.008, 0.065), accent * 0.48, smoothstep(0.28, 0.82, neb));
    darkSky += vec3(0.95, 0.92, 1.0) * stars * 1.40;
    darkSky += accent * speedLines * 0.75;

    // 3. Razor Leading Edge + White-Hot Core + Inner Rim Glow
    float edgeBand  = smoothstep(0.56, 0.94, edgeT);
    float hotCore   = smoothstep(0.84, 0.98, edgeT);
    float trailRim  = (1.0 - smoothstep(0.0, 0.20, edgeT)) * smoothstep(0.35, 0.85, wakeTurb) * 0.55;

    vec3 col = mix(darkSky, accent * 1.38, clamp(edgeBand * 0.92 + trailRim, 0.0, 1.0));
    col = mix(col, vec3(1.0, 0.97, 1.0), clamp(hotCore * 0.90 + speedLines * 0.35, 0.0, 1.0));

    // Blend in the translucent forward bow-shock & trailing cosmic sparks outside the main blade
    vec3 outerEnergyCol = mix(accent * 1.25, vec3(1.0, 0.97, 1.0), 0.55);
    col = mix(col, outerEnergyCol, clamp((bowShock + trailingSparks) * (1.0 - bodyShape), 0.0, 1.0));

    finalColor = vec4(col, totalAlpha * fragColor.a);
}
