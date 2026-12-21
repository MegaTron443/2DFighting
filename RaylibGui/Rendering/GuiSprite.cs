using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Border insets (in source texture pixels) for 9-slice scalable UI sprites.
/// </summary>
public readonly struct GuiNineSlice
{
    public float Left { get; }
    public float Top { get; }
    public float Right { get; }
    public float Bottom { get; }

    /// <summary>Creates a 9-slice border inset specification.</summary>
    public GuiNineSlice(float left, float top, float right, float bottom)
    {
        Left = left;
        Top = top;
        Right = right;
        Bottom = bottom;
    }

    /// <summary>Creates a uniform 9-slice border inset on all sides.</summary>
    public static GuiNineSlice All(float inset) => new(inset, inset, inset, inset);
}

/// <summary>
/// Lightweight sprite descriptor wrapping a Raylib Texture2D, source region, tint, and optional 9-slice borders.
/// </summary>
public sealed class GuiSprite
{
    public Texture2D Texture { get; }
    public Rectangle SourceRect { get; set; }
    public GuiNineSlice? NineSlice { get; set; }
    public Color Tint { get; set; } = Color.WHITE;
    public bool FlipX { get; set; }
    public bool FlipY { get; set; }

    public bool IsValid => Texture.id > 0;

    /// <summary>Wraps a Raylib texture with optional source rectangle, 9-slice insets, and tint.</summary>
    public GuiSprite(Texture2D texture, Rectangle? sourceRect = null, GuiNineSlice? nineSlice = null, Color? tint = null)
    {
        Texture = texture;
        SourceRect = sourceRect ?? new Rectangle(0f, 0f, texture.width, texture.height);
        NineSlice = nineSlice;
        if (tint.HasValue) Tint = tint.Value;
    }
}
