#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_ScrollSpeed;
uniform vec3 u_AccentColor;

void main() {
    // Pellet points right (+X): x=1.0 is leading tip, x=0.0 is trailing wake
    vec2 uv = fragTexCoord;
    float y = (uv.y - 0.5) * 2.0; // -1..1
    float x = uv.x;               // 0..1

    vec3 glowCol = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.20, 0.80, 1.0);
    vec3 hotCore = mix(glowCol, vec3(1.0), 0.82);

    // Tapered supersonic flechette envelope: narrow point at tip (x->1), plasma cone behind (x->0)
    float tipTaper = smoothstep(1.02, 0.62, x);
    float tailTaper = smoothstep(0.0, 0.35, x);
    float halfWidth = mix(0.18, 0.78, tipTaper) * smoothstep(0.0, 0.22, x);

    float coreMask = smoothstep(halfWidth * 0.42, halfWidth * 0.06, abs(y)) * smoothstep(0.18, 0.48, x) * smoothstep(1.0, 0.82, x);
    float haloMask = smoothstep(max(0.08, halfWidth), halfWidth * 0.22, abs(y)) * tailTaper * smoothstep(1.02, 0.88, x);

    float speed = (u_ScrollSpeed > 0.01) ? u_ScrollSpeed : 1.5;
    float streak = 0.75 + 0.25 * sin(x * 24.0 - u_Time * speed * 26.0);

    vec3 col = glowCol * haloMask * streak * 1.05
             + hotCore * coreMask * 1.45;
    float alpha = clamp(haloMask * 0.82 + coreMask, 0.0, 1.0);

    if (alpha < 0.02) discard;
    finalColor = vec4(col, alpha * fragColor.a);
}
