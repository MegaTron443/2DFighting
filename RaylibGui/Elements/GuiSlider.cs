using System;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Draggable horizontal or vertical slider supporting min/max bounds, step snapping, and formatted value readout.
/// </summary>
public class GuiSlider : GuiElement
{
    private float _value;
    private bool _dragging;

    public float Min { get; set; }
    public float Max { get; set; }
    public float Step { get; set; }
    public bool Vertical { get; set; }
    public bool ShowValueLabel { get; set; } = true;
    public string LabelFormat { get; set; } = "0";
    public Action<GuiContext, float>? OnChanged { get; set; }

    public float Value
    {
        get => _value;
        set => _value = ClampAndSnap(value);
    }

    public bool IsDragging => _dragging;
    public override bool CapturesPointer => base.CapturesPointer || _dragging;

    /// <summary>Creates a horizontal or vertical slider bounded by min and max.</summary>
    public GuiSlider(float min, float max, float initialValue, Action<GuiContext, float>? onChanged = null)
    {
        Min = min;
        Max = MathF.Max(min + 0.0001f, max);
        _value = ClampAndSnap(initialValue);
        OnChanged = onChanged;
        CanHover = true;
        Style.DrawBackground = false;
        Style.Padding = GuiEdges.Symmetric(4f, 6f);
    }

    private float ClampAndSnap(float v)
    {
        float clamped = Math.Clamp(v, Min, Max);
        if (Step > 0f)
        {
            float snapped = Min + MathF.Round((clamped - Min) / Step) * Step;
            return Math.Clamp(snapped, Min, Max);
        }
        return clamped;
    }

    /// <summary>Returns the default auto-sized dimensions for this slider orientation.</summary>
    public override Vector2 MeasureAutoSize(GuiContext ctx, Vector2 available) =>
        Vertical ? new Vector2(36f, 160f) : new Vector2(200f, 32f);

    private Rectangle GetTrackRect()
    {
        Rectangle c = ContentRect;
        if (Vertical)
        {
            float trackW = Math.Clamp(c.width * 0.28f, 6f, 12f);
            return new Rectangle(c.x + (c.width - trackW) * 0.5f, c.y + 6f, trackW, MathF.Max(12f, c.height - 12f));
        }

        float labelReserve = ShowValueLabel ? 50f : 0f;
        float trackH = Math.Clamp(c.height * 0.30f, 6f, 12f);
        return new Rectangle(c.x + 6f, c.y + (c.height - trackH) * 0.5f, MathF.Max(16f, c.width - labelReserve - 12f), trackH);
    }

    protected override void UpdateSelf(GuiContext ctx)
    {
        base.UpdateSelf(ctx);
        if (!IsEnabled)
        {
            _dragging = false;
            return;
        }

        if (IsHovered && ctx.Input.TryConsumeClick())
            _dragging = true;

        if (!ctx.Input.LeftMouseDown)
            _dragging = false;

        IsPressed = _dragging;
        if (_dragging)
        {
            Rectangle track = GetTrackRect();
            float norm = Vertical
                ? 1f - Math.Clamp((ctx.Input.MousePosition.Y - track.y) / MathF.Max(1f, track.height), 0f, 1f)
                : Math.Clamp((ctx.Input.MousePosition.X - track.x) / MathF.Max(1f, track.width), 0f, 1f);
            float next = ClampAndSnap(Min + (Max - Min) * norm);
            if (MathF.Abs(next - _value) > 0.0001f)
            {
                _value = next;
                OnChanged?.Invoke(ctx, _value);
            }
        }
    }

    protected override void DrawSelf(GuiContext ctx)
    {
        if (ctx.IsHeadless || !Raylib.IsWindowReady()) return;

        Rectangle track = GetTrackRect();
        float norm = Math.Clamp((_value - Min) / MathF.Max(0.0001f, Max - Min), 0f, 1f);
        Color accent = AccentToColor(Style.AccentColor);

        Raylib.DrawRectangleRounded(track, 0.9f, 8, new Color(18, 22, 34, 235));
        Raylib.DrawRectangleRoundedLines(track, 0.9f, 8, 1.2f, Style.BorderColor);

        Rectangle fill = Vertical
            ? new Rectangle(track.x, track.y + track.height * (1f - norm), track.width, track.height * norm)
            : new Rectangle(track.x, track.y, track.width * norm, track.height);
        if (fill.width > 1f && fill.height > 1f)
            Raylib.DrawRectangleRounded(fill, 0.9f, 8, accent);

        float knobR = Vertical ? MathF.Max(8f, track.width * 0.95f) : MathF.Max(8f, track.height * 0.95f);
        Vector2 knob = Vertical
            ? new Vector2(track.x + track.width * 0.5f, track.y + track.height * (1f - norm))
            : new Vector2(track.x + track.width * norm, track.y + track.height * 0.5f);
        Raylib.DrawCircleV(knob, knobR, _dragging || IsHovered ? Color.GOLD : Color.RAYWHITE);
        Raylib.DrawCircleLines((int)knob.X, (int)knob.Y, knobR, new Color(20, 24, 36, 220));

        if (ShowValueLabel && !Vertical)
        {
            int fontPx = ResolveFontSize(ctx, 10);
            string text = _value.ToString(LabelFormat);
            int tw = ctx.Fonts.MeasureText(text, fontPx);
            ctx.Fonts.DrawTextShadowed(text, ContentRect.x + ContentRect.width - tw, ContentRect.y + (ContentRect.height - fontPx) * 0.5f, fontPx, Style.TextColor, 1f);
        }
    }

    /// <summary>Returns true if the point lies inside this visible slider.</summary>
    public override bool HitTestTree(Vector2 point) =>
        IsVisible && Raylib.CheckCollisionPointRec(point, ResolvedRect);
}
