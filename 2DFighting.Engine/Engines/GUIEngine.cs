using System;
using RaylibGui;

/// <summary>
/// Engine-level facade owning the standalone RaylibGui GuiContext and all registered game screens/overlays.
/// </summary>
public class GUIEngine : IDisposable
{
    public const string MainMenuScreenId = "main_menu";
    public const string CharacterSelectScreenId = "char_select";
    public const string SettingsScreenId = "settings";
    public const string PlayingHudScreenId = "playing_hud";
    public const string PauseScreenId = "pause";
    public const string GameOverScreenId = "game_over";
    public const string LeaderboardScreenId = "leaderboard";
    public const string KeybindModalId = "keybind_rebind";

    private readonly EngineServices _services;
    private readonly GameGuiSession _session;
    private MainMenuScreen? _mainMenuScreen;
    private State _lastSyncedState = (State)(-1);
    private bool _initialized;

    public GuiContext Context { get; }
    public string[] RosterIds => _services.AvailableFighters;

    public GUIEngine(EngineServices services)
    {
        _services = services;
        _session = new GameGuiSession(services);
        Context = new GuiContext(new ModManagerGuiAssetResolver(services.ModManager), GuiTheme.DarkDefault(), isHeadless: false);
        Context.SetService(_session);
    }

    public void Initialize()
    {
        DisposeScreensOnly();
        Context.Initialize();
        Context.OnClickSound = () => _services.Sound?.PlayEx(null, "ui_click", "sfx_world", pitch: 1.00f, volumeMult: 0.55f);

        var rebindModal = new KeybindRebindModal(Context);
        var leaderboard = new LeaderboardOverlay(Context, _services);
        var mainMenu = new MainMenuScreen(Context, _services, leaderboard);
        _mainMenuScreen = mainMenu;
        var charSelect = new CharacterSelectScreen(Context, _services);
        var settings = new SettingsScreen(Context, rebindModal);
        var playingHud = new PlayingHudScreen(Context);
        var pauseOverlay = new PauseOverlay(Context);
        var gameOver = new GameOverScreen(Context);

        Context.Screens.Register(mainMenu);
        Context.Screens.Register(leaderboard);
        Context.Screens.Register(charSelect);
        Context.Screens.Register(settings);
        Context.Screens.Register(rebindModal);
        Context.Screens.Register(playingHud);
        Context.Screens.Register(pauseOverlay);
        Context.Screens.Register(gameOver);

        _lastSyncedState = (State)(-1);
        _initialized = true;
        SyncVisibleScreens(GameState.CurrentState);
    }

    public void BeginFrame() => Context.BeginFrame();

    public void Update(ref Player? p1, ref Player? p2, GameData data)
    {
        if (!_initialized) return;

        Player? currentP1 = p1;
        Player? currentP2 = p2;
        _session.Update(data, newP1 => currentP1 = newP1, newP2 => currentP2 = newP2);

        SyncVisibleScreens(GameState.CurrentState);
        Context.Update();
        SyncVisibleScreens(GameState.CurrentState);

        p1 = currentP1;
        p2 = currentP2;
    }

    public void DrawWorld(GameData data)
    {
        if (!_initialized) return;
        _session.Update(data, _ => { }, _ => { });
        if (GameState.CurrentState == State.MainMenu)
            _mainMenuScreen?.DrawWorld(data);
    }

    public void Draw(GameData data)
    {
        if (!_initialized) return;
        _session.Update(data, _ => { }, _ => { });
        Context.Draw();
    }

    private void SyncVisibleScreens(State state)
    {
        if (state == _lastSyncedState) return;
        _lastSyncedState = state;

        SetScreenVisible(MainMenuScreenId, state == State.MainMenu);
        SetScreenVisible(CharacterSelectScreenId, state == State.ChoiceMenu);
        SetScreenVisible(SettingsScreenId, state == State.Settings);
        SetScreenVisible(PlayingHudScreenId, state == State.Playing || state == State.Paused);
        SetScreenVisible(PauseScreenId, state == State.Paused);
        SetScreenVisible(GameOverScreenId, state == State.GameOver);

        if (state != State.MainMenu)
            Context.Screens.Hide(LeaderboardScreenId, Context);

        if (state != State.Settings)
            Context.Screens.Hide(KeybindModalId, Context);
    }

    private void SetScreenVisible(string id, bool visible)
    {
        if (Context.Screens.TryGet(id, out GuiScreen? screen) && screen != null)
            Context.Screens.SetVisible(screen, visible, Context, focus: visible && screen.CanFocus);
    }

    private void DisposeScreensOnly()
    {
        _mainMenuScreen = null;
        Context.Screens.Dispose();
        _initialized = false;
    }

    public void Dispose()
    {
        DisposeScreensOnly();
        Context.Dispose();
    }
}
