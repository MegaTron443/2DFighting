using System;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Shader-backed (gui_bar) or sprite-backed progress bar with secondary trailing fill, RTL fill, and optional centered label.
/// </summary>
public class GuiProgressBar : GuiElement
{
    public float Value { get; set; } = 1f;
    public float TrailValue { get; set; } = -1f;
    public bool RightToLeft { get; set; }
    public float SkewDir { get; set; }
    public Color FillColor { get; set; } = new(55, 195, 120, 255);
    public Color TrailColor { get; set; } = new(255, 215, 90, 255);
    public string Label { get; set; } = "";
    public GuiSprite? FillSprite { get; set; }
    public GuiSprite? FrameSprite { get; set; }

    /// <summary>Creates a normalized (0..1) progress bar.</summary>
    public GuiProgressBar(float initialValue = 1f)
    {
        Value = Math.Clamp(initialValue, 0f, 1f);
        Style.DrawBackground = true;
        Style.UseShaderPanel = true;
        Style.BackgroundColor = new Color(22, 24, 34, 225);
        Style.BorderColor = new Color(210, 220, 238, 255);
        Style.BorderThickness = 2f;
    }

    public override bool CapturesPointer => false;

    /// <summary>Returns default auto-sized bar dimensions.</summary>
    public override Vector2 MeasureAutoSize(GuiContext ctx, Vector2 available) => new(220f, 24f);

    protected override void DrawSelf(GuiContext ctx)
    {
        if (ctx.IsHeadless || !Raylib.IsWindowReady()) return;

        Rectangle bounds = ResolvedRect;
        float fillPct = Math.Clamp(Value, 0f, 1f);
        float trailPct = TrailValue >= 0f ? Math.Clamp(TrailValue, 0f, 1f) : -1f;

        bool hasSprites = (BackgroundSprite is { IsValid: true }) || (FillSprite is { IsValid: true }) || (FrameSprite is { IsValid: true });
        if (!hasSprites && Style.UseShaderPanel && ctx.Shaders.BeginShader(GuiBuiltInShaders.ProgressBarShaderId, out Shader shader))
        {
            ctx.Shaders.SetVec2(shader, "u_Size", new Vector2(bounds.width, bounds.height));
            ctx.Shaders.SetFloat(shader, "u_FillPct", fillPct);
            ctx.Shaders.SetFloat(shader, "u_TrailPct", trailPct);
            ctx.Shaders.SetFloat(shader, "u_RightToLeft", RightToLeft ? 1f : 0f);
            ctx.Shaders.SetFloat(shader, "u_SkewDir", MathF.Abs(SkewDir) > 0.01f ? SkewDir : (RightToLeft ? -1f : 1f));
            ctx.Shaders.SetVec4(shader, "u_BgColor", ToVec4(Style.BackgroundColor));
            ctx.Shaders.SetVec4(shader, "u_FillColor", ToVec4(FillColor));
            ctx.Shaders.SetVec4(shader, "u_BorderColor", ToVec4(Style.BorderColor));
            ctx.Shaders.SetFloat(shader, "u_BorderThickness", Style.BorderThickness);

            Raylib.DrawTexturePro(ctx.Sprites.WhitePixel, new Rectangle(0f, 0f, 1f, 1f), bounds, Vector2.Zero, 0f, Color.WHITE);
            ctx.Shaders.EndShader();
        }
        else
        {
            ctx.Shaders.EndShader();
            if (BackgroundSprite is { IsValid: true } bg)
                ctx.Sprites.DrawSprite(bg, bounds);
            else
                Raylib.DrawRectangleRec(bounds, Style.BackgroundColor);

            if (trailPct > fillPct)
            {
                float tw = bounds.width * trailPct;
                float tx = RightToLeft ? (bounds.x + bounds.width - tw) : bounds.x;
                Raylib.DrawRectangleRec(new Rectangle(tx, bounds.y, tw, bounds.height), TrailColor);
            }

            float fw = bounds.width * fillPct;
            float fx = RightToLeft ? (bounds.x + bounds.width - fw) : bounds.x;
            if (fw > 0f)
            {
                if (FillSprite is { IsValid: true } fs)
                {
                    float srcW = fs.SourceRect.width * fillPct;
                    float srcX = RightToLeft ? (fs.SourceRect.x + fs.SourceRect.width - srcW) : fs.SourceRect.x;
                    Raylib.DrawTexturePro(fs.Texture, new Rectangle(srcX, fs.SourceRect.y, srcW, fs.SourceRect.height), new Rectangle(fx, bounds.y, fw, bounds.height), Vector2.Zero, 0f, FillColor);
                }
                else
                {
                    Raylib.DrawRectangleRec(new Rectangle(fx, bounds.y, fw, bounds.height), FillColor);
                }
            }

            if (FrameSprite is { IsValid: true } fr)
                ctx.Sprites.DrawSprite(fr, bounds);
            else if (Style.BorderThickness > 0.01f)
                Raylib.DrawRectangleLinesEx(bounds, Style.BorderThickness, Style.BorderColor);
        }

        if (!string.IsNullOrEmpty(Label))
        {
            int pref = ResolveFontSize(ctx, 8);
            int fontPx = ctx.Fonts.FitFontSize(Label, pref, 8, MathF.Max(10f, bounds.width - 6f), out int textW);
            ctx.Fonts.DrawTextShadowed(Label, bounds.x + (bounds.width - textW) * 0.5f, bounds.y + (bounds.height - fontPx) * 0.5f, fontPx, Style.TextColor, 1f);
        }
    }

    private static Vector4 ToVec4(Color c) => new(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
}
