#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform vec2 u_Resolution;
uniform vec2 u_Center;      // Normalized screen origin of Stasis Riposte parry
uniform float u_WaveRadius; // 0.0 -> 1.85 expanding Za Warudo dome
uniform float u_Intensity;  // 0.0 -> 1.0 overall stasis fade

void main() {
    vec2 uv = fragTexCoord;
    vec2 center = (dot(u_Center, u_Center) < 0.0001) ? vec2(0.5, 0.5) : u_Center;
    float intensity = clamp(u_Intensity, 0.0, 1.0);

    vec2 res = max(u_Resolution, vec2(1280.0, 720.0));
    float aspect = res.x / res.y;
    vec2 diff = uv - center;
    diff.x *= aspect;
    float dist = length(diff);

    float waveBand = exp(-pow((dist - u_WaveRadius) / 0.075, 2.0));
    float inside = 1.0 - smoothstep(u_WaveRadius - 0.06, u_WaveRadius + 0.04, dist);

    // Subtle radial ripple + RGB split along the expanding temporal shockfront
    vec2 dir = (dist > 0.0001) ? normalize(diff) / vec2(aspect, 1.0) : vec2(0.0);
    vec2 rippleUv = clamp(uv + dir * waveBand * 0.018 * intensity, 0.001, 0.999);
    float splitAmt = waveBand * 0.014 * intensity;

    vec3 baseCol = texture(texture0, rippleUv).rgb;
    float rS = texture(texture0, clamp(rippleUv + vec2(splitAmt, 0.0), 0.001, 0.999)).r;
    float bS = texture(texture0, clamp(rippleUv - vec2(splitAmt, 0.0), 0.001, 0.999)).b;
    vec3 splitCol = vec3(rS, baseCol.g, bS);

    float luma = dot(splitCol, vec3(0.299, 0.587, 0.114));

    // Preserve vivid neon-pink accents inside the frozen monochrome world
    float pinkAffinity = clamp((splitCol.r - splitCol.g) * 1.4 + (splitCol.b - splitCol.g) * 0.5, 0.0, 1.0);
    vec3 coolMono = vec3(luma) * vec3(0.74, 0.78, 0.94);
    vec3 frozenLook = mix(coolMono, splitCol * vec3(1.12, 0.92, 1.08), pinkAffinity * 0.78);

    // Subtle dark temporal vignette inside freeze
    float vig = 1.0 - clamp(dist * 0.20 * inside, 0.0, 0.28);
    frozenLook *= vig;

    // Dramatic color inversion + neon magenta pulse right on the expanding wavefront
    vec3 inverted = vec3(1.0) - splitCol;
    vec3 waveTint = mix(inverted, vec3(1.0, 0.25, 0.65), 0.28);

    vec3 effectCol = mix(splitCol, frozenLook, inside);
    effectCol = mix(effectCol, waveTint, waveBand * 0.85);

    vec3 outCol = mix(baseCol, effectCol, intensity);
    finalColor = vec4(outCol, 1.0) * fragColor;
}
