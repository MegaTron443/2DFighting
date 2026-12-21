using System;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

public enum GuiBoolStyle
{
    Checkbox,
    Switch,
    TogglePill
}

/// <summary>
/// Boolean toggle control supporting Checkbox, sliding Switch, and TogglePill visual styles.
/// </summary>
public class GuiBoolButton : GuiElement
{
    public string Label { get; set; } = "";
    public string OnLabel { get; set; } = "ON";
    public string OffLabel { get; set; } = "OFF";
    public GuiBoolStyle BoolStyle { get; set; } = GuiBoolStyle.TogglePill;
    public bool Value { get; set; }
    public Action<GuiContext, bool>? OnChanged { get; set; }

    /// <summary>Creates a boolean toggle control with the chosen visual style.</summary>
    public GuiBoolButton(string label = "", bool initialValue = false, GuiBoolStyle style = GuiBoolStyle.TogglePill, Action<GuiContext, bool>? onChanged = null)
    {
        Label = label ?? "";
        Value = initialValue;
        IsSelected = initialValue;
        BoolStyle = style;
        OnChanged = onChanged;
        CanHover = true;
        Style.DrawBackground = style == GuiBoolStyle.TogglePill;
        Style.UseShaderPanel = style == GuiBoolStyle.TogglePill;
        Style.Padding = GuiEdges.Symmetric(4f, 10f);
    }

    /// <summary>Flips the boolean value and raises OnChanged.</summary>
    public void Toggle(GuiContext ctx)
    {
        Value = !Value;
        IsSelected = Value;
        ctx.OnClickSound?.Invoke();
        OnChanged?.Invoke(ctx, Value);
    }

    /// <summary>Computes preferred size for the label and toggle indicator.</summary>
    public override Vector2 MeasureAutoSize(GuiContext ctx, Vector2 available)
    {
        int fontPx = ResolveFontSize(ctx, 10);
        int tw = ctx.Fonts.MeasureText(Label, fontPx);
        float extra = BoolStyle == GuiBoolStyle.Switch ? 64f : (BoolStyle == GuiBoolStyle.Checkbox ? 38f : 72f);
        return new Vector2(tw + extra + Style.Padding.Horizontal, MathF.Max(30f, fontPx + Style.Padding.Vertical + 12f));
    }

    protected override void UpdateSelf(GuiContext ctx)
    {
        IsSelected = Value;
        base.UpdateSelf(ctx);
        IsPressed = IsEnabled && IsHovered && ctx.Input.LeftMouseDown;

        if (IsEnabled && IsHovered && ctx.Input.TryConsumeClick())
            Toggle(ctx);
    }

    protected override void DrawSelf(GuiContext ctx)
    {
        Rectangle r = ResolvedRect;
        Color accent = AccentToColor(Style.AccentColor);
        int fontPx = ResolveFontSize(ctx, 10);

        if (BoolStyle == GuiBoolStyle.TogglePill)
        {
            DrawStyledBackground(ctx, r, HoverLerp, Value);
            string status = Value ? OnLabel : OffLabel;
            string combined = string.IsNullOrWhiteSpace(Label) ? status : $"{Label}: {status}";
            int pillPref = Math.Min(fontPx, Math.Max(10, (int)MathF.Floor(ContentRect.height * 0.78f)));
            int fit = ctx.Fonts.FitFontSize(combined, pillPref, 10, MathF.Max(16f, ContentRect.width - 6f), out int cw);
            Color tc = IsHovered ? Color.GOLD : (Value ? Color.RAYWHITE : new Color(190, 200, 215, 235));
            ctx.Fonts.DrawTextShadowed(combined, ContentRect.x + (ContentRect.width - cw) * 0.5f, ContentRect.y + (ContentRect.height - fit) * 0.5f, fit, tc, 1f);
            return;
        }

        if (ctx.IsHeadless || !Raylib.IsWindowReady()) return;

        if (BoolStyle == GuiBoolStyle.Checkbox)
        {
            float boxSize = Math.Clamp(ContentRect.height * 0.72f, 16f, 28f);
            Rectangle box = new(ContentRect.x, ContentRect.y + (ContentRect.height - boxSize) * 0.5f, boxSize, boxSize);
            Raylib.DrawRectangleRec(box, Value ? accent : new Color(18, 22, 34, 240));
            Raylib.DrawRectangleLinesEx(box, 1.8f, IsHovered ? Color.GOLD : (Value ? Color.RAYWHITE : Style.BorderColor));
            if (Value)
            {
                Raylib.DrawLineEx(new Vector2(box.x + boxSize * 0.22f, box.y + boxSize * 0.52f), new Vector2(box.x + boxSize * 0.43f, box.y + boxSize * 0.74f), 2.5f, Color.BLACK);
                Raylib.DrawLineEx(new Vector2(box.x + boxSize * 0.43f, box.y + boxSize * 0.74f), new Vector2(box.x + boxSize * 0.78f, box.y + boxSize * 0.26f), 2.5f, Color.BLACK);
            }
            ctx.Fonts.DrawTextShadowed(Label, box.x + boxSize + 10f, ContentRect.y + (ContentRect.height - fontPx) * 0.5f, fontPx, IsHovered ? Color.GOLD : Style.TextColor, 1f);
            return;
        }

        // Switch style
        float trackH = Math.Clamp(ContentRect.height * 0.68f, 18f, 28f);
        float trackW = trackH * 1.95f;
        Rectangle track = new(ContentRect.x, ContentRect.y + (ContentRect.height - trackH) * 0.5f, trackW, trackH);
        Raylib.DrawRectangleRounded(track, 0.9f, 8, Value ? accent : new Color(46, 52, 68, 240));
        Raylib.DrawRectangleRoundedLines(track, 0.9f, 8, 1.4f, IsHovered ? Color.GOLD : Style.BorderColor);

        float knobR = trackH * 0.37f;
        float knobX = Value ? (track.x + track.width - trackH * 0.5f) : (track.x + trackH * 0.5f);
        Raylib.DrawCircleV(new Vector2(knobX, track.y + trackH * 0.5f), knobR, Color.RAYWHITE);

        if (!string.IsNullOrEmpty(Label))
        {
            ctx.Fonts.DrawTextShadowed(Label, track.x + trackW + 10f, ContentRect.y + (ContentRect.height - fontPx) * 0.5f, fontPx, IsHovered ? Color.GOLD : Style.TextColor, 1f);
        }
    }

    /// <summary>Returns true if the point lies inside this visible toggle control.</summary>
    public override bool HitTestTree(Vector2 point) =>
        IsVisible && Raylib.CheckCollisionPointRec(point, ResolvedRect);
}
