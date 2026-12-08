#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;
uniform vec3 u_AccentColor; // Bound from color = BLOOD_CREST

// Signed Distance Function for a 2D line segment
float sdSegment(vec2 p, vec2 a, vec2 b) {
    vec2 pa = p - a, ba = b - a;
    float h = clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0);
    return length(pa - ba * h);
}

// Signed Distance Function for an asymmetric diamond kunai blade
// Tip at (xTip, 0), widest shoulders at (xShoulder, +-halfW), base at (xBase, 0)
float sdKunaiBlade(vec2 p, float xTip, float xShoulder, float xBase, float halfW) {
    float ay = abs(p.y);
    if (p.x >= xShoulder) {
        // Front tapered edge from shoulder to tip
        float t = clamp((p.x - xShoulder) / (xTip - xShoulder), 0.0, 1.0);
        float maxY = mix(halfW, 0.0, t);
        return max(p.x - xTip, ay - maxY);
    } else {
        // Back bevel from base to shoulder
        float t = clamp((p.x - xBase) / (xShoulder - xBase), 0.0, 1.0);
        float maxY = mix(0.0, halfW, t);
        return max(xBase - p.x, ay - maxY);
    }
}

void main() {
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.01) discard;

    // Accent color from BLOOD_CREST, fallback to crimson
    vec3 bloodCol = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.86, 0.07, 0.18);
    vec3 hotEdge  = mix(bloodCol, vec3(1.0, 0.78, 0.84), 0.55);

    // Remap UV to [-1, 1] where +X is the forward tip (matches rotate_to_velocity = true)
    // Compress Y slightly inside the square quad (width_pct = 0.024, height_pct = 0.024)
    // so the kunai has sleek, sharp dagger proportions rather than looking stubby.
    vec2 p = fragTexCoord * 2.0 - 1.0;

    // 1. Pommel Ring (left side: x around -0.78)
    vec2 ringCenter = vec2(-0.78, 0.0);
    float dRing = abs(length(p - ringCenter) - 0.14) - 0.042;

    // 2. Wrapped Handle / Grip (from x = -0.64 to x = -0.18)
    float dHandle = sdSegment(p, vec2(-0.64, 0.0), vec2(-0.18, 0.0)) - 0.075;

    // 3. Crossguard Collar (at x = -0.18)
    float dGuard = sdSegment(p, vec2(-0.18, -0.16), vec2(-0.18, 0.16)) - 0.045;

    // 4. Diamond Blade (base at -0.16, wide shoulder at 0.12, razor tip at 0.94)
    float dBlade = sdKunaiBlade(p, 0.94, 0.12, -0.16, 0.34);

    // Combine all parts
    float dTotal = min(min(dRing, dHandle), min(dGuard, dBlade));

    // Crisp anti-aliased silhouette + black vector ink outline
    float outlineThickness = 0.045;
    float alpha = 1.0 - smoothstep(outlineThickness - 0.02, outlineThickness + 0.015, dTotal);
    if (alpha < 0.02) discard;

    // Default to crisp black ink outline
    vec3 col = vec3(0.02, 0.02, 0.03);

    // Inside the solid shape (inside the ink border)
    if (dTotal < 0.0) {
        if (dBlade < 0.0) {
            // Blade bevel shading: top facet brighter than bottom facet
            float facet = (p.y < 0.0) ? 1.0 : 0.45;
            vec3 steelDark = vec3(0.12, 0.13, 0.17);
            vec3 steelHi   = vec3(0.46, 0.50, 0.58);
            col = mix(steelDark, steelHi, facet);

            // Razor outer edge glow tinted with BLOOD_CREST
            float edgeGlow = smoothstep(-0.11, 0.0, dBlade);
            col = mix(col, bloodCol * 1.35, edgeGlow * 0.85);
            col = mix(col, hotEdge, smoothstep(-0.04, 0.0, dBlade) * 0.65);

            // Glowing crimson fuller (blood groove) down the center spine
            float dFuller = sdSegment(p, vec2(-0.06, 0.0), vec2(0.55, 0.0)) - 0.028;
            if (dFuller < 0.0) {
                float pulse = 0.85 + 0.15 * sin(u_Time * 14.0 - p.x * 10.0);
                col = mix(bloodCol, hotEdge, 0.5) * pulse;
            }
        } else if (dHandle < 0.0) {
            // Crimson-wrapped grip with dark diagonal cross-bindings
            float wrap = sin((p.x * 38.0) + abs(p.y) * 18.0);
            vec3 wrapDark = vec3(0.08, 0.02, 0.04);
            vec3 wrapRed  = bloodCol * 0.85;
            col = mix(wrapDark, wrapRed, smoothstep(-0.2, 0.3, wrap));
        } else {
            // Metallic guard & pommel ring
            float spec = smoothstep(0.04, -0.02, p.y);
            col = mix(vec3(0.16, 0.17, 0.22), vec3(0.45, 0.48, 0.56), spec);
        }
    }

    finalColor = vec4(col, alpha * tex.a * fragColor.a);
}
