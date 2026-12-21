using System;
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Fluent factory creating pre-themed screens, draggable windows, layouts, widgets, sprites, and shader materials.
/// </summary>
public sealed class GuiFactory
{
    private readonly GuiContext _ctx;

    /// <summary>Creates a widget factory bound to the given GUI context.</summary>
    public GuiFactory(GuiContext ctx)
    {
        _ctx = ctx;
    }

    /// <summary>Creates a full-viewport screen layer.</summary>
    public GuiScreen Screen(string id, int zIndex = 0)
    {
        var screen = new GuiScreen(id, zIndex);
        screen.Root.Style.FontSize = _ctx.Theme.DefaultFontSize;
        return screen;
    }

    /// <summary>Creates a draggable, focusable floating window with shader frame and body container.</summary>
    public (GuiScreen Window, GuiDraggableHeader Header, GuiContainer Body) Window(
        string id,
        string title,
        GuiLength width,
        GuiLength height,
        int zIndex = 10,
        Action<GuiContext>? onClose = null,
        GuiAnchor anchor = GuiAnchor.Center)
    {
        var win = new GuiScreen(id, zIndex)
        {
            CanFocus = true,
            BringToFrontOnClick = true,
            BlocksInputBehind = true,
            UseShaderFocus = true
        };
        win.AsWindow(width, height, anchor);
        win.Root.Style.Display = GuiDisplay.Column;
        win.Root.Style.DrawBackground = true;
        win.Root.Style.UseShaderPanel = true;
        win.Root.Style.UseCustomShaderBg = _ctx.Theme.UseCustomShaderBg;
        win.Root.Style.BackgroundColor = _ctx.Theme.WindowBg;
        win.Root.Style.BorderColor = _ctx.Theme.FocusedBorder;
        win.Root.Style.BorderThickness = 2f;
        win.Root.Style.AccentColor = _ctx.Theme.AccentVec3;
        win.Root.Style.Overflow = GuiOverflow.Clip;

        var header = DraggableHeader(title, onClose);
        var body = Column().Padding(12f).Gap(8f).Height(GuiLength.Fill());
        win.Add(header);
        win.Add(body);
        return (win, header, body);
    }

    /// <summary>Creates a themed panel container.</summary>
    public GuiContainer Panel()
    {
        var c = new GuiContainer(GuiDisplay.Column, drawBackground: true);
        ApplyPanelTheme(c.Style);
        return c;
    }

    /// <summary>Creates a transparent vertical flexbox container.</summary>
    public GuiContainer Column() => new(GuiDisplay.Column, drawBackground: false);

    /// <summary>Creates a transparent horizontal flexbox container.</summary>
    public GuiContainer Row() => new(GuiDisplay.Row, drawBackground: false);

    /// <summary>Creates a transparent overlapping stack container.</summary>
    public GuiContainer Stack() => new(GuiDisplay.Stack, drawBackground: false);

    /// <summary>Creates a transparent uniform grid container.</summary>
    public GuiContainer Grid(int columns, int rows = 0, float gap = 8f)
    {
        var g = new GuiContainer(GuiDisplay.Grid, drawBackground: false);
        g.Style.GridColumns = Math.Max(1, columns);
        g.Style.GridRows = rows;
        g.Style.Gap = gap;
        return g;
    }

    /// <summary>Creates a themed draggable window header bar.</summary>
    public GuiDraggableHeader DraggableHeader(string title, Action<GuiContext>? onClose = null)
    {
        var h = new GuiDraggableHeader(title, onClose);
        h.Style.BackgroundColor = _ctx.Theme.HeaderBg;
        h.Style.BorderColor = _ctx.Theme.Border;
        h.Style.AccentColor = _ctx.Theme.AccentVec3;
        h.Style.TextColor = _ctx.Theme.Text;
        h.Style.Height = GuiLength.Vh(4.6f);
        h.Style.MinHeight = GuiLength.Px(38f);
        h.Style.FontSize = GuiLength.Vh(2.2f);
        return h;
    }

