using System;
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Scrollable titled text panel with word-wrapping, wheel scrolling, scissor clipping, and draggable scrollbar thumb.
/// </summary>
public class GuiScrollText : GuiElement
{
    private readonly List<string> _lines = new();
    private string _title = "";
    private string _text = "";
    private string _cachedText = "";
    private int _cachedFont = -1;
    private float _cachedWrapW = -1f;
    private bool _dirty = true;
    private float _scrollOffset;
    private bool _draggingScrollbar;

    public string Title { get => _title; set => _title = value ?? ""; }
    public string Text
    {
        get => _text;
        set
        {
            string norm = value ?? "";
            if (!string.Equals(_text, norm, StringComparison.Ordinal))
            {
                _text = norm;
                _scrollOffset = 0f;
                _dirty = true;
            }
        }
    }

    public GuiLength TitleFontSize { get; set; } = GuiLength.Vh(2.2f);
    public float ScrollOffset => _scrollOffset;
    public bool IsDraggingScrollbar => _draggingScrollbar;
    public override bool CapturesPointer => base.CapturesPointer || _draggingScrollbar;

    /// <summary>Creates a scrollable titled text panel.</summary>
    public GuiScrollText(string title = "", string text = "")
    {
        _title = title ?? "";
        _text = text ?? "";
        CanHover = true;
        Style.DrawBackground = true;
        Style.UseShaderPanel = true;
        Style.Padding = GuiEdges.All(10f);
        Style.FontSize = GuiLength.Vh(1.9f);
    }

    protected override void UpdateSelf(GuiContext ctx)
    {
        base.UpdateSelf(ctx);
        float maxScroll = ComputeGeometry(ctx, out Rectangle track, out _, out _, out _, out _, out _);

        if (IsHovered && ctx.Input.TryConsumeWheel(out float wheel))
        {
            float step = MathF.Max(22f, ResolveFontSize(ctx, 11) * 2.2f);
            _scrollOffset = Math.Clamp(_scrollOffset - wheel * step, 0f, maxScroll);
        }

        if (!ctx.Input.PointerBlockedForLayer && Raylib.CheckCollisionPointRec(ctx.Input.MousePosition, track) && ctx.Input.TryConsumeClick())
            _draggingScrollbar = true;

        if (!ctx.Input.LeftMouseDown)
            _draggingScrollbar = false;

        if (_draggingScrollbar && track.height > 1f)
        {
            float t = Math.Clamp((ctx.Input.MousePosition.Y - track.y) / track.height, 0f, 1f);
            _scrollOffset = t * maxScroll;
        }

        _scrollOffset = Math.Clamp(_scrollOffset, 0f, maxScroll);
    }

    protected override void DrawSelf(GuiContext ctx)
    {
        if (ctx.IsHeadless || !Raylib.IsWindowReady()) return;

        DrawStyledBackground(ctx, ResolvedRect, HoverLerp, IsSelected);
        float maxScroll = ComputeGeometry(ctx, out Rectangle track, out Rectangle clip, out int titleFont, out int bodyFont, out int lineH, out float contentH);
        _scrollOffset = Math.Clamp(_scrollOffset, 0f, maxScroll);

        Rectangle b = ResolvedRect;
        float pad = Style.Padding.Left;
        if (!string.IsNullOrWhiteSpace(_title))
        {
            ctx.Fonts.DrawTextShadowed(_title, b.x + pad, b.y + 6f, titleFont, Color.GOLD, 1f);
            float lineY = b.y + titleFont + 10f;
            Raylib.DrawLine((int)(b.x + pad), (int)lineY, (int)(b.x + b.width - pad), (int)lineY, new Color(140, 150, 175, 130));
        }

        ctx.Shaders.EndShader();
        Raylib.BeginScissorMode((int)MathF.Floor(clip.x), (int)MathF.Floor(clip.y), Math.Max(1, (int)MathF.Ceiling(clip.width)), Math.Max(1, (int)MathF.Ceiling(clip.height)));

        float drawY = clip.y - _scrollOffset;
        for (int i = 0; i < _lines.Count; i++)
        {
            if (drawY + lineH >= clip.y && drawY <= clip.y + clip.height && _lines[i].Length > 0)
                ctx.Fonts.DrawTextShadowed(_lines[i], clip.x, drawY, bodyFont, Style.TextColor, 1f);
            drawY += lineH;
        }
        Raylib.EndScissorMode();

        if (track.height > 8f)
        {
            Raylib.DrawRectangleRec(track, new Color(15, 16, 22, 180));
            float thumbRatio = Math.Clamp(clip.height / MathF.Max(1f, contentH), 0.12f, 1f);
            float thumbH = MathF.Max(14f, track.height * thumbRatio);
            float norm = maxScroll > 0f ? (_scrollOffset / maxScroll) : 0f;
            float thumbY = track.y + norm * (track.height - thumbH);
            Color thumbCol = _draggingScrollbar ? Color.GOLD : AccentToColor(Style.AccentColor);
            Raylib.DrawRectangleRec(new Rectangle(track.x + 1f, thumbY, MathF.Max(4f, track.width - 2f), thumbH), thumbCol);
        }
    }

    private float ComputeGeometry(GuiContext ctx, out Rectangle track, out Rectangle clip, out int titleFont, out int bodyFont, out int lineH, out float contentH)
    {
        Rectangle b = ResolvedRect;
        float pad = MathF.Max(6f, Style.Padding.Left);
        const float scrollbarW = 10f;

        int prefTitle = Math.Max(13, (int)MathF.Round(TitleFontSize.Resolve(b.height, ctx.ViewportWidth, ctx.ViewportHeight, 18f)));
        titleFont = ctx.Fonts.FitFontSize(_title, prefTitle, 11, MathF.Max(24f, b.width - pad * 2f));
        float headerH = string.IsNullOrWhiteSpace(_title) ? 6f : (titleFont + 14f);

        bodyFont = ResolveFontSize(ctx, 11);
        lineH = (int)MathF.Ceiling(bodyFont * 1.32f);

        clip = new Rectangle(b.x + pad, b.y + headerH, MathF.Max(20f, b.width - pad * 2f - scrollbarW - 4f), MathF.Max(16f, b.height - headerH - 8f));
        track = new Rectangle(b.x + b.width - scrollbarW - 4f, clip.y, scrollbarW, clip.height);

        if (_dirty || !string.Equals(_cachedText, _text, StringComparison.Ordinal) || _cachedFont != bodyFont || MathF.Abs(_cachedWrapW - clip.width) >= 1f)
        {
            _dirty = false;
            _cachedText = _text;
            _cachedFont = bodyFont;
            _cachedWrapW = clip.width;
            ctx.Fonts.WrapText(_text, bodyFont, clip.width, _lines);
        }

        contentH = _lines.Count * lineH;
        return MathF.Max(0f, contentH - clip.height);
    }

    /// <summary>Returns true if the point lies inside this visible text panel.</summary>
    public override bool HitTestTree(Vector2 point) =>
        IsVisible && Raylib.CheckCollisionPointRec(point, ResolvedRect);
}
