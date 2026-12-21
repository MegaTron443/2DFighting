using System;
using Raylib_cs;
using RaylibGui;

/// <summary>
/// Active gameplay HUD screen hosting CombatHud or the logic-only AI training readout.
/// </summary>
public sealed class PlayingHudScreen : GuiScreen
{
    private readonly GuiContainer _combatRoot;
    private readonly CombatHud _combatHud;
    private readonly GuiContainer _trainingRoot;
    private readonly GuiLabel _trainVram;
    private readonly GuiLabel _trainMatchup;
    private readonly GuiLabel _trainEpisode;
    private readonly GuiLabel _trainHint;
    private readonly GuiProgressBar _trainP1Bar;
    private readonly GuiProgressBar _trainP2Bar;
    private readonly GuiLabel _trainP1Lbl;
    private readonly GuiLabel _trainP2Lbl;
    private bool _isTraining;

    public PlayingHudScreen(GuiContext ctx) : base(GUIEngine.PlayingHudScreenId, zIndex: 0)
    {
        CanFocus = false;
        Root.Style.Display = GuiDisplay.Stack;

        _combatRoot = ctx.Factory.Column().Size(GuiLength.Fill(), GuiLength.Fill());
        _combatHud = new CombatHud(ctx, _combatRoot);

        _trainingRoot = ctx.Factory.Column()
            .Size(GuiLength.Fill(), GuiLength.Fill())
            .Padding(GuiEdges.Symmetric(42f, 64f))
            .Gap(16f);
        _trainingRoot.IsVisible = false;

        var title = ctx.Factory.Label("AI VS AI TRAINING - LOGIC-ONLY SIMULATION")
            .TextColor(new Color(110, 235, 160, 255))
            .FontSize(GuiLength.Vh(3.5f))
            .Height(GuiLength.Vh(5f));
        _trainVram = ctx.Factory.Label("").TextColor(new Color(160, 175, 195, 255)).FontSize(GuiLength.Vh(1.9f)).Height(GuiLength.Vh(3f));
        _trainMatchup = ctx.Factory.Label("").TextColor(Color.WHITE).FontSize(GuiLength.Vh(2.3f)).Height(GuiLength.Vh(3.5f));

        var barRow = ctx.Factory.Row().Gap(36f).Height(GuiLength.Vh(7.5f));
        var p1Col = ctx.Factory.Column().Width(GuiLength.Fill()).Gap(4f);
        _trainP1Lbl = ctx.Factory.Label("").TextColor(Color.LIGHTGRAY).FontSize(GuiLength.Vh(1.8f)).Height(GuiLength.Vh(2.8f));
        _trainP1Bar = ctx.Factory.ProgressBar(1f).Height(GuiLength.Vh(3.2f)).ShaderPanel(false);
        _trainP1Bar.FillColor = new Color(220, 65, 75, 255);
        p1Col.AddRange(_trainP1Lbl, _trainP1Bar);

        var p2Col = ctx.Factory.Column().Width(GuiLength.Fill()).Gap(4f);
        _trainP2Lbl = ctx.Factory.Label("").TextColor(Color.LIGHTGRAY).FontSize(GuiLength.Vh(1.8f)).Height(GuiLength.Vh(2.8f));
        _trainP2Bar = ctx.Factory.ProgressBar(1f).Height(GuiLength.Vh(3.2f)).ShaderPanel(false);
        _trainP2Bar.FillColor = new Color(65, 145, 235, 255);
        p2Col.AddRange(_trainP2Lbl, _trainP2Bar);
        barRow.AddRange(p1Col, p2Col);

        _trainEpisode = ctx.Factory.Label("").TextColor(new Color(245, 205, 85, 255)).FontSize(GuiLength.Vh(2.3f)).Height(GuiLength.Vh(3.8f));
        _trainHint = ctx.Factory.Label("").TextColor(new Color(185, 195, 210, 255)).FontSize(GuiLength.Vh(1.9f)).Height(GuiLength.Vh(3.5f));

        _trainingRoot.AddRange(title, _trainVram, _trainMatchup, barRow, _trainEpisode, _trainHint);
        AddRange(_combatRoot, _trainingRoot);
    }

    public override void OnUpdate(GuiContext ctx)
    {
        if (ctx.TryGetService(out GameGuiSession session))
        {
            GameData data = session.Data;
            _isTraining = data.Services is { Match.IsTrainingMode: true, OnlineSession.IsActive: false };
            _combatRoot.IsVisible = !_isTraining;
            _trainingRoot.IsVisible = _isTraining;

            if (_isTraining && data.Services != null)
            {
                EngineServices s = data.Services;
                _trainVram.Text = $"Shaders in VRAM: {s.ShaderManager.LoadedShaderCount}  |  Sprite Textures: {CharacterLoader.LoadedTextureCount}  |  Scene/PostFX/VFX/Audio: OFF";
                if (data.Player1 != null && data.Player2 != null)
                {
                    string n1 = data.Player1.CurrentCharacter?.Name ?? data.Player1.Name;
                    string n2 = data.Player2.CurrentCharacter?.Name ?? data.Player2.Name;
                    _trainMatchup.Text = $"ROUND {s.Match.CurrentRound}  |  TIME {(int)MathF.Ceiling(s.Match.RoundTimer):00}s  |  {n1} ({data.Player1.RoundsWon}W) VS {n2} ({data.Player2.RoundsWon}W)";
                    int max1 = Math.Max(1, data.Player1.ActiveMember.MaxHealth);
                    int max2 = Math.Max(1, data.Player2.ActiveMember.MaxHealth);
                    _trainP1Lbl.Text = $"{n1}: {data.Player1.Health}/{max1} HP";
                    _trainP2Lbl.Text = $"{n2}: {data.Player2.Health}/{max2} HP";
                    _trainP1Bar.Value = Math.Clamp(data.Player1.Health / (float)max1, 0f, 1f);
                    _trainP2Bar.Value = Math.Clamp(data.Player2.Health / (float)max2, 0f, 1f);
                }
                _trainEpisode.Text = $"Episodes Learned: {MacroTacticalModel.SharedInstance.EpisodesTrained}";
                _trainHint.Text = $"Press {data.AppConfig.Controls.Pause} to Pause / Return to Menu";
            }
            else
            {
                _combatHud.Sync(data);
            }
        }

        base.OnUpdate(ctx);
    }

    public override void OnDraw(GuiContext ctx)
    {
        base.OnDraw(ctx);
        if (!_isTraining && ctx.TryGetService(out GameGuiSession session))
            _combatHud.DrawRoundPips(ctx, session.Data);
    }
}
