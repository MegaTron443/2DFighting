using System;
using System.Collections.Generic;
using System.Numerics;
using Raylib_cs;

public class MainMenuScreen : IUIScreen
{
    private enum LobbyQueueMode
    {
        None,
        Queue1v1,
        Queue2v2
    }

    private const float ToastDurationSeconds = 2.6f;

    private readonly EngineServices _services;
    private readonly DeterministicRng _menuRng = DeterministicRng.CreateNonDeterministic();
    private readonly List<WorldButton> _worldButtons = new();
    private PaginatedRosterWidget? _roster;
    private Button? _descPanel;
    private Button? _launchQueueButton;
    private Button? _cancelQueueButton;
    private LeaderboardOverlay? _leaderboardOverlay;

    private WorldButton? _modFilterBtn;
    private WorldButton? _queue1v1Btn;
    private WorldButton? _queue2v2Btn;
    private WorldButton? _leaderboardsBtn;
    private WorldButton? _debugHitboxBtn;
    private WorldButton? _dummyModeBtn;
    private WorldButton? _gaRunBtn;
    private WorldButton? _gaToggleBtn;
    private WorldButton? _gaResetBtn;
    private WorldButton? _labDummyBtn;
    private WorldButton? _labBlockBtn;
    private WorldButton? _labAutoHealBtn;

    private LobbyQueueMode _queueMode = LobbyQueueMode.None;
    private int _knownCatalogVersion = -1;
    private int _knownGaVersion = -1;
    private bool _wasGaRunning = false;
    private string _knownDescCharName = "";
    private string _knownDescCharHash = "";
    private string _toastText = "";
    private float _toastTimer = 0f;
    private int _lastDummyHp = -1;
    private int _lastP1Combo = -1;
    private string _cachedDummyInfo = "";

    public MainMenuScreen(EngineServices services)
    {
        _services = services;
    }

    public void Initialize()
    {
        Dispose();
        _worldButtons.Clear();
        _queueMode = LobbyQueueMode.None;
        _knownCatalogVersion = -1;
        _knownGaVersion = _services.GeneticBalanceTrainer.CompletedVersion;
        _wasGaRunning = _services.GeneticBalanceTrainer.IsRunning;
        _knownDescCharName = "";
        _knownDescCharHash = "";
        _toastText = "";
        _toastTimer = 0f;
        _lastDummyHp = -1;
        _lastP1Combo = -1;
        _cachedDummyInfo = "";

        BuildOfflineRoomButtons();
        BuildOnlineCenterButtons();
        BuildDeveloperAlcoveButtons();
        BuildTrainingLabButtons();
        BuildHudWidgets();
    }

    private void BuildOfflineRoomButtons()
    {
        WorldButton settingsBtn = CreateWorldButton(
            "settings", "SETTINGS", "OPTIONS & KEYS",
            LobbyRoom.LeftOffline,
            new Vector2(-0.75f, 0.37f), new Vector2(0.20f, 0.09f),
            new Vector3(0.45f, 0.78f, 1.0f), isToggle: false,
            _ => GameState.SetState(State.Settings));

        WorldButton exitBtn = CreateWorldButton(
            "exit", "EXIT", "QUIT GAME",
            LobbyRoom.LeftOffline,
            new Vector2(-0.25f, 0.37f), new Vector2(0.18f, 0.09f),
            new Vector3(0.95f, 0.32f, 0.36f), isToggle: false,
            _ => GameState.SetState(State.Exit));

        WorldButton local1v1Btn = CreateWorldButton(
            "local_1v1", "LOCAL 1v1", "VERSUS SELECT",
            LobbyRoom.LeftOffline,
            new Vector2(-0.79f, 0.505f), new Vector2(0.20f, 0.095f),
            new Vector3(1.0f, 0.62f, 0.28f), isToggle: false,
            ctx => OnLaunchLocalPvp(ctx, is2v2: false));

        WorldButton local2v2Btn = CreateWorldButton(
            "local_2v2", "LOCAL 2v2", "TAG VERSUS",
            LobbyRoom.LeftOffline,
            new Vector2(-0.50f, 0.505f), new Vector2(0.20f, 0.095f),
            new Vector3(0.95f, 0.48f, 0.72f), isToggle: false,
            ctx => OnLaunchLocalPvp(ctx, is2v2: true));

        WorldButton vsAiBtn = CreateWorldButton(
            "vs_ai", "VS AI", "QUICK START",
            LobbyRoom.LeftOffline,
            new Vector2(-0.21f, 0.505f), new Vector2(0.20f, 0.095f),
            new Vector3(0.25f, 0.90f, 0.48f), isToggle: false,
            OnLaunchVsAi);

        _worldButtons.AddRange(new[]
        {
            settingsBtn, exitBtn,
            local1v1Btn, local2v2Btn, vsAiBtn
        });
    }

    private void BuildOnlineCenterButtons()
    {
        _modFilterBtn = CreateWorldButton(
            "mod_filter", "MOD FILTER", GetFilterLabel(_services.ModManager.ActiveModFilter),
            LobbyRoom.Center,
            new Vector2(0.50f, 0.365f), new Vector2(0.23f, 0.090f),
            new Vector3(1.0f, 0.75f, 0.25f), isToggle: true,
            OnCycleModFilter);

        _leaderboardsBtn = CreateWorldButton(
            "leaderboards", "LEADERBOARDS", "RANKINGS",
            LobbyRoom.Center,
            new Vector2(0.50f, 0.505f), new Vector2(0.23f, 0.095f),
            new Vector3(1.0f, 0.80f, 0.25f), isToggle: true,
            _ =>
            {
                _leaderboardOverlay?.Toggle(_services.ModManager.ActiveModFilter);
                if (_leaderboardOverlay?.IsOpen == true)
                    ShowToast("SEASON 1 LEADERBOARDS");
            });

        _queue1v1Btn = CreateWorldButton(
            "play_1v1", "ONLINE 1v1", "QUEUE 1v1",
            LobbyRoom.Center,
            new Vector2(0.22f, 0.505f), new Vector2(0.21f, 0.095f),
            new Vector3(0.28f, 0.78f, 1.0f), isToggle: true,
            _ => ToggleQueueMode(LobbyQueueMode.Queue1v1));

        _queue2v2Btn = CreateWorldButton(
            "play_2v2", "ONLINE 2v2", "QUEUE 2v2",
            LobbyRoom.Center,
            new Vector2(0.78f, 0.505f), new Vector2(0.21f, 0.095f),
            new Vector3(0.68f, 0.45f, 1.0f), isToggle: true,
            _ => ToggleQueueMode(LobbyQueueMode.Queue2v2));

        _worldButtons.AddRange(new[]
        {
            _modFilterBtn, _leaderboardsBtn, _queue1v1Btn, _queue2v2Btn
        });
    }

