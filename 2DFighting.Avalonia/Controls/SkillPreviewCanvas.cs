using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using TwoDFighting.Avalonia.Services;
using TwoDFighting.Avalonia.ViewModels;
using TwoDFighting.Tokens;

namespace TwoDFighting.Avalonia.Controls;

/// <summary>
/// Renders a 1:1 preview of the character, parts, hitbox, hurtbox, VFX, projectiles, and interactive arrow gizmos.
/// Uses the same 1920x1080 logical coordinate space and character-relative percentage formulas as <c>2DFighting.Engine</c>.
/// </summary>
public sealed class SkillPreviewCanvas : Control
{
    public static readonly StyledProperty<CharacterEditorViewModel?> ViewModelProperty =
        AvaloniaProperty.Register<SkillPreviewCanvas, CharacterEditorViewModel?>(nameof(ViewModel));

    private static readonly Dictionary<string, Bitmap?> BitmapCache = new(StringComparer.OrdinalIgnoreCase);

    private ActiveDragTarget _dragTarget = ActiveDragTarget.None;
    private Point _dragStartPoint;
    private double _origX;
    private double _origY;
    private double _origW;
    private double _origH;

    public CharacterEditorViewModel? ViewModel
    {
        get => GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    public ActiveDragTarget CurrentDragTarget => _dragTarget;

    static SkillPreviewCanvas()
    {
        AffectsRender<SkillPreviewCanvas>(ViewModelProperty);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ViewModelProperty)
        {
            if (change.OldValue is CharacterEditorViewModel oldVm)
                oldVm.PropertyChanged -= OnVmPropertyChanged;
            if (change.NewValue is CharacterEditorViewModel newVm)
                newVm.PropertyChanged += OnVmPropertyChanged;
            InvalidateVisual();
        }
    }

