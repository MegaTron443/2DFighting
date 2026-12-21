using System;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Draggable window title bar that moves its owning floating GuiScreen (or explicit target element) and clamps to viewport.
/// </summary>
public class GuiDraggableHeader : GuiElement
{
    private bool _isDragging;
    private Vector2 _dragOffset;
    private float _closeHoverLerp;

    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public bool ShowCloseButton { get; set; } = true;
    public bool ClampToViewport { get; set; } = true;
    public GuiElement? DragTargetElement { get; set; }
    public Action<GuiContext>? OnClose { get; set; }
    public bool IsDragging => _isDragging;
    public bool IsCloseHovered { get; private set; }
    public bool IsClosePressed { get; private set; }
    public override bool CapturesPointer => base.CapturesPointer || _isDragging || IsCloseHovered;

    /// <summary>Creates a draggable window header bar with optional shader-backed close button.</summary>
    public GuiDraggableHeader(string title = "", Action<GuiContext>? onClose = null)
    {
        Title = title ?? "";
        OnClose = onClose;
        ShowCloseButton = onClose != null;
        CanHover = true;
        Style.DrawBackground = true;
        Style.UseShaderPanel = false;
        Style.BackgroundColor = new Color(26, 34, 52, 248);
        Style.BorderColor = new Color(110, 140, 195, 220);
        Style.Height = GuiLength.Px(40f);
        Style.Padding = GuiEdges.Symmetric(6f, 12f);
        Style.Width = GuiLength.Fill();
    }

    /// <summary>Returns the preferred bar dimensions.</summary>
    public override Vector2 MeasureAutoSize(GuiContext ctx, Vector2 available) =>
        new(MathF.Max(160f, available.X), MathF.Max(36f, Style.Height.Resolve(available.Y, ctx.ViewportWidth, ctx.ViewportHeight, 40f)));

    private Rectangle GetCloseButtonRect()
    {
        float size = MathF.Max(20f, ResolvedRect.height - 14f);
        return new Rectangle(ResolvedRect.x + ResolvedRect.width - size - 8f, ResolvedRect.y + (ResolvedRect.height - size) * 0.5f, size, size);
    }

    protected override void UpdateSelf(GuiContext ctx)
    {
        Vector2 mouse = ctx.Input.MousePosition;
        bool hasClose = ShowCloseButton && OnClose != null;
        bool overClose = hasClose && IsEnabled && !ctx.Input.PointerBlockedForLayer && Raylib.CheckCollisionPointRec(mouse, GetCloseButtonRect());

        if (overClose && !ctx.Input.IsHoverClaimed)
        {
            IsCloseHovered = ctx.Input.TryClaimHover(this, interactive: true);
            IsHovered = false;
            HoverLerp = Math.Clamp(HoverLerp + (0f - HoverLerp) * MathF.Min(1f, ctx.DeltaTime * 14f), 0f, 1f);
            IsClosePressed = IsCloseHovered && ctx.Input.LeftMouseDown;
            ctx.IsPointerOverUi = true;
            if (IsCloseHovered && ctx.Input.TryConsumeClick())
            {
                ctx.OnClickSound?.Invoke();
                OnClose!.Invoke(ctx);
                _isDragging = false;
                IsClosePressed = false;
                _closeHoverLerp = Math.Clamp(_closeHoverLerp + (1f - _closeHoverLerp) * MathF.Min(1f, ctx.DeltaTime * 16f), 0f, 1f);
                return;
            }
        }
        else
        {
            IsCloseHovered = false;
            IsClosePressed = false;
            base.UpdateSelf(ctx);
        }

        float closeTarget = IsCloseHovered ? 1f : 0f;
        _closeHoverLerp = Math.Clamp(_closeHoverLerp + (closeTarget - _closeHoverLerp) * MathF.Min(1f, ctx.DeltaTime * 16f), 0f, 1f);

        if (IsEnabled && IsHovered && ctx.Input.TryConsumeClick())
        {
            if (OwnerScreen != null && OwnerScreen.CanFocus)
                ctx.Screens.Focus(OwnerScreen, ctx);

            _isDragging = true;
            Vector2 origin = GetTargetOrigin();
            _dragOffset = mouse - origin;
        }

        if (!ctx.Input.LeftMouseDown)
            _isDragging = false;

        IsPressed = _isDragging;
        if (_isDragging)
        {
            Vector2 next = mouse - _dragOffset;
            SetTargetOrigin(next, ctx.ViewportWidth, ctx.ViewportHeight);
        }
    }

