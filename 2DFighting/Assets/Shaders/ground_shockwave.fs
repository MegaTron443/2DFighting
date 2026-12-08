#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform sampler2D texture0;
uniform float u_Time;
uniform vec2 u_Resolution;

// Optional Uniforms (tuned to match P1's Royal Blue / Cyan / Ink palette)
uniform float u_Direction;     // +1.0 right, -1.0 left (default: 1.0)
uniform float u_Intensity;     // Height & energy scale (default: 1.0)
uniform vec3 u_EnergyColor;    // Main cyan energy (default: vec3(0.22, 0.88, 1.0))
uniform vec3 u_DeepColor;      // Royal blue body (default: vec3(0.06, 0.34, 0.88))
uniform vec3 u_CrestColor;     // Crisp white-cyan leading edge (default: vec3(0.90, 0.99, 1.0))

float hash11(float p) {
    p = fract(p * 0.1031);
    p *= p + 33.33;
    p *= p + p;
    return fract(p);
}

// Sharp anti-aliased step
float aaStep(float edge, float x) {
    float w = max(fwidth(x), 0.003);
    return smoothstep(edge - w, edge + w, x);
}

// Evaluates a sharp, aggressive fighting-game shockwave blade (like Power Wave)
// Returns vec3(signedDist, normalizedInteriorX, normalizedHeight)
vec3 evalShockwave(vec2 p, float t, float inten) {
    // Snappy pulse in height & forward lean
    float pulse = sin(t * 22.0) * 0.02;
    float peakY = clamp((0.84 + pulse) * inten, 0.35, 0.94);
    float peakX = 0.68 + cos(t * 18.0) * 0.015; // Leaning aggressively FORWARD

    float baseY = 0.02;
    float h = clamp((p.y - baseY) / (peakY - baseY), 0.0, 1.0);

    // 1. Front leading edge: Sweeps forward from base (0.58) out to a razor-sharp hooking beak (peakX, peakY)
    //    Concave scoop near the top, convex punch in the middle
    float frontCurve = mix(0.56, peakX, pow(h, 0.65)) + sin(h * 3.14159) * 0.11;

    // 2. Back trailing edge: Sweeps from ground tail (0.06) up to peakX, with 3 sharp jagged energy tears!
    float backBase = mix(0.06, peakX, pow(h, 1.55)) - sin(h * 3.14159) * 0.06;

    // Jagged saw-tooth energy spikes ripping off the back edge (animated backward)
    float spikeCoord = h * 4.5 + t * 5.0;
    float spikeSaw = fract(spikeCoord); // 0 -> 1 saw-tooth
    float spikeMask = smoothstep(0.08, 0.25, h) * smoothstep(0.92, 0.72, h);
    float backSpikes = (1.0 - spikeSaw) * 0.11 * spikeMask;
    float backCurve = backBase - backSpikes;

    // Horizontal position inside the blade (0 = back jagged edge, 1 = front razor edge)
    float width = max(frontCurve - backCurve, 0.001);
    float uSlice = clamp((p.x - backCurve) / width, 0.0, 1.0);

    vec2 peakPt    = vec2(peakX, peakY);
    vec2 backFoot  = vec2(0.06, baseY);
    vec2 frontFoot = vec2(0.56, baseY);

    float sd;
    if (p.y > peakY) {
        sd = length(p - peakPt);
    } else if (p.y < baseY) {
        float cx = clamp(p.x, backFoot.x, frontFoot.x);
        sd = length(p - vec2(cx, baseY));
    } else if (p.x < backCurve) {
        sd = (backCurve - p.x) * 0.75;
    } else if (p.x > frontCurve) {
        sd = (p.x - frontCurve) * 0.75;
    } else {
        float dBack  = (p.x - backCurve) * 0.75;
        float dFront = (frontCurve - p.x) * 0.75;
        float dBot   = p.y - baseY;
        float dPeak  = length(p - peakPt) * 0.85;
        sd = -min(min(dBack, dFront), min(dBot, dPeak));
    }

    // 3. Sharp ground-skimming wedge / shock-fang at the front foot
    //    (Gives that heavy ground-scraping friction look)
    float wedgeH = 0.09 * clamp(1.0 - (p.x - 0.52) / 0.36, 0.0, 1.0);
    if (p.x > 0.50 && p.x < 0.88 && p.y >= baseY && p.y < baseY + 0.12) {
        float dWedgeY = (p.y - baseY) - wedgeH;
        float dWedgeX = max(0.50 - p.x, p.x - 0.88);
        float dWedge = max(dWedgeY, dWedgeX);
        sd = min(sd, dWedge);
    }

    // 4. Two sharp angular speed-shards trailing behind the wave (properly bounded in X!)
    float shard1Cycle = fract(t * 3.5);
    float s1X = 0.24 - shard1Cycle * 0.20;
    float s1Len = 0.14 * (1.0 - shard1Cycle * 0.5);
    float s1Y = 0.24;
    if (abs(p.x - s1X) < s1Len) {
        float taper = 1.0 - abs(p.x - s1X) / s1Len;
        float dShard1 = abs(p.y - s1Y) - 0.012 * taper;
        sd = min(sd, dShard1);
    }

    float shard2Cycle = fract(t * 3.5 + 0.5);
    float s2X = 0.34 - shard2Cycle * 0.22;
    float s2Len = 0.12 * (1.0 - shard2Cycle * 0.5);
    float s2Y = 0.44;
    if (abs(p.x - s2X) < s2Len) {
        float taper = 1.0 - abs(p.x - s2X) / s2Len;
        float dShard2 = abs(p.y - s2Y) - 0.010 * taper;
        sd = min(sd, dShard2);
    }

    return vec3(sd, uSlice, h);
}

