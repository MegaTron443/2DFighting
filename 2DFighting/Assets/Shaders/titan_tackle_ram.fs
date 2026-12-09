#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_Progress;
uniform float u_FlipX;
uniform float u_Reverse;
uniform vec3 u_AccentColor;

void main() {
    float t = clamp(u_Progress, 0.0, 1.0);
    float easeOut = 1.0 - pow(1.0 - t, 3.0);
    float fade = 1.0 - smoothstep(0.42, 1.0, t);

    // +X is forward leading shield ram nose (ShaderQuadVFXRenderer flips UV horizontally when !FacingRight)
    vec2 p = (fragTexCoord - 0.5) * 2.0;
    float absY = abs(p.y);

    float noseX = mix(0.35, 0.90, easeOut);
    float noseT = clamp((noseX - p.x) / 1.55, 0.0, 1.0);
    float coneW = mix(0.04, 0.86, pow(noseT, 0.68));

    float wakeFade = smoothstep(-0.98, -0.25, p.x) * smoothstep(0.98, 0.72, p.x);

    // Double forward Mach bow shockwave chevrons
    float bow1 = exp(-pow((absY - coneW * 0.80) * 10.5, 2.0)) * wakeFade;
    float bow2 = exp(-pow((absY - coneW * 0.52) * 12.0, 2.0)) * wakeFade * smoothstep(0.80, -0.30, p.x) * 0.85;

    // Armored kinetic air-wall fill inside cone nose
    float wallFill = smoothstep(0.08, -0.10, absY - coneW * 0.82) * smoothstep(0.95, 0.45, p.x) * smoothstep(-0.65, 0.35, p.x) * 0.42;

    // Horizontal speed-pressure streaks whipping off shield edges
    float streaks = pow(0.5 + 0.5 * sin(absY * 22.0 + p.x * 8.0 - u_Time * 20.0), 3.0)
                  * smoothstep(0.65, -0.85, p.x) * (1.0 - smoothstep(0.45, 0.95, absY)) * 0.72;

    float alpha = clamp((bow1 + bow2 + wallFill + streaks) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.22, 0.88, 1.00);
    vec3 cobalt   = vec3(0.08, 0.34, 0.86);
    vec3 whiteHot = mix(accent, vec3(1.0), 0.88);

    vec3 col = mix(cobalt, accent, clamp(wallFill + bow2 * 0.75 + streaks, 0.0, 1.0));
    col = mix(col, whiteHot, clamp(bow1 * 0.90 + bow2 * 0.45, 0.0, 1.0));

    finalColor = vec4(col, alpha * fragColor.a);
}
