using System;

namespace RaylibGui;

public enum GuiUnit
{
    Auto,
    Px,
    Percent,
    Vw,
    Vh,
    Fill
}

public enum GuiDisplay
{
    Column,
    Row,
    Grid,
    Stack
}

public enum GuiPositionMode
{
    Flow,
    Absolute
}

public enum GuiAnchor
{
    TopLeft,
    TopCenter,
    TopRight,
    CenterLeft,
    Center,
    CenterRight,
    BottomLeft,
    BottomCenter,
    BottomRight
}

public enum GuiJustify
{
    Start,
    Center,
    End,
    SpaceBetween,
    SpaceAround,
    SpaceEvenly
}

public enum GuiAlign
{
    Start,
    Center,
    End,
    Stretch
}

public enum GuiOverflow
{
    Visible,
    Clip,
    Scroll
}

public enum GuiTextAlign
{
    Left,
    Center,
    Right
}

public enum GuiVerticalAlign
{
    Top,
    Middle,
    Bottom
}

/// <summary>
/// HTML/CSS-style length unit supporting pixels, parent %, viewport vw/vh, auto, and flex fill weight.
/// </summary>
public readonly struct GuiLength : IEquatable<GuiLength>
{
    public float Value { get; }
    public GuiUnit Unit { get; }

    /// <summary>Creates a length value with the specified unit.</summary>
    public GuiLength(float value, GuiUnit unit)
    {
        Value = value;
        Unit = unit;
    }

    public static GuiLength Auto => new(0f, GuiUnit.Auto);
    /// <summary>Creates a fixed pixel length.</summary>
    public static GuiLength Px(float px) => new(px, GuiUnit.Px);
    /// <summary>Creates a percentage length relative to parent size.</summary>
    public static GuiLength Pct(float percent) => new(percent, GuiUnit.Percent);
    /// <summary>Creates a length relative to viewport width percentage.</summary>
    public static GuiLength Vw(float viewportWidthPct) => new(viewportWidthPct, GuiUnit.Vw);
    /// <summary>Creates a length relative to viewport height percentage.</summary>
    public static GuiLength Vh(float viewportHeightPct) => new(viewportHeightPct, GuiUnit.Vh);
    /// <summary>Creates a flexible fill length with the given relative weight.</summary>
    public static GuiLength Fill(float weight = 1f) => new(MathF.Max(0.01f, weight), GuiUnit.Fill);

    public bool IsAuto => Unit == GuiUnit.Auto;
    public bool IsFill => Unit == GuiUnit.Fill;

    /// <summary>Resolves this length to pixels using parent and viewport dimensions.</summary>
    public float Resolve(float parentSize, float viewportW, float viewportH, float autoValue = 0f) => Unit switch
    {
        GuiUnit.Px      => Value,
        GuiUnit.Percent => parentSize * (Value * 0.01f),
        GuiUnit.Vw      => viewportW * (Value * 0.01f),
        GuiUnit.Vh      => viewportH * (Value * 0.01f),
        GuiUnit.Fill    => parentSize,
        _               => autoValue
    };

    /// <summary>Resolves this length to pixels when explicit; returns false for Auto or Fill.</summary>
    public bool ResolveOptional(float parentSize, float viewportW, float viewportH, out float pixels)
    {
        if (Unit == GuiUnit.Auto || Unit == GuiUnit.Fill)
        {
            pixels = 0f;
            return false;
        }
        pixels = Resolve(parentSize, viewportW, viewportH, 0f);
        return true;
    }

    public static implicit operator GuiLength(float px) => Px(px);

    public bool Equals(GuiLength other) => Value.Equals(other.Value) && Unit == other.Unit;
    public override bool Equals(object? obj) => obj is GuiLength other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Value, Unit);
    public static bool operator ==(GuiLength a, GuiLength b) => a.Equals(b);
    public static bool operator !=(GuiLength a, GuiLength b) => !a.Equals(b);

    public override string ToString() => Unit switch
    {
        GuiUnit.Px      => $"{Value:0.#}px",
        GuiUnit.Percent => $"{Value:0.#}%",
        GuiUnit.Vw      => $"{Value:0.#}vw",
        GuiUnit.Vh      => $"{Value:0.#}vh",
        GuiUnit.Fill    => $"fill({Value:0.#})",
        _               => "auto"
    };
}

/// <summary>
/// Four-sided box spacing (margins or padding) in pixels.
/// </summary>
public readonly struct GuiEdges : IEquatable<GuiEdges>
{
    public float Top { get; }
    public float Right { get; }
    public float Bottom { get; }
    public float Left { get; }

    /// <summary>Creates four-sided box spacing in pixels.</summary>
    public GuiEdges(float top, float right, float bottom, float left)
    {
        Top = top;
        Right = right;
        Bottom = bottom;
        Left = left;
    }

    public static GuiEdges Zero => new(0f, 0f, 0f, 0f);
    /// <summary>Creates uniform spacing on all four sides.</summary>
    public static GuiEdges All(float v) => new(v, v, v, v);
    /// <summary>Creates symmetric vertical and horizontal spacing.</summary>
    public static GuiEdges Symmetric(float vertical, float horizontal) => new(vertical, horizontal, vertical, horizontal);
    /// <summary>Creates spacing from explicit top, right, bottom, and left values.</summary>
    public static GuiEdges From(float top, float right, float bottom, float left) => new(top, right, bottom, left);

    public float Horizontal => Left + Right;
    public float Vertical => Top + Bottom;

    public bool Equals(GuiEdges other) =>
        Top.Equals(other.Top) && Right.Equals(other.Right) && Bottom.Equals(other.Bottom) && Left.Equals(other.Left);
    public override bool Equals(object? obj) => obj is GuiEdges other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Top, Right, Bottom, Left);
    public static bool operator ==(GuiEdges a, GuiEdges b) => a.Equals(b);
    public static bool operator !=(GuiEdges a, GuiEdges b) => !a.Equals(b);
}
