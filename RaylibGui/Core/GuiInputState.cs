using System;
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

/// <summary>
/// Per-frame mouse, wheel, keyboard, focus, and layer-blocking state.
/// Works identically from live Raylib input or injected headless test frames.
/// </summary>
public sealed class GuiInputState
{
    private readonly List<char> _typedChars = new();
    private readonly List<KeyboardKey> _pressedKeys = new();
    private readonly Dictionary<KeyboardKey, float> _heldKeyTimers = new();
    private bool _hasPrevMouse;
    private Vector2 _prevMouse;

    private bool _pointerBlocked;
    private bool _savedClickAvailable;
    private bool _savedWheelAvailable;
    private bool _hoverClaimed;

    public Vector2 MousePosition { get; private set; }
    public Vector2 MouseDelta { get; private set; }
    public bool LeftClickPressed { get; private set; }
    public bool LeftMouseDown { get; private set; }
    public bool LeftMouseReleased { get; private set; }
    public bool RightClickPressed { get; private set; }
    public float MouseWheelDelta { get; private set; }
    public bool IsControlDown { get; private set; }
    public bool IsShiftDown { get; private set; }

    public IReadOnlyList<char> TypedChars => _typedChars;
    public IReadOnlyList<KeyboardKey> PressedKeys => _pressedKeys;

    public bool HasUnconsumedClick { get; private set; }
    public bool HasUnconsumedWheel { get; private set; }
    public bool PointerBlockedForLayer => _pointerBlocked;
    public bool KeyboardConsumed { get; private set; }

    public GuiElement? FocusedElement { get; private set; }
    public GuiElement? HoveredElement { get; private set; }
    public bool IsHoverClaimed => _hoverClaimed;

    /// <summary>Polls live Raylib mouse, wheel, and keyboard input for the current frame.</summary>
    public void BeginFrame(float dt)
    {
        Vector2 pos = Raylib.GetMousePosition();
        bool leftPressed = Raylib.IsMouseButtonPressed(MouseButton.MOUSE_BUTTON_LEFT);
        bool leftDown = Raylib.IsMouseButtonDown(MouseButton.MOUSE_BUTTON_LEFT);
        bool leftReleased = Raylib.IsMouseButtonReleased(MouseButton.MOUSE_BUTTON_LEFT);
        bool rightPressed = Raylib.IsMouseButtonPressed(MouseButton.MOUSE_BUTTON_RIGHT);
        float wheel = Raylib.GetMouseWheelMove();
        bool ctrl = Raylib.IsKeyDown(KeyboardKey.KEY_LEFT_CONTROL) || Raylib.IsKeyDown(KeyboardKey.KEY_RIGHT_CONTROL);
        bool shift = Raylib.IsKeyDown(KeyboardKey.KEY_LEFT_SHIFT) || Raylib.IsKeyDown(KeyboardKey.KEY_RIGHT_SHIFT);

        _typedChars.Clear();
        int cp = Raylib.GetCharPressed();
        while (cp > 0)
        {
            if (cp >= 32 && cp <= 0x10FFFF)
                _typedChars.Add((char)cp);
            cp = Raylib.GetCharPressed();
        }

        _pressedKeys.Clear();
        int k = Raylib.GetKeyPressed();
        while (k > 0)
        {
            _pressedKeys.Add((KeyboardKey)k);
            k = Raylib.GetKeyPressed();
        }

        // Synthesize key-repeat for text navigation/editing keys (compatible with Raylib 4.2).
        UpdateKeyRepeat(KeyboardKey.KEY_BACKSPACE, dt);
        UpdateKeyRepeat(KeyboardKey.KEY_DELETE, dt);
        UpdateKeyRepeat(KeyboardKey.KEY_LEFT, dt);
        UpdateKeyRepeat(KeyboardKey.KEY_RIGHT, dt);

        ApplyFrameState(pos, leftPressed, leftDown, leftReleased, rightPressed, wheel, ctrl, shift);
    }

    /// <summary>Injects synthetic pointer and keyboard state for a frame (useful in headless tests).</summary>
    public void BeginFrame(
        Vector2 mousePos,
        bool leftPressed,
        bool leftDown,
        bool leftReleased,
        float wheel = 0f,
        IEnumerable<char>? typedChars = null,
        IEnumerable<KeyboardKey>? pressedKeys = null,
        bool rightPressed = false,
        bool controlDown = false,
        bool shiftDown = false)
    {
        _typedChars.Clear();
        if (typedChars != null)
        {
            foreach (char c in typedChars)
                _typedChars.Add(c);
        }

        _pressedKeys.Clear();
        if (pressedKeys != null)
        {
            foreach (KeyboardKey key in pressedKeys)
                _pressedKeys.Add(key);
        }

        ApplyFrameState(mousePos, leftPressed, leftDown, leftReleased, rightPressed, wheel, controlDown, shiftDown);
    }

