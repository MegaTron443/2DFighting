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
    float fade = 1.0 - smoothstep(0.30, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;

    vec3 accent  = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.00, 0.60, 0.16);
    vec3 hotCore = mix(accent, vec3(1.0, 0.98, 0.82), 0.82);

    // 1. Flattened Ground-Hugging Molten Shockwave Ellipse
    vec2 gp = p - vec2(0.0, 0.55);
    float gDist = length(vec2(gp.x, gp.y * 2.8));
    float gRing = smoothstep(0.08 * (1.2 - t * 0.6), 0.01, abs(gDist - (0.14 + 0.78 * easeOut)));

    // 2. Erupting Overhead Slam Impact Crown & Radial Shock Rays
    float rayAngle = atan(gp.y, gp.x);
    float upwardRays = pow(max(0.0, abs(sin(rayAngle * 7.0))), 6.0)
                     * step(gp.y, 0.15)
                     * smoothstep(0.95, 0.08, length(gp));

    // 3. Superheated Ground Crater Core Flash
    float craterFlash = smoothstep(0.44 * (1.0 - t * 0.5), 0.02, length(vec2(gp.x, gp.y * 1.7)))
                      * (1.0 - smoothstep(0.08, 0.80, t));

    vec3 col = accent * (gRing * 1.05 + upwardRays * 0.90)
             + hotCore * (craterFlash * 1.45 + gRing * 0.45);
    float alpha = clamp((gRing + upwardRays * 0.78 + craterFlash) * fade, 0.0, 1.0);

    if (alpha < 0.02) discard;
    finalColor = vec4(col * fragColor.rgb, alpha);
}
