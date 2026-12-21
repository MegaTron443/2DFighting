using System;
using Raylib_cs;
using RaylibGui;

/// <summary>
/// Interactive 4-room lobby main menu screen built on RaylibGui with world-space buttons and HUD overlays.
/// </summary>
public sealed class MainMenuScreen : GuiScreen
{
    private const float ToastDurationSeconds = 2.6f;

    private readonly GuiContext _ctx;
    private readonly EngineServices _services;
    private readonly LeaderboardOverlay _leaderboard;
    private readonly PaginatedRosterWidget _roster;
    private readonly GuiScrollText _descPanel;
    private readonly GuiContainer _queueBanner;
    private readonly GuiLabel _queueLabel;
    private readonly GuiProgressBar _dummyHpBar;
    private readonly GuiLabel _dummyHpLabel;
    private readonly GuiLabel _roomHintLabel;
    private readonly GuiContainer _gaStatusBadge;
    private readonly GuiLabel _gaStatusLabel;
    private readonly GuiContainer _toastBox;
    private readonly GuiLabel _toastLabel;

    private readonly LobbyActions _actions;
    private readonly LobbyWorldButtons _worldButtons;

    private int _knownCatalogVersion = -1;
    private string _knownDescName = "";
    private string _knownDescHash = "";
    private float _toastTimer;

    public MainMenuScreen(GuiContext ctx, EngineServices services, LeaderboardOverlay leaderboard)
        : base(GUIEngine.MainMenuScreenId, zIndex: 5)
    {
        _ctx = ctx;
        _services = services;
        _leaderboard = leaderboard;
        CanFocus = false;

        _roster = new PaginatedRosterWidget(ctx, services, columns: 6, rows: 1)
            .Absolute(left: GuiLength.Pct(1.5f), top: GuiLength.Pct(1.5f))
            .Size(GuiLength.Pct(58.5f), GuiLength.Pct(17.5f));
        _roster.TryLoadPanelSprite("roster_panel.png");

        _descPanel = ctx.Factory.ScrollText("FIGHTER INFO", "Select a fighter to view archetype and move list.")
            .Absolute(left: GuiLength.Pct(61.5f), top: GuiLength.Pct(1.5f))
            .Size(GuiLength.Pct(37f), GuiLength.Pct(23.5f));
        _descPanel.TitleFontSize = GuiLength.Vh(2.3f);
        _descPanel.Style.FontSize = GuiLength.Vh(1.9f);
        string? descTex = services.ModManager.ResolveFile("Assets", "UI", "desc_panel.png");
        if (descTex != null) _descPanel.BackgroundSprite = ctx.Factory.Sprite(descTex);

        _actions = new LobbyActions(services, leaderboard, ShowToast, RefreshRoster, () => { _knownDescName = ""; _knownDescHash = ""; });
        _worldButtons = new LobbyWorldButtons(ctx, services, _actions, leaderboard, _roster, ShowToast);

        // Queue status banner
        _queueBanner = ctx.Factory.Panel()
            .Absolute(left: GuiLength.Pct(1.5f), top: GuiLength.Pct(20.0f))
            .Size(GuiLength.Pct(58.5f), GuiLength.Pct(5.8f))
            .ShaderPanel(false)
            .Bg(new Color(18, 24, 38, 232))
            .Border(Color.SKYBLUE, 2f)
            .Display(GuiDisplay.Row)
            .Padding(4f, 12f)
            .Gap(8f)
            .Align(GuiAlign.Center)
            .Visible(false);

        _queueLabel = ctx.Factory.Label("").Width(GuiLength.Fill()).FontSize(GuiLength.Vh(2.0f));
        var launchBtn = ctx.Factory.Button("LAUNCH PvP", c =>
        {
            if (c.TryGetService(out GameGuiSession s)) _actions.LaunchQueuedPvp(s, _roster.SelectedFighterId);
        }).Size(GuiLength.Pct(22f), GuiLength.Fill()).FontSize(GuiLength.Vh(1.8f)).Accent(0.25f, 0.90f, 0.50f);
        var cancelBtn = ctx.Factory.Button("CANCEL", _ => _actions.ToggleQueueMode(LobbyActions.QueueMode.None))
            .Size(GuiLength.Pct(17f), GuiLength.Fill()).FontSize(GuiLength.Vh(1.8f)).Accent(0.95f, 0.35f, 0.35f);
        _queueBanner.AddRange(_queueLabel, launchBtn, cancelBtn);

        // Training dummy bottom readout
        _dummyHpBar = ctx.Factory.ProgressBar(1f)
            .Absolute(left: GuiLength.Pct(2f), top: GuiLength.Pct(88.5f))
            .Size(GuiLength.Pct(24f), GuiLength.Pct(3.2f))
            .Visible(false);
        _dummyHpLabel = ctx.Factory.Label("")
            .Absolute(left: GuiLength.Pct(2f), top: GuiLength.Pct(92.2f))
            .Size(GuiLength.Pct(32f), GuiLength.Pct(3f))
            .FontSize(GuiLength.Vh(1.9f))
            .Visible(false);

        _roomHintLabel = ctx.Factory.Label("")
            .Absolute(right: GuiLength.Pct(1.5f), bottom: GuiLength.Pct(2.0f))
            .Size(GuiLength.Pct(62f), GuiLength.Pct(4.0f))
            .TextAlign(GuiTextAlign.Right)
            .TextColor(Color.LIGHTGRAY)
            .FontSize(GuiLength.Vh(1.9f));

        // Background GA badge
        _gaStatusBadge = ctx.Factory.Panel()
            .Absolute(left: GuiLength.Pct(1.5f), bottom: GuiLength.Pct(16.5f))
            .Size(GuiLength.Auto, GuiLength.Px(30f))
            .Padding(4f, 12f)
            .ShaderPanel(false)
            .Bg(new Color(12, 18, 30, 225))
            .Border(new Color(55, 255, 165, 225), 1.5f)
            .Visible(false);
        _gaStatusLabel = ctx.Factory.Label("").TextColor(new Color(55, 255, 165, 255)).FontSize(GuiLength.Vh(1.75f));
        _gaStatusBadge.AddChild(_gaStatusLabel);

        // Floating toast popup
        _toastBox = ctx.Factory.Panel()
            .Absolute(left: GuiLength.Pct(50f), top: GuiLength.Pct(27f))
            .Anchor(GuiAnchor.TopCenter)
            .Size(GuiLength.Auto, GuiLength.Px(42f))
            .Padding(8f, 20f)
            .ShaderPanel(false)
            .Bg(new Color(16, 20, 32, 238))
            .Border(Color.GOLD, 1.8f)
            .Justify(GuiJustify.Center)
            .Align(GuiAlign.Center)
            .Visible(false);
        _toastLabel = ctx.Factory.Label("").TextColor(Color.GOLD).TextAlign(GuiTextAlign.Center).FontSize(GuiLength.Vh(2.4f));
        _toastBox.AddChild(_toastLabel);

        AddRange(_roster, _descPanel, _queueBanner, _dummyHpBar, _dummyHpLabel, _roomHintLabel, _gaStatusBadge, _toastBox);
    }

