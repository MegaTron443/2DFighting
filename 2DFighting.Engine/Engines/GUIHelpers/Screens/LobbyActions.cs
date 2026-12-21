using System;
using System.Numerics;

/// <summary>
/// Lobby match-launch, mod-reload, GA balance, and sparring dummy actions invoked by MainMenuScreen and LobbyWorldButtons.
/// </summary>
public sealed class LobbyActions
{
    public enum QueueMode { None, Queue1v1, Queue2v2 }

    private readonly EngineServices _services;
    private readonly DeterministicRng _menuRng = DeterministicRng.CreateNonDeterministic();
    private readonly Action<string> _showToast;
    private readonly Action<GameData> _refreshRoster;
    private readonly Action _invalidateDesc;
    private readonly LeaderboardOverlay _leaderboard;

    public QueueMode ActiveQueueMode { get; set; } = QueueMode.None;
    public int KnownGaVersion { get; set; } = -1;
    public bool WasGaRunning { get; set; }

    public LobbyActions(
        EngineServices services,
        LeaderboardOverlay leaderboard,
        Action<string> showToast,
        Action<GameData> refreshRoster,
        Action invalidateDesc)
    {
        _services = services;
        _leaderboard = leaderboard;
        _showToast = showToast;
        _refreshRoster = refreshRoster;
        _invalidateDesc = invalidateDesc;
        KnownGaVersion = services.GeneticBalanceTrainer.CompletedVersion;
        WasGaRunning = services.GeneticBalanceTrainer.IsRunning;
    }

    public static string GetFilterLabel(ModFilterMode mode) => mode switch
    {
        ModFilterMode.VanillaOnly    => "VANILLA ONLY",
        ModFilterMode.VanillaAndMods => "VANILLA + MODS",
        ModFilterMode.ModsOnly       => "MODS ONLY",
        _                            => "VANILLA + MODS"
    };

    public static string GetDummyBlockLabel(DummyBlockMode mode) => mode switch
    {
        DummyBlockMode.Stand  => "STAND",
        DummyBlockMode.Crouch => "CROUCH",
        _                     => "OFF"
    };

    public string[] GetPlayablePool(EngineServices? services)
    {
        EngineServices target = services ?? _services;
        if (target.FilteredFighters.Length > 0) return target.FilteredFighters;
        if (target.AvailableFighters.Length > 0) return target.AvailableFighters;
        return EngineServices.DefaultFighters;
    }

    public void CycleModFilter(GameGuiSession session)
    {
        _services.ModManager.ActiveModFilter = _services.ModManager.ActiveModFilter switch
        {
            ModFilterMode.VanillaOnly    => ModFilterMode.VanillaAndMods,
            ModFilterMode.VanillaAndMods => ModFilterMode.ModsOnly,
            _                            => ModFilterMode.VanillaOnly
        };

        _showToast($"FILTER: {GetFilterLabel(_services.ModManager.ActiveModFilter)}");
        _refreshRoster(session.Data);
        if (_leaderboard.IsOpen)
            _leaderboard.SelectFilter(_services.ModManager.ActiveModFilter);
    }

    public void ToggleQueueMode(QueueMode requested)
    {
        if (requested == QueueMode.None || ActiveQueueMode == requested)
        {
            ActiveQueueMode = QueueMode.None;
            if (_services.SteamWrapper.SteamManager.IsInitialized && _services.SteamWrapper.LobbyManager.IsInMatchLobby)
                _services.SteamWrapper.LobbyManager.LeaveLobby();
            _showToast("LEFT MATCHMAKING QUEUE");
            return;
        }

        ActiveQueueMode = requested;
        string modeStr = requested == QueueMode.Queue2v2 ? "2v2" : "1v1";
        if (_services.SteamWrapper.SteamManager.IsInitialized)
        {
            _services.SteamWrapper.LobbyManager.StartMatchmaking(modeStr, _services.ModManager.ActiveModFilter, BalanceOverrideStore.IsEnabled);
            _showToast($"STEAM QUEUE {modeStr.ToUpperInvariant()} — SEARCHING...");
        }
        else
        {
            _showToast($"QUEUED FOR {modeStr} (OFFLINE FALLBACK)");
        }
    }

    public void LaunchVsAi(GameGuiSession session, string? selectedRosterId)
    {
        EngineServices services = session.Data.Services ?? _services;
        string[] pool = GetPlayablePool(services);
        string p1Id = ResolveFighter(pool, selectedRosterId ?? services.SelectedLobbyFighterId);
        string p2Id = pool[_menuRng.Next(pool.Length)];
        services.StartMatchFromLobby(false, true, p1Id, p2Id, true, false, "VS_AI");
        session.SetP1(services.Player1);
        session.SetP2(services.Player2);
    }