    private void BuildDeveloperAlcoveButtons()
    {
        Vector2 devBtnSize = new Vector2(0.195f, 0.088f);

        _debugHitboxBtn = CreateWorldButton(
            "dev_hitboxes", "DEBUG HITBOXES", Character.ShowDebugBoxes ? "ON" : "OFF",
            LobbyRoom.RightDev,
            new Vector2(1.15f, 0.370f), devBtnSize,
            new Vector3(0.0f, 1.0f, 0.95f), isToggle: true,
            _ =>
            {
                Character.ShowDebugBoxes = !Character.ShowDebugBoxes;
                ShowToast($"DEBUG HITBOXES: {(Character.ShowDebugBoxes ? "ON" : "OFF")}");
            });

        _dummyModeBtn = CreateWorldButton(
            "dev_dummy_mode", "DUMMY MODE", "PASSIVE",
            LobbyRoom.RightDev,
            new Vector2(1.383f, 0.370f), devBtnSize,
            new Vector3(0.38f, 1.0f, 0.30f), isToggle: true,
            ToggleDummyMode);

        WorldButton aiTrainBtn = CreateWorldButton(
            "dev_ai_train", "AI VS AI", "TURBO TRAIN",
            LobbyRoom.RightDev,
            new Vector2(1.617f, 0.370f), devBtnSize,
            new Vector3(1.0f, 0.18f, 0.85f), isToggle: false,
            OnLaunchAiTraining);

        _gaRunBtn = CreateWorldButton(
            "dev_ga_run", "GA AUTO-BALANCE", "EVOLVE ROSTER",
            LobbyRoom.RightDev,
            new Vector2(1.85f, 0.370f), devBtnSize,
            new Vector3(0.20f, 1.0f, 0.62f), isToggle: true,
            OnToggleGaRun);

        WorldButton reloadModsBtn = CreateWorldButton(
            "dev_reload_mods", "RELOAD MODS", "HOT REFRESH",
            LobbyRoom.RightDev,
            new Vector2(1.15f, 0.500f), devBtnSize,
            new Vector3(1.0f, 0.72f, 0.12f), isToggle: false,
            OnReloadMods);

        WorldButton resetWeightsBtn = CreateWorldButton(
            "dev_reset_weights", "RESET AI WEIGHTS", "CLEAR RL MODEL",
            LobbyRoom.RightDev,
            new Vector2(1.383f, 0.500f), devBtnSize,
            new Vector3(1.0f, 0.25f, 0.30f), isToggle: false,
            _ =>
            {
                MacroTacticalModel.SharedInstance.ResetWeights();
                ShowToast("AI WEIGHTS RESET TO PRETRAINED");
            });

        _gaToggleBtn = CreateWorldButton(
            "dev_ga_toggle", "GA PATCHES", BalanceOverrideStore.IsEnabled ? "ON" : "OFF",
            LobbyRoom.RightDev,
            new Vector2(1.617f, 0.500f), devBtnSize,
            new Vector3(0.35f, 0.85f, 1.0f), isToggle: true,
            OnToggleGaPatches);

        _gaResetBtn = CreateWorldButton(
            "dev_ga_reset", "RESET GA PATCHES", "RESTORE LUA",
            LobbyRoom.RightDev,
            new Vector2(1.85f, 0.500f), devBtnSize,
            new Vector3(1.0f, 0.42f, 0.25f), isToggle: false,
            OnResetGaPatches);

        _worldButtons.AddRange(new[]
        {
            _debugHitboxBtn, _dummyModeBtn, aiTrainBtn, _gaRunBtn,
            reloadModsBtn, resetWeightsBtn, _gaToggleBtn, _gaResetBtn
        });
    }

    private void BuildTrainingLabButtons()
    {
        _labDummyBtn = CreateWorldButton(
            "lab_dummy", "DUMMY", "PASSIVE",
            LobbyRoom.BottomTraining,
            new Vector2(0.11f, 1.32f), new Vector2(0.175f, 0.082f),
            new Vector3(0.38f, 1.0f, 0.30f), isToggle: true,
            ToggleDummyMode,
            allowCombatTrigger: false);

        _labBlockBtn = CreateWorldButton(
            "lab_block", "BLOCK", "OFF",
            LobbyRoom.BottomTraining,
            new Vector2(0.305f, 1.32f), new Vector2(0.175f, 0.082f),
            new Vector3(0.35f, 0.75f, 1.0f), isToggle: true,
            ctx =>
            {
                Player? dummy = ctx.Data.Player2;
                if (dummy == null) return;
                dummy.DummyBlock = dummy.DummyBlock switch
                {
                    DummyBlockMode.Off   => DummyBlockMode.Stand,
                    DummyBlockMode.Stand => DummyBlockMode.Crouch,
                    _                    => DummyBlockMode.Off
                };
                ShowToast($"DUMMY BLOCK: {GetDummyBlockLabel(dummy.DummyBlock)}");
            },
            allowCombatTrigger: false);

        _labAutoHealBtn = CreateWorldButton(
            "lab_autoheal", "AUTO-HEAL", "ON",
            LobbyRoom.BottomTraining,
            new Vector2(0.50f, 1.32f), new Vector2(0.175f, 0.082f),
            new Vector3(0.25f, 0.92f, 0.55f), isToggle: true,
            ctx =>
            {
                Player? dummy = ctx.Data.Player2;
                if (dummy == null) return;
                dummy.AutoHealEnabled = !dummy.AutoHealEnabled;
                if (dummy.AutoHealEnabled && dummy.Health < Player.MAX_HEALTH)
                {
                    dummy.Health = Player.MAX_HEALTH;
                }
                ShowToast($"AUTO-HEAL: {(dummy.AutoHealEnabled ? "ON" : "OFF")}");
            },
            allowCombatTrigger: false);

        WorldButton resetPosBtn = CreateWorldButton(
            "lab_reset", "RESET POSITIONS", "HP & SPAWN",
            LobbyRoom.BottomTraining,
            new Vector2(0.695f, 1.32f), new Vector2(0.175f, 0.082f),
            new Vector3(1.0f, 0.72f, 0.18f), isToggle: false,
            OnResetTrainingLabPositions,
            allowCombatTrigger: false);

        WorldButton returnLobbyBtn = CreateWorldButton(
            "lab_return", "RETURN TO LOBBY", "CENTER HUB",
            LobbyRoom.BottomTraining,
            new Vector2(0.89f, 1.32f), new Vector2(0.175f, 0.082f),
            new Vector3(0.45f, 0.85f, 1.0f), isToggle: false,
            OnReturnFromTrainingLab,
            allowCombatTrigger: false);

        _worldButtons.AddRange(new[]
        {
            _labDummyBtn, _labBlockBtn, _labAutoHealBtn,
            resetPosBtn, returnLobbyBtn
        });
    }

    private void ToggleDummyMode(ButtonContext ctx)
    {
        Player? dummy = ctx.Data.Player2;
        if (dummy == null) return;
        dummy.IsPassiveDummy = !dummy.IsPassiveDummy;
        dummy.SetAIDifficulty(AIDifficulty.Hard);
        string modeName = dummy.IsPassiveDummy ? "PASSIVE" : "AI (HARD)";
        ShowToast($"SPARRING DUMMY: {modeName}");
    }

