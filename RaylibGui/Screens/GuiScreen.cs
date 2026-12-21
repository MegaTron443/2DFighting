using System;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Logical GUI layer / floating window owning a root layout tree, ZIndex, focus state, and modal behavior.
/// Elements are placed cleanly inside via Add(...) / AddRange(...).
/// </summary>
public class GuiScreen : IDisposable
{
    public string Id { get; }
    public int ZIndex { get; set; }
    public long FocusOrder { get; internal set; }

    public bool IsVisible { get; set; } = true;
    public bool IsEnabled { get; set; } = true;
    public bool IsModal { get; set; }
    public bool BlocksInputBehind { get; set; }
    public bool CanFocus { get; set; } = true;
    public bool BringToFrontOnClick { get; set; } = true;
    public bool IsFocused { get; internal set; }
    public bool UseShaderFocus { get; set; } = true;
    public float FocusLerp { get; private set; }

    public bool IsWindow { get; set; }
    public Rectangle WindowRect { get; set; }
    public bool DrawModalBackdrop { get; set; } = true;
    public Color ModalBackdropColor { get; set; } = new(6, 9, 16, 178);

    public GuiContainer Root { get; }

    public Action<GuiContext>? ShowCallback { get; set; }
    public Action<GuiContext>? HideCallback { get; set; }
    public Action<GuiContext>? FocusCallback { get; set; }
    public Action<GuiContext>? BlurCallback { get; set; }
    public Action<GuiContext>? UpdateCallback { get; set; }
    public Action<GuiContext>? DrawCallback { get; set; }

