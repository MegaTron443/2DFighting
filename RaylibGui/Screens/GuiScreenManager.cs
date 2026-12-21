using System;
using System.Collections.Generic;
using System.Numerics;

namespace RaylibGui;

/// <summary>
/// Manages GUI screens/windows ordered by (IsModal, ZIndex, FocusOrder) with click-to-focus and modal blocking.
/// </summary>
public sealed class GuiScreenManager : IDisposable
{
    private readonly List<GuiScreen> _screens = new();
    private readonly Dictionary<string, GuiScreen> _byId = new(StringComparer.OrdinalIgnoreCase);
    private long _focusSequence;

    public IReadOnlyList<GuiScreen> Screens => _screens;
    public GuiScreen? FocusedScreen { get; private set; }

    /// <summary>Registers a screen with the manager, replacing any existing screen with the same ID.</summary>
    public GuiScreen Register(GuiScreen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        if (_byId.TryGetValue(screen.Id, out GuiScreen? existing))
        {
            if (ReferenceEquals(existing, screen))
                return screen;
            Unregister(existing.Id, dispose: true);
        }

        _screens.Add(screen);
        _byId[screen.Id] = screen;
        if (screen.FocusOrder == 0)
            screen.FocusOrder = ++_focusSequence;
        return screen;
    }

    /// <summary>Unregisters a screen by ID and restores focus to the topmost remaining screen if needed.</summary>
    public bool Unregister(string id, bool dispose = true)
    {
        if (!_byId.TryGetValue(id, out GuiScreen? screen))
            return false;

        _byId.Remove(id);
        _screens.Remove(screen);
        if (ReferenceEquals(FocusedScreen, screen))
        {
            screen.IsFocused = false;
            FocusedScreen = null;
            FocusTopmostVisible(null);
        }
        if (dispose) screen.Dispose();
        return true;
    }

    /// <summary>Retrieves a registered screen by ID or throws if missing.</summary>
    public GuiScreen Get(string id)
    {
        if (_byId.TryGetValue(id, out GuiScreen? screen))
            return screen;
        throw new KeyNotFoundException($"GuiScreen '{id}' is not registered.");
    }

    /// <summary>Attempts to retrieve a registered screen by ID.</summary>
    public bool TryGet(string id, out GuiScreen? screen) => _byId.TryGetValue(id, out screen);

    /// <summary>Shows a registered screen by ID and optionally focuses it.</summary>
    public void Show(string id, GuiContext? ctx = null, bool focus = true)
    {
        if (_byId.TryGetValue(id, out GuiScreen? screen))
            SetVisible(screen, true, ctx, focus);
    }

    /// <summary>Hides a registered screen by ID.</summary>
    public void Hide(string id, GuiContext? ctx = null)
    {
        if (_byId.TryGetValue(id, out GuiScreen? screen))
            SetVisible(screen, false, ctx, focus: false);
    }

    /// <summary>Toggles visibility of a registered screen by ID.</summary>
    public void Toggle(string id, GuiContext? ctx = null)
    {
        if (_byId.TryGetValue(id, out GuiScreen? screen))
            SetVisible(screen, !screen.IsVisible, ctx, focus: !screen.IsVisible);
    }

    /// <summary>Sets a screen's visibility, firing lifecycle hooks and transferring focus when hiding.</summary>
    public void SetVisible(GuiScreen screen, bool visible, GuiContext? ctx = null, bool focus = true)
    {
        if (screen.IsVisible == visible)
        {
            if (visible && focus && screen.CanFocus)
                Focus(screen, ctx);
            return;
        }

        screen.IsVisible = visible;
        if (visible)
        {
            if (ctx != null) screen.OnShow(ctx);
            if (focus && screen.CanFocus)
                Focus(screen, ctx);
        }
        else
        {
            if (ctx?.Input.FocusedElement?.OwnerScreen == screen)
                ctx.Input.SetFocusedElement(null);

            if (ReferenceEquals(FocusedScreen, screen))
            {
                screen.IsFocused = false;
                if (ctx != null) screen.OnBlur(ctx);
                FocusedScreen = null;
                FocusTopmostVisible(ctx);
            }
            if (ctx != null) screen.OnHide(ctx);
        }
    }

    /// <summary>Focuses a screen, blurs the previously focused screen, and raises it among siblings.</summary>
    public void Focus(GuiScreen screen, GuiContext? ctx = null)
    {
        if (!screen.CanFocus) return;

        bool wasFocused = ReferenceEquals(FocusedScreen, screen);
        if (!wasFocused && FocusedScreen != null)
        {
            if (ctx?.Input.FocusedElement?.OwnerScreen == FocusedScreen)
                ctx.Input.SetFocusedElement(null);

            FocusedScreen.IsFocused = false;
            if (ctx != null) FocusedScreen.OnBlur(ctx);
        }

        FocusedScreen = screen;
        screen.IsFocused = true;
        screen.FocusOrder = ++_focusSequence;

        if (screen.BringToFrontOnClick && !screen.IsModal)
            RaiseToSiblingTop(screen);

        if (!wasFocused && ctx != null)
            screen.OnFocus(ctx);
    }

    /// <summary>Moves a screen to the top of its modal/non-modal Z-order group.</summary>
    public void BringToFront(GuiScreen screen)
    {
        screen.FocusOrder = ++_focusSequence;
        if (!screen.IsModal)
            RaiseToSiblingTop(screen);
    }