    private void OnResetTrainingLabPositions(ButtonContext ctx)
    {
        int sw = PhysicsEngine.LogicalWidth;
        int sh = PhysicsEngine.LogicalHeight;
        float labGroundY = (1.0f + PhysicsEngine.GROUND_Y_PCT) * sh;

        Player? p1 = ctx.Data.Player1;
        Player? p2 = ctx.Data.Player2;

        if (p1 != null)
        {
            float halfH = (p1.CurrentCharacter?.Height ?? sh * 0.20f) * 0.5f;
            p1.ResetState(faceRight: true);
            p1.Position = new Vector2(sw * 0.32f, labGroundY - halfH);
            p1.PreviousPosition = p1.Position;
        }

        if (p2 != null)
        {
            float halfH = (p2.CurrentCharacter?.Height ?? sh * 0.20f) * 0.5f;
            p2.ResetState(faceRight: false);
            p2.Position = new Vector2(sw * 0.68f, labGroundY - halfH);
            p2.PreviousPosition = p2.Position;
        }

        ctx.Data.Services?.Projectiles.Clear();
        _services.VFXManager.Clear();
        ShowToast("TRAINING POSITIONS RESET");
    }

    private void OnReturnFromTrainingLab(ButtonContext ctx)
    {
        Player? p1 = ctx.Data.Player1;
        if (p1 == null) return;

        int sw = PhysicsEngine.LogicalWidth;
        int sh = PhysicsEngine.LogicalHeight;
        float halfH = (p1.CurrentCharacter?.Height ?? sh * 0.20f) * 0.5f;

        p1.Velocity = Vector2.Zero;
        p1.PlatformDropTimer = 0f;
        p1.IsOnPlatform = false;
        p1.IsGrounded = true;
        p1.Position = new Vector2(sw * 0.50f, PhysicsEngine.GroundY - halfH);
        p1.PreviousPosition = p1.Position;

        _services.VFXManager.SpawnPreset(VFXPreset.Shockwave, p1.Position, p1.FacingRight);
        ShowToast("RETURNED TO CENTER HUB");
    }

    private static string GetDummyBlockLabel(DummyBlockMode mode) => mode switch
    {
        DummyBlockMode.Stand  => "STAND",
        DummyBlockMode.Crouch => "CROUCH",
        _                     => "OFF"
    };

    private void BuildHudWidgets()
    {
        _roster = new PaginatedRosterWidget(
            _services,
            xPct: 0.015f,
            yPct: 0.015f,
            widthPct: 0.585f,
            heightPct: 0.175f,
            columns: 6,
            rows: 1
        );
        TryLoadOptionalUiTexture("roster_panel.png", p => _roster.LoadPanelTexture(p));

        _descPanel = new Button(
            xPct: 0.615f,
            yPct: 0.015f,
            widthPct: 0.37f,
            heightPct: 0.235f,
            text: "Select a fighter to view archetype and move list."
        )
        .WithTitle("FIGHTER INFO")
        .WithFontSize(0.017f)
        .WithScrolling();
        TryLoadOptionalUiTexture("desc_panel.png", p => _descPanel.LoadBackgroundTexture(p, _services.ModManager));

        _launchQueueButton = new Button(0.36f, 0.205f, 0.13f, 0.048f, "LAUNCH PvP", OnLaunchQueuedPvp)
        {
            FontSizePct = 0.018f,
            AccentColor = new Vector3(0.25f, 0.90f, 0.50f)
        };

        _cancelQueueButton = new Button(0.50f, 0.205f, 0.10f, 0.048f, "CANCEL", _ => ToggleQueueMode(LobbyQueueMode.None))
        {
            FontSizePct = 0.018f,
            AccentColor = new Vector3(0.95f, 0.35f, 0.35f)
        };

        _leaderboardOverlay = new LeaderboardOverlay(_services);
    }

    private WorldButton CreateWorldButton(
        string id,
        string label,
        string subLabel,
        LobbyRoom room,
        Vector2 worldPosPct,
        Vector2 sizePct,
        Vector3 accentColor,
        bool isToggle,
        Action<ButtonContext> onTrigger,
        bool allowCombatTrigger = true)
    {
        var btn = new WorldButton
        {
            Id = id,
            Label = label,
            SubLabel = subLabel,
            Room = room,
            WorldPositionPct = worldPosPct,
            SizePct = sizePct,
            AccentColor = accentColor,
            IsToggle = isToggle,
            AllowCombatTrigger = allowCombatTrigger,
            OnTrigger = onTrigger
        };
        TryLoadOptionalUiTexture($"world_btn_{id}.png", p => btn.LoadTexture(p, _services.ModManager));
        return btn;
    }

    private void TryLoadOptionalUiTexture(string fileName, Action<string> loader)
    {
        string? path = _services.ModManager.ResolveFile("Assets", "UI", fileName);
        if (path != null)
            loader(path);
    }

    private static string GetFilterLabel(ModFilterMode mode) => mode switch
    {
        ModFilterMode.VanillaOnly    => "VANILLA ONLY",
        ModFilterMode.VanillaAndMods => "VANILLA + MODS",
        ModFilterMode.ModsOnly       => "MODS ONLY",
        _                            => "VANILLA + MODS"
    };

    private void OnCycleModFilter(ButtonContext ctx)
    {
        _services.ModManager.ActiveModFilter = _services.ModManager.ActiveModFilter switch
        {
            ModFilterMode.VanillaOnly    => ModFilterMode.VanillaAndMods,
            ModFilterMode.VanillaAndMods => ModFilterMode.ModsOnly,
            _                            => ModFilterMode.VanillaOnly
        };

        ShowToast($"FILTER: {GetFilterLabel(_services.ModManager.ActiveModFilter)}");
        RefreshRoster(ctx.Data);
        if (_leaderboardOverlay?.IsOpen == true)
            _leaderboardOverlay.SelectFilter(_services.ModManager.ActiveModFilter);
    }

    private void ToggleQueueMode(LobbyQueueMode requested)
    {
        if (requested == LobbyQueueMode.None || _queueMode == requested)
        {
            _queueMode = LobbyQueueMode.None;
            if (_services.SteamWrapper.SteamManager.IsInitialized && _services.SteamWrapper.LobbyManager.IsInMatchLobby)
            {
                _services.SteamWrapper.LobbyManager.LeaveLobby();
            }
            ShowToast("LEFT MATCHMAKING QUEUE");
            return;
        }

        _queueMode = requested;
        string modeStr = _queueMode == LobbyQueueMode.Queue2v2 ? "2v2" : "1v1";

        if (_services.SteamWrapper.SteamManager.IsInitialized)
        {
            _services.SteamWrapper.LobbyManager.StartMatchmaking(modeStr, _services.ModManager.ActiveModFilter, BalanceOverrideStore.IsEnabled);
            ShowToast($"STEAM QUEUE {modeStr.ToUpperInvariant()} — SEARCHING...");
        }
        else
        {
            ShowToast($"QUEUED FOR {modeStr} (OFFLINE FALLBACK)");
        }
    }

