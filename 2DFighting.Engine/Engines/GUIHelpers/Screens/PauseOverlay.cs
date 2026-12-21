using Raylib_cs;
using RaylibGui;

/// <summary>
/// Draggable modal pause window layered above the live match HUD.
/// </summary>
public sealed class PauseOverlay : GuiScreen
{
    private readonly GuiLabel _hintLabel;

    public PauseOverlay(GuiContext ctx) : base(GUIEngine.PauseScreenId, zIndex: 100)
    {
        IsModal = true;
        BlocksInputBehind = true;
        DrawModalBackdrop = true;
        ModalBackdropColor = new Color(6, 9, 16, 175);
        CanFocus = true;
        BringToFrontOnClick = true;

        AsWindow(GuiLength.Vw(32f), GuiLength.Vh(42f), GuiAnchor.Center);
        UseShaderFocus = true;
        Root.Style.Display = GuiDisplay.Column;
        Root.Style.DrawBackground = true;
        Root.Style.UseShaderPanel = true;
        Root.Style.BackgroundColor = ctx.Theme.WindowBg;
        Root.Style.BorderColor = ctx.Theme.FocusedBorder;
        Root.Style.AccentColor = ctx.Theme.AccentVec3;
        Root.Style.BorderThickness = 2f;
        Root.Style.Padding = GuiEdges.All(2f);
        Root.Style.Overflow = GuiOverflow.Clip;
        Root.Style.MinWidth = GuiLength.Px(300f);
        Root.Style.MinHeight = GuiLength.Px(260f);

        var header = ctx.Factory.DraggableHeader("GAME PAUSED", _ => GameState.SetState(State.Playing));

        var body = ctx.Factory.Column()
            .Height(GuiLength.Fill())
            .Padding(18f)
            .Gap(12f)
            .Justify(GuiJustify.Center)
            .Align(GuiAlign.Stretch);

        _hintLabel = ctx.Factory.Label("Press = to resume")
            .TextColor(ctx.Theme.MutedText)
            .TextAlign(GuiTextAlign.Center)
            .FontSize(GuiLength.Vh(2.2f))
            .Height(GuiLength.Vh(3.5f));

        var resumeBtn = ctx.Factory.Button("Resume", _ => GameState.SetState(State.Playing))
            .Height(GuiLength.Vh(7f))
            .Accent(0.28f, 0.90f, 0.50f);

        var settingsBtn = ctx.Factory.Button("Settings", _ => GameState.SetState(State.Settings))
            .Height(GuiLength.Vh(7f))
            .Accent(0.45f, 0.78f, 1.0f);

        var quitBtn = ctx.Factory.Button("Quit to Menu", _ => GameState.SetState(State.MainMenu))
            .Height(GuiLength.Vh(7f))
            .Accent(0.95f, 0.35f, 0.38f);

        body.AddRange(_hintLabel, resumeBtn, settingsBtn, quitBtn);
        AddRange(header, body);
    }

    public override void OnUpdate(GuiContext ctx)
    {
        if (ctx.TryGetService(out GameGuiSession session))
        {
            _hintLabel.Text = $"Press {session.Data.AppConfig.Controls.Pause} to resume";
        }
        base.OnUpdate(ctx);
    }
}
