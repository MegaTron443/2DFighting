#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_ScrollSpeed;
uniform vec3 u_AccentColor; // CYBER_BLUE or CYBER_OVERWOUND

void main() {
    vec4 tex = texture(texture0, fragTexCoord);
    if (tex.a < 0.15) discard;

    float luma = dot(tex.rgb, vec3(0.299, 0.587, 0.114));

    // Preserve crisp vector ink border of Arrow.png
    if (luma < 0.15 || tex.a < 0.82) {
        finalColor = vec4(0.02, 0.025, 0.04, tex.a) * fragColor;
        return;
    }

    vec3 accent = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.18, 0.78, 1.0);
    vec3 hotCore = mix(accent, vec3(1.0), 0.75);

    float speed = (u_ScrollSpeed > 0.01) ? u_ScrollSpeed : 1.4;
    float pulse = 0.90 + 0.10 * sin(u_Time * 18.0 - fragTexCoord.x * 22.0);
    float energyStreak = smoothstep(0.28, 0.92, fract(fragTexCoord.x * 2.8 - u_Time * speed * 3.4));

    vec3 outCol;
    if (luma > 0.65) {
        // Superheated plasma arrowhead core (matches reference glowing arrow tip)
        outCol = mix(accent, hotCore, 0.68 + 0.30 * energyStreak) * pulse * 1.30;
    } else if (luma > 0.46) {
        // Arrowhead outer bevel & rear energy fins
        float tipBoost = smoothstep(0.55, 0.95, fragTexCoord.x);
        outCol = mix(accent * 0.82, hotCore, 0.42 + tipBoost * 0.25) * pulse;
    } else {
        // Brushed titanium-carbon rail shaft with central cyan energy conduit
        vec3 shaftMetal = vec3(0.16, 0.20, 0.28);
        float centerRail = smoothstep(0.26, 0.0, abs(fragTexCoord.y - 0.5));
        float spark = smoothstep(0.75, 0.98, energyStreak) * centerRail;
        outCol = mix(shaftMetal, accent, centerRail * (0.55 + 0.45 * energyStreak))
               + hotCore * spark * 0.65;
    }

    finalColor = vec4(outCol, tex.a) * fragColor;
}
