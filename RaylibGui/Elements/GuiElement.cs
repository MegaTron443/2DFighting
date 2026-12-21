using System;
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Base class for all RaylibGui elements. Supports CSS-style fluent configuration and hierarchical trees.
/// </summary>
public abstract class GuiElement : IDisposable
{
    private readonly List<GuiElement> _children = new();

    public string Id { get; set; } = "";
    public object? Tag { get; set; }
    public GuiStyle Style { get; set; } = new();
    public GuiElement? Parent { get; private set; }
    public GuiScreen? OwnerScreen { get; internal set; }
    public IReadOnlyList<GuiElement> Children => _children;

    public bool IsVisible { get; set; } = true;
    public bool IsEnabled { get; set; } = true;
    public bool CanHover { get; set; }
    public bool IsHovered { get; protected set; }
    public bool IsPressed { get; protected set; }
    public bool IsSelected { get; set; }
    public bool IsFocused { get; private set; }
    public float HoverLerp { get; protected set; }
    public virtual bool CapturesPointer => IsVisible && (IsHovered || IsPressed);

    public Rectangle ResolvedRect { get; private set; }
    public Rectangle ContentRect { get; private set; }
    public GuiMaterial? Material { get; set; }
    public GuiSprite? BackgroundSprite { get; set; }

    internal void SetResolvedRectInternal(Rectangle rect) => ResolvedRect = rect;
    internal void SetContentRectInternal(Rectangle rect) => ContentRect = rect;
    internal void SetFocusedInternal(bool focused) => IsFocused = focused;

    internal void SetOwnerScreenRecursive(GuiScreen? screen)
    {
        OwnerScreen = screen;
        for (int i = 0; i < _children.Count; i++)
            _children[i].SetOwnerScreenRecursive(screen);
    }

    /// <summary>Attaches a child element, removing it from any previous parent.</summary>
    public void AddChild(GuiElement child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (child.Parent != null)
            child.Parent.RemoveChild(child);

        child.Parent = this;
        child.SetOwnerScreenRecursive(OwnerScreen);
        _children.Add(child);
    }

    /// <summary>Detaches a child element if present.</summary>
    public bool RemoveChild(GuiElement child)
    {
        if (!_children.Remove(child))
            return false;

        child.Parent = null;
        child.SetOwnerScreenRecursive(null);
        return true;
    }

    /// <summary>Removes and optionally disposes all child elements.</summary>
    public void ClearChildren(bool dispose = true)
    {
        if (dispose)
        {
            for (int i = 0; i < _children.Count; i++)
                _children[i].Dispose();
        }
        for (int i = 0; i < _children.Count; i++)
        {
            _children[i].Parent = null;
            _children[i].SetOwnerScreenRecursive(null);
        }
        _children.Clear();
    }

    /// <summary>Recursively searches this subtree for the first element with the given ID.</summary>
    public GuiElement? FindById(string id)
    {
        if (string.Equals(Id, id, StringComparison.Ordinal))
            return this;

        for (int i = 0; i < _children.Count; i++)
        {
            GuiElement? found = _children[i].FindById(id);
            if (found != null) return found;
        }
        return null;
    }

    /// <summary>Returns the preferred intrinsic size when Width or Height is Auto.</summary>
    public virtual Vector2 MeasureAutoSize(GuiContext ctx, Vector2 available) => new(120f, 36f);

    /// <summary>Updates child elements top-to-bottom before updating this element.</summary>
    public virtual void Update(GuiContext ctx)
    {
        if (!IsVisible) return;

        // Update children top-to-bottom (higher ZIndex first) so overlays consume pointer input first.
        if (_children.Count > 0)
        {
            List<GuiElement> ordered = GetChildrenSortedByZ(descending: true);
            for (int i = 0; i < ordered.Count; i++)
            {
                if (ordered[i].IsVisible)
                    ordered[i].Update(ctx);
            }
        }

        UpdateSelf(ctx);
    }

    protected virtual void UpdateSelf(GuiContext ctx)
    {
        if (!IsEnabled)
        {
            IsHovered = false;
            IsPressed = false;
            HoverLerp = 0f;
            return;
        }

        Vector2 mouse = ctx.Input.MousePosition;
        bool inBounds = !ctx.Input.PointerBlockedForLayer && Raylib.CheckCollisionPointRec(mouse, ResolvedRect);
        if (inBounds && CanHover)
        {
            IsHovered = ctx.Input.TryClaimHover(this, interactive: true);
            if (IsHovered) ctx.IsPointerOverUi = true;
        }
        else if (inBounds && Style.DrawBackground)
        {
            IsHovered = false;
            ctx.Input.TryClaimHover(this, interactive: false);
            ctx.IsPointerOverUi = true;
        }
        else
        {
            IsHovered = false;
        }

        float target = IsHovered ? 1f : 0f;
        HoverLerp = Math.Clamp(HoverLerp + (target - HoverLerp) * MathF.Min(1f, ctx.DeltaTime * 14f), 0f, 1f);
    }

    /// <summary>Draws this element and then its visible child elements back-to-front.</summary>
    public virtual void Draw(GuiContext ctx)
    {
        if (!IsVisible) return;
        DrawSelf(ctx);
        DrawChildren(ctx);
    }