    /// <summary>Creates a new screen layer with the given identifier and Z-order.</summary>
    public GuiScreen(string id, int zIndex = 0)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        ZIndex = zIndex;
        Root = new GuiContainer(GuiDisplay.Column, drawBackground: false)
        {
            Id = $"{id}_root"
        };
        Root.SetOwnerScreenRecursive(this);
    }

    /// <summary>Adds a child element to this screen's root container.</summary>
    public GuiScreen Add(GuiElement element)
    {
        Root.AddChild(element);
        return this;
    }

    /// <summary>Adds multiple child elements to this screen's root container.</summary>
    public GuiScreen AddRange(params GuiElement[] elements)
    {
        for (int i = 0; i < elements.Length; i++)
            Root.AddChild(elements[i]);
        return this;
    }

    /// <summary>Removes and optionally disposes all elements inside this screen.</summary>
    public void Clear(bool dispose = true) => Root.ClearChildren(dispose);

    /// <summary>Searches this screen's element tree for the first matching ID.</summary>
    public GuiElement? FindById(string id) => Root.FindById(id);

    /// <summary>Sets this screen's Z-order priority.</summary>
    public GuiScreen WithZIndex(int zIndex) { ZIndex = zIndex; return this; }
    /// <summary>Configures modal behavior and optional dimmed backdrop rendering.</summary>
    public GuiScreen Modal(bool isModal = true, bool drawBackdrop = true) { IsModal = isModal; BlocksInputBehind = isModal || BlocksInputBehind; DrawModalBackdrop = drawBackdrop; return this; }
    /// <summary>Configures whether this screen accepts focus and rises to front on click.</summary>
    public GuiScreen Focusable(bool canFocus = true, bool bringToFront = true) { CanFocus = canFocus; BringToFrontOnClick = bringToFront; return this; }
    /// <summary>Configures whether pointer events stop on this screen and do not pass behind it.</summary>
    public GuiScreen BlockBehind(bool block = true) { BlocksInputBehind = block; return this; }
    /// <summary>Sets initial screen visibility.</summary>
    public GuiScreen Visible(bool visible) { IsVisible = visible; return this; }
    /// <summary>Configures this screen as a floating window at an explicit pixel rectangle.</summary>
    public GuiScreen AsWindow(Rectangle initialRect) { IsWindow = true; BlocksInputBehind = true; WindowRect = initialRect; return this; }
    /// <summary>Configures this screen as a floating window sized and anchored via CSS-style units.</summary>
    public GuiScreen AsWindow(GuiLength width, GuiLength height, GuiAnchor anchor = GuiAnchor.Center)
    {
        IsWindow = true;
        BlocksInputBehind = true;
        Root.Style.Width = width;
        Root.Style.Height = height;
        Root.Style.Anchor = anchor;
        WindowRect = default;
        return this;
    }

    /// <summary>Computes layout geometry for this screen and its child elements.</summary>
    public virtual void Layout(GuiContext ctx)
    {
        if (IsWindow)
        {
            if (WindowRect.width <= 1f || WindowRect.height <= 1f)
                WindowRect = GuiLayoutEngine.ComputeWindowInitialRect(this, ctx);
            else
                ClampWindowToViewport(ctx.ViewportWidth, ctx.ViewportHeight);

            GuiLayoutEngine.ComputeLayout(Root, WindowRect, ctx);
        }
        else
        {
            GuiLayoutEngine.ComputeLayout(Root, new Rectangle(0f, 0f, ctx.ViewportWidth, ctx.ViewportHeight), ctx);
        }
    }

    /// <summary>Clamps this floating window's rectangle so it stays within viewport bounds.</summary>
    public void ClampWindowToViewport(float viewportW, float viewportH)
    {
        float w = MathF.Min(WindowRect.width, viewportW);
        float h = MathF.Min(WindowRect.height, viewportH);
        float x = Math.Clamp(WindowRect.x, 0f, MathF.Max(0f, viewportW - w));
        float y = Math.Clamp(WindowRect.y, 0f, MathF.Max(0f, viewportH - h));
        WindowRect = new Rectangle(x, y, w, h);
    }

    /// <summary>Returns true if the screen intercepts the specified screen-space point.</summary>
    public virtual bool HitTest(Vector2 point)
    {
        if (!IsVisible || !IsEnabled)
            return false;

        if (IsWindow)
            return Raylib.CheckCollisionPointRec(point, WindowRect);

        if (Root.HitTestTree(point))
            return true;

        return IsModal && BlocksInputBehind;
    }

    /// <summary>Called when the screen becomes visible.</summary>
    public virtual void OnShow(GuiContext ctx) => ShowCallback?.Invoke(ctx);
    /// <summary>Called when the screen is hidden.</summary>
    public virtual void OnHide(GuiContext ctx) => HideCallback?.Invoke(ctx);
    /// <summary>Called when the screen gains focus.</summary>
    public virtual void OnFocus(GuiContext ctx) => FocusCallback?.Invoke(ctx);
    /// <summary>Called when the screen loses focus.</summary>
    public virtual void OnBlur(GuiContext ctx) => BlurCallback?.Invoke(ctx);

    /// <summary>Updates focus animation, callbacks, and child element interactions.</summary>
    public virtual void OnUpdate(GuiContext ctx)
    {
        float targetFocus = (IsFocused && CanFocus) ? 1f : 0f;
        FocusLerp = Math.Clamp(FocusLerp + (targetFocus - FocusLerp) * MathF.Min(1f, ctx.DeltaTime * 14f), 0f, 1f);
        UpdateCallback?.Invoke(ctx);
        Root.Update(ctx);
    }

    /// <summary>Draws the optional modal backdrop, root element tree, and draw callback.</summary>
    public virtual void OnDraw(GuiContext ctx)
    {
        if (IsModal && DrawModalBackdrop && !ctx.IsHeadless && Raylib.IsWindowReady())
        {
            ctx.Shaders.EndShader();
            Raylib.DrawRectangle(0, 0, (int)MathF.Ceiling(ctx.ViewportWidth), (int)MathF.Ceiling(ctx.ViewportHeight), ModalBackdropColor);
        }

        Root.Draw(ctx);
        DrawCallback?.Invoke(ctx);
    }

    /// <summary>Disposes this screen and its child elements.</summary>
    public virtual void Dispose() => Root.Dispose();
}
