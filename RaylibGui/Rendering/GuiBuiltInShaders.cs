using System.Collections.Generic;

namespace RaylibGui;

/// <summary>
/// Self-contained GLSL 330 fragment shaders bundled inside RaylibGui so it ships with zero external assets.
/// </summary>
public static class GuiBuiltInShaders
{
    public const string PanelShaderId = "gui_panel";
    public const string ProgressBarShaderId = "gui_bar";
    public const string CloseButtonShaderId = "gui_close_button";

    public const string PanelFragment = @"#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform vec2 u_Size;
uniform float u_Time;
uniform float u_Hover;
uniform float u_Selected;
uniform float u_Focused;
uniform float u_Radius;
uniform float u_BorderThickness;
uniform vec3 u_AccentColor;
uniform vec4 u_BgColor;
uniform float u_UseCustomBg;

float sdRoundedBox(vec2 p, vec2 b, float r)
{
    vec2 q = abs(p) - b + r;
    return min(max(q.x, q.y), 0.0) + length(max(q, 0.0)) - r;
}

void main()
{
    vec2 size = max(u_Size, vec2(16.0, 16.0));
    vec2 pixelPos = (fragTexCoord - 0.5) * size;
    vec2 halfSize = size * 0.5;

    float maxR = min(halfSize.x, halfSize.y) * 0.38;
    float radius = clamp((u_Radius > 0.0) ? u_Radius : 8.0, 0.0, maxR);
    float dist = sdRoundedBox(pixelPos, halfSize - vec2(1.5), radius);

    float outerAlpha = 1.0 - smoothstep(-0.75, 0.75, dist);
    float focusAmt = clamp(u_Focused, 0.0, 1.0);

    vec3 bgTop;
    vec3 bgBot;
    float baseAlpha;
    if (u_UseCustomBg > 0.5 && u_BgColor.a > 0.01)
    {
        vec3 baseCol = u_BgColor.rgb;
        baseAlpha = u_BgColor.a;
        bgTop = mix(baseCol * 1.12, min(baseCol * 1.24 + vec3(0.04, 0.03, 0.08), vec3(1.0)), u_Hover);
        bgBot = mix(baseCol * 0.86, baseCol * 0.96, u_Hover);
    }
    else
    {
        bgTop = mix(vec3(0.16, 0.16, 0.20), vec3(0.24, 0.22, 0.34), u_Hover);
        bgBot = mix(vec3(0.09, 0.09, 0.12), vec3(0.14, 0.12, 0.22), u_Hover);
        bgTop += vec3(0.025, 0.028, 0.045) * focusAmt;
        bgBot += vec3(0.012, 0.014, 0.025) * focusAmt;
        baseAlpha = 0.95;
    }

    vec3 col = mix(bgTop, bgBot, fragTexCoord.y);

    // Subtle horizontal scanlines
    float scanline = 0.5 + 0.5 * sin(fragTexCoord.y * size.y * 1.6);
    col -= vec3(0.025) * scanline;

    // Animated diagonal hover sheen
    if (u_Hover > 0.01)
    {
        float sweepPos = mod(u_Time * 1.4, 2.6) - 0.8;
        float diag = (fragTexCoord.x * 0.85) + (fragTexCoord.y * 0.35);
        float sheen = smoothstep(0.18, 0.0, abs(diag - sweepPos)) * u_Hover * 0.28;
        col += u_AccentColor * sheen;
    }

    // Crisp SDF border + inner rim glow
    float highlight = max(max(u_Hover, u_Selected), focusAmt);
    float bt = (u_BorderThickness > 0.0) ? u_BorderThickness : 1.6;
    float borderThickness = mix(bt, bt + 1.0, highlight);
    float borderMask = 1.0 - smoothstep(0.0, 1.2, abs(dist + borderThickness * 0.5) - borderThickness * 0.5);

    vec3 idleBorder = vec3(0.45, 0.46, 0.52);
    vec3 focusBorder = mix(u_AccentColor, vec3(1.0, 0.84, 0.15), 0.35);
    vec3 activeBorder = (u_Selected > 0.5)
        ? vec3(1.0, 0.84, 0.15)
        : ((u_Hover > 0.01) ? u_AccentColor : focusBorder);
    vec3 borderCol = mix(idleBorder, activeBorder, highlight);

    float glowStrength = max(max(u_Hover, u_Selected) * 0.32, focusAmt * 0.18);
    float innerGlow = exp(dist * 0.22) * glowStrength;
    col += activeBorder * innerGlow;

    col = mix(col, borderCol, borderMask);
    finalColor = vec4(col, outerAlpha * baseAlpha);
}";