    /// <summary>Moves a screen behind other screens in its modal/non-modal group.</summary>
    public void SendToBack(GuiScreen screen)
    {
        int minZ = screen.ZIndex;
        for (int i = 0; i < _screens.Count; i++)
        {
            GuiScreen other = _screens[i];
            if (!ReferenceEquals(other, screen) && other.IsModal == screen.IsModal)
                minZ = Math.Min(minZ, other.ZIndex);
        }
        screen.ZIndex = minZ - 1;
        screen.FocusOrder = 0;
    }

    /// <summary>Updates a screen's Z-order priority and bumps its focus sequence.</summary>
    public void SetZIndex(GuiScreen screen, int zIndex)
    {
        screen.ZIndex = zIndex;
        screen.FocusOrder = ++_focusSequence;
    }

    private void RaiseToSiblingTop(GuiScreen screen)
    {
        int maxOtherZ = screen.ZIndex;
        for (int i = 0; i < _screens.Count; i++)
        {
            GuiScreen other = _screens[i];
            if (!ReferenceEquals(other, screen) && !other.IsModal && other.CanFocus && other.BringToFrontOnClick)
                maxOtherZ = Math.Max(maxOtherZ, other.ZIndex);
        }
        if (screen.ZIndex < maxOtherZ)
            screen.ZIndex = maxOtherZ;
    }

    private void FocusTopmostVisible(GuiContext? ctx)
    {
        List<GuiScreen> sortedDesc = GetSortedScreens(descending: true);
        for (int i = 0; i < sortedDesc.Count; i++)
        {
            GuiScreen candidate = sortedDesc[i];
            if (candidate.IsVisible && candidate.IsEnabled && candidate.CanFocus)
            {
                Focus(candidate, ctx);
                return;
            }
        }
    }

    /// <summary>Returns all registered screens sorted by (IsModal, ZIndex, FocusOrder).</summary>
    public List<GuiScreen> GetSortedScreens(bool descending = false)
    {
        var copy = new List<GuiScreen>(_screens);
        copy.Sort((a, b) =>
        {
            int modalCmp = (a.IsModal ? 1 : 0).CompareTo(b.IsModal ? 1 : 0);
            if (modalCmp != 0) return descending ? -modalCmp : modalCmp;

            int zCmp = a.ZIndex.CompareTo(b.ZIndex);
            if (zCmp != 0) return descending ? -zCmp : zCmp;

            int fCmp = a.FocusOrder.CompareTo(b.FocusOrder);
            return descending ? -fCmp : fCmp;
        });
        return copy;
    }

    /// <summary>Runs layout, click-to-focus routing, and top-to-bottom updates across visible screens.</summary>
    public void Update(GuiContext ctx)
    {
        List<GuiScreen> sortedAsc = GetSortedScreens(descending: false);
        for (int i = 0; i < sortedAsc.Count; i++)
        {
            if (sortedAsc[i].IsVisible)
                sortedAsc[i].Layout(ctx);
        }

        // Click-to-focus pass (top-to-bottom) BEFORE dispatching widget updates so the first click both focuses and interacts.
        if (ctx.Input.LeftClickPressed)
        {
            Vector2 mouse = ctx.Input.MousePosition;
            for (int i = sortedAsc.Count - 1; i >= 0; i--)
            {
                GuiScreen s = sortedAsc[i];
                if (!s.IsVisible || !s.IsEnabled) continue;
                if (s.HitTest(mouse))
                {
                    if (s.CanFocus)
                        Focus(s, ctx);
                    break;
                }
                if (s.IsModal)
                    break;
            }
        }

        // Re-sort after potential focus change, then update top-to-bottom with modal/behind-pointer blocking.
        List<GuiScreen> sortedDesc = GetSortedScreens(descending: true);
        bool blockedForLower = false;
        Vector2 mousePos = ctx.Input.MousePosition;

        for (int i = 0; i < sortedDesc.Count; i++)
        {
            GuiScreen s = sortedDesc[i];
            if (!s.IsVisible || !s.IsEnabled) continue;

            if (blockedForLower)
                ctx.Input.BlockPointerForLowerLayers();

            s.OnUpdate(ctx);

            if (!blockedForLower)
            {
                if (s.IsModal)
                {
                    blockedForLower = true;
                    ctx.Input.ConsumeKeyboard();
                    ctx.Input.BlockPointerForLowerLayers();
                }
                else if (s.BlocksInputBehind && s.HitTest(mousePos))
                {
                    blockedForLower = true;
                    ctx.Input.BlockPointerForLowerLayers();
                }
            }
        }

        if (blockedForLower)
            ctx.Input.RestorePointerBlock();
    }

    /// <summary>Draws all visible screens back-to-front and flushes any active GUI shader.</summary>
    public void Draw(GuiContext ctx)
    {
        List<GuiScreen> sortedAsc = GetSortedScreens(descending: false);
        for (int i = 0; i < sortedAsc.Count; i++)
        {
            if (sortedAsc[i].IsVisible)
                sortedAsc[i].OnDraw(ctx);
        }
        ctx.Shaders.EndShader();
    }

    /// <summary>Disposes all registered screens and clears manager state.</summary>
    public void Dispose()
    {
        for (int i = 0; i < _screens.Count; i++)
            _screens[i].Dispose();

        _screens.Clear();
        _byId.Clear();
        FocusedScreen = null;
    }
}
