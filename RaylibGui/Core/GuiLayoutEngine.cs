using System;
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Two-pass HTML/CSS-style layout engine supporting Column/Row flexbox, Grid, Stack, and Absolute+Anchor positioning.
/// </summary>
public static class GuiLayoutEngine
{
    /// <summary>Computes the initial anchored bounding rectangle for a floating window screen.</summary>
    public static Rectangle ComputeWindowInitialRect(GuiScreen screen, GuiContext ctx)
    {
        float vw = ctx.ViewportWidth;
        float vh = ctx.ViewportHeight;
        GuiStyle s = screen.Root.Style;

        float w = s.Width.Resolve(vw, vw, vh, vw * 0.45f);
        float h = s.Height.Resolve(vh, vw, vh, vh * 0.45f);
        w = ClampMinMax(w, s.MinWidth, s.MaxWidth, vw, vw, vh);
        h = ClampMinMax(h, s.MinHeight, s.MaxHeight, vh, vw, vh);

        Rectangle vp = new(0f, 0f, vw, vh);
        return PlaceAbsolute(vp, w, h, s, vw, vh);
    }

    /// <summary>Computes layout rectangles recursively for a root element and its visible subtree.</summary>
    public static void ComputeLayout(GuiElement root, Rectangle rootBounds, GuiContext ctx)
    {
        float vw = ctx.ViewportWidth;
        float vh = ctx.ViewportHeight;
        ApplyRect(root, rootBounds);
        LayoutChildren(root, ctx, vw, vh);
    }

    /// <summary>Assigns outer and padded inner content rectangles to an element.</summary>
    public static void ApplyRect(GuiElement el, Rectangle outerRect)
    {
        el.SetResolvedRectInternal(outerRect);
        GuiEdges pad = el.Style.Padding;
        float cw = MathF.Max(0f, outerRect.width - pad.Horizontal);
        float ch = MathF.Max(0f, outerRect.height - pad.Vertical);
        el.SetContentRectInternal(new Rectangle(outerRect.x + pad.Left, outerRect.y + pad.Top, cw, ch));
    }

    private static void LayoutChildren(GuiElement parent, GuiContext ctx, float vw, float vh)
    {
        var children = parent.Children;
        if (children.Count == 0) return;

        var flow = new List<GuiElement>(children.Count);
        var absolute = new List<GuiElement>();

        for (int i = 0; i < children.Count; i++)
        {
            GuiElement ch = children[i];
            if (!ch.IsVisible) continue;
            if (ch.Style.Position == GuiPositionMode.Absolute)
                absolute.Add(ch);
            else
                flow.Add(ch);
        }

        Rectangle content = parent.ContentRect;
        if (flow.Count > 0)
        {
            switch (parent.Style.Display)
            {
                case GuiDisplay.Row:
                    LayoutFlex(parent, flow, isRow: true, content, ctx, vw, vh);
                    break;
                case GuiDisplay.Grid:
                    LayoutGrid(parent, flow, content, vw, vh);
                    break;
                case GuiDisplay.Stack:
                    LayoutStack(parent, flow, content, ctx, vw, vh);
                    break;
                default:
                    LayoutFlex(parent, flow, isRow: false, content, ctx, vw, vh);
                    break;
            }
        }

        for (int i = 0; i < absolute.Count; i++)
        {
            GuiElement ch = absolute[i];
            Rectangle rect = ResolveAbsoluteChild(ch, content, ctx, vw, vh);
            ApplyRect(ch, rect);
        }

        for (int i = 0; i < children.Count; i++)
        {
            GuiElement ch = children[i];
            if (!ch.IsVisible) continue;

            if (ch is GuiScrollArea scrollArea)
            {
                scrollArea.LayoutScrollContent(ctx, vw, vh);
            }
            else
            {
                LayoutChildren(ch, ctx, vw, vh);
            }
        }
    }