void main()
{
    vec2 uv = fragTexCoord;
    float dir = (u_Direction < 0.0) ? -1.0 : 1.0;
    float inten = (u_Intensity > 0.01) ? u_Intensity : 1.0;

    // Snappy 20 FPS arcade animation
    float fps = 20.0;
    float t = floor(u_Time * fps) / fps;

    // Flip horizontally when facing left; y = 0.0 is ground baseline
    vec2 p = vec2((dir > 0.0) ? uv.x : (1.0 - uv.x), 1.0 - uv.y);

    vec3 wave = evalShockwave(p, t, inten);
    float sd = wave.x;
    float uSlice = wave.y;
    float h = wave.z;

    // Crisp ink thickness (matches P1's bold black outlines) + subtle outer cyan rim so it pops off dark BGs
    float inkWidth  = 0.014;
    float auraWidth = 0.024;
    float aa = max(fwidth(sd), 0.002);

    if (sd > auraWidth + aa) discard;

    vec3 mainCol  = (length(u_EnergyColor) > 0.01) ? u_EnergyColor : vec3(0.22, 0.88, 1.00);
    vec3 deepCol  = (length(u_DeepColor)   > 0.01) ? u_DeepColor   : vec3(0.06, 0.34, 0.88);
    vec3 crestCol = (length(u_CrestColor)  > 0.01) ? u_CrestColor  : vec3(0.92, 0.99, 1.00);
    vec3 inkCol   = vec3(0.02, 0.02, 0.04);

    // 1. Outside the wave body: Bold Black Ink Outline + Thin Bright Cyan Outer Rim
    if (sd > 0.0) {
        if (sd < inkWidth) {
            finalColor = vec4(inkCol, 1.0) * fragColor;
        } else {
            // Thin glowing cyan halo outside the black ink so the silhouette reads clearly on dark stages
            float rimAlpha = (1.0 - smoothstep(inkWidth, auraWidth, sd)) * 0.65;
            finalColor = vec4(mainCol, rimAlpha) * fragColor;
        }
        return;
    }

    // 2. Inside the Wave: Clean Vector/Mecha Cel-Shaded Energy Bands (matches P1's armor shading!)
    //    Curved arc coordinate following the forward-leaning blade
    float bladeCurve = uSlice + pow(h, 1.4) * 0.28 - sin(h * 3.14159) * 0.08;

    // Animated energy chevrons surging up along the blade
    float surgeWave = sin((h * 6.0 - uSlice * 3.0) - t * 18.0) * 0.06;
    float bandVal = bladeCurve + surgeWave;

    // 3 crisp, flat cel-shaded zones (Zero noisy blobs!)
    // Zone 1 (Back 45%): Royal Blue (matches P1's armor blue)
    // Zone 2 (Mid 35%):  Bright Cyan (matches P1's visor/core glow)
    // Zone 3 (Front 20%): Crisp White-Hot Cutting Edge
    float isCyan  = aaStep(0.46, bandVal);
    float isWhite = aaStep(0.80, bandVal);

    vec3 col = mix(deepCol, mainCol, isCyan);
    col = mix(col, crestCol, isWhite);

    // Sharp graphic panel/energy split line between Royal Blue and Cyan (matches P1's black panel lines)
    float splitLine = 1.0 - aaStep(0.018, abs(bandVal - 0.46));
    col = mix(col, inkCol, splitLine * 0.75);

    // Crisp white-hot tip & bottom ground-friction flash
    float groundFlash = (1.0 - aaStep(0.055, p.y)) * aaStep(0.45, uSlice);
    col = mix(col, vec3(1.0, 1.0, 1.0), groundFlash * 0.85);

    finalColor = vec4(col, 1.0) * fragColor;
}