    public void LaunchLocalPvp(GameGuiSession session, string? selectedRosterId, bool is2v2)
    {
        EngineServices services = session.Data.Services ?? _services;
        string[] pool = GetPlayablePool(services);
        string p1Id = ResolveFighter(pool, selectedRosterId ?? services.SelectedLobbyFighterId);
        if (is2v2) _showToast("LOCAL 2v2 — SELECT FIGHTERS");
        services.StartMatchFromLobby(false, false, p1Id, null, false, false, is2v2 ? "2v2" : "1v1_Local");
        session.SetP1(services.Player1);
        session.SetP2(services.Player2);
    }

    public void LaunchQueuedPvp(GameGuiSession session, string? selectedRosterId)
    {
        EngineServices services = session.Data.Services ?? _services;
        string[] pool = GetPlayablePool(services);
        string p1Id = ResolveFighter(pool, selectedRosterId ?? services.SelectedLobbyFighterId);
        string mode = ActiveQueueMode == QueueMode.Queue2v2 ? "2v2" : "1v1_Online";
        ActiveQueueMode = QueueMode.None;
        services.StartMatchFromLobby(false, false, p1Id, null, false, false, mode);
        session.SetP1(services.Player1);
        session.SetP2(services.Player2);
    }

    public void LaunchAiTraining(GameGuiSession session)
    {
        EngineServices services = session.Data.Services ?? _services;
        string[] pool = GetPlayablePool(services);
        string p1Id = pool[_menuRng.Next(pool.Length)];
        string p2Id = pool[_menuRng.Next(pool.Length)];
        services.StartMatchFromLobby(true, true, p1Id, p2Id, true, true, "AI_GA_Eval");
        session.SetP1(services.Player1);
        session.SetP2(services.Player2);
    }

    public void ToggleDummyMode(GameGuiSession session)
    {
        Player? dummy = session.Data.Player2;
        if (dummy == null) return;
        dummy.IsPassiveDummy = !dummy.IsPassiveDummy;
        dummy.SetAIDifficulty(AIDifficulty.Hard);
        _showToast($"SPARRING DUMMY: {(dummy.IsPassiveDummy ? "PASSIVE" : "AI (HARD)")}");
    }

    public void CycleDummyBlock(GameGuiSession session)
    {
        Player? dummy = session.Data.Player2;
        if (dummy == null) return;
        dummy.DummyBlock = dummy.DummyBlock switch
        {
            DummyBlockMode.Off   => DummyBlockMode.Stand,
            DummyBlockMode.Stand => DummyBlockMode.Crouch,
            _                    => DummyBlockMode.Off
        };
        _showToast($"DUMMY BLOCK: {GetDummyBlockLabel(dummy.DummyBlock)}");
    }

    public void ToggleAutoHeal(GameGuiSession session)
    {
        Player? dummy = session.Data.Player2;
        if (dummy == null) return;
        dummy.AutoHealEnabled = !dummy.AutoHealEnabled;
        if (dummy.AutoHealEnabled && dummy.Health < Player.MAX_HEALTH) dummy.Health = Player.MAX_HEALTH;
        _showToast($"AUTO-HEAL: {(dummy.AutoHealEnabled ? "ON" : "OFF")}");
    }

    public void ResetTrainingPositions(GameGuiSession session)
    {
        int sw = PhysicsEngine.LogicalWidth;
        int sh = PhysicsEngine.LogicalHeight;
        float labGroundY = (1.0f + PhysicsEngine.GROUND_Y_PCT) * sh;

        if (session.Data.Player1 is { } p1)
        {
            float halfH = (p1.CurrentCharacter?.Height ?? sh * 0.20f) * 0.5f;
            p1.ResetState(faceRight: true);
            p1.Position = new Vector2(sw * 0.32f, labGroundY - halfH);
            p1.PreviousPosition = p1.Position;
        }
        if (session.Data.Player2 is { } p2)
        {
            float halfH = (p2.CurrentCharacter?.Height ?? sh * 0.20f) * 0.5f;
            p2.ResetState(faceRight: false);
            p2.Position = new Vector2(sw * 0.68f, labGroundY - halfH);
            p2.PreviousPosition = p2.Position;
        }
        session.Data.Services?.Projectiles.Clear();
        _services.VFXManager.Clear();
        _showToast("TRAINING POSITIONS RESET");
    }

    public void ReturnFromTrainingLab(GameGuiSession session)
    {
        if (session.Data.Player1 is not { } p1) return;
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
        _showToast("RETURNED TO CENTER HUB");
    }