    private static void LayoutFlex(GuiElement parent, List<GuiElement> flow, bool isRow, Rectangle content, GuiContext ctx, float vw, float vh)
    {
        int n = flow.Count;
        float gap = MathF.Max(0f, parent.Style.Gap);
        float totalGap = gap * Math.Max(0, n - 1);
        float availMain = isRow ? content.width : content.height;
        float availCross = isRow ? content.height : content.width;

        float[] mainSizes = new float[n];
        float[] flexWeights = new float[n];
        float usedMain = totalGap;
        float totalFlex = 0f;

        for (int i = 0; i < n; i++)
        {
            GuiElement ch = flow[i];
            GuiStyle s = ch.Style;
            float marginMain = isRow ? s.Margin.Horizontal : s.Margin.Vertical;
            float marginCross = isRow ? s.Margin.Vertical : s.Margin.Horizontal;

            GuiLength mainLen = isRow ? s.Width : s.Height;
            float weight = s.FlexGrow > 0f ? s.FlexGrow : (mainLen.IsFill ? mainLen.Value : 0f);
            flexWeights[i] = weight;

            if (weight > 0f)
            {
                totalFlex += weight;
                usedMain += marginMain;
            }
            else
            {
                Vector2 auto = ch.MeasureAutoSize(ctx, new Vector2(MathF.Max(0f, content.width - s.Margin.Horizontal), MathF.Max(0f, content.height - s.Margin.Vertical)));
                float autoMain = isRow ? auto.X : auto.Y;
                float size = mainLen.Resolve(availMain, vw, vh, autoMain);
                size = isRow
                    ? ClampMinMax(size, s.MinWidth, s.MaxWidth, availMain, vw, vh)
                    : ClampMinMax(size, s.MinHeight, s.MaxHeight, availMain, vw, vh);
                mainSizes[i] = MathF.Max(0f, size);
                usedMain += mainSizes[i] + marginMain;
            }

            _ = marginCross;
        }

        float remaining = MathF.Max(0f, availMain - usedMain);
        if (totalFlex > 0f)
        {
            for (int i = 0; i < n; i++)
            {
                if (flexWeights[i] <= 0f) continue;
                GuiStyle s = flow[i].Style;
                float share = remaining * (flexWeights[i] / totalFlex);
                share = isRow
                    ? ClampMinMax(share, s.MinWidth, s.MaxWidth, availMain, vw, vh)
                    : ClampMinMax(share, s.MinHeight, s.MaxHeight, availMain, vw, vh);
                mainSizes[i] = MathF.Max(0f, share);
            }
        }

        float totalPlaced = totalGap;
        for (int i = 0; i < n; i++)
        {
            GuiStyle s = flow[i].Style;
            totalPlaced += mainSizes[i] + (isRow ? s.Margin.Horizontal : s.Margin.Vertical);
        }

        float freeSpace = availMain - totalPlaced;
        float cursor = isRow ? content.x : content.y;
        float extraGap = gap;

        switch (parent.Style.JustifyContent)
        {
            case GuiJustify.Center:
                cursor += freeSpace * 0.5f;
                break;
            case GuiJustify.End:
                cursor += freeSpace;
                break;
            case GuiJustify.SpaceBetween:
                if (n > 1 && freeSpace > 0f) extraGap = gap + (freeSpace / (n - 1));
                break;
            case GuiJustify.SpaceAround:
                if (freeSpace > 0f)
                {
                    float pad = freeSpace / n;
                    cursor += pad * 0.5f;
                    extraGap = gap + pad;
                }
                break;
            case GuiJustify.SpaceEvenly:
                if (freeSpace > 0f)
                {
                    float pad = freeSpace / (n + 1);
                    cursor += pad;
                    extraGap = gap + pad;
                }
                break;
        }

        for (int i = 0; i < n; i++)
        {
            GuiElement ch = flow[i];
            GuiStyle s = ch.Style;
            GuiAlign align = s.AlignSelf ?? parent.Style.AlignItems;

            float mLeadMain = isRow ? s.Margin.Left : s.Margin.Top;
            float mTrailMain = isRow ? s.Margin.Right : s.Margin.Bottom;
            float mLeadCross = isRow ? s.Margin.Top : s.Margin.Left;
            float mCrossTotal = isRow ? s.Margin.Vertical : s.Margin.Horizontal;

            GuiLength crossLen = isRow ? s.Height : s.Width;
            float crossSize;
            if (align == GuiAlign.Stretch && (crossLen.IsAuto || crossLen.IsFill))
            {
                crossSize = MathF.Max(0f, availCross - mCrossTotal);
            }
            else
            {
                Vector2 auto = ch.MeasureAutoSize(ctx, new Vector2(content.width, content.height));
                float autoCross = isRow ? auto.Y : auto.X;
                crossSize = crossLen.Resolve(MathF.Max(0f, availCross - mCrossTotal), vw, vh, autoCross);
            }
            crossSize = isRow
                ? ClampMinMax(crossSize, s.MinHeight, s.MaxHeight, availCross, vw, vh)
                : ClampMinMax(crossSize, s.MinWidth, s.MaxWidth, availCross, vw, vh);

            float crossStart = isRow ? content.y : content.x;
            float crossPos = align switch
            {
                GuiAlign.Center => crossStart + (availCross - crossSize) * 0.5f,
                GuiAlign.End    => crossStart + availCross - crossSize - (isRow ? s.Margin.Bottom : s.Margin.Right),
                _               => crossStart + mLeadCross
            };

            float mainPos = cursor + mLeadMain;
            Rectangle rect = isRow
                ? new Rectangle(mainPos, crossPos, mainSizes[i], crossSize)
                : new Rectangle(crossPos, mainPos, crossSize, mainSizes[i]);

            ApplyRect(ch, rect);
            cursor = mainPos + mainSizes[i] + mTrailMain + extraGap;
        }
    }

