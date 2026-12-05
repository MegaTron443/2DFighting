#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;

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
    for (int i = 0; i < 4; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.04 + vec2(13.1, 7.7);
        amp *= 0.5;
    }
    return v;
}

void main()
{
    // Centered coordinates (-1 .. +1); +X is the leading nose, -X is the trailing flame wake
    vec2 p = (fragTexCoord - 0.5) * 2.0;

    // Shift center forward (+X) so the bright yellow head sits cleanly in front
    vec2 headP = p - vec2(0.24, 0.0);

    // Teardrop / comet compression: blunt nose on +X, elongated tail on -X
    float stretchX = (headP.x < 0.0) ? (headP.x * 0.58) : (headP.x * 1.24);
    float tailTaper = mix(1.0, 1.48, clamp(-headP.x * 0.85, 0.0, 1.0));
    vec2 shapeP = vec2(stretchX, headP.y * tailTaper);
    float dist = length(shapeP);

    // Fast rearward-rushing plasma turbulence (flows from +X nose toward -X tail)
    vec2 flowUV = vec2(p.x * 2.6 - u_Time * 9.5, p.y * 3.4);
    float warp = fbm(flowUV);
    float turb = fbm(flowUV * 1.85 + vec2(-u_Time * 5.0, warp * 2.4));

    // Licking flame tongues tearing backward more strongly in the wake (-X)
    float wakeFactor = smoothstep(0.35, -0.95, p.x);
    float flameDisplace = (turb - 0.42) * mix(0.11, 0.44, wakeFactor);

    float pulse = sin(u_Time * 24.0) * 0.025;
    float flameField = (0.76 + pulse) - (dist + flameDisplace);

    // Crisp outer flame silhouette
    float bodyAlpha = smoothstep(-0.02, 0.05, flameField);

    // Detached flying ember sparks peeling off the wake
    vec2 emberUV = vec2(p.x * 9.0 - u_Time * 14.0, p.y * 9.0 + sin(p.x * 6.0 + u_Time * 8.0) * 0.4);
    vec2 eId = floor(emberUV);
    vec2 eGv = fract(emberUV) - 0.5;
    float eRnd = hash21(eId);
    float sparkDist = length(vec2(eGv.x * 0.45, eGv.y * 1.4));
    float spark = (eRnd > 0.83) ? smoothstep(0.24, 0.04, sparkDist) : 0.0;
    float emberZone = smoothstep(0.45, -0.85, p.x) * (1.0 - smoothstep(0.45, 0.95, abs(p.y)));
    float emberAlpha = spark * emberZone * (1.0 - bodyAlpha) * 0.95;

    float alpha = clamp(bodyAlpha + emberAlpha, 0.0, 1.0);
    if (alpha < 0.025) discard;

    // 4-tier stylized fighting-game fire palette
    vec3 rimCrimson = vec3(0.82, 0.09, 0.02);
    vec3 midOrange  = vec3(1.00, 0.38, 0.03);
    vec3 brightGold = vec3(1.00, 0.86, 0.14);
    vec3 whiteCore  = vec3(1.00, 0.99, 0.82);

    // Forward bias pushes yellow-gold heat toward the front (+X) and keeps the tail orange/red
    float forwardHeatBias = smoothstep(-0.45, 0.45, headP.x) * 0.34;
    float heat = clamp(flameField * 1.35 + forwardHeatBias + (turb - 0.38) * 0.45, 0.0, 1.35);

    // Build outer orange-red flame first
    vec3 outerFlame = mix(rimCrimson, midOrange, smoothstep(0.02, 0.28, heat));

    // Apply fragColor tint only to the outer fire so an orange projectile color doesn't kill the yellow core
    vec3 tint = (length(fragColor.rgb) > 0.01) ? fragColor.rgb : vec3(1.0);
    outerFlame *= mix(vec3(1.0), tint, 0.55);

    // Layer bright golden-yellow and white-hot core on top un-darkened
    vec3 col = mix(outerFlame, brightGold, smoothstep(0.26, 0.54, heat));
    col = mix(col, whiteCore, smoothstep(0.56, 0.86, heat));

    // Dedicated glowing yellow-white fireball head & compressed bow-shock arc in front (+X)
    float frontCore = exp(-pow(length((headP - vec2(0.06, 0.0)) * vec2(1.25, 1.15)) * 2.5, 2.0));
    float noseArc   = exp(-pow((length(headP * vec2(1.35, 0.95)) - 0.42) * 16.0, 2.0))
                    * smoothstep(-0.10, 0.30, headP.x);

    col = mix(col, brightGold, clamp(frontCore * 0.75, 0.0, 1.0));
    col = mix(col, whiteCore, clamp(frontCore * 0.65 + noseArc * 0.80, 0.0, 1.0));

    // Bright yellow-orange detached ember sparks
    vec3 emberCol = mix(midOrange, brightGold, fract(eRnd * 17.3));
    col = mix(col, emberCol, clamp(emberAlpha, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