    /// <summary>Creates a compact push button using the built-in SDF close-button shader.</summary>
    public GuiButton CloseButton(Action<GuiContext>? onClick = null)
    {
        var btn = new GuiButton("", onClick)
        {
            Material = new GuiMaterial { ShaderId = GuiBuiltInShaders.CloseButtonShaderId }
        };
        btn.Style.Width = GuiLength.Px(26f);
        btn.Style.Height = GuiLength.Px(26f);
        btn.Style.Padding = GuiEdges.Zero;
        btn.Style.CornerRadius = 5f;
        btn.Style.AccentColor = new Vector3(0.95f, 0.28f, 0.34f);
        return btn;
    }

    /// <summary>Creates a themed push button.</summary>
    public GuiButton Button(string text, Action<GuiContext>? onClick = null)
    {
        var b = new GuiButton(text, onClick);
        b.Style.BackgroundColor = _ctx.Theme.ControlBg;
        b.Style.HoverColor = _ctx.Theme.ControlHoverBg;
        b.Style.ActiveColor = _ctx.Theme.ControlActiveBg;
        b.Style.BorderColor = _ctx.Theme.Border;
        b.Style.SelectedBorderColor = _ctx.Theme.FocusedBorder;
        b.Style.TextColor = _ctx.Theme.Text;
        b.Style.AccentColor = _ctx.Theme.AccentVec3;
        b.Style.FontSize = _ctx.Theme.DefaultFontSize;
        b.Style.CornerRadius = _ctx.Theme.DefaultCornerRadius;
        b.Style.BorderThickness = _ctx.Theme.DefaultBorderThickness;
        b.Style.UseCustomShaderBg = _ctx.Theme.UseCustomShaderBg;
        return b;
    }

    /// <summary>Creates a boolean toggle button with the specified visual style.</summary>
    public GuiBoolButton BoolButton(
        string label,
        bool initialValue = false,
        GuiBoolStyle style = GuiBoolStyle.TogglePill,
        Action<GuiContext, bool>? onChanged = null)
    {
        var b = new GuiBoolButton(label, initialValue, style, onChanged);
        b.Style.BackgroundColor = _ctx.Theme.ControlBg;
        b.Style.HoverColor = _ctx.Theme.ControlHoverBg;
        b.Style.BorderColor = _ctx.Theme.Border;
        b.Style.SelectedBorderColor = _ctx.Theme.FocusedBorder;
        b.Style.TextColor = _ctx.Theme.Text;
        b.Style.AccentColor = _ctx.Theme.AccentVec3;
        b.Style.FontSize = _ctx.Theme.DefaultFontSize;
        b.Style.UseCustomShaderBg = _ctx.Theme.UseCustomShaderBg;
        return b;
    }

    /// <summary>Creates a checkbox boolean toggle control.</summary>
    public GuiBoolButton Checkbox(string label, bool initialValue = false, Action<GuiContext, bool>? onChanged = null) =>
        BoolButton(label, initialValue, GuiBoolStyle.Checkbox, onChanged);

    /// <summary>Creates a sliding switch boolean toggle control.</summary>
    public GuiBoolButton ToggleSwitch(string label, bool initialValue = false, Action<GuiContext, bool>? onChanged = null) =>
        BoolButton(label, initialValue, GuiBoolStyle.Switch, onChanged);

    /// <summary>Creates a themed single-line text input box.</summary>
    public GuiInputBox InputBox(string placeholder = "", string initialText = "", Action<GuiContext, string>? onChanged = null)
    {
        var box = new GuiInputBox(placeholder, initialText, onChanged);
        box.Style.BackgroundColor = _ctx.Theme.InputBg;
        box.Style.BorderColor = _ctx.Theme.Border;
        box.Style.SelectedBorderColor = _ctx.Theme.FocusedBorder;
        box.Style.TextColor = _ctx.Theme.Text;
        box.Style.AccentColor = _ctx.Theme.AccentVec3;
        box.Style.FontSize = _ctx.Theme.DefaultFontSize;
        return box;
    }

    /// <summary>Creates a mutually exclusive group of radio buttons or tab buttons.</summary>
    public GuiRadioGroup RadioGroup(
        IEnumerable<string> options,
        int selectedIndex = 0,
        GuiRadioStyle style = GuiRadioStyle.Circle,
        GuiDisplay layout = GuiDisplay.Row,
        Action<GuiContext, int, string>? onChanged = null)
    {
        var grp = new GuiRadioGroup(options, selectedIndex, style, layout, onChanged);
        grp.Style.AccentColor = _ctx.Theme.AccentVec3;
        grp.Style.FontSize = _ctx.Theme.DefaultFontSize;
        grp.SyncAccent();
        return grp;
    }