    private Vector2 GetTargetOrigin()
    {
        if (DragTargetElement != null)
            return new Vector2(DragTargetElement.ResolvedRect.x, DragTargetElement.ResolvedRect.y);

        if (OwnerScreen is { IsWindow: true })
            return new Vector2(OwnerScreen.WindowRect.x, OwnerScreen.WindowRect.y);

        return new Vector2(ResolvedRect.x, ResolvedRect.y);
    }

    private void SetTargetOrigin(Vector2 nextPos, float viewportW, float viewportH)
    {
        if (DragTargetElement != null)
        {
            float w = DragTargetElement.ResolvedRect.width;
            float h = DragTargetElement.ResolvedRect.height;
            float x = ClampToViewport ? Math.Clamp(nextPos.X, 0f, MathF.Max(0f, viewportW - w)) : nextPos.X;
            float y = ClampToViewport ? Math.Clamp(nextPos.Y, 0f, MathF.Max(0f, viewportH - h)) : nextPos.Y;
            DragTargetElement.Style.Position = GuiPositionMode.Absolute;
            DragTargetElement.Style.Anchor = GuiAnchor.TopLeft;
            DragTargetElement.Style.Left = GuiLength.Px(x);
            DragTargetElement.Style.Top = GuiLength.Px(y);
            return;
        }

        if (OwnerScreen is { IsWindow: true } win)
        {
            Rectangle wr = win.WindowRect;
            float x = ClampToViewport ? Math.Clamp(nextPos.X, 0f, MathF.Max(0f, viewportW - wr.width)) : nextPos.X;
            float y = ClampToViewport ? Math.Clamp(nextPos.Y, 0f, MathF.Max(0f, viewportH - wr.height)) : nextPos.Y;
            win.WindowRect = new Rectangle(x, y, wr.width, wr.height);
        }
    }

    protected override void DrawSelf(GuiContext ctx)
    {
        if (ctx.IsHeadless || !Raylib.IsWindowReady()) return;

        Rectangle r = ResolvedRect;
        Color bg = _isDragging ? new Color(36, 52, 82, 252) : (IsHovered ? new Color(32, 44, 68, 250) : Style.BackgroundColor);
        Raylib.DrawRectangleRec(r, bg);
        Raylib.DrawRectangle((int)r.x, (int)(r.y + r.height - 2f), (int)r.width, 2,
            OwnerScreen?.IsFocused == true ? AccentToColor(Style.AccentColor) : Style.BorderColor);

        int fontPx = ResolveFontSize(ctx, 12);
        float closeReserve = (ShowCloseButton && OnClose != null) ? (r.height + 6f) : 8f;
        int fit = ctx.Fonts.FitFontSize(Title, fontPx, 10, MathF.Max(20f, r.width - closeReserve - 20f));
        Color titleCol = OwnerScreen?.IsFocused == true ? Color.GOLD : Style.TextColor;
        ctx.Fonts.DrawTextShadowed(Title, r.x + 12f, r.y + (r.height - fit) * 0.5f, fit, titleCol, 1f);

        if (!string.IsNullOrEmpty(Subtitle))
        {
            int subFont = Math.Max(9, (int)MathF.Round(fit * 0.72f));
            int subW = ctx.Fonts.MeasureText(Subtitle, subFont);
            ctx.Fonts.DrawText(Subtitle, r.x + r.width - closeReserve - subW - 10f, r.y + (r.height - subFont) * 0.5f, subFont, new Color(175, 192, 220, 225));
        }

        if (ShowCloseButton && OnClose != null)
        {
            Rectangle cb = GetCloseButtonRect();
            ctx.Sprites.DrawCloseButton(cb, _closeHoverLerp, IsClosePressed);
        }
    }

    /// <summary>Returns true if the point lies inside this visible header bar.</summary>
    public override bool HitTestTree(Vector2 point) =>
        IsVisible && Raylib.CheckCollisionPointRec(point, ResolvedRect);
}
