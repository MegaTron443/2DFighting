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
    float fade = 1.0 - smoothstep(0.32, 1.0, t);

    vec2 p = (fragTexCoord - 0.5) * 2.0;
    vec2 gp = p - vec2(0.0, 0.42);

    vec3 accent   = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(1.00, 0.52, 0.14);
    vec3 deepFire = vec3(0.90, 0.14, 0.04);
    vec3 hotCore  = mix(accent, vec3(1.0, 0.98, 0.84), 0.85);

    // 1. Twin Expanding Ground-Crater Shockwave Rings
    float gDist = length(vec2(gp.x, gp.y * 2.6));
    float ring1 = smoothstep(0.09 * (1.15 - t * 0.5), 0.01, abs(gDist - (0.14 + 0.82 * easeOut)));
    float ring2 = smoothstep(0.07, 0.01, abs(gDist - (0.08 + 0.54 * easeOut)));

    // 2. Erupting Vertical Magma Blast Pillar
    float pillarW = 0.24 + 0.16 * easeOut;
    float pillar = smoothstep(pillarW, 0.02, abs(gp.x)) * smoothstep(0.18, -1.35, gp.y)
                 * (0.75 + 0.25 * sin(gp.y * 18.0 + t * 24.0));

    // 3. Incandescent Radial Debris Rays
    float rayA = atan(gp.y, gp.x);
    float rays = pow(max(0.0, abs(sin(rayA * 9.0 + 0.4))), 7.0)
               * step(gp.y, 0.20)
               * smoothstep(0.95, 0.10, length(gp));

    // 4. White-Hot Impact Flash Core
    float coreFlash = smoothstep(0.46 * (1.0 - t * 0.55), 0.02, length(vec2(gp.x, gp.y * 1.4)))
                    * (1.0 - smoothstep(0.06, 0.78, t));

    vec3 col = deepFire * (pillar * 0.45 + rays * 0.35)
             + accent * (ring1 * 1.05 + ring2 * 0.90 + pillar * 0.75 + rays * 0.70)
             + hotCore * (coreFlash * 1.55 + ring1 * 0.40 + ring2 * 0.35);

    float alpha = clamp((ring1 + ring2 * 0.85 + pillar * 0.80 + rays * 0.75 + coreFlash) * fade, 0.0, 1.0);
    if (alpha < 0.02) discard;

    finalColor = vec4(col * fragColor.rgb, alpha);
}