    private void UpdateKeyRepeat(KeyboardKey key, float dt)
    {
        if (!Raylib.IsKeyDown(key))
        {
            _heldKeyTimers.Remove(key);
            return;
        }

        if (Raylib.IsKeyPressed(key))
        {
            _heldKeyTimers[key] = 0.42f;
            return;
        }

        if (!_heldKeyTimers.TryGetValue(key, out float timer))
        {
            _heldKeyTimers[key] = 0.42f;
            return;
        }

        timer -= dt;
        if (timer <= 0f)
        {
            if (!_pressedKeys.Contains(key))
                _pressedKeys.Add(key);
            timer = 0.045f;
        }
        _heldKeyTimers[key] = timer;
    }

    private void ApplyFrameState(
        Vector2 mousePos,
        bool leftPressed,
        bool leftDown,
        bool leftReleased,
        bool rightPressed,
        float wheel,
        bool ctrl,
        bool shift)
    {
        MousePosition = mousePos;
        MouseDelta = _hasPrevMouse ? (mousePos - _prevMouse) : Vector2.Zero;
        _prevMouse = mousePos;
        _hasPrevMouse = true;

        LeftClickPressed = leftPressed;
        LeftMouseDown = leftDown;
        LeftMouseReleased = leftReleased;
        RightClickPressed = rightPressed;
        MouseWheelDelta = wheel;
        IsControlDown = ctrl;
        IsShiftDown = shift;

        HasUnconsumedClick = leftPressed;
        HasUnconsumedWheel = MathF.Abs(wheel) > 0.001f;
        KeyboardConsumed = false;
        _pointerBlocked = false;
        HoveredElement = null;
        _hoverClaimed = false;
    }

    /// <summary>Claims single-winner pointer hover for the first element hit top-to-bottom.</summary>
    public bool TryClaimHover(GuiElement element, bool interactive)
    {
        if (_pointerBlocked || _hoverClaimed)
            return false;

        _hoverClaimed = true;
        if (!interactive)
            return false;

        HoveredElement = element;
        return true;
    }

    /// <summary>Consumes the pending left click if available and unblocked.</summary>
    public bool TryConsumeClick()
    {
        if (!HasUnconsumedClick || _pointerBlocked)
            return false;

        HasUnconsumedClick = false;
        return true;
    }

    /// <summary>Marks the current frame's left click as consumed.</summary>
    public void ConsumeClick() => HasUnconsumedClick = false;

    /// <summary>Consumes the pending mouse wheel delta if available and unblocked.</summary>
    public bool TryConsumeWheel(out float delta)
    {
        if (!HasUnconsumedWheel || _pointerBlocked)
        {
            delta = 0f;
            return false;
        }

        delta = MouseWheelDelta;
        HasUnconsumedWheel = false;
        return true;
    }

    /// <summary>Returns true if the specified key was pressed this frame and not yet consumed.</summary>
    public bool IsKeyPressedThisFrame(KeyboardKey key)
    {
        if (KeyboardConsumed) return false;
        for (int i = 0; i < _pressedKeys.Count; i++)
        {
            if (_pressedKeys[i] == key) return true;
        }
        return false;
    }

    /// <summary>Marks keyboard input as consumed for lower layers this frame.</summary>
    public void ConsumeKeyboard() => KeyboardConsumed = true;

    /// <summary>Transfers keyboard focus to the specified element (or clears focus when null).</summary>
    public void SetFocusedElement(GuiElement? element)
    {
        if (ReferenceEquals(FocusedElement, element))
            return;

        if (FocusedElement != null)
            FocusedElement.SetFocusedInternal(false);

        FocusedElement = element;

        if (FocusedElement != null)
            FocusedElement.SetFocusedInternal(true);
    }

    /// <summary>Blocks pointer events from reaching lower layers until restored.</summary>
    public void BlockPointerForLowerLayers()
    {
        if (_pointerBlocked) return;
        _savedClickAvailable = HasUnconsumedClick;
        _savedWheelAvailable = HasUnconsumedWheel;
        _pointerBlocked = true;
        HasUnconsumedClick = false;
        HasUnconsumedWheel = false;
    }

    /// <summary>Restores pointer availability after finishing lower-layer traversal.</summary>
    public void RestorePointerBlock()
    {
        if (!_pointerBlocked) return;
        _pointerBlocked = false;
        HasUnconsumedClick = _savedClickAvailable;
        HasUnconsumedWheel = _savedWheelAvailable;
    }
}
