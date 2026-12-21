using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// CSS-inspired layout and visual style properties attached to every GuiElement.
/// </summary>
public sealed class GuiStyle
{
    public GuiDisplay Display { get; set; } = GuiDisplay.Column;
    public GuiPositionMode Position { get; set; } = GuiPositionMode.Flow;
    public GuiAnchor Anchor { get; set; } = GuiAnchor.TopLeft;

    public GuiLength Top { get; set; } = GuiLength.Auto;
    public GuiLength Right { get; set; } = GuiLength.Auto;
    public GuiLength Bottom { get; set; } = GuiLength.Auto;
    public GuiLength Left { get; set; } = GuiLength.Auto;

    public GuiLength Width { get; set; } = GuiLength.Auto;
    public GuiLength Height { get; set; } = GuiLength.Auto;
    public GuiLength MinWidth { get; set; } = GuiLength.Auto;
    public GuiLength MaxWidth { get; set; } = GuiLength.Auto;
    public GuiLength MinHeight { get; set; } = GuiLength.Auto;
    public GuiLength MaxHeight { get; set; } = GuiLength.Auto;

    public GuiEdges Margin { get; set; } = GuiEdges.Zero;
    public GuiEdges Padding { get; set; } = GuiEdges.Zero;
    public float Gap { get; set; } = 0f;

    public int GridColumns { get; set; } = 2;
    public int GridRows { get; set; } = 0;

    public GuiJustify JustifyContent { get; set; } = GuiJustify.Start;
    public GuiAlign AlignItems { get; set; } = GuiAlign.Stretch;
    public GuiAlign? AlignSelf { get; set; } = null;
    public float FlexGrow { get; set; } = 0f;

    public int ZIndex { get; set; } = 0;
    public GuiOverflow Overflow { get; set; } = GuiOverflow.Visible;

    public Color BackgroundColor { get; set; } = new(24, 28, 40, 225);
    public Color HoverColor { get; set; } = new(44, 50, 68, 240);
    public Color ActiveColor { get; set; } = new(62, 72, 98, 245);
    public Color BorderColor { get; set; } = new(110, 120, 145, 220);
    public Color SelectedBorderColor { get; set; } = Color.GOLD;
    public Color TextColor { get; set; } = Color.RAYWHITE;
    public Vector3 AccentColor { get; set; } = new(0.45f, 0.78f, 1.0f);

    public float BorderThickness { get; set; } = 1.5f;
    public float CornerRadius { get; set; } = 8f;
    public GuiLength FontSize { get; set; } = GuiLength.Vh(2.4f);
    public GuiTextAlign TextAlign { get; set; } = GuiTextAlign.Center;
    public GuiVerticalAlign VerticalTextAlign { get; set; } = GuiVerticalAlign.Middle;
    public bool UseShaderPanel { get; set; } = true;
    public bool UseCustomShaderBg { get; set; } = false;
    public bool DrawBackground { get; set; } = false;

    /// <summary>Returns a shallow copy of this style object.</summary>
    public GuiStyle Clone() => (GuiStyle)MemberwiseClone();
}