    public const string CloseButtonFragment = @"#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform vec2 u_Size;
uniform float u_Time;
uniform float u_Hover;
uniform float u_Pressed;
uniform float u_Radius;
uniform vec3 u_AccentColor;

float sdRoundedBox(vec2 p, vec2 b, float r)
{
    vec2 q = abs(p) - b + r;
    return min(max(q.x, q.y), 0.0) + length(max(q, 0.0)) - r;
}

float sdSegment(vec2 p, vec2 a, vec2 b)
{
    vec2 pa = p - a, ba = b - a;
    float h = clamp(dot(pa, ba) / max(dot(ba, ba), 0.0001), 0.0, 1.0);
    return length(pa - ba * h);
}

void main()
{
    vec2 size = max(u_Size, vec2(12.0, 12.0));
    vec2 p = (fragTexCoord - 0.5) * size;
    vec2 halfSize = size * 0.5;

    float maxR = min(halfSize.x, halfSize.y) * 0.42;
    float radius = clamp((u_Radius > 0.0) ? u_Radius : 5.0, 0.0, maxR);
    float dist = sdRoundedBox(p, halfSize - vec2(1.0), radius);
    float outerAlpha = 1.0 - smoothstep(-0.75, 0.75, dist);

    vec3 accent = (dot(u_AccentColor, u_AccentColor) > 0.01) ? u_AccentColor : vec3(0.95, 0.24, 0.30);
    float pressDim = mix(1.0, 0.76, clamp(u_Pressed, 0.0, 1.0));
    vec3 idleTop = vec3(0.24, 0.14, 0.17);
    vec3 idleBot = vec3(0.13, 0.08, 0.10);
    vec3 hoverTop = mix(vec3(0.68, 0.16, 0.22), accent, 0.45);
    vec3 hoverBot = mix(vec3(0.42, 0.09, 0.14), accent * 0.65, 0.40);

    vec3 col = mix(mix(idleTop, hoverTop, u_Hover), mix(idleBot, hoverBot, u_Hover), fragTexCoord.y) * pressDim;

    float scanline = 0.5 + 0.5 * sin(fragTexCoord.y * size.y * 1.6);
    col -= vec3(0.022) * scanline;

    if (u_Hover > 0.01)
    {
        float sweepPos = mod(u_Time * 1.8, 2.4) - 0.7;
        float diag = (fragTexCoord.x * 0.85) + (fragTexCoord.y * 0.35);
        float sheen = smoothstep(0.24, 0.0, abs(diag - sweepPos)) * u_Hover * 0.30;
        col += vec3(1.0, 0.75, 0.78) * sheen;
    }

    float bt = mix(1.3, 2.0, u_Hover);
    float borderMask = 1.0 - smoothstep(0.0, 1.1, abs(dist + bt * 0.5) - bt * 0.5);
    vec3 borderCol = mix(vec3(0.62, 0.36, 0.40), vec3(1.0, 0.82, 0.84), u_Hover);
    col += accent * exp(dist * 0.28) * 0.35 * u_Hover;
    col = mix(col, borderCol, borderMask);

    // Anti-aliased SDF X cross
    float arm = min(halfSize.x, halfSize.y) * 0.42;
    float d1 = sdSegment(p, vec2(-arm, -arm), vec2(arm, arm));
    float d2 = sdSegment(p, vec2(-arm, arm), vec2(arm, -arm));
    float xDist = min(d1, d2) - max(1.0, min(size.x, size.y) * 0.075);
    float xMask = 1.0 - smoothstep(-0.65, 0.65, xDist);
    vec3 xCol = mix(vec3(0.88, 0.82, 0.84), vec3(1.0, 1.0, 1.0), u_Hover);
    col = mix(col, xCol, xMask);

    finalColor = vec4(col, outerAlpha * 0.96);
}";