    private void OnVmPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CharacterEditorViewModel.PreviewState)
            or nameof(CharacterEditorViewModel.SelectedPart)
            or nameof(CharacterEditorViewModel.SelectedSkill)
            or nameof(CharacterEditorViewModel.ActiveGizmoMode)
            or nameof(CharacterEditorViewModel.FacingRight))
        {
            InvalidateVisual();
        }
    }

    public (Point Origin, double GroundY, double WorldScale, double LogicalW, double LogicalH, double CharW, double CharH, double Dir) GetTransform(Size size)
    {
        double worldScale = Math.Min(size.Width / 760.0, size.Height / 520.0) * 0.85;
        double logicalW = SkillPreviewEvaluator.LogicalWidth * worldScale;
        double logicalH = SkillPreviewEvaluator.LogicalHeight * worldScale;
        double physW = ViewModel?.PreviewState.Hurtbox.WidthPct ?? ViewModel?.Ir.Physics.WidthPct ?? 0.05;
        double physH = ViewModel?.PreviewState.Hurtbox.HeightPct ?? ViewModel?.Ir.Physics.HeightPct ?? 0.20;
        double charW = Math.Max(8.0, logicalW * physW);
        double charH = Math.Max(16.0, logicalH * physH);
        double groundY = size.Height * 0.76;
        Point origin = new(size.Width * 0.42, groundY - charH * 0.5);
        double dir = (ViewModel?.FacingRight ?? true) ? 1.0 : -1.0;
        return (origin, groundY, worldScale, logicalW, logicalH, charW, charH, dir);
    }

    public Rect GetHurtboxRect(Size size)
    {
        var (origin, _, _, _, _, charW, charH, _) = GetTransform(size);
        return new Rect(origin.X - charW * 0.5, origin.Y - charH * 0.5, charW, charH);
    }

    public Rect? GetHitboxRect(Size size)
    {
        HitboxIr? hb = ViewModel?.PreviewState.ActiveHitbox ?? ViewModel?.SelectedSkill?.Model.Hitbox;
        if (hb == null) return null;
        var (_, _, _, _, _, _, _, dir) = GetTransform(size);
        return ComputeHitboxRect(GetHurtboxRect(size), dir, hb);
    }

    public Point? GetSelectedPartCenter(Size size)
    {
        if (ViewModel?.SelectedPart == null) return null;
        var (origin, _, _, _, _, charW, charH, dir) = GetTransform(size);
        PreviewFrameState state = ViewModel.PreviewState;
        PreviewPartState? sel = state.Parts.Find(p => string.Equals(p.Name, ViewModel.SelectedPart.Name, StringComparison.Ordinal));
        if (sel == null)
        {
            double x = origin.X + (ViewModel.SelectedPart.OffsetXPct * charW * dir) + (charW * state.DrawOffsetXPct);
            double y = origin.Y + (ViewModel.SelectedPart.OffsetYPct * charH) + (charH * state.DrawOffsetYPct);
            return new Point(x, y);
        }

        double offX = (sel.OffsetXPct + (sel.IsSocket ? sel.SocketOffsetXPct : 0.0)) * charW * dir;
        double offY = (sel.OffsetYPct + (sel.IsSocket ? sel.SocketOffsetYPct : 0.0)) * charH;
        return new Point(origin.X + offX + (charW * state.DrawOffsetXPct), origin.Y + offY + (charH * state.DrawOffsetYPct));
    }

    private static Rect ComputeHitboxRect(Rect hurtRect, double dir, HitboxIr hb)
    {
        double charW = hurtRect.Width;
        double charH = hurtRect.Height;
        double hbW = Math.Max(6.0, charW * hb.WidthPct);
        double hbH = Math.Max(6.0, charH * hb.HeightPct);
        double offX = charW * hb.XOffsetPct;
        double offY = charH * hb.YOffsetPct;
        double hitX = dir >= 0
            ? hurtRect.X + offX
            : hurtRect.X + charW - offX - hbW;
        double hitY = hurtRect.Y + offY;
        return new Rect(hitX, hitY, hbW, hbH);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        Rect bounds = new(Bounds.Size);
        if (bounds.Width <= 10 || bounds.Height <= 10) return;

        context.FillRectangle(new SolidColorBrush(Color.FromRgb(16, 20, 30)), bounds);

        var (origin, groundY, worldScale, logicalW, logicalH, charW, charH, dir) = GetTransform(Bounds.Size);

        var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(24, 150, 175, 220)), 1);
        for (double gx = origin.X % 40; gx < bounds.Width; gx += 40)
            context.DrawLine(gridPen, new Point(gx, 0), new Point(gx, bounds.Height));
        for (double gy = groundY % 40; gy < bounds.Height; gy += 40)
            context.DrawLine(gridPen, new Point(0, gy), new Point(bounds.Width, gy));

        context.DrawLine(new Pen(new SolidColorBrush(Color.FromRgb(95, 115, 165)), 2), new Point(0, groundY), new Point(bounds.Width, groundY));

        if (ViewModel == null) return;
        PreviewFrameState state = ViewModel.PreviewState;
        Rect hurtRect = new(origin.X - charW * 0.5, origin.Y - charH * 0.5, charW, charH);
        double drawOffX = charW * state.DrawOffsetXPct;
        double drawOffY = charH * state.DrawOffsetYPct;

        // 1. Hurtbox (green dashed outline)
        var hurtPen = new Pen(new SolidColorBrush(Color.FromRgb(52, 211, 153)), 1.6, new DashStyle(new[] { 5.0, 4.0 }, 0));
        context.FillRectangle(new SolidColorBrush(Color.FromArgb(24, 52, 211, 153)), hurtRect);
        context.DrawRectangle(hurtPen, hurtRect);

        // 2. Character Sprite Parts or Single Atlas Sprite
        if (state.Parts.Count > 0)
        {
            foreach (PreviewPartState part in state.Parts)
            {
                if (!part.Visible) continue;
                DrawPreviewPart(context, state, part, origin, charW, charH, drawOffX, drawOffY, dir);
            }
        }
        else if (!string.IsNullOrEmpty(state.BaseSpriteSheet))
        {
            DrawSingleAtlasSprite(context, state, hurtRect, drawOffX, drawOffY, dir);
        }

        // 3. VFX & Projectile markers (screen-relative 1920x1080)
        foreach (PreviewVfxState vfx in state.VfxMarkers)
        {
            Point vp = new(origin.X + vfx.XOffsetPct * dir * logicalW, origin.Y + vfx.YOffsetPct * logicalH);
            double rad = Math.Max(8, 16 * vfx.Scale);
            context.DrawEllipse(new SolidColorBrush(Color.FromArgb(50, 192, 132, 252)), new Pen(new SolidColorBrush(Color.FromRgb(192, 132, 252)), 1.5), vp, rad, rad);
        }

        foreach (PreviewProjectileState proj in state.Projectiles)
        {
            double pw = Math.Max(14, proj.WidthPct * logicalW), ph = Math.Max(14, proj.HeightPct * logicalH);
            double px = origin.X + proj.XOffsetPct * dir * logicalW - pw * 0.5, py = origin.Y + proj.YOffsetPct * logicalH - ph * 0.5;
            Rect pRect = new(px, py, pw, ph);
            Bitmap? pBmp = TryLoadBitmap(ViewModel.Workspace.ResolveAssetPath(proj.SpriteSheet, ViewModel.ModName));
            if (pBmp != null)
            {
                Matrix pMat = Matrix.CreateTranslation(-pw * 0.5, -ph * 0.5) * Matrix.CreateScale(dir, 1.0) * Matrix.CreateTranslation(px + pw * 0.5, py + ph * 0.5);
                using (context.PushTransform(pMat)) context.DrawImage(pBmp, new Rect(0, 0, pw, ph));
            }
            else
            {
                context.FillRectangle(new SolidColorBrush(Color.FromArgb(65, 56, 189, 248)), pRect);
            }
            context.DrawRectangle(new Pen(new SolidColorBrush(Color.FromRgb(56, 189, 248)), 1.8), pRect);
        }

        // 4. Teleport target marker
        if (state.TeleportTarget != null)
        {
            double baseLogicalY = SkillPreviewEvaluator.GroundY - SkillPreviewEvaluator.LogicalHeight * state.Hurtbox.HeightPct * 0.5;
            double dx = (state.TeleportTarget.PosX - SkillPreviewEvaluator.DefaultAnchorX) * worldScale;
            double dy = (state.TeleportTarget.PosY - baseLogicalY) * worldScale;
            Point tp = new(origin.X + dx, origin.Y + dy);
            context.DrawEllipse(new SolidColorBrush(Color.FromArgb(70, 236, 72, 153)), new Pen(new SolidColorBrush(Color.FromRgb(244, 114, 182)), 2), tp, 14, 14);
        }

        // 5. Skill Hitbox & Interactive Gizmo Arrows
        if (state.ActiveHitbox != null)
        {
            Rect hitRect = ComputeHitboxRect(hurtRect, dir, state.ActiveHitbox);
            Color stroke = state.IsHitboxActive ? Color.FromRgb(239, 68, 68) : Color.FromRgb(245, 158, 11);
            Color fill = state.IsHitboxActive ? Color.FromArgb(80, 239, 68, 68) : Color.FromArgb(32, 245, 158, 11);
            context.FillRectangle(new SolidColorBrush(fill), hitRect);
            context.DrawRectangle(new Pen(new SolidColorBrush(stroke), 2), hitRect);

            if (ViewModel.ActiveGizmoMode == GizmoMode.Hitbox)
            {
                PreviewGizmoOverlay.DrawMoveAxes(
                    context, hitRect.Center, dir, Colors.Red, _dragTarget,
                    ActiveDragTarget.HitboxMoveX, ActiveDragTarget.HitboxMoveY, ActiveDragTarget.HitboxMove);
                Point resizeHandle = dir >= 0 ? hitRect.BottomRight : hitRect.BottomLeft;
                PreviewGizmoOverlay.DrawCornerHandle(context, resizeHandle, Colors.Yellow, _dragTarget == ActiveDragTarget.HitboxResize);
            }
        }

        if (ViewModel.ActiveGizmoMode == GizmoMode.PartOffset)
        {
            Point? pt = GetSelectedPartCenter(Bounds.Size);
            if (pt.HasValue)
            {
                PreviewGizmoOverlay.DrawMoveAxes(
                    context, pt.Value, dir, Colors.Orange, _dragTarget,
                    ActiveDragTarget.PartOffsetX, ActiveDragTarget.PartOffsetY, ActiveDragTarget.PartOffset);
            }
        }

        if (ViewModel.ActiveGizmoMode == GizmoMode.Hurtbox)
        {
            PreviewGizmoOverlay.DrawHurtboxGizmo(context, hurtRect, _dragTarget);
        }

        context.DrawEllipse(Brushes.White, null, origin, 3.5, 3.5);
    }

    private void DrawPreviewPart(DrawingContext context, PreviewFrameState state, PreviewPartState part, Point origin, double charW, double charH, double drawOffX, double drawOffY, double dir)
    {
        double partW = charW * part.WidthPct;
        double partH = charH * part.HeightPct;
        double offX = (part.OffsetXPct + (part.IsSocket ? part.SocketOffsetXPct : 0.0)) * charW * dir;
        double offY = (part.OffsetYPct + (part.IsSocket ? part.SocketOffsetYPct : 0.0)) * charH;
        double rotDeg = (part.RotationDeg + (part.IsSocket ? part.SocketAngleDeg : 0.0)) * dir;

        double destX = origin.X + offX - (partW * 0.5) + drawOffX;
        double destY = origin.Y + offY - (partH * 0.5) + drawOffY;

        double pivotX = part.IsSocket ? (dir >= 0 ? partW * 0.12 : partW * 0.88) : partW * 0.5;
        double pivotY = part.IsSocket ? partH * 0.12 : partH * 0.5;
        double rotRad = rotDeg * Math.PI / 180.0;

        Matrix flipMat = Matrix.CreateTranslation(-partW * 0.5, -partH * 0.5)
                       * Matrix.CreateScale(dir, 1.0)
                       * Matrix.CreateTranslation(partW * 0.5, partH * 0.5);
        Matrix rotMat = Matrix.CreateTranslation(-pivotX, -pivotY)
                      * Matrix.CreateRotation(rotRad)
                      * Matrix.CreateTranslation(destX + pivotX, destY + pivotY);

        using (context.PushTransform(flipMat * rotMat))
        {
            Rect localRect = new(0, 0, partW, partH);
            Bitmap? bmp = TryLoadBitmap(ViewModel!.Workspace.ResolveAssetPath(part.SpriteSheet, ViewModel.ModName));
            if (bmp != null)
            {
                context.DrawImage(bmp, localRect);
            }
            else
            {
                Color fill = Color.FromArgb(200, (byte)Math.Clamp(part.Color.R, 0, 255), (byte)Math.Clamp(part.Color.G, 0, 255), (byte)Math.Clamp(part.Color.B, 0, 255));
                context.FillRectangle(new SolidColorBrush(fill), localRect, 4f);
                context.DrawRectangle(new Pen(Brushes.White, 1), localRect, 4f);
            }

            if (ViewModel.SelectedPart != null && string.Equals(ViewModel.SelectedPart.Name, part.Name, StringComparison.Ordinal))
                context.DrawRectangle(new Pen(new SolidColorBrush(Color.FromRgb(251, 191, 36)), 1.5), localRect);
        }
    }

    private void DrawSingleAtlasSprite(DrawingContext context, PreviewFrameState state, Rect hurtRect, double drawOffX, double drawOffY, double dir)
    {
        Bitmap? bmp = TryLoadBitmap(ViewModel!.Workspace.ResolveAssetPath(state.BaseSpriteSheet, ViewModel.ModName));
        if (bmp == null) return;

        int fw = Math.Max(1, state.FrameWidth);
        int fh = Math.Max(1, state.FrameHeight);
        int cols = Math.Max(1, bmp.PixelSize.Width / fw);
        int srcX = (state.AtlasFrame % cols) * fw;
        int srcY = (state.AtlasFrame / cols) * fh;

        double w = hurtRect.Width * 2.0;
        double h = hurtRect.Height * 1.15;
        double dx = hurtRect.X + drawOffX;
        double dy = hurtRect.Y + drawOffY;

        Matrix mat = Matrix.CreateTranslation(-w * 0.5, -h * 0.5)
                   * Matrix.CreateScale(dir, 1.0)
                   * Matrix.CreateTranslation(dx + w * 0.5, dy + h * 0.5);

        using (context.PushTransform(mat))
        {
            context.DrawImage(bmp, new Rect(srcX, srcY, fw, fh), new Rect(0, 0, w, h));
        }
    }

    public ActiveDragTarget BeginDragAt(Point point, Size? overrideSize = null)
    {
        _dragTarget = ActiveDragTarget.None;
        if (ViewModel == null) return _dragTarget;

        Size sz = overrideSize ?? Bounds.Size;
        if (sz.Width <= 10 || sz.Height <= 10) sz = new Size(760, 520);
        var (_, _, _, _, _, charW, charH, dir) = GetTransform(sz);
        _dragStartPoint = point;

        if (ViewModel.ActiveGizmoMode == GizmoMode.Hitbox && ViewModel.SelectedSkill != null)
        {
            ViewModel.SelectedSkill.EnsureHitbox();
            HitboxIr hb = ViewModel.SelectedSkill.Model.Hitbox!;
            Rect hitRect = ComputeHitboxRect(GetHurtboxRect(sz), dir, hb);
            _origX = hb.XOffsetPct;
            _origY = hb.YOffsetPct;
            _origW = hb.WidthPct;
            _origH = hb.HeightPct;

            Point resizeCorner = dir >= 0 ? hitRect.BottomRight : hitRect.BottomLeft;
            var (xEnd, yEnd) = PreviewGizmoOverlay.GetMoveArrowEndpoints(hitRect.Center, dir);

            if (PreviewGizmoOverlay.HitTestHandle(point, resizeCorner)) _dragTarget = ActiveDragTarget.HitboxResize;
            else if (PreviewGizmoOverlay.HitTestHandle(point, hitRect.Center)) _dragTarget = ActiveDragTarget.HitboxMove;
            else if (PreviewGizmoOverlay.HitTestArrow(point, hitRect.Center, xEnd)) _dragTarget = ActiveDragTarget.HitboxMoveX;
            else if (PreviewGizmoOverlay.HitTestArrow(point, hitRect.Center, yEnd)) _dragTarget = ActiveDragTarget.HitboxMoveY;
            else if (hitRect.Inflate(8).Contains(point)) _dragTarget = ActiveDragTarget.HitboxMove;
        }
        else if (ViewModel.ActiveGizmoMode == GizmoMode.PartOffset && ViewModel.SelectedPart != null)
        {
            PartIr part = ViewModel.SelectedPart.Model;
            _origX = part.OffsetXPct;
            _origY = part.OffsetYPct;
            Point? handle = GetSelectedPartCenter(sz);
            if (handle.HasValue)
            {
                var (xEnd, yEnd) = PreviewGizmoOverlay.GetMoveArrowEndpoints(handle.Value, dir);
                if (PreviewGizmoOverlay.HitTestHandle(point, handle.Value, 12.0)) _dragTarget = ActiveDragTarget.PartOffset;
                else if (PreviewGizmoOverlay.HitTestArrow(point, handle.Value, xEnd)) _dragTarget = ActiveDragTarget.PartOffsetX;
                else if (PreviewGizmoOverlay.HitTestArrow(point, handle.Value, yEnd)) _dragTarget = ActiveDragTarget.PartOffsetY;
                else if (PreviewGizmoOverlay.HitTestHandle(point, handle.Value, 20.0)) _dragTarget = ActiveDragTarget.PartOffset;
            }
        }
        else if (ViewModel.ActiveGizmoMode == GizmoMode.Hurtbox)
        {
            Rect hurtRect = GetHurtboxRect(sz);
            _origW = ViewModel.Ir.Physics.WidthPct;
            _origH = ViewModel.Ir.Physics.HeightPct;
            var (wEnd, hEnd) = PreviewGizmoOverlay.GetHurtboxArrowEndpoints(hurtRect);

            if (PreviewGizmoOverlay.HitTestArrow(point, new Point(hurtRect.Right, hurtRect.Center.Y), wEnd)) _dragTarget = ActiveDragTarget.HurtboxResizeX;
            else if (PreviewGizmoOverlay.HitTestArrow(point, new Point(hurtRect.Center.X, hurtRect.Top), hEnd)) _dragTarget = ActiveDragTarget.HurtboxResizeY;
            else if (PreviewGizmoOverlay.HitTestHandle(point, hurtRect.BottomRight, 18.0) || hurtRect.Inflate(8).Contains(point)) _dragTarget = ActiveDragTarget.HurtboxResize;
        }

        if (_dragTarget != ActiveDragTarget.None)
            ViewModel.BeginGizmoDrag();

        return _dragTarget;
    }

    public void UpdateDragTo(Point point, Size? overrideSize = null)
    {
        if (ViewModel == null || _dragTarget == ActiveDragTarget.None) return;

        Size sz = overrideSize ?? Bounds.Size;
        if (sz.Width <= 10 || sz.Height <= 10) sz = new Size(760, 520);
        var (_, _, _, logicalW, logicalH, charW, charH, dir) = GetTransform(sz);

        double dx = point.X - _dragStartPoint.X;
        double dy = point.Y - _dragStartPoint.Y;

        switch (_dragTarget)
        {
            case ActiveDragTarget.HitboxMove:
                ViewModel.ApplyHitboxGizmo(_origX + (dx / (charW * dir)), _origY + (dy / charH), _origW, _origH);
                break;
            case ActiveDragTarget.HitboxMoveX:
                ViewModel.ApplyHitboxGizmo(_origX + (dx / (charW * dir)), _origY, _origW, _origH);
                break;
            case ActiveDragTarget.HitboxMoveY:
                ViewModel.ApplyHitboxGizmo(_origX, _origY + (dy / charH), _origW, _origH);
                break;
            case ActiveDragTarget.HitboxResize:
                ViewModel.ApplyHitboxGizmo(_origX, _origY, Math.Clamp(_origW + ((dx * dir) / charW), 0.05, 8.0), Math.Clamp(_origH + (dy / charH), 0.05, 8.0));
                break;

            case ActiveDragTarget.PartOffset:
                ViewModel.ApplyPartOffsetGizmo(_origX + (dx / (charW * dir)), _origY + (dy / charH));
                break;
            case ActiveDragTarget.PartOffsetX:
                ViewModel.ApplyPartOffsetGizmo(_origX + (dx / (charW * dir)), _origY);
                break;
            case ActiveDragTarget.PartOffsetY:
                ViewModel.ApplyPartOffsetGizmo(_origX, _origY + (dy / charH));
                break;

            case ActiveDragTarget.HurtboxResize:
                ViewModel.ApplyHurtboxGizmo(Math.Clamp(_origW + (dx * 2.0 / logicalW), 0.02, 0.50), Math.Clamp(_origH + (dy * 2.0 / logicalH), 0.02, 0.50));
                break;
            case ActiveDragTarget.HurtboxResizeX:
                ViewModel.ApplyHurtboxGizmo(Math.Clamp(_origW + (dx * 2.0 / logicalW), 0.02, 0.50), _origH);
                break;
            case ActiveDragTarget.HurtboxResizeY:
                ViewModel.ApplyHurtboxGizmo(_origW, Math.Clamp(_origH + (-dy / logicalH), 0.02, 0.50));
                break;
        }
    }

    public void EndDrag()
    {
        if (_dragTarget == ActiveDragTarget.None) return;
        _dragTarget = ActiveDragTarget.None;
        ViewModel?.EndGizmoDrag();
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (BeginDragAt(e.GetPosition(this)) != ActiveDragTarget.None)
        {
            e.Pointer.Capture(this);
            InvalidateVisual();
            e.Handled = true;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_dragTarget != ActiveDragTarget.None)
        {
            UpdateDragTo(e.GetPosition(this));
            InvalidateVisual();
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_dragTarget != ActiveDragTarget.None)
        {
            EndDrag();
            e.Pointer.Capture(null);
            e.Handled = true;
        }
    }

    private static Bitmap? TryLoadBitmap(string? filePath)
    {
        if (string.IsNullOrEmpty(filePath)) return null;
        if (BitmapCache.TryGetValue(filePath, out Bitmap? cached))
            return cached;

        try
        {
            if (File.Exists(filePath))
            {
                var bmp = new Bitmap(filePath);
                BitmapCache[filePath] = bmp;
                return bmp;
            }
        }
        catch { }

        BitmapCache[filePath] = null;
        return null;
    }
}