    private static void LayoutGrid(GuiElement parent, List<GuiElement> flow, Rectangle content, float vw, float vh)
    {
        int cols = Math.Max(1, parent.Style.GridColumns);
        int rows = parent.Style.GridRows > 0
            ? parent.Style.GridRows
            : Math.Max(1, (int)MathF.Ceiling(flow.Count / (float)cols));

        float gap = MathF.Max(0f, parent.Style.Gap);
        float cellW = MathF.Max(0f, (content.width - gap * (cols - 1)) / cols);
        float cellH = MathF.Max(0f, (content.height - gap * (rows - 1)) / rows);

        for (int i = 0; i < flow.Count; i++)
        {
            int col = i % cols;
            int row = i / cols;
            GuiElement ch = flow[i];
            GuiEdges m = ch.Style.Margin;

            float x = content.x + col * (cellW + gap) + m.Left;
            float y = content.y + row * (cellH + gap) + m.Top;
            float w = MathF.Max(0f, cellW - m.Horizontal);
            float h = MathF.Max(0f, cellH - m.Vertical);

            w = ClampMinMax(w, ch.Style.MinWidth, ch.Style.MaxWidth, cellW, vw, vh);
            h = ClampMinMax(h, ch.Style.MinHeight, ch.Style.MaxHeight, cellH, vw, vh);
            ApplyRect(ch, new Rectangle(x, y, w, h));
        }
    }

    private static void LayoutStack(GuiElement parent, List<GuiElement> flow, Rectangle content, GuiContext ctx, float vw, float vh)
    {
        for (int i = 0; i < flow.Count; i++)
        {
            GuiElement ch = flow[i];
            GuiStyle s = ch.Style;
            Vector2 auto = ch.MeasureAutoSize(ctx, new Vector2(content.width, content.height));
            GuiAlign align = s.AlignSelf ?? parent.Style.AlignItems;
            float w = s.Width.IsFill
                ? content.width - s.Margin.Horizontal
                : s.Width.IsAuto
                    ? (align == GuiAlign.Stretch ? content.width - s.Margin.Horizontal : auto.X)
                    : s.Width.Resolve(content.width, vw, vh, auto.X);
            float h = s.Height.IsFill
                ? content.height - s.Margin.Vertical
                : s.Height.IsAuto
                    ? (align == GuiAlign.Stretch ? content.height - s.Margin.Vertical : auto.Y)
                    : s.Height.Resolve(content.height, vw, vh, auto.Y);

            w = ClampMinMax(w, s.MinWidth, s.MaxWidth, content.width, vw, vh);
            h = ClampMinMax(h, s.MinHeight, s.MaxHeight, content.height, vw, vh);

            float x = parent.Style.JustifyContent switch
            {
                GuiJustify.Center => content.x + (content.width - w) * 0.5f,
                GuiJustify.End    => content.x + content.width - w - s.Margin.Right,
                _                 => content.x + s.Margin.Left
            };
            float y = (s.AlignSelf ?? parent.Style.AlignItems) switch
            {
                GuiAlign.Center => content.y + (content.height - h) * 0.5f,
                GuiAlign.End    => content.y + content.height - h - s.Margin.Bottom,
                _               => content.y + s.Margin.Top
            };
            ApplyRect(ch, new Rectangle(x, y, w, h));
        }
    }

