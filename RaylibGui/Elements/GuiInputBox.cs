using System;
using System.Numerics;
using Raylib_cs;

namespace RaylibGui;

public enum GuiInputFilter
{
    Any,
    Numeric,
    Decimal,
    Alphanumeric
}

/// <summary>
/// Single-line interactive text input box with caret navigation, character filters, password masking, and submit callback.
/// </summary>
public class GuiInputBox : GuiElement
{
    private string _text = "";
    private int _caretIndex;
    private float _blinkTimer;
    private float _scrollX;

    public string Text
    {
        get => _text;
        set
        {
            string next = value ?? "";
            if (MaxLength > 0 && next.Length > MaxLength)
                next = next[..MaxLength];
            _text = next;
            _caretIndex = Math.Clamp(_caretIndex, 0, _text.Length);
        }
    }

    public string Placeholder { get; set; } = "";
    public int MaxLength { get; set; } = 64;
    public bool IsPassword { get; set; }
    public GuiInputFilter Filter { get; set; } = GuiInputFilter.Any;
    public Action<GuiContext, string>? OnChanged { get; set; }
    public Action<GuiContext, string>? OnSubmit { get; set; }
    public int CaretIndex => _caretIndex;

    /// <summary>Creates a single-line text input box.</summary>
    public GuiInputBox(string placeholder = "", string initialText = "", Action<GuiContext, string>? onChanged = null)
    {
        Placeholder = placeholder ?? "";
        _text = initialText ?? "";
        _caretIndex = _text.Length;
        OnChanged = onChanged;
        CanHover = true;
        Style.DrawBackground = true;
        Style.UseShaderPanel = false;
        Style.BackgroundColor = new Color(12, 16, 26, 240);
        Style.BorderColor = new Color(96, 114, 150, 220);
        Style.SelectedBorderColor = Color.GOLD;
        Style.Padding = GuiEdges.Symmetric(4f, 10f);
        Style.TextAlign = GuiTextAlign.Left;
    }

    /// <summary>Computes default input box dimensions from font size and padding.</summary>
    public override Vector2 MeasureAutoSize(GuiContext ctx, Vector2 available)
    {
        int fontPx = ResolveFontSize(ctx, 11);
        return new Vector2(200f, MathF.Max(32f, fontPx + Style.Padding.Vertical + 12f));
    }

    protected override void UpdateSelf(GuiContext ctx)
    {
        base.UpdateSelf(ctx);

        if (IsEnabled && ctx.Input.LeftClickPressed && !ctx.Input.PointerBlockedForLayer)
        {
            if (IsHovered)
            {
                ctx.Input.TryConsumeClick();
                ctx.Input.SetFocusedElement(this);
                _blinkTimer = 0f;
                int fontPx = ResolveFontSize(ctx, 11);
                PlaceCaretFromMouse(ctx, fontPx);
            }
            else if (IsFocused)
            {
                ctx.Input.SetFocusedElement(null);
            }
        }

        if (!IsFocused || !IsEnabled)
            return;

        _blinkTimer += ctx.DeltaTime;
        bool changed = false;

        var typed = ctx.Input.TypedChars;
        for (int i = 0; i < typed.Count; i++)
        {
            char c = typed[i];
            if (!PassesFilter(c)) continue;
            if (MaxLength > 0 && _text.Length >= MaxLength) break;
            _text = _text.Insert(_caretIndex, c.ToString());
            _caretIndex++;
            _blinkTimer = 0f;
            changed = true;
        }

        if (ctx.Input.IsKeyPressedThisFrame(KeyboardKey.KEY_BACKSPACE) && _caretIndex > 0)
        {
            _text = _text.Remove(_caretIndex - 1, 1);
            _caretIndex--;
            _blinkTimer = 0f;
            changed = true;
        }

        if (ctx.Input.IsKeyPressedThisFrame(KeyboardKey.KEY_DELETE) && _caretIndex < _text.Length)
        {
            _text = _text.Remove(_caretIndex, 1);
            _blinkTimer = 0f;
            changed = true;
        }

        if (ctx.Input.IsKeyPressedThisFrame(KeyboardKey.KEY_LEFT) && _caretIndex > 0)
        {
            _caretIndex--;
            _blinkTimer = 0f;
        }

        if (ctx.Input.IsKeyPressedThisFrame(KeyboardKey.KEY_RIGHT) && _caretIndex < _text.Length)
        {
            _caretIndex++;
            _blinkTimer = 0f;
        }

        if (ctx.Input.IsKeyPressedThisFrame(KeyboardKey.KEY_HOME))
        {
            _caretIndex = 0;
            _blinkTimer = 0f;
        }

        if (ctx.Input.IsKeyPressedThisFrame(KeyboardKey.KEY_END))
        {
            _caretIndex = _text.Length;
            _blinkTimer = 0f;
        }

        if (ctx.Input.IsKeyPressedThisFrame(KeyboardKey.KEY_ENTER))
        {
            ctx.Input.ConsumeKeyboard();
            OnSubmit?.Invoke(ctx, _text);
            return;
        }

        if (ctx.Input.IsKeyPressedThisFrame(KeyboardKey.KEY_ESCAPE))
        {
            ctx.Input.SetFocusedElement(null);
            ctx.Input.ConsumeKeyboard();
            return;
        }

        if (typed.Count > 0 || ctx.Input.PressedKeys.Count > 0)
            ctx.Input.ConsumeKeyboard();

        if (changed)
            OnChanged?.Invoke(ctx, _text);
    }

