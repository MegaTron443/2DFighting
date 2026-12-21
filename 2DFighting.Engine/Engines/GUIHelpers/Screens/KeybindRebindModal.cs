using System;
using Raylib_cs;
using RaylibGui;

/// <summary>
/// High-Z modal screen capturing the next pressed key for settings rebinding.
/// </summary>
public sealed class KeybindRebindModal : GuiScreen
{
    private readonly GuiContext _ctx;
    private readonly GuiLabel _promptLabel;
    private Action<KeyboardKey>? _pendingSetter;
    private Action? _onCompleted;
    private bool _skipFirstFrame;

    public bool IsWaiting => _pendingSetter != null;

    public KeybindRebindModal(GuiContext ctx) : base(GUIEngine.KeybindModalId, zIndex: 200)
    {
        _ctx = ctx;
        IsModal = true;
        BlocksInputBehind = true;
        DrawModalBackdrop = true;
        ModalBackdropColor = new Color(0, 0, 0, 185);
        IsVisible = false;
        CanFocus = true;

        AsWindow(GuiLength.Vw(54f), GuiLength.Vh(24f), GuiAnchor.Center);
        UseShaderFocus = true;
        Root.Style.Display = GuiDisplay.Column;
        Root.Style.DrawBackground = true;
        Root.Style.UseShaderPanel = true;
        Root.Style.BackgroundColor = new Color(24, 28, 40, 250);
        Root.Style.BorderColor = Color.GOLD;
        Root.Style.AccentColor = GuiElement.ColorToAccent(Color.GOLD);
        Root.Style.BorderThickness = 2.5f;
        Root.Style.JustifyContent = GuiJustify.Center;
        Root.Style.AlignItems = GuiAlign.Center;
        Root.Style.Padding = GuiEdges.All(20f);
        Root.Style.Gap = 12f;

        _promptLabel = ctx.Factory.Label("PRESS ANY KEY")
            .TextColor(Color.GOLD)
            .TextAlign(GuiTextAlign.Center)
            .FontSize(GuiLength.Vh(2.8f))
            .Size(GuiLength.Pct(95f), GuiLength.Vh(5f));

        var cancelLabel = ctx.Factory.Label("(Press ESC to cancel)")
            .TextColor(Color.LIGHTGRAY)
            .TextAlign(GuiTextAlign.Center)
            .FontSize(GuiLength.Vh(2.1f))
            .Size(GuiLength.Pct(95f), GuiLength.Vh(4f));

        AddRange(_promptLabel, cancelLabel);
    }

    public void BeginRebind(string label, Action<KeyboardKey> setter, Action? onCompleted = null)
    {
        _pendingSetter = setter;
        _onCompleted = onCompleted;
        _promptLabel.Text = $"PRESS ANY KEY FOR [{label.ToUpperInvariant()}]";
        _skipFirstFrame = true;
        _ctx.Screens.SetVisible(this, true, _ctx, focus: true);
    }

    public void Cancel()
    {
        _pendingSetter = null;
        _onCompleted = null;
        _ctx.Screens.SetVisible(this, false, _ctx, focus: false);
    }

    public override void OnUpdate(GuiContext ctx)
    {
        ctx.Input.ConsumeClick();

        if (_pendingSetter == null)
        {
            Cancel();
            return;
        }

        if (_skipFirstFrame)
        {
            _skipFirstFrame = false;
            return;
        }

        if (ctx.Input.IsKeyPressedThisFrame(KeyboardKey.KEY_ESCAPE))
        {
            ctx.Input.ConsumeKeyboard();
            Cancel();
            return;
        }

        if (ctx.Input.PressedKeys.Count > 0)
        {
            KeyboardKey captured = ctx.Input.PressedKeys[0];
            ctx.Input.ConsumeKeyboard();
            Action<KeyboardKey> setter = _pendingSetter;
            Action? done = _onCompleted;
            Cancel();
            setter(captured);
            done?.Invoke();
        }
    }
}