    private void ShowToast(string msg)
    {
        _toastLabel.Text = msg;
        _toastTimer = ToastDurationSeconds;
        _toastBox.IsVisible = true;
    }

    private void RefreshRoster(GameData data)
    {
        EngineServices services = data.Services ?? _services;
        _roster.SetFighters(services.FilteredFighters, OnSelectLobbyFighter, services.SelectedLobbyFighterId);
        _knownCatalogVersion = _services.ModManager.CatalogVersion;
    }

    private void OnSelectLobbyFighter(string fighterId, GameGuiSession session)
    {
        EngineServices services = session.Data.Services ?? _services;
        services.SelectedLobbyFighterId = fighterId;

        if (session.Data.Player1 is { } p1)
        {
            p1.ChangeCharacter(session.Data.LuaEngine.CreateCharacter(fighterId, slot: 0));
            services.PruneUnusedCharacterSpriteSheets();
            session.Data.SoundHandler?.ReloadCharacterBanks(p1, session.Data.Player2);
            _services.VFXManager.SpawnPreset(VFXPreset.Shockwave, p1.Position, p1.FacingRight);
        }
        _knownDescName = "";
        _knownDescHash = "";
    }

    public override void OnUpdate(GuiContext ctx)
    {
        if (!ctx.TryGetService(out GameGuiSession session))
            return;

        if (_toastTimer > 0f)
        {
            _toastTimer = MathF.Max(0f, _toastTimer - ctx.DeltaTime);
            _toastBox.IsVisible = _toastTimer > 0f;
        }

        if (_knownCatalogVersion != _services.ModManager.CatalogVersion)
            RefreshRoster(session.Data);

        bool gaRunning = _services.GeneticBalanceTrainer.IsRunning;
        int gaVer = _services.GeneticBalanceTrainer.CompletedVersion;
        if (gaVer != _actions.KnownGaVersion)
        {
            _actions.KnownGaVersion = gaVer;
            if (!gaRunning && _actions.WasGaRunning)
            {
                if (BalanceOverrideStore.IsEnabled)
                    _actions.RefreshActiveCharactersForBalance(session.Data);
                string status = _services.GeneticBalanceTrainer.StatusMessage;
                ShowToast(string.IsNullOrEmpty(status) ? "GA AUTO-BALANCE FINISHED" : status);
            }
        }
        _actions.WasGaRunning = gaRunning;

        SyncHudWidgets(session.Data);
        _worldButtons.SyncLabels(session.Data);

        base.OnUpdate(ctx);

        bool hudCaptured = _leaderboard.IsOpen ||
                           ctx.Input.PointerBlockedForLayer ||
                           _roster.HitTestTree(ctx.Input.MousePosition) ||
                           _descPanel.HitTestTree(ctx.Input.MousePosition) ||
                           (_queueBanner.IsVisible && _queueBanner.HitTestTree(ctx.Input.MousePosition));

        _worldButtons.UpdateAll(session, blockMouseInput: hudCaptured);
    }