    public void ToggleGaRun(GameGuiSession session)
    {
        if (_services.GeneticBalanceTrainer.IsRunning)
        {
            _services.GeneticBalanceTrainer.Cancel();
            _showToast("STOPPING GA AUTO-BALANCE...");
            return;
        }
        string[] pool = GetPlayablePool(session.Data.Services);
        if (_services.GeneticBalanceTrainer.StartAsync(pool, GeneticBalanceTrainer.DefaultGenerations))
        {
            KnownGaVersion = _services.GeneticBalanceTrainer.CompletedVersion;
            WasGaRunning = true;
            _showToast("GA AUTO-BALANCE STARTED");
        }
    }

    public void ToggleGaPatches(GameGuiSession session)
    {
        BalanceOverrideStore.IsEnabled = !BalanceOverrideStore.IsEnabled;
        RefreshActiveCharactersForBalance(session.Data);
        _showToast($"GA PATCHES: {(BalanceOverrideStore.IsEnabled ? "ON" : "OFF")}");
    }

    public void ResetGaPatches(GameGuiSession session)
    {
        _services.GeneticBalanceTrainer.StopAndWait(500);
        int cleared = BalanceOverrideStore.ClearAllGenomes();
        _services.GeneticBalanceTrainer.ResetStatus();
        RefreshActiveCharactersForBalance(session.Data);
        _showToast(cleared > 0 ? $"CLEARED {cleared} GA PATCHES — DEFAULT LUA RESTORED" : "NO GA PATCHES TO CLEAR — DEFAULT LUA ACTIVE");
    }

    public void ReloadMods(GameGuiSession session, PaginatedRosterWidget roster)
    {
        _services.ModManager.Initialize();
        session.Data.LuaEngine.ClearCharacterCache();
        LuaMoveTranslator.InitializeCache(session.Data.LuaEngine, _services.ModManager);
        roster.ReloadThumbnails();

        EngineServices services = session.Data.Services ?? _services;
        string[] pool = GetPlayablePool(services);
        if (session.Data.Player1 is { } p1)
        {
            string p1Id = string.IsNullOrEmpty(_services.ModManager.ResolveCharacterScript(services.SelectedLobbyFighterId)) ? pool[0] : services.SelectedLobbyFighterId;
            p1.ChangeCharacter(session.Data.LuaEngine.CreateCharacter(p1Id, slot: 0));
            services.SelectedLobbyFighterId = p1Id;
            roster.SelectedFighterId = p1Id;
        }
        if (session.Data.Player2 is { CurrentCharacter: not null } p2)
        {
            string dummyId = Array.Exists(pool, f => string.Equals(f, "titan", StringComparison.OrdinalIgnoreCase)) ? "titan" : pool[0];
            p2.ChangeCharacter(session.Data.LuaEngine.CreateCharacter(dummyId, slot: 1));
        }
        session.Data.SoundHandler?.ReloadCharacterBanks(session.Data.Player1, session.Data.Player2);
        _invalidateDesc();
        _refreshRoster(session.Data);
        _showToast("MODS & SCRIPTS RELOADED!");
    }

    public void RefreshActiveCharactersForBalance(GameData data)
    {
        data.LuaEngine.ClearCharacterCache();
        ReloadFighter(data.Player1, data, 0, data.Services?.SelectedLobbyFighterId ?? "brawler");
        ReloadFighter(data.Player2, data, 1, "titan");
        data.Services?.PruneUnusedCharacterSpriteSheets();
        data.SoundHandler?.ReloadCharacterBanks(data.Player1, data.Player2);
        _invalidateDesc();
    }

    private static void ReloadFighter(Player? player, GameData data, int slot, string fallbackId)
    {
        if (player?.CurrentCharacter == null) return;
        string id = string.IsNullOrWhiteSpace(player.CurrentCharacter.CharacterId) ? fallbackId : player.CurrentCharacter.CharacterId;
        Vector2 pos = player.Position;
        Vector2 prev = player.PreviousPosition;
        bool facing = player.FacingRight;
        int hp = player.Health;
        player.ChangeCharacter(data.LuaEngine.CreateCharacter(id, slot: slot));
        player.Position = pos;
        player.PreviousPosition = prev;
        player.FacingRight = facing;
        player.Health = Math.Clamp(hp, 1, Player.MAX_HEALTH);
    }

    private static string ResolveFighter(string[] pool, string preferred) =>
        Array.Exists(pool, f => string.Equals(f, preferred, StringComparison.OrdinalIgnoreCase)) ? preferred : pool[0];
}
