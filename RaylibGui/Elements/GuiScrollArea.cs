using System;
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Generalized vertically scrollable container for arbitrary child GuiElements.
/// </summary>
public class GuiScrollArea : GuiContainer
{
    private float _scrollOffset;
    private float _contentHeight;
    private bool _draggingThumb;

    public float ScrollOffset
    {
        get => _scrollOffset;
        set => _scrollOffset = Math.Clamp(value, 0f, MaxScroll);
    }

    public float ContentHeight => _contentHeight;
    public float MaxScroll => MathF.Max(0f, _contentHeight - ContentRect.height);
    public bool ShowScrollbar { get; set; } = true;
    public override bool CapturesPointer => base.CapturesPointer || _draggingThumb;

    /// <summary>Creates a vertically scrollable container with optional scrollbar.</summary>
    public GuiScrollArea() : base(GuiDisplay.Column, drawBackground: true)
    {
        Style.Overflow = GuiOverflow.Clip;
        Style.UseShaderPanel = false;
        Style.BackgroundColor = new Color(11, 15, 25, 225);
        Style.BorderColor = new Color(65, 88, 130, 175);
    }

    /// <summary>Resets vertical scroll position to the top.</summary>
    public void ScrollToTop() => _scrollOffset = 0f;

    internal void LayoutScrollContent(GuiContext ctx, float vw, float vh)
    {
        float scrollbarReserve = ShowScrollbar ? 12f : 0f;
        float availW = MathF.Max(10f, ContentRect.width - scrollbarReserve);
        float gap = MathF.Max(0f, Style.Gap);
        float cursorY = ContentRect.y - _scrollOffset;
        float totalH = 0f;
        int visibleCount = 0;

        for (int i = 0; i < Children.Count; i++)
        {
            GuiElement ch = Children[i];
            if (!ch.IsVisible) continue;
            if (visibleCount > 0)
            {
                cursorY += gap;
                totalH += gap;
            }

            Vector2 auto = ch.MeasureAutoSize(ctx, new Vector2(availW, ContentRect.height));
            float h = ch.Style.Height.Resolve(ContentRect.height, vw, vh, auto.Y);
            float w = ch.Style.Width.IsAuto || ch.Style.Width.IsFill
                ? MathF.Max(0f, availW - ch.Style.Margin.Horizontal)
                : ch.Style.Width.Resolve(availW, vw, vh, auto.X);

            Rectangle childRect = new(ContentRect.x + ch.Style.Margin.Left, cursorY + ch.Style.Margin.Top, w, h);
            GuiLayoutEngine.ComputeLayout(ch, childRect, ctx);

            float step = h + ch.Style.Margin.Vertical;
            cursorY += step;
            totalH += step;
            visibleCount++;
        }

        _contentHeight = totalH;
        _scrollOffset = Math.Clamp(_scrollOffset, 0f, MaxScroll);
    }

    private Rectangle GetTrackRect() =>
        new(ContentRect.x + ContentRect.width - 8f, ContentRect.y + 2f, 6f, MathF.Max(10f, ContentRect.height - 4f));

    protected override void UpdateSelf(GuiContext ctx)
    {
        base.UpdateSelf(ctx);

        bool pointerInArea = !ctx.Input.PointerBlockedForLayer && Raylib.CheckCollisionPointRec(ctx.Input.MousePosition, ResolvedRect);
        if (pointerInArea && MaxScroll > 0.5f && ctx.Input.TryConsumeWheel(out float wheel))
        {
            _scrollOffset = Math.Clamp(_scrollOffset - wheel * 42f, 0f, MaxScroll);
        }

        if (ShowScrollbar && MaxScroll > 0.5f)
        {
            Rectangle track = GetTrackRect();
            if (!ctx.Input.PointerBlockedForLayer && Raylib.CheckCollisionPointRec(ctx.Input.MousePosition, track) && ctx.Input.TryConsumeClick())
                _draggingThumb = true;

            if (!ctx.Input.LeftMouseDown)
                _draggingThumb = false;

            if (_draggingThumb && track.height > 1f)
            {
                float t = Math.Clamp((ctx.Input.MousePosition.Y - track.y) / track.height, 0f, 1f);
                _scrollOffset = t * MaxScroll;
            }
        }
        else
        {
            _draggingThumb = false;
        }
    }

    protected override void DrawChildren(GuiContext ctx)
    {
        bool clip = !ctx.IsHeadless && Raylib.IsWindowReady();
        if (clip)
        {
            ctx.Shaders.EndShader();
            Raylib.BeginScissorMode(
                (int)MathF.Floor(ContentRect.x),
                (int)MathF.Floor(ContentRect.y),
                Math.Max(1, (int)MathF.Ceiling(ContentRect.width)),
                Math.Max(1, (int)MathF.Ceiling(ContentRect.height)));
        }

        float viewTop = ContentRect.y;
        float viewBot = ContentRect.y + ContentRect.height;
        for (int i = 0; i < Children.Count; i++)
        {
            GuiElement ch = Children[i];
            if (!ch.IsVisible) continue;
            if (ch.ResolvedRect.y + ch.ResolvedRect.height < viewTop || ch.ResolvedRect.y > viewBot)
                continue;
            ch.Draw(ctx);
        }

        if (clip)
        {
            ctx.Shaders.EndShader();
            Raylib.EndScissorMode();

            if (ShowScrollbar && MaxScroll > 0.5f)
            {
                Rectangle track = GetTrackRect();
                float ratio = Math.Clamp(ContentRect.height / MathF.Max(1f, _contentHeight), 0.12f, 1f);
                float thumbH = MathF.Max(18f, track.height * ratio);
                float norm = _scrollOffset / MaxScroll;
                float thumbY = track.y + norm * (track.height - thumbH);
                Raylib.DrawRectangleRec(track, new Color(16, 20, 32, 180));
                Raylib.DrawRectangleRec(new Rectangle(track.x, thumbY, track.width, thumbH), _draggingThumb ? Color.GOLD : AccentToColor(Style.AccentColor));
            }
        }
    }

    /// <summary>Updates visible children while clipping pointer hits to the viewport bounds.</summary>
    public override void Update(GuiContext ctx)
    {
        if (!IsVisible) return;

        // Clip pointer interaction for children scrolled outside the visible viewport without unblocking outer layers (e.g., modals).
        bool wasBlocked = ctx.Input.PointerBlockedForLayer;
        bool inViewport = !wasBlocked && Raylib.CheckCollisionPointRec(ctx.Input.MousePosition, ContentRect);
        bool didBlock = !wasBlocked && !inViewport;
        if (didBlock) ctx.Input.BlockPointerForLowerLayers();
        base.Update(ctx);
        if (didBlock) ctx.Input.RestorePointerBlock();
    }
}
