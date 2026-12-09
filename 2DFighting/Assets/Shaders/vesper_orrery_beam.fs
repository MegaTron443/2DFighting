#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform float u_ScrollSpeed;
uniform vec3 u_AccentColor;

void main() {
    // Hyper-lance rail beam flying right (+X): x=1 is spearhead nose, x=0 is trailing plasma wake
    vec2 uv = fragTexCoord;
    float x = uv.x;
    float y = (uv.y - 0.5) * 2.0; // -1..1
    float ay = abs(y);

    vec3 glowCol = (length(u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.20, 0.82, 1.0);
    vec3 hotCore = mix(glowCol, vec3(1.0), 0.85);

    float speed = (u_ScrollSpeed > 0.01) ? u_ScrollSpeed : 1.8;
    float tFlow = u_Time * speed * 14.0;

    // Tapered hyper-lance nose at x > 0.82 and soft wake fade at x < 0.18
    float noseEnvelope = mix(1.0, smoothstep(1.0, 0.82, x), step(0.82, x));
    float wakeEnvelope = smoothstep(0.0, 0.20, x);
    float env = noseEnvelope * wakeEnvelope;

    // High-energy scrolling plasma wave & core beam
    float waveJitter = sin(x * 18.0 - tFlow) * 0.06;
    float outerSheath = smoothstep(0.92 * env, 0.24 * env, ay + waveJitter * 0.5) * env;
    float midBeam     = smoothstep(0.52 * env, 0.10 * env, ay) * env;
    float whiteCore   = smoothstep(0.24 * env, 0.03 * env, ay) * env * smoothstep(0.05, 0.22, x);

    // Propagating forward chevron shock-rings along the lance
    float chevronPhase = fract(x * 3.8 - abs(y) * 0.75 - u_Time * speed * 2.6);
    float chevron = smoothstep(0.12, 0.02, abs(chevronPhase - 0.5)) * outerSheath;

    // Crackling outer lightning rails
    float railTop = smoothstep(0.08, 0.01, abs(ay - (0.58 + 0.16 * sin(x * 26.0 + tFlow * 1.4)))) * env;

    vec3 col = glowCol * (outerSheath * 0.78 + midBeam * 0.85 + railTop * 0.90)
             + hotCore * (whiteCore * 1.55 + chevron * 0.95);

    float alpha = clamp(outerSheath * 0.78 + midBeam * 0.90 + whiteCore + railTop * 0.65, 0.0, 1.0);
    if (alpha < 0.02) discard;

    finalColor = vec4(col, alpha * fragColor.a);
}
