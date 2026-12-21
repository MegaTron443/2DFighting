using System;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Interactive push button supporting optional icon sprite, sub-label, hover sheen shader, and selection state.
/// </summary>
public class GuiButton : GuiElement
{
    public string Text { get; set; } = "";
    public string SubText { get; set; } = "";
    public GuiSprite? Icon { get; set; }
    public Color HoverTextColor { get; set; } = Color.GOLD;
    public Action<GuiContext>? OnClick { get; set; }
    public bool KeepShaderBoundOnDraw { get; set; }

    /// <summary>Creates an interactive push button.</summary>
    public GuiButton(string text = "", Action<GuiContext>? onClick = null)
    {
        Text = text ?? "";
        OnClick = onClick;
        CanHover = true;
        Style.DrawBackground = true;
        Style.UseShaderPanel = true;
        Style.Padding = GuiEdges.Symmetric(4f, 8f);
        Style.TextAlign = GuiTextAlign.Center;
        Style.VerticalTextAlign = GuiVerticalAlign.Middle;
    }

    /// <summary>Computes preferred button dimensions from label text and padding.</summary>
    public override Vector2 MeasureAutoSize(GuiContext ctx, Vector2 available)
    {
        int fontPx = ResolveFontSize(ctx, 12);
        int tw = ctx.Fonts.MeasureText(Text, fontPx);
        float h = fontPx + Style.Padding.Vertical + (string.IsNullOrEmpty(SubText) ? 14f : fontPx * 0.9f + 16f);
        return new Vector2(MathF.Max(80f, tw + Style.Padding.Horizontal + 20f), MathF.Max(30f, h));
    }

    protected override void UpdateSelf(GuiContext ctx)
    {
        bool wasHovered = IsHovered;
        base.UpdateSelf(ctx);

        if (IsHovered && !wasHovered && IsEnabled)
            ctx.OnHoverSound?.Invoke();

        IsPressed = IsEnabled && IsHovered && ctx.Input.LeftMouseDown;

        if (IsEnabled && IsHovered && OnClick != null && ctx.Input.TryConsumeClick())
        {
            ctx.OnClickSound?.Invoke();
            OnClick.Invoke(ctx);
        }
    }

    /// <summary>Draws only the button panel background/shader (useful for batching).</summary>
    public void DrawPanelOnly(GuiContext ctx, bool keepShaderBound = true)
    {
        if (!IsVisible) return;
        DrawStyledBackground(ctx, ResolvedRect, HoverLerp, IsSelected, keepShaderBound, focused: IsFocused ? 1f : 0f);
    }

    /// <summary>Draws only the button icon, label, and sub-label.</summary>
    public void DrawContentOnly(GuiContext ctx)
    {
        if (!IsVisible) return;

        Rectangle rect = ContentRect;
        bool hasSub = !string.IsNullOrWhiteSpace(SubText);
        bool hasText = !string.IsNullOrEmpty(Text);
        int heightCap = Math.Max(10, (int)MathF.Floor(rect.height * (hasSub ? 0.44f : 0.78f)));
        int prefFont = Math.Min(ResolveFontSize(ctx, 12), heightCap);
        int fontPx = hasText
            ? ctx.Fonts.FitFontSize(Text, prefFont, 10, MathF.Max(14f, rect.width - 4f), out int textW)
            : prefFont;
        int measuredW = hasText ? ctx.Fonts.MeasureText(Text, fontPx) : 0;

        if (Icon is { IsValid: true } icon)
        {
            float bottomPad = (hasText && Style.VerticalTextAlign == GuiVerticalAlign.Bottom) ? (fontPx + 6f) : 2f;
            Rectangle iconRect = new(rect.x + 2f, rect.y + 2f, MathF.Max(4f, rect.width - 4f), MathF.Max(4f, rect.height - bottomPad - 2f));
            ctx.Sprites.DrawSprite(icon, iconRect, preserveAspect: true);
        }

        if (!hasText && !hasSub) return;

        if (hasText)
        {
            float textX = Style.TextAlign switch
            {
                GuiTextAlign.Left  => rect.x,
                GuiTextAlign.Right => rect.x + rect.width - measuredW,
                _                  => rect.x + (rect.width - measuredW) * 0.5f
            };

            float textY = hasSub
                ? rect.y + rect.height * 0.30f - fontPx * 0.45f
                : Style.VerticalTextAlign switch
                {
                    GuiVerticalAlign.Top    => rect.y,
                    GuiVerticalAlign.Bottom => rect.y + rect.height - fontPx,
                    _                       => rect.y + (rect.height - fontPx) * 0.5f
                };

            Color labelColor = !IsEnabled
                ? new Color(130, 136, 150, 220)
                : (IsHovered ? HoverTextColor : Style.TextColor);
            ctx.Fonts.DrawTextShadowed(Text, textX, textY, fontPx, labelColor, shadowOffset: 1f);
        }

        if (hasSub)
        {
            int subPref = Math.Max(10, (int)MathF.Round(prefFont * 0.74f));
            int subFont = ctx.Fonts.FitFontSize(SubText, subPref, 9, MathF.Max(14f, rect.width - 4f), out int subW);
            float subX = rect.x + (rect.width - subW) * 0.5f;
            float subY = rect.y + rect.height * 0.70f - subFont * 0.45f;
            Color subCol = IsSelected ? AccentToColor(Style.AccentColor) : new Color(185, 200, 222, 235);
            ctx.Fonts.DrawTextShadowed(SubText, subX, subY, subFont, subCol, shadowOffset: 1f);
        }
    }

    protected override void DrawSelf(GuiContext ctx)
    {
        DrawPanelOnly(ctx, keepShaderBound: KeepShaderBoundOnDraw);
        DrawContentOnly(ctx);
    }

    /// <summary>Returns true if the point lies inside this visible button rectangle.</summary>
    public override bool HitTestTree(Vector2 point) =>
        IsVisible && Raylib.CheckCollisionPointRec(point, ResolvedRect);
}
