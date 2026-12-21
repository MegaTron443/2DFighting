using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Fluent CSS-inspired builder extension methods for configuring any GuiElement.
/// </summary>
public static class GuiElementFluentExtensions
{
    /// <summary>Sets the element identifier.</summary>
    public static T WithId<T>(this T el, string id) where T : GuiElement { el.Id = id; return el; }
    /// <summary>Sets the child layout mode (Column, Row, Grid, or Stack).</summary>
    public static T Display<T>(this T el, GuiDisplay d) where T : GuiElement { el.Style.Display = d; return el; }
    /// <summary>Switches the element to absolute positioning with optional inset offsets.</summary>
    public static T Absolute<T>(this T el, GuiLength? left = null, GuiLength? top = null, GuiLength? right = null, GuiLength? bottom = null) where T : GuiElement
    {
        el.Style.Position = GuiPositionMode.Absolute;
        if (left.HasValue) el.Style.Left = left.Value;
        if (top.HasValue) el.Style.Top = top.Value;
        if (right.HasValue) el.Style.Right = right.Value;
        if (bottom.HasValue) el.Style.Bottom = bottom.Value;
        return el;
    }
    /// <summary>Sets the pivot anchor used for absolute positioning.</summary>
    public static T Anchor<T>(this T el, GuiAnchor anchor) where T : GuiElement { el.Style.Anchor = anchor; return el; }
    /// <summary>Sets the top inset offset.</summary>
    public static T Top<T>(this T el, GuiLength v) where T : GuiElement { el.Style.Top = v; return el; }
    /// <summary>Sets the left inset offset.</summary>
    public static T Left<T>(this T el, GuiLength v) where T : GuiElement { el.Style.Left = v; return el; }
    /// <summary>Sets the right inset offset.</summary>
    public static T Right<T>(this T el, GuiLength v) where T : GuiElement { el.Style.Right = v; return el; }
    /// <summary>Sets the bottom inset offset.</summary>
    public static T Bottom<T>(this T el, GuiLength v) where T : GuiElement { el.Style.Bottom = v; return el; }
    /// <summary>Sets both width and height.</summary>
    public static T Size<T>(this T el, GuiLength width, GuiLength height) where T : GuiElement { el.Style.Width = width; el.Style.Height = height; return el; }
    /// <summary>Sets the element width.</summary>
    public static T Width<T>(this T el, GuiLength width) where T : GuiElement { el.Style.Width = width; return el; }
    /// <summary>Sets the element height.</summary>
    public static T Height<T>(this T el, GuiLength height) where T : GuiElement { el.Style.Height = height; return el; }
    /// <summary>Sets minimum width and height constraints.</summary>
    public static T MinSize<T>(this T el, GuiLength w, GuiLength h) where T : GuiElement { el.Style.MinWidth = w; el.Style.MinHeight = h; return el; }
    /// <summary>Sets maximum width and height constraints.</summary>
    public static T MaxSize<T>(this T el, GuiLength w, GuiLength h) where T : GuiElement { el.Style.MaxWidth = w; el.Style.MaxHeight = h; return el; }
    /// <summary>Sets uniform outer margin in pixels.</summary>
    public static T Margin<T>(this T el, float all) where T : GuiElement { el.Style.Margin = GuiEdges.All(all); return el; }
    /// <summary>Sets explicit four-sided outer margins.</summary>
    public static T Margin<T>(this T el, GuiEdges edges) where T : GuiElement { el.Style.Margin = edges; return el; }
    /// <summary>Sets uniform inner padding in pixels.</summary>
    public static T Padding<T>(this T el, float all) where T : GuiElement { el.Style.Padding = GuiEdges.All(all); return el; }
    /// <summary>Sets symmetric vertical and horizontal inner padding.</summary>
    public static T Padding<T>(this T el, float vertical, float horizontal) where T : GuiElement { el.Style.Padding = GuiEdges.Symmetric(vertical, horizontal); return el; }
    /// <summary>Sets explicit four-sided inner padding.</summary>
    public static T Padding<T>(this T el, GuiEdges edges) where T : GuiElement { el.Style.Padding = edges; return el; }
    /// <summary>Sets spacing between child elements.</summary>
    public static T Gap<T>(this T el, float gap) where T : GuiElement { el.Style.Gap = gap; return el; }
    /// <summary>Configures grid layout mode with column and optional row counts.</summary>
    public static T Grid<T>(this T el, int cols, int rows = 0) where T : GuiElement { el.Style.Display = GuiDisplay.Grid; el.Style.GridColumns = cols; el.Style.GridRows = rows; return el; }
    /// <summary>Sets main-axis content justification.</summary>
    public static T Justify<T>(this T el, GuiJustify justify) where T : GuiElement { el.Style.JustifyContent = justify; return el; }
    /// <summary>Sets cross-axis child alignment.</summary>
    public static T Align<T>(this T el, GuiAlign align) where T : GuiElement { el.Style.AlignItems = align; return el; }
    /// <summary>Overrides cross-axis alignment for this element only.</summary>
    public static T AlignSelf<T>(this T el, GuiAlign align) where T : GuiElement { el.Style.AlignSelf = align; return el; }
    /// <summary>Sets relative flex growth weight along the parent main axis.</summary>
    public static T FlexGrow<T>(this T el, float grow) where T : GuiElement { el.Style.FlexGrow = grow; return el; }
    /// <summary>Sets sibling Z-order priority.</summary>
    public static T Z<T>(this T el, int zIndex) where T : GuiElement { el.Style.ZIndex = zIndex; return el; }
    /// <summary>Sets child overflow clipping behavior.</summary>
    public static T Overflow<T>(this T el, GuiOverflow overflow) where T : GuiElement { el.Style.Overflow = overflow; return el; }
    /// <summary>Sets background color and enables or disables background drawing.</summary>
    public static T Bg<T>(this T el, Color bg, bool draw = true) where T : GuiElement { el.Style.BackgroundColor = bg; el.Style.DrawBackground = draw; return el; }
    /// <summary>Sets border color and thickness.</summary>
    public static T Border<T>(this T el, Color border, float thickness = 1.5f) where T : GuiElement { el.Style.BorderColor = border; el.Style.BorderThickness = thickness; return el; }
    /// <summary>Sets corner rounding radius in pixels.</summary>
    public static T Radius<T>(this T el, float r) where T : GuiElement { el.Style.CornerRadius = r; return el; }
    /// <summary>Sets accent highlight color from a Raylib Color.</summary>
    public static T Accent<T>(this T el, Color c) where T : GuiElement { el.Style.AccentColor = GuiElement.ColorToAccent(c); return el; }
    /// <summary>Sets accent highlight color from RGB components (0..1 or 0..255).</summary>
    public static T Accent<T>(this T el, float r, float g, float b) where T : GuiElement { el.Style.AccentColor = (r > 1f || g > 1f || b > 1f) ? new Vector3(r / 255f, g / 255f, b / 255f) : new Vector3(r, g, b); return el; }
    /// <summary>Sets text foreground color.</summary>
    public static T TextColor<T>(this T el, Color c) where T : GuiElement { el.Style.TextColor = c; return el; }
    /// <summary>Sets preferred font size.</summary>
    public static T FontSize<T>(this T el, GuiLength size) where T : GuiElement { el.Style.FontSize = size; return el; }
    /// <summary>Sets horizontal text alignment.</summary>
    public static T TextAlign<T>(this T el, GuiTextAlign align) where T : GuiElement { el.Style.TextAlign = align; return el; }
    /// <summary>Enables or disables the built-in panel shader for this element.</summary>
    public static T ShaderPanel<T>(this T el, bool enabled = true) where T : GuiElement { el.Style.UseShaderPanel = enabled; return el; }
    /// <summary>Enables or disables tinting the panel shader with BackgroundColor.</summary>
    public static T CustomShaderBg<T>(this T el, bool enabled = true) where T : GuiElement { el.Style.UseCustomShaderBg = enabled; return el; }
    /// <summary>Enables or disables hover highlight capture for this element.</summary>
    public static T Hoverable<T>(this T el, bool enabled = true) where T : GuiElement { el.CanHover = enabled; return el; }
    /// <summary>Assigns an explicit shader material.</summary>
    public static T WithMaterial<T>(this T el, GuiMaterial mat) where T : GuiElement { el.Material = mat; return el; }
    /// <summary>Assigns a background sprite or 9-slice texture.</summary>
    public static T WithSprite<T>(this T el, GuiSprite? sprite) where T : GuiElement { el.BackgroundSprite = sprite; return el; }
    /// <summary>Sets element visibility.</summary>
    public static T Visible<T>(this T el, bool visible) where T : GuiElement { el.IsVisible = visible; return el; }
    /// <summary>Sets whether the element accepts interaction.</summary>
    public static T Enabled<T>(this T el, bool enabled) where T : GuiElement { el.IsEnabled = enabled; return el; }
    /// <summary>Appends a single child element.</summary>
    public static T Add<T>(this T el, GuiElement child) where T : GuiElement { el.AddChild(child); return el; }
    /// <summary>Appends multiple child elements in order.</summary>
    public static T AddRange<T>(this T el, params GuiElement[] children) where T : GuiElement
    {
        for (int i = 0; i < children.Length; i++) el.AddChild(children[i]);
        return el;
    }
}