    private void SyncHudWidgets(GameData data)
    {
        if (data.Player1?.CurrentCharacter is { } c)
        {
            if (!string.Equals(_knownDescName, c.Name, StringComparison.Ordinal) ||
                !string.Equals(_knownDescHash, c.ScriptHash, StringComparison.Ordinal))
            {
                _knownDescName = c.Name;
                _knownDescHash = c.ScriptHash;
                _descPanel.Title = c.Name.ToUpperInvariant();
                _descPanel.Text = c.Description;
            }
        }

        bool queued = _actions.ActiveQueueMode != LobbyActions.QueueMode.None;
        _queueBanner.IsVisible = queued;
        if (queued)
        {
            Color col = _actions.ActiveQueueMode == LobbyActions.QueueMode.Queue1v1 ? Color.SKYBLUE : new Color(180, 115, 255, 255);
            _queueBanner.Style.BorderColor = col;
            _queueLabel.Style.TextColor = col;
            _queueLabel.Text = (_services.SteamWrapper.SteamManager.IsInitialized && !string.IsNullOrEmpty(_services.SteamWrapper.LobbyManager.StatusText))
                ? _services.SteamWrapper.LobbyManager.StatusText
                : (_actions.ActiveQueueMode == LobbyActions.QueueMode.Queue1v1 ? "QUEUE ACTIVE: 1v1 PvP — KEEP SPARRING!" : "QUEUE ACTIVE: 2v2 MODE — KEEP SPARRING!");
        }

        bool inLab = _services.CameraManager.CurrentLobbyRoom == LobbyRoom.BottomTraining && data.Player2 != null;
        _dummyHpBar.IsVisible = inLab;
        _dummyHpLabel.IsVisible = inLab;
        if (inLab && data.Player2 != null)
        {
            _dummyHpBar.Value = Math.Clamp(data.Player2.Health / (float)Player.MAX_HEALTH, 0f, 1f);
            _dummyHpBar.FillColor = data.Player2.IsPassiveDummy ? new Color(255, 195, 50, 255) : new Color(230, 65, 65, 255);
            int combo = data.Player1?.ComboCount ?? 0;
            _dummyHpLabel.Text = combo > 1 ? $"DUMMY HP: {data.Player2.Health}/{Player.MAX_HEALTH}   |   {combo} HIT COMBO!" : $"DUMMY HP: {data.Player2.Health}/{Player.MAX_HEALTH}";
        }

        _roomHintLabel.Text = _services.CameraManager.CurrentLobbyRoom switch
        {
            LobbyRoom.LeftOffline    => "OFFLINE MODES: ATTACK OR CLICK   |   WALK RIGHT FOR ONLINE HUB",
            LobbyRoom.RightDev       => "DEV ALCOVE: JUMP PLATFORMS TO HIT TOOLS   |   WALK LEFT FOR ONLINE HUB",
            LobbyRoom.BottomTraining => "TRAINING LAB: CLICK TOP WALL TO CONFIGURE DUMMY   |   ATTACK TO TEST",
            _                        => "WALK LEFT: OFFLINE   |   WALK RIGHT: DEV   |   CENTER HATCH + CROUCH: TRAINING LAB"
        };

        bool showGaBadge = _services.GeneticBalanceTrainer.IsRunning &&
                           _services.CameraManager.CurrentLobbyRoom != LobbyRoom.RightDev &&
                           !string.IsNullOrEmpty(_services.GeneticBalanceTrainer.StatusMessage);
        _gaStatusBadge.IsVisible = showGaBadge;
        if (showGaBadge) _gaStatusLabel.Text = _services.GeneticBalanceTrainer.StatusMessage;
    }

    public void DrawWorld(GameData data)
    {
        LobbyWorldDecor.Draw(_ctx, _services, data);
        _worldButtons.DrawAll();
        LobbyWorldDecor.DrawFighterTags(_ctx, data);
    }

    public override void Dispose()
    {
        _worldButtons.Dispose();
        base.Dispose();
    }
}