    protected virtual void DrawSelf(GuiContext ctx)
    {
        if (!Style.DrawBackground) return;
        float focusAmt = (OwnerScreen != null && ReferenceEquals(this, OwnerScreen.Root) && OwnerScreen.UseShaderFocus && OwnerScreen.CanFocus)
            ? OwnerScreen.FocusLerp
            : (IsFocused ? 1f : 0f);
        DrawStyledBackground(ctx, ResolvedRect, HoverLerp, IsSelected, keepShaderBound: false, focused: focusAmt);
    }

    protected void DrawStyledBackground(GuiContext ctx, Rectangle rect, float hover, bool selected, bool keepShaderBound = false, float focused = 0f)
    {
        Color bg = IsPressed ? Style.ActiveColor : (IsHovered ? Style.HoverColor : Style.BackgroundColor);
        Color border = selected ? Style.SelectedBorderColor : (focused > 0.25f ? Style.SelectedBorderColor : (IsHovered ? AccentToColor(Style.AccentColor) : Style.BorderColor));
        GuiMaterial? mat = Style.UseShaderPanel
            ? (Material ??= new GuiMaterial { ShaderId = GuiBuiltInShaders.PanelShaderId })
            : Material;
        ctx.Sprites.DrawStyledPanel(
            rect,
            mat,
            BackgroundSprite,
            hover,
            selected,
            Style.AccentColor,
            bg,
            border,
            Style.BorderThickness,
            Style.CornerRadius,
            keepShaderBound,
            focused,
            IsPressed,
            Style.UseCustomShaderBg);
    }

    protected virtual void DrawChildren(GuiContext ctx)
    {
        if (_children.Count == 0) return;

        bool clip = Style.Overflow == GuiOverflow.Clip && !ctx.IsHeadless && Raylib.IsWindowReady();
        if (clip)
        {
            ctx.Shaders.EndShader();
            Raylib.BeginScissorMode(
                (int)MathF.Floor(ContentRect.x),
                (int)MathF.Floor(ContentRect.y),
                Math.Max(1, (int)MathF.Ceiling(ContentRect.width)),
                Math.Max(1, (int)MathF.Ceiling(ContentRect.height)));
        }

        List<GuiElement> ordered = GetChildrenSortedByZ(descending: false);
        for (int i = 0; i < ordered.Count; i++)
        {
            if (ordered[i].IsVisible)
                ordered[i].Draw(ctx);
        }

        if (clip)
        {
            ctx.Shaders.EndShader();
            Raylib.EndScissorMode();
        }
    }

    /// <summary>Returns true if the point hits any visible child or this element's drawn background.</summary>
    public virtual bool HitTestTree(Vector2 point)
    {
        if (!IsVisible) return false;
        for (int i = _children.Count - 1; i >= 0; i--)
        {
            if (_children[i].HitTestTree(point))
                return true;
        }
        return Style.DrawBackground && Raylib.CheckCollisionPointRec(point, ResolvedRect);
    }

    protected List<GuiElement> GetChildrenSortedByZ(bool descending)
    {
        var copy = new List<GuiElement>(_children.Count);
        if (descending)
        {
            // Reverse declaration order so later (visually topmost) equal-Z siblings update first.
            for (int i = _children.Count - 1; i >= 0; i--)
                copy.Add(_children[i]);
        }
        else
        {
            copy.AddRange(_children);
        }
        if (copy.Count <= 1) return copy;

        // Stable insertion sort preserves relative order for equal ZIndex.
        for (int i = 1; i < copy.Count; i++)
        {
            GuiElement key = copy[i];
            int keyZ = key.Style.ZIndex;
            int j = i - 1;
            while (j >= 0 && (descending ? copy[j].Style.ZIndex < keyZ : copy[j].Style.ZIndex > keyZ))
            {
                copy[j + 1] = copy[j];
                j--;
            }
            copy[j + 1] = key;
        }
        return copy;
    }

    /// <summary>Resolves this element's FontSize style to pixels with a minimum readability clamp.</summary>
    public int ResolveFontSize(GuiContext ctx, int minPx = 12)
    {
        float raw = Style.FontSize.Resolve(ContentRect.height > 0f ? ContentRect.height : ctx.ViewportHeight, ctx.ViewportWidth, ctx.ViewportHeight, ctx.ViewportHeight * 0.024f);
        return Math.Max(minPx, (int)MathF.Round(raw));
    }

    /// <summary>Converts a normalized RGB accent vector to a Raylib Color.</summary>
    public static Color AccentToColor(Vector3 accent, byte alpha = 255) => new(
        (byte)Math.Clamp(accent.X * 255f, 0f, 255f),
        (byte)Math.Clamp(accent.Y * 255f, 0f, 255f),
        (byte)Math.Clamp(accent.Z * 255f, 0f, 255f),
        alpha);

    /// <summary>Converts a Raylib Color to a normalized RGB accent vector.</summary>
    public static Vector3 ColorToAccent(Color c) => new(c.r / 255f, c.g / 255f, c.b / 255f);

    /// <summary>Disposes this element and all descendants.</summary>
    public virtual void Dispose() => ClearChildren(dispose: true);
}