    private bool PassesFilter(char c) => Filter switch
    {
        GuiInputFilter.Numeric      => char.IsAsciiDigit(c),
        GuiInputFilter.Decimal      => char.IsAsciiDigit(c) || (c == '.' && !_text.Contains('.')) || (c == '-' && _caretIndex == 0 && !_text.Contains('-')),
        GuiInputFilter.Alphanumeric => char.IsAsciiLetterOrDigit(c) || c == '_' || c == '-' || c == ' ',
        _                           => !char.IsControl(c)
    };

    private void PlaceCaretFromMouse(GuiContext ctx, int fontPx)
    {
        float localX = ctx.Input.MousePosition.X - ContentRect.x + _scrollX;
        string display = GetDisplayText();
        int bestIdx = display.Length;
        float bestDist = float.MaxValue;
        for (int i = 0; i <= display.Length; i++)
        {
            float px = ctx.Fonts.MeasureText(display[..i], fontPx);
            float d = MathF.Abs(px - localX);
            if (d < bestDist)
            {
                bestDist = d;
                bestIdx = i;
            }
        }
        _caretIndex = Math.Clamp(bestIdx, 0, _text.Length);
    }

    private string GetDisplayText() => IsPassword ? new string('*', _text.Length) : _text;

    protected override void DrawSelf(GuiContext ctx)
    {
        if (ctx.IsHeadless || !Raylib.IsWindowReady()) return;

        Rectangle r = ResolvedRect;
        Color border = IsFocused ? Style.SelectedBorderColor : (IsHovered ? AccentToColor(Style.AccentColor) : Style.BorderColor);
        Raylib.DrawRectangleRec(r, Style.BackgroundColor);
        Raylib.DrawRectangleLinesEx(r, IsFocused ? 2.2f : MathF.Max(1.2f, Style.BorderThickness), border);

        Rectangle c = ContentRect;
        int fontPx = ResolveFontSize(ctx, 11);
        string display = GetDisplayText();
        float caretOffsetX = ctx.Fonts.MeasureText(display[..Math.Clamp(_caretIndex, 0, display.Length)], fontPx);

        if (caretOffsetX - _scrollX > c.width - 4f)
            _scrollX = caretOffsetX - c.width + 8f;
        else if (caretOffsetX - _scrollX < 0f)
            _scrollX = MathF.Max(0f, caretOffsetX - 8f);

        ctx.Shaders.EndShader();
        Raylib.BeginScissorMode((int)MathF.Floor(c.x), (int)MathF.Floor(c.y), Math.Max(1, (int)MathF.Ceiling(c.width)), Math.Max(1, (int)MathF.Ceiling(c.height)));

        float textY = c.y + (c.height - fontPx) * 0.5f;
        if (display.Length == 0 && !IsFocused && !string.IsNullOrEmpty(Placeholder))
        {
            ctx.Fonts.DrawText(Placeholder, c.x, textY, fontPx, new Color(135, 148, 175, 190));
        }
        else
        {
            ctx.Fonts.DrawText(display, c.x - _scrollX, textY, fontPx, Style.TextColor);
        }

        if (IsFocused && ((int)(_blinkTimer * 2f) % 2 == 0))
        {
            float cx = c.x + caretOffsetX - _scrollX;
            Raylib.DrawRectangle((int)cx, (int)(c.y + 3f), 2, Math.Max(6, (int)(c.height - 6f)), AccentToColor(Style.AccentColor));
        }

        Raylib.EndScissorMode();
    }

    /// <summary>Returns true if the point lies inside this visible input box.</summary>
    public override bool HitTestTree(Vector2 point) =>
        IsVisible && Raylib.CheckCollisionPointRec(point, ResolvedRect);
}