    private void OnLaunchVsAi(ButtonContext ctx)
    {
        EngineServices services = ctx.Data.Services ?? _services;

        string[] pool = GetPlayablePool(services);
        string p1Id = _roster?.SelectedFighterId ?? services.SelectedLobbyFighterId;
        if (!Array.Exists(pool, f => string.Equals(f, p1Id, StringComparison.OrdinalIgnoreCase)))
            p1Id = pool[0];

        string p2Id = pool[_menuRng.Next(pool.Length)];
        services.StartMatchFromLobby(
            p1AI: false,
            p2AI: true,
            p1CharId: p1Id,
            p2CharId: p2Id,
            startImmediately: true,
            isTrainingMode: false,
            matchMode: "VS_AI"
        );
        ctx.SetP1(services.Player1);
        ctx.SetP2(services.Player2);
    }

    private void OnLaunchLocalPvp(ButtonContext ctx, bool is2v2)
    {
        EngineServices services = ctx.Data.Services ?? _services;

        string[] pool = GetPlayablePool(services);
        string p1Id = _roster?.SelectedFighterId ?? services.SelectedLobbyFighterId;
        if (!Array.Exists(pool, f => string.Equals(f, p1Id, StringComparison.OrdinalIgnoreCase)))
            p1Id = pool[0];

        if (is2v2)
        {
            ShowToast("LOCAL 2v2 — SELECT FIGHTERS");
        }

        services.StartMatchFromLobby(
            p1AI: false,
            p2AI: false,
            p1CharId: p1Id,
            p2CharId: null,
            startImmediately: false,
            isTrainingMode: false,
            matchMode: is2v2 ? "2v2" : "1v1_Local"
        );
        ctx.SetP1(services.Player1);
        ctx.SetP2(services.Player2);
    }

    private void OnLaunchQueuedPvp(ButtonContext ctx)
    {
        EngineServices services = ctx.Data.Services ?? _services;

        string[] pool = GetPlayablePool(services);
        string p1Id = _roster?.SelectedFighterId ?? services.SelectedLobbyFighterId;
        if (!Array.Exists(pool, f => string.Equals(f, p1Id, StringComparison.OrdinalIgnoreCase)))
            p1Id = pool[0];

        string queuedMode = _queueMode == LobbyQueueMode.Queue2v2 ? "2v2" : "1v1_Online";
        _queueMode = LobbyQueueMode.None;
        services.StartMatchFromLobby(
            p1AI: false,
            p2AI: false,
            p1CharId: p1Id,
            p2CharId: null,
            startImmediately: false,
            isTrainingMode: false,
            matchMode: queuedMode
        );
        ctx.SetP1(services.Player1);
        ctx.SetP2(services.Player2);
    }

    private void OnLaunchAiTraining(ButtonContext ctx)
    {
        EngineServices services = ctx.Data.Services ?? _services;

        string[] pool = GetPlayablePool(services);
        string p1Id = pool[_menuRng.Next(pool.Length)];
        string p2Id = pool[_menuRng.Next(pool.Length)];

        services.StartMatchFromLobby(
            p1AI: true,
            p2AI: true,
            p1CharId: p1Id,
            p2CharId: p2Id,
            startImmediately: true,
            isTrainingMode: true,
            matchMode: "AI_GA_Eval"
        );
        ctx.SetP1(services.Player1);
        ctx.SetP2(services.Player2);
    }

    private void OnToggleGaRun(ButtonContext ctx)
    {
        if (_services.GeneticBalanceTrainer.IsRunning)
        {
            _services.GeneticBalanceTrainer.Cancel();
            ShowToast("STOPPING GA AUTO-BALANCE...");
            return;
        }

        EngineServices services = ctx.Data.Services ?? _services;
        string[] pool = GetPlayablePool(services);
        if (_services.GeneticBalanceTrainer.StartAsync(pool, GeneticBalanceTrainer.DefaultGenerations))
        {
            _knownGaVersion = _services.GeneticBalanceTrainer.CompletedVersion;
            _wasGaRunning = true;
            ShowToast("GA AUTO-BALANCE STARTED");
        }
    }

    private void OnToggleGaPatches(ButtonContext ctx)
    {
        BalanceOverrideStore.IsEnabled = !BalanceOverrideStore.IsEnabled;
        RefreshActiveCharactersForBalance(ctx.Data);
        ShowToast($"GA PATCHES: {(BalanceOverrideStore.IsEnabled ? "ON" : "OFF")}");
    }

    private void OnResetGaPatches(ButtonContext ctx)
    {
        _services.GeneticBalanceTrainer.StopAndWait(500);
        int cleared = BalanceOverrideStore.ClearAllGenomes();
        _services.GeneticBalanceTrainer.ResetStatus();
        RefreshActiveCharactersForBalance(ctx.Data);
        ShowToast(cleared > 0
            ? $"CLEARED {cleared} GA PATCHES — DEFAULT LUA RESTORED"
            : "NO GA PATCHES TO CLEAR — DEFAULT LUA ACTIVE");
    }

    private void RefreshActiveCharactersForBalance(GameData data)
    {
        data.LuaEngine.ClearCharacterCache();

        Player? p1 = data.Player1;
        if (p1?.CurrentCharacter != null)
        {
            string p1Id = string.IsNullOrWhiteSpace(p1.CurrentCharacter.CharacterId)
                ? data.Services?.SelectedLobbyFighterId ?? "brawler"
                : p1.CurrentCharacter.CharacterId;
            Vector2 pos = p1.Position;
            Vector2 prevPos = p1.PreviousPosition;
            bool facing = p1.FacingRight;
            int hp = p1.Health;

            p1.ChangeCharacter(data.LuaEngine.CreateCharacter(p1Id, slot: 0));
            p1.Position = pos;
            p1.PreviousPosition = prevPos;
            p1.FacingRight = facing;
            p1.Health = Math.Clamp(hp, 1, Player.MAX_HEALTH);
        }

        Player? p2 = data.Player2;
        if (p2?.CurrentCharacter != null)
        {
            string p2Id = string.IsNullOrWhiteSpace(p2.CurrentCharacter.CharacterId)
                ? "titan"
                : p2.CurrentCharacter.CharacterId;
            Vector2 pos = p2.Position;
            Vector2 prevPos = p2.PreviousPosition;
            bool facing = p2.FacingRight;
            int hp = p2.Health;

            p2.ChangeCharacter(data.LuaEngine.CreateCharacter(p2Id, slot: 1));
            p2.Position = pos;
            p2.PreviousPosition = prevPos;
            p2.FacingRight = facing;
            p2.Health = Math.Clamp(hp, 1, Player.MAX_HEALTH);
        }

        data.Services?.PruneUnusedCharacterSpriteSheets();
        data.SoundHandler?.ReloadCharacterBanks(p1, p2);
        _knownDescCharName = "";
        _knownDescCharHash = "";
    }