    public const string ProgressBarFragment = @"#version 330
in vec2 fragTexCoord;
in vec4 fragColor;
out vec4 finalColor;

uniform vec2 u_Size;
uniform float u_Time;
uniform float u_FillPct;
uniform float u_TrailPct;
uniform float u_RightToLeft;
uniform float u_SkewDir;
uniform vec4 u_BgColor;
uniform vec4 u_FillColor;
uniform vec4 u_BorderColor;
uniform float u_BorderThickness;

float sdRoundedBox(vec2 p, vec2 b, float r)
{
    vec2 q = abs(p) - b + r;
    return min(max(q.x, q.y), 0.0) + length(max(q, 0.0)) - r;
}

void main()
{
    vec2 size = max(u_Size, vec2(12.0, 6.0));
    vec2 halfSize = size * 0.5;
    vec2 p = (fragTexCoord - 0.5) * size;

    float skewDir = (abs(u_SkewDir) > 0.01) ? u_SkewDir : ((u_RightToLeft > 0.5) ? -1.0 : 1.0);
    float skewOffset = (fragTexCoord.y - 0.5) * (size.y * 0.34) * skewDir;
    float insetX = size.y * 0.22;

    vec2 boxHalf = vec2(max(2.0, halfSize.x - insetX - 1.5), max(2.0, halfSize.y - 1.5));
    float radius = min(4.0, boxHalf.y * 0.35);
    float dist = sdRoundedBox(vec2(p.x - skewOffset, p.y), boxHalf, radius);

    float outerAlpha = 1.0 - smoothstep(-0.8, 0.8, dist);
    if (outerAlpha <= 0.005)
    {
        finalColor = vec4(0.0);
        return;
    }

    float skewedU = fragTexCoord.x - (skewOffset / size.x);
    float innerMin = insetX / size.x;
    float normU = clamp((skewedU - innerMin) / max(0.001, 1.0 - 2.0 * innerMin), 0.0, 1.0);
    float barT = (u_RightToLeft > 0.5) ? (1.0 - normU) : normU;

    vec3 trackBase = (u_BgColor.a > 0.01) ? u_BgColor.rgb * 0.42 : vec3(0.07, 0.08, 0.12);
    float stripe = 0.5 + 0.5 * sin((p.x + p.y * 1.4) * 0.55);
    vec3 col = trackBase * mix(0.88, 1.08, stripe);
    float alpha = (u_BgColor.a > 0.01) ? max(u_BgColor.a, 0.86) : 0.86;

    float fillPct = clamp(u_FillPct, 0.0, 1.0);
    float trailPct = clamp(u_TrailPct, -1.0, 1.0);

    if (trailPct > fillPct && barT <= trailPct)
    {
        vec3 trailTop = vec3(1.0, 0.88, 0.42);
        vec3 trailBot = vec3(0.88, 0.55, 0.12);
        col = mix(trailTop, trailBot, fragTexCoord.y);
        alpha = 0.96;
    }

    if (fillPct > 0.001 && barT <= fillPct)
    {
        vec3 fillTop = min(u_FillColor.rgb * 1.25 + vec3(0.06), vec3(1.0));
        vec3 fillBot = u_FillColor.rgb * 0.58;
        vec3 fillCol = mix(fillTop, fillBot, smoothstep(0.15, 0.95, fragTexCoord.y));

        float sweepPos = mod(u_Time * 0.75, 2.4) - 0.5;
        float sheen = smoothstep(0.18, 0.0, abs(barT - sweepPos)) * 0.20;
        fillCol += vec3(1.0) * sheen;

        if (fillPct < 0.995)
        {
            float edgeGlow = 1.0 - smoothstep(0.0, 0.016, abs(barT - fillPct));
            fillCol = mix(fillCol, vec3(1.0, 0.98, 0.95), edgeGlow * 0.72);
        }

        col = fillCol;
        alpha = max(u_FillColor.a, 0.94);
    }

    float gloss = smoothstep(0.06, 0.16, fragTexCoord.y) * (1.0 - smoothstep(0.24, 0.44, fragTexCoord.y));
    col += vec3(1.0) * gloss * 0.15;

    if (u_BorderThickness > 0.01)
    {
        float bt = max(1.1, u_BorderThickness);
        float borderMask = 1.0 - smoothstep(0.0, 1.1, abs(dist + bt * 0.5) - bt * 0.5);
        vec3 borderTop = min(u_BorderColor.rgb * 1.15, vec3(1.0));
        vec3 borderBot = u_BorderColor.rgb * 0.65;
        vec3 borderCol = mix(borderTop, borderBot, fragTexCoord.y);
        col = mix(col, borderCol, borderMask * 0.95);
        alpha = max(alpha, borderMask * 0.95);
    }

    finalColor = vec4(col, outerAlpha * alpha) * fragColor;
}";

    public static readonly IReadOnlyDictionary<string, string> FragmentSources = new Dictionary<string, string>
    {
        [PanelShaderId]       = PanelFragment,
        [ProgressBarShaderId] = ProgressBarFragment,
        [CloseButtonShaderId] = CloseButtonFragment
    };
}
