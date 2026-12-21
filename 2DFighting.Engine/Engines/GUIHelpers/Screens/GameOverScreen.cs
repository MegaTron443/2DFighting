using Raylib_cs;
using RaylibGui;

/// <summary>
/// Game-over summary screen built declaratively on RaylibGui.
/// </summary>
public sealed class GameOverScreen : GuiScreen
{
    private readonly GuiLabel _winnerLabel;

    public GameOverScreen(GuiContext ctx) : base(GUIEngine.GameOverScreenId, zIndex: 20)
    {
        CanFocus = true;
        Root.Style.Display = GuiDisplay.Column;
        Root.Style.JustifyContent = GuiJustify.Center;
        Root.Style.AlignItems = GuiAlign.Center;
        Root.Style.Gap = 18f;

        var title = ctx.Factory.Label("GAME OVER")
            .TextColor(Color.RED)
            .TextAlign(GuiTextAlign.Center)
            .FontSize(GuiLength.Vh(6.0f))
            .Size(GuiLength.Pct(80f), GuiLength.Vh(8f));

        _winnerLabel = ctx.Factory.Label("")
            .TextColor(Color.DARKGREEN)
            .TextAlign(GuiTextAlign.Center)
            .FontSize(GuiLength.Vh(4.0f))
            .Size(GuiLength.Pct(80f), GuiLength.Vh(6f));

        var hint = ctx.Factory.Label("Press Enter or Click Below to Return to Menu")
            .TextColor(Color.DARKGRAY)
            .TextAlign(GuiTextAlign.Center)
            .FontSize(GuiLength.Vh(2.8f))
            .Size(GuiLength.Pct(80f), GuiLength.Vh(4.5f));

        var menuBtn = ctx.Factory.Button("Main Menu", _ => GameState.SetState(State.MainMenu))
            .Size(GuiLength.Vw(25f), GuiLength.Vh(8f))
            .Accent(0.35f, 0.85f, 0.55f);

        AddRange(title, _winnerLabel, hint, menuBtn);
    }

    public override void OnUpdate(GuiContext ctx)
    {
        if (ctx.TryGetService(out GameGuiSession session))
        {
            _winnerLabel.Text = session.Data.Services?.Match.MatchWinnerText ?? PhysicsEngine.MatchWinnerText;
            _winnerLabel.IsVisible = !string.IsNullOrEmpty(_winnerLabel.Text);
        }

        base.OnUpdate(ctx);

        if (ctx.Input.IsKeyPressedThisFrame(KeyboardKey.KEY_ENTER))
            GameState.SetState(State.MainMenu);
    }
}
