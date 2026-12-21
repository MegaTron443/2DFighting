using System.Numerics;

namespace RaylibGui;

/// <summary>
/// Structural layout container (Column, Row, Grid, Stack, or styled Panel).
/// </summary>
public class GuiContainer : GuiElement
{
    /// <summary>Creates a structural layout container with optional background rendering.</summary>
    public GuiContainer(GuiDisplay display = GuiDisplay.Column, bool drawBackground = false)
    {
        Style.Display = display;
        Style.DrawBackground = drawBackground;
    }

    /// <summary>Computes the intrinsic size needed by visible flow children plus padding and gaps.</summary>
    public override Vector2 MeasureAutoSize(GuiContext ctx, Vector2 available)
    {
        float padH = Style.Padding.Horizontal;
        float padV = Style.Padding.Vertical;
        float gap = Style.Gap;
        int visible = 0;
        float maxW = 0f;
        float maxH = 0f;
        float sumW = 0f;
        float sumH = 0f;

        for (int i = 0; i < Children.Count; i++)
        {
            GuiElement ch = Children[i];
            if (!ch.IsVisible || ch.Style.Position == GuiPositionMode.Absolute) continue;
            Vector2 sz = ch.MeasureAutoSize(ctx, available);
            float cw = ch.Style.Width.Resolve(available.X, ctx.ViewportWidth, ctx.ViewportHeight, sz.X) + ch.Style.Margin.Horizontal;
            float chH = ch.Style.Height.Resolve(available.Y, ctx.ViewportWidth, ctx.ViewportHeight, sz.Y) + ch.Style.Margin.Vertical;
            maxW = System.MathF.Max(maxW, cw);
            maxH = System.MathF.Max(maxH, chH);
            sumW += cw;
            sumH += chH;
            visible++;
        }

        float gapSum = gap * System.Math.Max(0, visible - 1);
        return Style.Display == GuiDisplay.Row
            ? new Vector2(sumW + gapSum + padH, maxH + padV)
            : new Vector2(maxW + padH, sumH + gapSum + padV);
    }
}