    private void OnReloadMods(ButtonContext ctx)
    {
        _services.ModManager.Initialize();
        ctx.Data.LuaEngine.ClearCharacterCache();
        LuaMoveTranslator.InitializeCache(ctx.Data.LuaEngine, _services.ModManager);
        _roster?.ReloadThumbnails();

        EngineServices services = ctx.Data.Services ?? _services;
        string[] pool = GetPlayablePool(services);
        Player? p1 = ctx.Data.Player1;
        Player? p2 = ctx.Data.Player2;

        if (p1 != null)
        {
            string p1Id = services.SelectedLobbyFighterId;
            if (string.IsNullOrEmpty(_services.ModManager.ResolveCharacterScript(p1Id)))
                p1Id = pool[0];

            p1.ChangeCharacter(ctx.Data.LuaEngine.CreateCharacter(p1Id, slot: 0));
            services.SelectedLobbyFighterId = p1Id;
            if (_roster != null) _roster.SelectedFighterId = p1Id;
        }

        if (p2?.CurrentCharacter != null)
        {
            string dummyId = Array.Exists(pool, f => string.Equals(f, "titan", StringComparison.OrdinalIgnoreCase))
                ? "titan"
                : pool[0];
            p2.ChangeCharacter(ctx.Data.LuaEngine.CreateCharacter(dummyId, slot: 1));
        }

        ctx.Data.SoundHandler?.ReloadCharacterBanks(p1, p2);
        _knownDescCharName = "";
        _knownDescCharHash = "";
        RefreshRoster(ctx.Data);
        ShowToast("MODS & SCRIPTS RELOADED!");
    }

    private string[] GetPlayablePool(EngineServices? services)
    {
        EngineServices target = services ?? _services;
        if (target.FilteredFighters.Length > 0)
            return target.FilteredFighters;
        if (target.AvailableFighters.Length > 0)
            return target.AvailableFighters;
        return EngineServices.DefaultFighters;
    }

    private void RefreshRoster(GameData data)
    {
        if (_roster == null) return;

        EngineServices services = data.Services ?? _services;
        string[] fighters = services.FilteredFighters;

        string selectedId = services.SelectedLobbyFighterId;
        _roster.SetFighters(fighters, OnSelectLobbyFighter, selectedId);
        _knownCatalogVersion = _services.ModManager.CatalogVersion;
    }

    private void OnSelectLobbyFighter(string fighterId, ButtonContext ctx)
    {
        EngineServices services = ctx.Data.Services ?? _services;
        services.SelectedLobbyFighterId = fighterId;

        Player? p1 = ctx.Data.Player1;
        if (p1 != null)
        {
            Character loaded = ctx.Data.LuaEngine.CreateCharacter(fighterId, slot: 0);
            p1.ChangeCharacter(loaded);
            services.PruneUnusedCharacterSpriteSheets();
            ctx.Data.SoundHandler?.ReloadCharacterBanks(p1, ctx.Data.Player2);
            _services.VFXManager.SpawnPreset(VFXPreset.Shockwave, p1.Position, p1.FacingRight);
        }

        _knownDescCharName = "";
        _knownDescCharHash = "";
    }

    private void SyncDynamicLabels(GameData data)
    {
        if (_modFilterBtn != null)
        {
            _modFilterBtn.SubLabel = GetFilterLabel(_services.ModManager.ActiveModFilter);
            _modFilterBtn.IsSelected = _services.ModManager.ActiveModFilter != ModFilterMode.VanillaOnly;
        }

        if (_queue1v1Btn != null)
        {
            _queue1v1Btn.IsSelected = _queueMode == LobbyQueueMode.Queue1v1;
            _queue1v1Btn.SubLabel = _queue1v1Btn.IsSelected ? "IN QUEUE" : "QUEUE 1v1";
        }

        if (_queue2v2Btn != null)
        {
            _queue2v2Btn.IsSelected = _queueMode == LobbyQueueMode.Queue2v2;
            _queue2v2Btn.SubLabel = _queue2v2Btn.IsSelected ? "IN QUEUE" : "QUEUE 2v2";
        }

        if (_leaderboardsBtn != null)
        {
            bool overlayOpen = _leaderboardOverlay?.IsOpen == true;
            _leaderboardsBtn.IsSelected = overlayOpen;
            _leaderboardsBtn.SubLabel = overlayOpen ? "VIEWING" : "RANKINGS";
        }

        if (_debugHitboxBtn != null)
        {
            _debugHitboxBtn.IsSelected = Character.ShowDebugBoxes;
            _debugHitboxBtn.SubLabel = Character.ShowDebugBoxes ? "ON" : "OFF";
        }

        if (_dummyModeBtn != null && data.Player2 != null)
        {
            bool fighting = !data.Player2.IsPassiveDummy;
            _dummyModeBtn.IsSelected = fighting;
            _dummyModeBtn.SubLabel = fighting ? "AI (HARD)" : "PASSIVE";
        }

        if (_gaRunBtn != null)
        {
            bool running = _services.GeneticBalanceTrainer.IsRunning;
            _gaRunBtn.IsSelected = running;
            _gaRunBtn.SubLabel = running
                ? $"GEN {_services.GeneticBalanceTrainer.CurrentGeneration}/{_services.GeneticBalanceTrainer.TotalGenerations}"
                : "EVOLVE ROSTER";
        }

        if (_gaToggleBtn != null)
        {
            bool enabled = BalanceOverrideStore.IsEnabled;
            _gaToggleBtn.IsSelected = enabled;
            _gaToggleBtn.SubLabel = enabled ? "ON" : "OFF";
        }

        if (_labDummyBtn != null && data.Player2 != null)
        {
            bool fighting = !data.Player2.IsPassiveDummy;
            _labDummyBtn.IsSelected = fighting;
            _labDummyBtn.SubLabel = fighting ? "AI (HARD)" : "PASSIVE";
        }

        if (_labBlockBtn != null && data.Player2 != null)
        {
            _labBlockBtn.IsSelected = data.Player2.DummyBlock != DummyBlockMode.Off;
            _labBlockBtn.SubLabel = GetDummyBlockLabel(data.Player2.DummyBlock);
        }

        if (_labAutoHealBtn != null && data.Player2 != null)
        {
            _labAutoHealBtn.IsSelected = data.Player2.AutoHealEnabled;
            _labAutoHealBtn.SubLabel = data.Player2.AutoHealEnabled ? "ON" : "OFF";
        }

        Character? activeChar = data.Player1?.CurrentCharacter;
        if (_descPanel != null && activeChar != null)
        {
            if (!string.Equals(_knownDescCharName, activeChar.Name, StringComparison.Ordinal) ||
                !string.Equals(_knownDescCharHash, activeChar.ScriptHash, StringComparison.Ordinal))
            {
                _knownDescCharName = activeChar.Name;
                _knownDescCharHash = activeChar.ScriptHash;
                _descPanel.Title = activeChar.Name.ToUpperInvariant();
                _descPanel.Text = activeChar.Description;
            }
        }
    }

