#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;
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
        p = rot * p * 2.03 + vec2(11.3, 5.7);
        amp *= 0.5;
    }
    return v;
}

vec3 hsv2rgb(vec3 c) {
    vec3 p = abs(fract(c.xxx + vec3(1.0, 2.0/3.0, 1.0/3.0)) * 6.0 - 3.0);
    return c.z * mix(vec3(1.0), clamp(p - 1.0, 0.0, 1.0), c.y);
}

void main()
{
    vec2 uv = fragTexCoord;
    float speed = (u_ScrollSpeed > 0.01) ? u_ScrollSpeed : 3.4;

    // Slight flare at the bottom ground impact (uv.y -> 1.0) and subtle pulsing width
    float impactZone = smoothstep(0.75, 1.0, uv.y);
    float pulse = 0.94 + 0.06 * sin(u_Time * 22.0 - uv.y * 10.0);
    float halfW = (0.36 + impactZone * 0.14) * pulse;

    // Organic high-speed water ripple along the outer walls
    float edgeRipple = (fbm(vec2(uv.y * 9.0 - u_Time * (speed * 1.4), u_Time * 1.2)) - 0.5) * 0.075;
    float dx = uv.x - 0.5;
    float absDx = abs(dx);
    float effectiveHalfW = max(0.05, halfW + edgeRipple);

    // Crisp pressurized column mask (sharp edge instead of fuzzy airbrush gradient)
    float beamMask = 1.0 - smoothstep(effectiveHalfW - 0.025, effectiveHalfW + 0.015, absDx);

    // True 3D cylindrical wrap across the beam width (-PI/2 .. +PI/2)
    float normX = clamp(dx / effectiveHalfW, -1.0, 1.0);
    float cylAngle = asin(normX);
    float cylDepth = cos(cylAngle); // 1.0 at center, 0.0 at wrapping edges

    // Domain-warped FBM caustics wrapped around the 3D cylinder
    vec2 cylUV = vec2(cylAngle * 1.8 + sin(uv.y * 6.0 - u_Time * 2.0) * 0.35, uv.y * 5.0 - u_Time * speed);
    float warp = fbm(cylUV);
    float caustics = fbm(cylUV * 1.8 + vec2(warp * 1.8, -u_Time * (speed * 0.6)));
    float sharpCaustic = smoothstep(0.66, 0.90, 1.0 - abs(caustics * 2.0 - 1.0));

    // High-velocity vertical pressure needles shooting downward
    float needleNoise = noise2D(vec2(cylAngle * 9.0, uv.y * 2.2 - u_Time * (speed * 2.4)));
    float pressureStreaks = smoothstep(0.72, 0.95, needleNoise);

    // Detached rising mist & water droplets outside the main column
    vec2 dropUV = vec2(dx * 16.0, uv.y * 10.0 - u_Time * (speed * 0.85));
    vec2 dropId = floor(dropUV);
    vec2 dropGv = fract(dropUV) - 0.5;
    float dropRnd = hash21(dropId);
    float dropShape = (dropRnd > 0.78) ? smoothstep(0.28, 0.08, length(dropGv)) : 0.0;
    float outerZone = smoothstep(effectiveHalfW - 0.01, effectiveHalfW + 0.04, absDx)
                    * (1.0 - smoothstep(effectiveHalfW + 0.04, 0.50, absDx));
    float sprayDroplets = dropShape * outerZone * 0.85;

    // Ground impact shockwave collar at the bottom (uv.y > 0.88)
    float baseFlare = exp(-pow((1.0 - uv.y) * 18.0, 2.0)) * (1.0 - smoothstep(0.20, 0.48, absDx));

    // Top entry fade so the beam doesn't clip harshly at the top quad edge
    float topFade = smoothstep(0.0, 0.06, uv.y);

    float totalAlpha = clamp(beamMask * topFade + sprayDroplets * topFade + baseFlare * 0.85, 0.0, 1.0);
    if (totalAlpha < 0.025) discard;

    // Chromatic / prismatic dispersion: shifts hue vertically + refracts strongly along the cylindrical edges
    float hue = fract(uv.y * 0.75 - u_Time * 0.65 + warp * 0.30 + (1.0 - cylDepth) * 0.22);
    vec3 prismCol = hsv2rgb(vec3(hue, 0.76, 1.0));
    vec3 deepAqua = vec3(0.08, 0.36, 0.62);

    // Layering: deep aquatic body -> prismatic refraction -> bright caustic web -> white-hot inner core
    vec3 col = mix(deepAqua, prismCol, 0.55 + 0.45 * warp);
    col = mix(col, min(prismCol * 1.35 + vec3(0.20), vec3(1.0)), sharpCaustic * 0.75);

    // Crisp rim highlight along the cylinder walls + blinding white core
    float rimGlow = (1.0 - cylDepth) * beamMask * 0.70;
    float innerCore = pow(cylDepth, 2.4) * beamMask;
    float whiteHot = clamp(innerCore * 0.72 + pressureStreaks * 0.55 + rimGlow * 0.45 + baseFlare * 0.85, 0.0, 1.0);

    col = mix(col, vec3(0.96, 0.99, 1.0), whiteHot);

    // Tint outer droplets with the local prismatic color
    vec3 dropCol = mix(prismCol, vec3(0.95, 1.0, 1.0), 0.65);
    col = mix(col, dropCol, clamp(sprayDroplets * (1.0 - beamMask), 0.0, 1.0));

    finalColor = vec4(col, totalAlpha * fragColor.a);
}
