#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_ScrollSpeed;
uniform vec3 u_AccentColor; // {255,140,40} normal or {255,105,30} Overdrive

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

void main() {
    // Centered coordinates (-1..1); +X is forward leading shockwave nose, -X is fiery wake
    vec2 p = (fragTexCoord - 0.5) * 2.0;
    vec2 orbP = p - vec2(0.20, 0.0);

    vec3 accent    = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.00, 0.55, 0.16);
    vec3 rimRed    = mix(vec3(0.88, 0.12, 0.04), accent * 0.55, 0.35);
    vec3 brightGold = vec3(1.00, 0.88, 0.24);
    vec3 whiteCore  = vec3(1.00, 0.99, 0.88);

    float speed = (u_ScrollSpeed > 0.01) ? u_ScrollSpeed : 1.5;

    // 1. Compressed Kinetic Orb + Trailing Magma Wake
    float stretchX = (orbP.x < 0.0) ? orbP.x * 0.62 : orbP.x * 1.18;
    float taperY = mix(1.0, 1.38, clamp(-orbP.x * 0.85, 0.0, 1.0));
    float dist = length(vec2(stretchX, orbP.y * taperY));

    vec2 swirlUV = vec2(p.x * 2.8 - u_Time * speed * 6.5, p.y * 3.4);
    float turb = fbm(swirlUV + vec2(0.0, fbm(swirlUV * 1.6) * 1.8));
    float wakeFactor = smoothstep(0.30, -0.95, p.x);
    float disp = (turb - 0.44) * mix(0.10, 0.38, wakeFactor);

    float pulse = sin(u_Time * 26.0) * 0.025;
    float orbField = (0.72 + pulse) - (dist + disp);
    float bodyAlpha = smoothstep(-0.03, 0.06, orbField);

    // 2. Twin Forward Kinetic Shockwave Rings (punch-cannon compression waves)
    float ring1Dist = length((orbP - vec2(0.18, 0.0)) * vec2(1.65, 0.95));
    float ring2Dist = length((orbP - vec2(0.32, 0.0)) * vec2(1.90, 1.05));
    float frontHalf = smoothstep(-0.15, 0.35, orbP.x);
    float shock1 = exp(-pow((ring1Dist - 0.48) * 15.0, 2.0)) * frontHalf;
    float shock2 = exp(-pow((ring2Dist - 0.56) * 18.0, 2.0)) * frontHalf * 0.80;

    // 3. Flying Ember Sparks in Wake
    vec2 emberUV = vec2(p.x * 8.5 - u_Time * speed * 9.0, p.y * 8.5);
    float eRnd = hash21(floor(emberUV));
    vec2 eGv = fract(emberUV) - 0.5;
    float spark = (eRnd > 0.84) ? smoothstep(0.24, 0.04, length(vec2(eGv.x * 0.48, eGv.y * 1.4))) : 0.0;
    float emberZone = smoothstep(0.35, -0.90, p.x) * (1.0 - smoothstep(0.45, 0.95, abs(p.y)));
    float emberAlpha = spark * emberZone * (1.0 - bodyAlpha) * 0.95;

    float alpha = clamp(bodyAlpha + shock1 * 0.75 + shock2 * 0.55 + emberAlpha, 0.0, 1.0);
    if (alpha < 0.025) discard;

    float heatBias = smoothstep(-0.45, 0.42, orbP.x) * 0.35;
    float heat = clamp(orbField * 1.35 + heatBias + (turb - 0.40) * 0.40, 0.0, 1.35);

    vec3 col = mix(rimRed, accent, smoothstep(0.02, 0.30, heat));
    col = mix(col, brightGold, smoothstep(0.30, 0.58, heat));
    col = mix(col, whiteCore, smoothstep(0.58, 0.88, heat));

    // Pressurized gauntlet shock-core + crisp white-gold bow shockwaves
    float coreSpot = exp(-pow(length((orbP - vec2(0.06, 0.0)) * vec2(1.15, 1.15)) * 2.7, 2.0));
    col = mix(col, whiteCore, clamp(coreSpot * 0.82 + shock1 * 0.75 + shock2 * 0.60, 0.0, 1.0));

    vec3 emberCol = mix(accent, brightGold, fract(eRnd * 13.7));
    col = mix(col, emberCol, clamp(emberAlpha, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