    private void ShowToast(string message)
    {
        _toastText = message;
        _toastTimer = ToastDurationSeconds;
    }

    public void Update(ButtonContext context)
    {
        float dt = Raylib.GetFrameTime();
        if (_toastTimer > 0f)
            _toastTimer = MathF.Max(0f, _toastTimer - dt);

        if (_knownCatalogVersion != _services.ModManager.CatalogVersion)
            RefreshRoster(context.Data);

        bool gaRunningNow = _services.GeneticBalanceTrainer.IsRunning;
        int gaVersionNow = _services.GeneticBalanceTrainer.CompletedVersion;
        if (gaVersionNow != _knownGaVersion)
        {
            _knownGaVersion = gaVersionNow;
            if (!gaRunningNow && _wasGaRunning)
            {
                if (BalanceOverrideStore.IsEnabled)
                    RefreshActiveCharactersForBalance(context.Data);

                string status = _services.GeneticBalanceTrainer.StatusMessage;
                ShowToast(string.IsNullOrEmpty(status) ? "GA AUTO-BALANCE FINISHED" : status);
            }
        }
        _wasGaRunning = gaRunningNow;

        SyncDynamicLabels(context.Data);

        bool overlayWasOpen = _leaderboardOverlay?.IsOpen == true;
        if (overlayWasOpen)
        {
            _leaderboardOverlay!.Update(context);
        }
        else
        {
            _roster?.Update(context);
            _descPanel?.Update(context);
        }

        bool pointerInBanner = false;
        if (!overlayWasOpen && _queueMode != LobbyQueueMode.None)
        {
            Rectangle bannerBounds = UIRenderer.GetPctRect(0.015f, 0.200f, 0.585f, 0.058f);
            pointerInBanner = Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), bannerBounds);
            _launchQueueButton?.Update(context);
            _cancelQueueButton?.Update(context);
        }

        bool hudCapturedPointer = overlayWasOpen ||
                                  (_leaderboardOverlay?.IsOpen == true) ||
                                  (_roster?.CapturesPointer ?? false) ||
                                  (_descPanel?.CapturesPointer ?? false) ||
                                  pointerInBanner;

        for (int i = 0; i < _worldButtons.Count; i++)
        {
            _worldButtons[i].Update(context, dt, blockMouseInput: hudCapturedPointer);
        }
    }

    public void DrawWorld(GameData data)
    {
        int sw = PhysicsEngine.LogicalWidth;
        int sh = PhysicsEngine.LogicalHeight;
        float groundY = PhysicsEngine.GroundY;

        DrawOfflineRoomDecor(sw, sh, groundY);
        DrawCenterRoomDecor(sw, sh, groundY);
        DrawDeveloperAlcoveDecor(sw, sh, groundY);
        DrawTrainingLabDecor(sw, sh);

        for (int i = 0; i < _worldButtons.Count; i++)
        {
            _worldButtons[i].DrawPanel(keepShaderBound: true);
        }
        _services.ShaderManager.EndShader();

        for (int i = 0; i < _worldButtons.Count; i++)
        {
            _worldButtons[i].DrawOverlay();
        }

        DrawWorldFighterTags(data, sh);
    }

    private static void DrawOfflineRoomDecor(int sw, int sh, float groundY)
    {
        Rectangle offlineRect = new Rectangle(-sw, 0f, sw * 0.995f, groundY);
        Raylib.DrawRectangleRec(offlineRect, new Color(24, 14, 18, 125));

        int titleFont = Math.Max(18, (int)(sh * 0.034f));
        string header = "// OFFLINE MODES & SYSTEM //";
        int hw = UIRenderer.MeasureText(header, titleFont);
        UIRenderer.DrawTextShadowed(header, -sw * 0.50f - hw * 0.5f, sh * 0.255f, titleFont, new Color(255, 175, 95, 255));

        float leftPortalX = 0f;
        float dividerTop = sh * 0.28f;
        Raylib.DrawRectangle((int)(leftPortalX - 3f), (int)dividerTop, 6, (int)(groundY - dividerTop), new Color(255, 165, 80, 85));

        int signFont = Math.Max(12, (int)(sh * 0.018f));
        UIRenderer.DrawTextShadowed("< OFFLINE", leftPortalX + 10f, dividerTop - signFont - 4f, signFont, new Color(255, 185, 110, 220), shadowOffset: 1f);

        string backSign = "ONLINE HUB >";
        int bsw = UIRenderer.MeasureText(backSign, signFont);
        UIRenderer.DrawTextShadowed(backSign, leftPortalX - bsw - 10f, dividerTop - signFont - 4f, signFont, new Color(130, 210, 255, 220), shadowOffset: 1f);
    }

    private static void DrawCenterRoomDecor(int sw, int sh, float groundY)
    {
        int titleFont = Math.Max(16, (int)(sh * 0.028f));
        string header = "// ONLINE HUB & LEADERBOARDS //";
        int hw = UIRenderer.MeasureText(header, titleFont);
        UIRenderer.DrawTextShadowed(header, sw * 0.50f - hw * 0.5f, sh * 0.265f, titleFont, new Color(135, 210, 255, 245));

        float hatchLeft = sw * PhysicsEngine.LOBBY_HATCH_LEFT_PCT;
        float hatchRight = sw * PhysicsEngine.LOBBY_HATCH_RIGHT_PCT;
        float hatchW = hatchRight - hatchLeft;
        float hatchTop = groundY;
        float shaftBottom = sh * 1.02f;

        // Open drop-shaft beneath the one-way hatch platform
        Raylib.DrawRectangle((int)hatchLeft, (int)hatchTop, (int)hatchW, (int)(shaftBottom - hatchTop), new Color(8, 12, 20, 220));
        Raylib.DrawRectangleLinesEx(new Rectangle(hatchLeft, hatchTop, hatchW, shaftBottom - hatchTop), 2f, new Color(80, 255, 165, 160));

        int signFont = Math.Max(12, (int)(sh * 0.018f));
        string hatchLabel = "v TRAINING LAB";
        int hlw = UIRenderer.MeasureText(hatchLabel, signFont);
        UIRenderer.DrawTextShadowed(hatchLabel, (hatchLeft + hatchRight - hlw) * 0.5f, groundY - signFont - 12f, signFont, new Color(95, 255, 175, 240), shadowOffset: 1f);

        int subFont = Math.Max(10, (int)(sh * 0.014f));
        string hatchSub = "CROUCH TO DROP";
        int hsw = UIRenderer.MeasureText(hatchSub, subFont);
        UIRenderer.DrawTextShadowed(hatchSub, (hatchLeft + hatchRight - hsw) * 0.5f, groundY + 18f, subFont, new Color(170, 235, 200, 210), shadowOffset: 1f);
    }

    private void DrawDeveloperAlcoveDecor(int sw, int sh, float groundY)
    {
        float portalX = sw * 1.00f;
        float dividerTop = sh * 0.28f;

        // Passable boundary marker between Center Hub and Right Developer Alcove
        Raylib.DrawRectangle((int)(portalX - 3f), (int)dividerTop, 6, (int)(groundY - dividerTop), new Color(0, 235, 220, 75));
        int signFont = Math.Max(12, (int)(sh * 0.018f));
        string devSign = "DEV >";
        int dsw = UIRenderer.MeasureText(devSign, signFont);
        UIRenderer.DrawTextShadowed(devSign, portalX - dsw - 10f, dividerTop - signFont - 4f, signFont, new Color(110, 220, 255, 210), shadowOffset: 1f);
        UIRenderer.DrawTextShadowed("< ONLINE", portalX + 10f, dividerTop - signFont - 4f, signFont, new Color(135, 210, 255, 210), shadowOffset: 1f);

        // Alcove floor & cyber grid
        Rectangle alcoveRect = new Rectangle(sw * 1.01f, 0f, sw * 0.99f, groundY);
        Raylib.DrawRectangleRec(alcoveRect, new Color(10, 12, 22, 160));

        int gridStep = Math.Max(40, (int)(sw * 0.06f));
        for (int gx = (int)(sw * 1.04f); gx < sw * 2; gx += gridStep)
        {
            Raylib.DrawLine(gx, (int)(sh * 0.12f), gx, (int)groundY, new Color(40, 210, 220, 28));
        }

        int devTitleSize = Math.Max(18, (int)(sh * 0.036f));
        string devHeader = "// DEVELOPER SANDBOX ALCOVE //";
        int hw = UIRenderer.MeasureText(devHeader, devTitleSize);
        UIRenderer.DrawText(devHeader, sw * 1.50f - hw * 0.5f, sh * 0.210f, devTitleSize, new Color(90, 250, 235, 255));

        int hintSize = Math.Max(13, (int)(sh * 0.019f));
        string devHint = "PUNCH OR CLICK TOOLS   |   <- WALK LEFT TO CENTER HUB";
        int dhw = UIRenderer.MeasureText(devHint, hintSize);
        UIRenderer.DrawText(devHint, sw * 1.50f - dhw * 0.5f, sh * 0.250f, hintSize, Color.LIGHTGRAY);

        string gaStatus = _services.GeneticBalanceTrainer.StatusMessage;
        if (!string.IsNullOrEmpty(gaStatus))
        {
            int statusFont = Math.Max(12, (int)(sh * 0.018f));
            int stW = UIRenderer.MeasureText(gaStatus, statusFont);
            int padX = 18;
            int boxW = stW + padX * 2;
            int boxH = statusFont + 10;
            float bx = sw * 1.50f - boxW * 0.5f;
            float by = sh * 0.278f;
            Color borderCol = _services.GeneticBalanceTrainer.IsRunning
                ? new Color(55, 255, 165, 235)
                : new Color(115, 220, 255, 220);

            Raylib.DrawRectangle((int)bx, (int)by, boxW, boxH, new Color(12, 18, 30, 230));
            Raylib.DrawRectangleLines((int)bx, (int)by, boxW, boxH, borderCol);
            UIRenderer.DrawTextShadowed(gaStatus, bx + padX, by + 5f, statusFont, borderCol, shadowOffset: 1f);
        }
    }

    private static void DrawTrainingLabDecor(int sw, int sh)
    {
        float labTop = sh * 1.0f;
        float labGroundY = (1.0f + PhysicsEngine.GROUND_Y_PCT) * sh;

        // Training Lab chamber backdrop and lower floor
        Raylib.DrawRectangle(0, (int)labTop, sw, sh, new Color(10, 13, 22, 245));
        Raylib.DrawRectangle(0, (int)labGroundY, sw, (int)(sh * 2.0f - labGroundY), new Color(18, 22, 34, 255));

        // Training measurement grid
        int stepX = Math.Max(48, (int)(sw * 0.0625f));
        for (int gx = stepX; gx < sw; gx += stepX)
        {
            Raylib.DrawLine(gx, (int)(labTop + sh * 0.06f), gx, (int)labGroundY, new Color(65, 110, 155, 32));
        }
        int stepY = Math.Max(42, (int)(sh * 0.09f));
        for (int gy = (int)(labTop + sh * 0.12f); gy < (int)labGroundY; gy += stepY)
        {
            Raylib.DrawLine(0, gy, sw, gy, new Color(65, 110, 155, 24));
        }

        // Crisp glowing Training Lab floor edge
        Raylib.DrawLineEx(new Vector2(0f, labGroundY), new Vector2(sw, labGroundY), 3f, new Color(95, 255, 175, 210));

        // Hatch ceiling opening indicator
        float hatchLeft = sw * PhysicsEngine.LOBBY_HATCH_LEFT_PCT;
        float hatchRight = sw * PhysicsEngine.LOBBY_HATCH_RIGHT_PCT;
        Raylib.DrawRectangle((int)hatchLeft, (int)labTop, (int)(hatchRight - hatchLeft), (int)(sh * 0.03f), new Color(22, 48, 42, 180));
        Raylib.DrawRectangleLinesEx(new Rectangle(hatchLeft, labTop, hatchRight - hatchLeft, sh * 0.03f), 2f, new Color(95, 255, 175, 180));

        int titleFont = Math.Max(16, (int)(sh * 0.025f));
        string header = "// TRAINING LAB — MOUSE-CLICK DUMMY CONTROLS //";
        int hw = UIRenderer.MeasureText(header, titleFont);
        UIRenderer.DrawTextShadowed(header, sw * 0.50f - hw * 0.5f, labTop + sh * 0.24f, titleFont, new Color(110, 255, 190, 245));
    }

    private static void DrawWorldFighterTags(GameData data, int sh)
    {
        int tagFont = Math.Max(12, (int)(sh * 0.018f));

        if (data.Player1?.CurrentCharacter != null)
        {
            string p1Tag = "P1";
            int tw = UIRenderer.MeasureText(p1Tag, tagFont);
            float tx = data.Player1.Position.X - tw * 0.5f;
            float ty = data.Player1.Position.Y - data.Player1.CurrentCharacter.Height * 0.72f;
            UIRenderer.DrawTextShadowed(p1Tag, tx, ty, tagFont, Color.SKYBLUE, shadowOffset: 1f);
        }

        if (data.Player2?.CurrentCharacter != null)
        {
            string dummyTag = data.Player2.IsPassiveDummy ? "SPARRING DUMMY" : "DUMMY [AI HARD]";
            int tw = UIRenderer.MeasureText(dummyTag, tagFont);
            float tx = data.Player2.Position.X - tw * 0.5f;
            float ty = data.Player2.Position.Y - data.Player2.CurrentCharacter.Height * 0.72f;
            UIRenderer.DrawTextShadowed(dummyTag, tx, ty, tagFont, data.Player2.IsPassiveDummy ? Color.GOLD : Color.RED, shadowOffset: 1f);
        }
    }

    public void Draw(GameData data)
    {
        _roster?.Draw();
        _descPanel?.Draw();

        if (_queueMode != LobbyQueueMode.None)
            DrawQueueBanner();

        DrawBottomLobbyBar(data);

        if (_services.GeneticBalanceTrainer.IsRunning &&
            _services.CameraManager.CurrentLobbyRoom != LobbyRoom.RightDev &&
            !string.IsNullOrEmpty(_services.GeneticBalanceTrainer.StatusMessage))
        {
            int sh = Raylib.GetScreenHeight();
            float screenGroundY = PhysicsEngine.GROUND_Y_PCT * sh;
            int font = Math.Max(11, (int)(sh * 0.016f));
            string status = _services.GeneticBalanceTrainer.StatusMessage;
            int w = UIRenderer.MeasureText(status, font);
            int bx = (int)(Raylib.GetScreenWidth() * 0.015f);
            int by = (int)(screenGroundY - font - 18f);
            Raylib.DrawRectangle(bx, by, w + 20, font + 10, new Color(12, 18, 30, 225));
            Raylib.DrawRectangleLines(bx, by, w + 20, font + 10, new Color(55, 255, 165, 225));
            UIRenderer.DrawTextShadowed(status, bx + 10f, by + 5f, font, new Color(55, 255, 165, 255), shadowOffset: 1f);
        }

        _leaderboardOverlay?.Draw();
    }

    private void DrawQueueBanner()
    {
        Rectangle banner = UIRenderer.GetPctRect(0.015f, 0.200f, 0.585f, 0.058f);
        Color bannerBorder = _queueMode == LobbyQueueMode.Queue1v1 ? Color.SKYBLUE : new Color(180, 115, 255, 255);
        Raylib.DrawRectangleRec(banner, new Color(18, 24, 38, 232));
        Raylib.DrawRectangleLinesEx(banner, 2f, bannerBorder);

        string modeText;
        if (_services.SteamWrapper.SteamManager.IsInitialized && !string.IsNullOrEmpty(_services.SteamWrapper.LobbyManager.StatusText))
        {
            modeText = _services.SteamWrapper.LobbyManager.StatusText;
        }
        else
        {
            modeText = _queueMode == LobbyQueueMode.Queue1v1
                ? "QUEUE ACTIVE: 1v1 PvP — KEEP SPARRING!"
                : "QUEUE ACTIVE: 2v2 MODE — KEEP SPARRING!";
        }

        int sh = Raylib.GetScreenHeight();
        int fontSize = UIRenderer.FitFontSize(modeText, Math.Max(13, (int)(sh * 0.020f)), 11, banner.width * 0.54f);
        UIRenderer.DrawText(modeText, banner.x + 12f, banner.y + (banner.height - fontSize) * 0.5f, fontSize, bannerBorder);

        _launchQueueButton?.Draw();
        _cancelQueueButton?.Draw();
    }

    private void DrawBottomLobbyBar(GameData data)
    {
        int sw = Raylib.GetScreenWidth();
        int sh = Raylib.GetScreenHeight();
        float groundY = PhysicsEngine.GROUND_Y_PCT * sh;

        if (data.Player2 != null && _services.CameraManager.CurrentLobbyRoom == LobbyRoom.BottomTraining)
        {
            Rectangle hpRect = UIRenderer.GetPctRect(0.02f, 0.885f, 0.24f, 0.032f);
            float hpPct = data.Player2.Health / (float)Player.MAX_HEALTH;
            UIRenderer.DrawProgressBar(hpRect, hpPct, new UIBarStyle
            {
                BackgroundColor = new Color(35, 35, 42, 220),
                FillColor = data.Player2.IsPassiveDummy ? new Color(255, 195, 50, 255) : new Color(230, 65, 65, 255),
                BorderColor = Color.RAYWHITE,
                BorderThickness = 1.5f
            });

            int labelFont = Math.Max(12, (int)(sh * 0.018f));
            int dummyHp = data.Player2.Health;
            int p1Combo = data.Player1?.ComboCount ?? 0;
            if (dummyHp != _lastDummyHp || p1Combo != _lastP1Combo)
            {
                _lastDummyHp = dummyHp;
                _lastP1Combo = p1Combo;
                _cachedDummyInfo = p1Combo > 1
                    ? $"DUMMY HP: {dummyHp}/{Player.MAX_HEALTH}   |   {p1Combo} HIT COMBO!"
                    : $"DUMMY HP: {dummyHp}/{Player.MAX_HEALTH}";
            }
            UIRenderer.DrawTextShadowed(_cachedDummyInfo, hpRect.x, hpRect.y + hpRect.height + 5f, labelFont, Color.RAYWHITE, shadowOffset: 1f);
        }

        int hintFont = Math.Max(12, (int)(sh * 0.018f));
        string hint = _services.CameraManager.CurrentLobbyRoom switch
        {
            LobbyRoom.LeftOffline    => "OFFLINE MODES: ATTACK OR CLICK   |   WALK RIGHT FOR ONLINE HUB",
            LobbyRoom.RightDev       => "DEV ALCOVE: JUMP PLATFORMS TO HIT TOOLS   |   WALK LEFT FOR ONLINE HUB",
            LobbyRoom.BottomTraining => "TRAINING LAB: CLICK TOP WALL TO CONFIGURE DUMMY   |   ATTACK TO TEST",
            _                        => "WALK LEFT: OFFLINE   |   WALK RIGHT: DEV   |   CENTER HATCH + CROUCH: TRAINING LAB"
        };
        int hw = UIRenderer.MeasureText(hint, hintFont);
        UIRenderer.DrawTextShadowed(hint, sw * 0.985f - hw, groundY + (sh - groundY - hintFont) * 0.5f, hintFont, Color.LIGHTGRAY, shadowOffset: 1f);

        if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText))
        {
            int toastFont = Math.Max(16, (int)(sh * 0.026f));
            int tw = UIRenderer.MeasureText(_toastText, toastFont);
            int boxW = tw + 36;
            int boxH = toastFont + 16;
            int bx = (sw - boxW) / 2;
            int by = (int)(sh * 0.27f);
            Raylib.DrawRectangle(bx, by, boxW, boxH, new Color(16, 20, 32, 235));
            Raylib.DrawRectangleLines(bx, by, boxW, boxH, Color.GOLD);
            UIRenderer.DrawText(_toastText, bx + 18, by + 8, toastFont, Color.GOLD);
        }
    }

    public void Dispose()
    {
        for (int i = 0; i < _worldButtons.Count; i++)
        {
            _worldButtons[i].Dispose();
        }
        _worldButtons.Clear();

        _roster?.Dispose();
        _roster = null;

        _descPanel?.Dispose();
        _descPanel = null;

        _launchQueueButton?.Dispose();
        _launchQueueButton = null;

        _cancelQueueButton?.Dispose();
        _cancelQueueButton = null;

        _leaderboardOverlay?.Dispose();
        _leaderboardOverlay = null;
    }
}
