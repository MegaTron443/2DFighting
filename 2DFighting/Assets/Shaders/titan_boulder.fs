#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;

// Optional Uniforms (defaults to seismic granite + cyan core fissures)
uniform vec3 u_RockColor;      // Main stone color (default: vec3(0.36, 0.33, 0.30))
uniform vec3 u_RockShadow;     // Deep rock crevice color (default: vec3(0.14, 0.12, 0.12))
uniform vec3 u_FissureColor;   // Glowing seismic vein color (default: vec3(0.22, 0.88, 1.0))

float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.23);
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
    for (int i = 0; i < 4; i++) {
        v += amp * noise2D(p);
        p = rot * p * 2.05 + vec2(9.2, 4.1);
        amp *= 0.5;
    }
    return v;
}

// Voronoi cellular distance for jagged stone facets & glowing cracks
float voronoiEdge(vec2 x) {
    vec2 n = floor(x);
    vec2 f = fract(x);

    vec2 mg, mr;
    float md = 8.0;

    for (int j = -1; j <= 1; j++) {
        for (int i = -1; i <= 1; i++) {
            vec2 g = vec2(float(i), float(j));
            vec2 o = vec2(hash21(n + g), hash21(n + g + vec2(17.3, 41.9)));
            vec2 r = g + o - f;
            float d = dot(r, r);
            if (d < md) {
                md = d;
                mr = r;
                mg = g;
            }
        }
    }

    md = 8.0;
    for (int j = -1; j <= 1; j++) {
        for (int i = -1; i <= 1; i++) {
            vec2 g = mg + vec2(float(i), float(j));
            vec2 o = vec2(hash21(n + g), hash21(n + g + vec2(17.3, 41.9)));
            vec2 r = g + o - f;
            if (dot(mr - r, mr - r) > 0.0001) {
                md = min(md, dot(0.5 * (mr + r), normalize(r - mr)));
            }
        }
    }
    return md;
}

void main()
{
    vec2 centered = (fragTexCoord - 0.5) * 2.0;

    // Tumbling spin in flight
    float angle = u_Time * 6.5;
    float ca = cos(angle);
    float sa = sin(angle);
    vec2 spinUV = mat2(ca, -sa, sa, ca) * centered;

    // Faceted, craggy boulder silhouette using low-frequency FBM + angular chiseling
    float a = atan(spinUV.y, spinUV.x);
    float facet = abs(sin(a * 3.5 + 0.6)) * 0.08 + fbm(spinUV * 2.4) * 0.22;
    float radius = length(centered) + facet;

    // Discard outside rock silhouette
    if (radius > 0.98) discard;

    // Crisp dark ink border around boulder matching character linework
    if (radius > 0.89) {
        finalColor = vec4(0.02, 0.02, 0.04, 1.0) * fragColor;
        return;
    }

    vec3 rockMid   = (length(u_RockColor)    > 0.01) ? u_RockColor    : vec3(0.36, 0.33, 0.30);
    vec3 rockDark  = (length(u_RockShadow)   > 0.01) ? u_RockShadow   : vec3(0.13, 0.11, 0.11);
    vec3 crackGlow = (length(u_FissureColor) > 0.01) ? u_FissureColor : vec3(0.22, 0.88, 1.00);
    vec3 rockHi    = min(rockMid * 1.45 + vec3(0.08), vec3(0.88));

    // Voronoi rock plates & tectonic cracks
    vec2 stoneCoord = spinUV * 2.8 + vec2(3.4, 7.1);
    float edgeDist = voronoiEdge(stoneCoord);
    float grain = fbm(spinUV * 10.0);
    float micro = noise2D(spinUV * 28.0);

    // Directional top-left 3D sphere shading (unrotated so light stays from above while rock tumbles)
    vec3 normal = normalize(vec3(centered.x, centered.y, sqrt(max(0.05, 1.0 - dot(centered, centered)))));
    vec3 lightDir = normalize(vec3(-0.35, -0.75, 0.56));
    float diff = clamp(dot(normal, lightDir), 0.0, 1.0);

    // Cel-stepped + gritty stone shading
    float shade = smoothstep(0.10, 0.85, diff * 0.75 + grain * 0.35);
    vec3 col = mix(rockDark, rockMid, smoothstep(0.0, 0.55, shade));
    col = mix(col, rockHi, smoothstep(0.55, 1.0, shade));
    col *= (0.90 + 0.18 * micro);

    // Dark crevices along Voronoi plate borders
    float crevice = smoothstep(0.14, 0.02, edgeDist);
    col = mix(col, rockDark * 0.45, crevice * 0.75);

    // Glowing seismic energy veins deep inside the core cracks
    float coreProx = smoothstep(0.82, 0.15, length(centered));
    float pulse = 0.85 + 0.15 * sin(u_Time * 8.0);
    float fissure = smoothstep(0.055, 0.005, edgeDist) * coreProx;
    col = mix(col, min(crackGlow * 1.25 + vec3(0.25), vec3(1.05)), fissure * pulse);

    // Inner ambient occlusion next to the black ink outline
    float rimAO = smoothstep(0.76, 0.89, radius);
    col = mix(col, rockDark * 0.40, rimAO * 0.70);

    finalColor = vec4(col, 1.0) * fragColor;
}