    /// <summary>Creates a draggable numeric slider.</summary>
    public GuiSlider Slider(float min, float max, float initialValue, Action<GuiContext, float>? onChanged = null)
    {
        var s = new GuiSlider(min, max, initialValue, onChanged);
        s.Style.BorderColor = _ctx.Theme.Border;
        s.Style.AccentColor = _ctx.Theme.AccentVec3;
        s.Style.TextColor = _ctx.Theme.Text;
        s.Style.FontSize = _ctx.Theme.DefaultFontSize;
        return s;
    }

    /// <summary>Creates a shader-backed progress bar.</summary>
    public GuiProgressBar ProgressBar(float initialValue = 1f)
    {
        var p = new GuiProgressBar(initialValue);
        p.Style.BackgroundColor = new Color(22, 24, 34, 225);
        p.Style.BorderColor = _ctx.Theme.Border;
        p.Style.TextColor = _ctx.Theme.Text;
        p.Style.FontSize = GuiLength.Vh(1.65f);
        return p;
    }

    /// <summary>Creates a themed text label.</summary>
    public GuiLabel Label(string text = "")
    {
        var l = new GuiLabel(text);
        l.Style.TextColor = _ctx.Theme.Text;
        l.Style.FontSize = _ctx.Theme.DefaultFontSize;
        return l;
    }

    /// <summary>Creates a scrollable titled text panel.</summary>
    public GuiScrollText ScrollText(string title, string text = "")
    {
        var s = new GuiScrollText(title, text);
        ApplyPanelTheme(s.Style);
        s.Style.Padding = GuiEdges.All(10f);
        s.Style.FontSize = GuiLength.Vh(1.9f);
        return s;
    }

    /// <summary>Creates a vertically scrollable container for child elements.</summary>
    public GuiScrollArea ScrollArea()
    {
        var s = new GuiScrollArea();
        s.Style.AccentColor = _ctx.Theme.AccentVec3;
        s.Style.BorderColor = _ctx.Theme.Border;
        return s;
    }

    /// <summary>Loads a sprite from path through the context's sprite pipeline.</summary>
    public GuiSprite? Sprite(string path, Rectangle? sourceRect = null, Color? tint = null) =>
        _ctx.Sprites.CreateSprite(path, sourceRect, null, tint);

    /// <summary>Loads a 9-slice sprite from path through the context's sprite pipeline.</summary>
    public GuiSprite? NineSliceSprite(string path, float left, float top, float right, float bottom, Color? tint = null) =>
        _ctx.Sprites.CreateSprite(path, null, new GuiNineSlice(left, top, right, bottom), tint);

    /// <summary>Creates a shader material referencing the given shader ID.</summary>
    public GuiMaterial ShaderMaterial(string shaderId) => new() { ShaderId = shaderId };

    /// <summary>Creates a panel shader material preconfigured with an accent color.</summary>
    public GuiMaterial PanelMaterial(Vector3? accent = null)
    {
        var m = new GuiMaterial { ShaderId = GuiBuiltInShaders.PanelShaderId };
        Vector3 a = accent ?? _ctx.Theme.AccentVec3;
        m.SetColor("u_AccentColor", a.X, a.Y, a.Z);
        return m;
    }

    private void ApplyPanelTheme(GuiStyle style)
    {
        style.DrawBackground = true;
        style.UseShaderPanel = true;
        style.UseCustomShaderBg = _ctx.Theme.UseCustomShaderBg;
        style.BackgroundColor = _ctx.Theme.PanelBg;
        style.HoverColor = _ctx.Theme.PanelBg;
        style.ActiveColor = _ctx.Theme.PanelBg;
        style.BorderColor = _ctx.Theme.Border;
        style.SelectedBorderColor = _ctx.Theme.FocusedBorder;
        style.TextColor = _ctx.Theme.Text;
        style.AccentColor = _ctx.Theme.AccentVec3;
        style.CornerRadius = _ctx.Theme.DefaultCornerRadius;
        style.BorderThickness = _ctx.Theme.DefaultBorderThickness;
    }
}
