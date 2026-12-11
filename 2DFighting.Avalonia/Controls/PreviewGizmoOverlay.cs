using System;
using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace TwoDFighting.Avalonia.Controls;

public enum ActiveDragTarget
{
    None,
    HitboxMove,
    HitboxMoveX,
    HitboxMoveY,
    HitboxResize,
    PartOffset,
    PartOffsetX,
    PartOffsetY,
    HurtboxResize,
    HurtboxResizeX,
    HurtboxResizeY
}

/// <summary>
/// Renders 2D axis arrow gizmos (X red, Y green) and resize handles and provides hit-testing for pointer drags.
/// </summary>
public static class PreviewGizmoOverlay
{
    public const double AxisArrowLengthPx = 44.0;
    public const double ArrowHitTolerancePx = 11.0;
    public const double HandleHitRadiusPx = 13.0;

    private static readonly Color XAxisColor = Color.FromRgb(239, 68, 68);
    private static readonly Color YAxisColor = Color.FromRgb(34, 197, 94);
    private static readonly Color HighlightColor = Color.FromRgb(253, 224, 71);

    public static (Point XEnd, Point YEnd) GetMoveArrowEndpoints(Point anchor, double dir)
    {
        double sign = dir >= 0 ? 1.0 : -1.0;
        return (
            new Point(anchor.X + AxisArrowLengthPx * sign, anchor.Y),
            new Point(anchor.X, anchor.Y + AxisArrowLengthPx)
        );
    }

    public static (Point WidthEnd, Point HeightEnd) GetHurtboxArrowEndpoints(Rect hurtRect) =>
    (
        new Point(hurtRect.Right + 40.0, hurtRect.Center.Y),
        new Point(hurtRect.Center.X, hurtRect.Top - 40.0)
    );

    public static void DrawMoveAxes(
        DrawingContext ctx,
        Point anchor,
        double dir,
        Color centerColor,
        ActiveDragTarget currentTarget,
        ActiveDragTarget xTarget,
        ActiveDragTarget yTarget,
        ActiveDragTarget centerTarget)
    {
        var (xEnd, yEnd) = GetMoveArrowEndpoints(anchor, dir);
        DrawAxisArrow(ctx, anchor, xEnd, XAxisColor, currentTarget == xTarget, "X");
        DrawAxisArrow(ctx, anchor, yEnd, YAxisColor, currentTarget == yTarget, "Y");
        DrawCornerHandle(ctx, anchor, centerColor, currentTarget == centerTarget);
    }

    public static void DrawHurtboxGizmo(DrawingContext ctx, Rect hurtRect, ActiveDragTarget currentTarget)
    {
        var (wEnd, hEnd) = GetHurtboxArrowEndpoints(hurtRect);
        DrawAxisArrow(ctx, new Point(hurtRect.Right, hurtRect.Center.Y), wEnd, XAxisColor, currentTarget == ActiveDragTarget.HurtboxResizeX, "W");
        DrawAxisArrow(ctx, new Point(hurtRect.Center.X, hurtRect.Top), hEnd, YAxisColor, currentTarget == ActiveDragTarget.HurtboxResizeY, "H");
        DrawCornerHandle(ctx, hurtRect.BottomRight, Color.FromRgb(52, 211, 153), currentTarget == ActiveDragTarget.HurtboxResize);
    }

    public static void DrawAxisArrow(
        DrawingContext ctx,
        Point start,
        Point end,
        Color baseColor,
        bool isHighlighted,
        string label)
    {
        Color c = isHighlighted ? HighlightColor : baseColor;
        double thickness = isHighlighted ? 3.4 : 2.4;
        var brush = new SolidColorBrush(c);
        var pen = new Pen(brush, thickness);

        double dx = end.X - start.X;
        double dy = end.Y - start.Y;
        double len = Math.Sqrt(dx * dx + dy * dy);
        if (len < 1e-3) return;

        double ux = dx / len;
        double uy = dy / len;
        double px = -uy;
        double py = ux;

        const double headLen = 10.0;
        const double headHalfW = 5.0;
        Point shaftEnd = new(end.X - ux * (headLen * 0.7), end.Y - uy * (headLen * 0.7));
        ctx.DrawLine(pen, start, shaftEnd);

        Point tip = end;
        Point left = new(end.X - ux * headLen + px * headHalfW, end.Y - uy * headLen + py * headHalfW);
        Point right = new(end.X - ux * headLen - px * headHalfW, end.Y - uy * headLen - py * headHalfW);

        var headGeo = new StreamGeometry();
        using (StreamGeometryContext g = headGeo.Open())
        {
            g.BeginFigure(tip, isFilled: true);
            g.LineTo(left);
            g.LineTo(right);
            g.EndFigure(isClosed: true);
        }
        ctx.DrawGeometry(brush, null, headGeo);

        if (!string.IsNullOrEmpty(label))
        {
            var ft = new FormattedText(
                label,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                Typeface.Default,
                10,
                brush);
            Point labelPos = new(end.X + ux * 6.0 - ft.Width * 0.5, end.Y + uy * 6.0 - ft.Height * 0.5);
            ctx.DrawText(ft, labelPos);
        }
    }

    public static void DrawCornerHandle(DrawingContext ctx, Point center, Color color, bool isHighlighted)
    {
        Color c = isHighlighted ? HighlightColor : color;
        double half = isHighlighted ? 7.0 : 5.5;
        Rect r = new(center.X - half, center.Y - half, half * 2.0, half * 2.0);
        ctx.FillRectangle(new SolidColorBrush(c), r, 2f);
        ctx.DrawRectangle(new Pen(Brushes.White, 1.5), r, 2f);
    }

    public static bool HitTestHandle(Point pt, Point center, double radius = HandleHitRadiusPx)
    {
        double dx = pt.X - center.X;
        double dy = pt.Y - center.Y;
        return Math.Sqrt(dx * dx + dy * dy) <= radius;
    }

    public static bool HitTestArrow(Point pt, Point start, Point end, double tolerance = ArrowHitTolerancePx)
    {
        double vx = end.X - start.X;
        double vy = end.Y - start.Y;
        double lenSq = vx * vx + vy * vy;
        if (lenSq < 1e-6) return HitTestHandle(pt, start, tolerance);

        double t = Math.Clamp(((pt.X - start.X) * vx + (pt.Y - start.Y) * vy) / lenSq, 0.0, 1.0);
        double projX = start.X + t * vx;
        double projY = start.Y + t * vy;
        double dx = pt.X - projX;
        double dy = pt.Y - projY;
        return Math.Sqrt(dx * dx + dy * dy) <= tolerance;
    }
}
