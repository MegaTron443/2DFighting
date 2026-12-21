using System;
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

public enum GuiRadioStyle
{
    Circle,
    TabButton
}

public sealed class GuiRadioOption
{
    public string Label { get; set; }
    public string Value { get; set; }

    /// <summary>Creates a labeled radio option descriptor.</summary>
    public GuiRadioOption(string label, string? value = null)
    {
        Label = label ?? "";
        Value = value ?? Label;
    }
}

public class GuiRadioButton : GuiElement
{
    public GuiRadioOption Option { get; }
    public GuiRadioStyle RadioStyle { get; set; }
    public Action<GuiContext>? OnSelect { get; set; }

    /// <summary>Creates a single selectable radio button item.</summary>
    public GuiRadioButton(GuiRadioOption option, GuiRadioStyle style = GuiRadioStyle.Circle, Action<GuiContext>? onSelect = null)
    {
        Option = option;
        RadioStyle = style;
        OnSelect = onSelect;
        CanHover = true;
        Style.DrawBackground = style == GuiRadioStyle.TabButton;
        Style.UseShaderPanel = style == GuiRadioStyle.TabButton;
        Style.Padding = GuiEdges.Symmetric(4f, 8f);
    }

    /// <summary>Computes preferred dimensions for the radio indicator and label.</summary>
    public override Vector2 MeasureAutoSize(GuiContext ctx, Vector2 available)
    {
        int fontPx = ResolveFontSize(ctx, 10);
        int tw = ctx.Fonts.MeasureText(Option.Label, fontPx);
        float extra = RadioStyle == GuiRadioStyle.Circle ? 30f : 20f;
        return new Vector2(tw + extra + Style.Padding.Horizontal, MathF.Max(28f, fontPx + Style.Padding.Vertical + 10f));
    }

    protected override void UpdateSelf(GuiContext ctx)
    {
        base.UpdateSelf(ctx);
        IsPressed = IsEnabled && IsHovered && ctx.Input.LeftMouseDown;

        if (IsEnabled && IsHovered && ctx.Input.TryConsumeClick())
        {
            ctx.OnClickSound?.Invoke();
            OnSelect?.Invoke(ctx);
        }
    }

    protected override void DrawSelf(GuiContext ctx)
    {
        if (RadioStyle == GuiRadioStyle.TabButton)
        {
            DrawStyledBackground(ctx, ResolvedRect, HoverLerp, IsSelected);
            int heightCap = Math.Max(10, (int)MathF.Floor(ContentRect.height * 0.76f));
            int fontPx = Math.Min(ResolveFontSize(ctx, 11), heightCap);
            int fit = ctx.Fonts.FitFontSize(Option.Label, fontPx, 9, MathF.Max(14f, ContentRect.width - 4f), out int tw);
            Color col = IsSelected ? Color.GOLD : (IsHovered ? Color.GOLD : Style.TextColor);
            ctx.Fonts.DrawTextShadowed(Option.Label, ContentRect.x + (ContentRect.width - tw) * 0.5f, ContentRect.y + (ContentRect.height - fit) * 0.5f, fit, col, 1f);
            return;
        }

        if (ctx.IsHeadless || !Raylib.IsWindowReady()) return;

        int labelFont = ResolveFontSize(ctx, 10);
        float r = Math.Clamp(ContentRect.height * 0.32f, 7f, 12f);
        Vector2 center = new(ContentRect.x + r + 2f, ContentRect.y + ContentRect.height * 0.5f);
        Color accent = AccentToColor(Style.AccentColor);
        Raylib.DrawCircleV(center, r, new Color(18, 22, 34, 240));
        Raylib.DrawCircleLines((int)center.X, (int)center.Y, r, IsSelected ? accent : (IsHovered ? Color.GOLD : Style.BorderColor));
        if (IsSelected)
            Raylib.DrawCircleV(center, r * 0.54f, accent);

        ctx.Fonts.DrawTextShadowed(Option.Label, center.X + r + 8f, ContentRect.y + (ContentRect.height - labelFont) * 0.5f, labelFont, IsSelected || IsHovered ? Color.GOLD : Style.TextColor, 1f);
    }

    /// <summary>Returns true if the point lies inside this visible radio button.</summary>
    public override bool HitTestTree(Vector2 point) =>
        IsVisible && Raylib.CheckCollisionPointRec(point, ResolvedRect);
}

/// <summary>
/// Mutually exclusive group of GuiRadioButton items supporting Circle or TabButton appearance.
/// </summary>
public class GuiRadioGroup : GuiContainer
{
    private readonly List<GuiRadioButton> _buttons = new();
    private int _selectedIndex = -1;

    public GuiRadioStyle RadioStyle { get; }
    public int SelectedIndex => _selectedIndex;
    public string SelectedValue => (_selectedIndex >= 0 && _selectedIndex < _buttons.Count) ? _buttons[_selectedIndex].Option.Value : "";
    public IReadOnlyList<GuiRadioButton> Buttons => _buttons;
    public Action<GuiContext, int, string>? OnChanged { get; set; }

    /// <summary>Creates a mutually exclusive group of radio options.</summary>
    public GuiRadioGroup(
        IEnumerable<string> options,
        int selectedIndex = 0,
        GuiRadioStyle style = GuiRadioStyle.Circle,
        GuiDisplay layout = GuiDisplay.Row,
        Action<GuiContext, int, string>? onChanged = null) : base(layout, drawBackground: false)
    {
        RadioStyle = style;
        OnChanged = onChanged;
        Style.Gap = 6f;

        int idx = 0;
        foreach (string label in options)
        {
            int captured = idx;
            var btn = new GuiRadioButton(new GuiRadioOption(label), style, ctx => Select(captured, ctx, fireEvent: true));
            if (layout == GuiDisplay.Row && style == GuiRadioStyle.TabButton)
                btn.Style.Width = GuiLength.Fill();
            _buttons.Add(btn);
            AddChild(btn);
            idx++;
        }

        if (_buttons.Count > 0)
            Select(Math.Clamp(selectedIndex, 0, _buttons.Count - 1), ctx: null, fireEvent: false);
    }

    /// <summary>Selects an option by index and optionally invokes OnChanged.</summary>
    public void Select(int index, GuiContext? ctx = null, bool fireEvent = true)
    {
        if (index < 0 || index >= _buttons.Count)
            return;

        bool changed = _selectedIndex != index;
        _selectedIndex = index;
        for (int i = 0; i < _buttons.Count; i++)
            _buttons[i].IsSelected = i == _selectedIndex;

        if (changed && fireEvent && ctx != null)
            OnChanged?.Invoke(ctx, _selectedIndex, SelectedValue);
    }

    /// <summary>Selects the first option matching the given value string.</summary>
    public void SelectValue(string value, GuiContext? ctx = null, bool fireEvent = false)
    {
        for (int i = 0; i < _buttons.Count; i++)
        {
            if (string.Equals(_buttons[i].Option.Value, value, StringComparison.OrdinalIgnoreCase))
            {
                Select(i, ctx, fireEvent);
                return;
            }
        }
    }

    /// <summary>Propagates group accent color and font size to all child radio buttons.</summary>
    public void SyncAccent()
    {
        for (int i = 0; i < _buttons.Count; i++)
        {
            _buttons[i].Style.AccentColor = Style.AccentColor;
            _buttons[i].Style.FontSize = Style.FontSize;
        }
    }

    protected override void UpdateSelf(GuiContext ctx)
    {
        SyncAccent();
        base.UpdateSelf(ctx);
    }
}