    private static Rectangle ResolveAbsoluteChild(GuiElement ch, Rectangle parentRect, GuiContext ctx, float vw, float vh)
    {
        GuiStyle s = ch.Style;
        Vector2 auto = ch.MeasureAutoSize(ctx, new Vector2(parentRect.width, parentRect.height));

        bool hasLeft = s.Left.ResolveOptional(parentRect.width, vw, vh, out float leftPx);
        bool hasRight = s.Right.ResolveOptional(parentRect.width, vw, vh, out float rightPx);
        bool hasTop = s.Top.ResolveOptional(parentRect.height, vw, vh, out float topPx);
        bool hasBottom = s.Bottom.ResolveOptional(parentRect.height, vw, vh, out float bottomPx);

        float w = (s.Width.IsAuto && hasLeft && hasRight)
            ? MathF.Max(0f, parentRect.width - leftPx - rightPx)
            : s.Width.Resolve(parentRect.width, vw, vh, auto.X);
        float h = (s.Height.IsAuto && hasTop && hasBottom)
            ? MathF.Max(0f, parentRect.height - topPx - bottomPx)
            : s.Height.Resolve(parentRect.height, vw, vh, auto.Y);

        w = ClampMinMax(w, s.MinWidth, s.MaxWidth, parentRect.width, vw, vh);
        h = ClampMinMax(h, s.MinHeight, s.MaxHeight, parentRect.height, vw, vh);

        return PlaceAbsolute(parentRect, w, h, s, vw, vh);
    }

    private static Rectangle PlaceAbsolute(Rectangle container, float w, float h, GuiStyle s, float vw, float vh)
    {
        bool hasLeft = s.Left.ResolveOptional(container.width, vw, vh, out float leftPx);
        bool hasRight = s.Right.ResolveOptional(container.width, vw, vh, out float rightPx);
        bool hasTop = s.Top.ResolveOptional(container.height, vw, vh, out float topPx);
        bool hasBottom = s.Bottom.ResolveOptional(container.height, vw, vh, out float bottomPx);

        float pivotX = s.Anchor switch
        {
            GuiAnchor.TopCenter or GuiAnchor.Center or GuiAnchor.BottomCenter => 0.5f,
            GuiAnchor.TopRight or GuiAnchor.CenterRight or GuiAnchor.BottomRight => 1f,
            _ => 0f
        };
        float pivotY = s.Anchor switch
        {
            GuiAnchor.CenterLeft or GuiAnchor.Center or GuiAnchor.CenterRight => 0.5f,
            GuiAnchor.BottomLeft or GuiAnchor.BottomCenter or GuiAnchor.BottomRight => 1f,
            _ => 0f
        };

        float x = hasLeft
            ? container.x + leftPx - w * pivotX
            : hasRight
                ? container.x + container.width - rightPx - w
                : container.x + (container.width - w) * pivotX;

        float y = hasTop
            ? container.y + topPx - h * pivotY
            : hasBottom
                ? container.y + container.height - bottomPx - h
                : container.y + (container.height - h) * pivotY;

        return new Rectangle(x, y, MathF.Max(0f, w), MathF.Max(0f, h));
    }

    private static float ClampMinMax(float value, GuiLength minLen, GuiLength maxLen, float parentSize, float vw, float vh)
    {
        if (minLen.ResolveOptional(parentSize, vw, vh, out float minPx))
            value = MathF.Max(value, minPx);
        if (maxLen.ResolveOptional(parentSize, vw, vh, out float maxPx))
            value = MathF.Min(value, maxPx);
        return MathF.Max(0f, value);
    }
}
