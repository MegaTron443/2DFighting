using System;
using System.Numerics;
using Raylib_cs;

public class EngineServices
{
    public static readonly string[] DefaultFighters =
    {
        "brawler", "lancer", "pyromancer", "phantom", "titan", "chronomancer", "gravity", "priest"
    };

    public AppConfig Config { get; }
    public IPlayerIdentityProvider Identity { get; private set; }
    public Timer Timer { get; }
    public CameraManager CameraManager { get; }
    public SteamWrapper SteamWrapper { get; }
    public ModManager ModManager { get; }
    public ShaderManager ShaderManager { get; }
    public PostFXManager PostFXManager { get; }
    public VFXManager VFXManager { get; }
    public SceneManager SceneManager { get; }
    public LeaderboardDatabase LeaderboardDatabase { get; }
    public GeneticBalanceTrainer GeneticBalanceTrainer { get; }
    public PhysicsEngine Physics { get; }
    public LuaEngine Lua { get; }
    public OnlineMatchSession OnlineSession { get; }
    public GUIEngine GUIEngine { get; }

    public MatchManager Match => Physics.Match;
    public ProjectileManager Projectiles => Physics.Projectiles;
    public CombatResolver Combat => Physics.Combat;

    public SoundHandler? Sound { get; set; }
    public Player? Player1 { get; set; }
    public Player? Player2 { get; set; }

    public bool IsLobbySession { get; private set; } = false;
    public string SelectedLobbyFighterId { get; set; } = "brawler";

    public string[] AvailableFighters => ModManager.AvailableFighters.Length > 0
        ? ModManager.AvailableFighters
        : DefaultFighters;

    public string[] FilteredFighters
    {
        get
        {
            string[] filtered = ModManager.GetFilteredFighters(ModManager.ActiveModFilter);
            if (filtered.Length > 0) return filtered;
            return ModManager.ActiveModFilter == ModFilterMode.ModsOnly ? Array.Empty<string>() : DefaultFighters;
        }
    }

    public EngineServices(AppConfig config, INetTransport? netTransport = null)
    {
        Config = config;
        Identity = new LocalIdentityProvider(config);
        Timer = new Timer();
        CameraManager = new CameraManager();
        SteamWrapper = new SteamWrapper(this);
        ModManager = new ModManager(SteamWrapper);
        ShaderManager = new ShaderManager(ModManager, CameraManager);
        PostFXManager = new PostFXManager(ShaderManager);
        VFXManager = new VFXManager(ModManager, ShaderManager);
        SceneManager = new SceneManager(ModManager, CameraManager, ShaderManager);
        LeaderboardDatabase = new LeaderboardDatabase(ModManager, SteamWrapper.LeaderboardSync);
        GeneticBalanceTrainer = new GeneticBalanceTrainer(ModManager, LeaderboardDatabase);
        Physics = new PhysicsEngine(this);
        Lua = new LuaEngine(this);
        OnlineSession = new OnlineMatchSession(netTransport ?? SteamWrapper.NetTransport);
        GUIEngine = new GUIEngine(this);
    }

    public void InitializeAll()
    {
        Physics.Initialize();
        Timer.Initialize();
        Lua.Initialize();
        SteamWrapper.Initialize();
        if (SteamWrapper.SteamManager.IsInitialized)
        {
            Identity = new SteamIdentityProvider(SteamWrapper, Config);
        }
        ModManager.Initialize();
        BalanceOverrideStore.Initialize(ModManager.CacheDir);
        LeaderboardDatabase.Initialize();
        ShaderManager.Initialize();
        PostFXManager.Initialize();
        SceneManager.Initialize();
        CameraManager.Initialize();
        LuaMoveTranslator.InitializeCache(Lua, ModManager);
        UIRenderer.InitializeFont(ModManager, ShaderManager);
        GUIEngine.Initialize();
    }

    public GameData CreateGameData() => new(Player1, Player2, Timer, Lua, Config, Sound, this);

    public void EnsureMatchSoundHandler()
    {
        if (Match.IsTrainingMode)
            return;

        if (GameState.IsLiveArena && Sound == null &&
            Player1?.CurrentCharacter != null && Player2?.CurrentCharacter != null)
        {
            Sound = new SoundHandler(CreateGameData());
            if (GameState.CurrentState == State.Playing)
            {
                Sound.PlaySound(SoundType.RoundStart);
            }
        }
    }

    public void SyncSessionForCurrentState()
    {
        SteamLobbyManager lobby = SteamWrapper.LobbyManager;

        if (lobby.ShouldEnterCharacterSelect && GameState.CurrentState == State.MainMenu)
        {
            lobby.ConsumeEnterCharacterSelectFlag();
            string mode = string.Equals(lobby.QueuedMode, "2v2", StringComparison.OrdinalIgnoreCase)
                ? "2v2"
                : "1v1_Online";
            EnterOnlineCharacterSelect(mode);
        }

        if (lobby.PendingStart is PendingOnlineMatchStart pending &&
            GameState.CurrentState == State.ChoiceMenu)
        {
            lobby.ConsumePendingStart();
            StartVerifiedOnlineMatch(pending.MatchSeed, pending.InputDelayFrames, pending.RollbackEnabled);
        }

        if (GameState.CurrentState == State.Playing)
        {
            if (OnlineSession.IsMatchConfirmedOver)
            {
                FinalizeMatchTelemetryIfNeeded();
                GameState.SetState(State.GameOver);
            }
            else if (OnlineSession.PeerDisconnected)
            {
                if (Match.IsMatchOver)
                {
                    FinalizeMatchTelemetryIfNeeded();
                }
                else
                {
                    Match.SetMatchEndedByDisconnect(OnlineSession.DisconnectReason);
                }
                GameState.SetState(State.GameOver);
            }
        }

        if (GameState.CurrentState == State.GameOver)
        {
            OnlineSession.Disconnect();
            if (lobby.IsInMatchLobby)
                lobby.LeaveLobby();
            DisposeMatchSession();
            SteamWrapper.RichPresence.UpdateForSession(this);
            return;
        }

        if (GameState.CurrentState == State.MainMenu)
        {
            OnlineSession.Disconnect();
            if (lobby.State == LobbySearchState.Playing)
                lobby.LeaveLobby();
            if (!IsLobbySession && (Player1 != null || Player2 != null || Sound != null))
            {
                DisposeMatchSession();
            }
            EnsureLobbySession();
        }

        SteamWrapper.RichPresence.UpdateForSession(this);
    }

    public void EnsureLobbySession()
    {
        if (IsLobbySession && Player1?.CurrentCharacter != null && Player2?.CurrentCharacter != null)
            return;

        Match.IsTrainingMode = false;
        ShaderManager.ResumeFromLogicOnlyMode();
        SceneManager.LoadLobbyScene();

        string[] fighters = FilteredFighters;
        string[] fallbackPool = fighters.Length > 0 ? fighters : AvailableFighters;

        if (!Array.Exists(fallbackPool, f => string.Equals(f, SelectedLobbyFighterId, StringComparison.OrdinalIgnoreCase)))
        {
            SelectedLobbyFighterId = fallbackPool[0];
        }

        string dummyId = Array.Exists(AvailableFighters, f => string.Equals(f, "titan", StringComparison.OrdinalIgnoreCase))
            ? "titan"
            : fallbackPool[^1];

        int sw = PhysicsEngine.LogicalWidth;
        int sh = PhysicsEngine.LogicalHeight;
        Vector2 spawnP1 = new Vector2(sw * 0.30f, PhysicsEngine.GroundY * 0.86f);
        Vector2 spawnP2 = new Vector2(sw * 0.65f, sh + (PhysicsEngine.GroundY * 0.86f));

        Player1?.Dispose();
        Player2?.Dispose();

        Player p1 = Player.Create("Player 1", 0, spawnP1, Config, isAI: false, services: this);
        Player p2 = Player.Create("Sparring Dummy", 1, spawnP2, Config, isAI: true, services: this);
        p2.IsPassiveDummy = true;
        p2.SetAIDifficulty(AIDifficulty.Hard);
        p1.SetOpponent(p2);
        p2.SetOpponent(p1);

        p1.ChangeCharacter(Lua.CreateCharacter(SelectedLobbyFighterId, slot: 0));
        p2.ChangeCharacter(Lua.CreateCharacter(dummyId, slot: 1));
        p1.ResetState(faceRight: true);
        p2.ResetState(faceRight: false);

        Player1 = p1;
        Player2 = p2;
        PruneUnusedCharacterSpriteSheets();

        Projectiles.Clear();
        VFXManager.Clear();
        PostFXManager.ResetAll();
        Match.HitstopTimer = 0f;
        CameraManager.Reset();

        Sound?.Dispose();
        Sound = new SoundHandler(CreateGameData());
        IsLobbySession = true;
    }

    private void SuspendPresentationForTraining()
    {
        SceneManager.ClearScene();
        PostFXManager.Dispose();
        VFXManager.Dispose();
        Projectile.UnloadAllSprites();
        ShaderManager.SuspendForLogicOnlyMode();
    }

    public void StartMatchFromLobby(
        bool p1AI,
        bool p2AI,
        string? p1CharId,
        string? p2CharId,
        bool startImmediately,
        bool isTrainingMode,
        string matchMode = "1v1_Local")
    {
        OnlineSession.Disconnect();
        DisposeMatchSession(unloadTextures: isTrainingMode);
        Match.IsTrainingMode = isTrainingMode;
        Match.CurrentMatchMode = string.IsNullOrWhiteSpace(matchMode) ? "1v1_Local" : matchMode;
        if (isTrainingMode)
        {
            SuspendPresentationForTraining();
        }
        else
        {
            ShaderManager.ResumeFromLogicOnlyMode();
            SceneManager.LoadMatchScene();
        }

        int sw = PhysicsEngine.LogicalWidth;
        Vector2 spawnP1 = new Vector2(sw * 0.15f, PhysicsEngine.GroundY * 0.9f);
        Vector2 spawnP2 = new Vector2(sw * 0.85f, PhysicsEngine.GroundY * 0.9f);

        Player p1 = Player.Create("Player 1", 0, spawnP1, Config, isAI: p1AI, services: this);
        Player p2 = Player.Create("Player 2", 1, spawnP2, Config, isAI: p2AI, services: this);
        p1.SetOpponent(p2);
        p2.SetOpponent(p1);

        if (!string.IsNullOrEmpty(p1CharId))
            p1.ChangeCharacter(Lua.CreateCharacter(p1CharId, slot: 0, skipGpuAssets: isTrainingMode));

        if (!string.IsNullOrEmpty(p2CharId))
            p2.ChangeCharacter(Lua.CreateCharacter(p2CharId, slot: 1, skipGpuAssets: isTrainingMode));

        Player1 = p1;
        Player2 = p2;
        if (!isTrainingMode)
        {
            PruneUnusedCharacterSpriteSheets();
        }

        if (startImmediately)
        {
            Match.ResetMatch(p1, p2, Projectiles);
            GameState.SetState(State.Playing);
        }
        else
        {
            GameState.SetState(State.ChoiceMenu);
        }
    }

    public void EnterOnlineCharacterSelect(string matchMode = "1v1_Online")
    {
        OnlineSession.Disconnect();
        DisposeMatchSession(unloadTextures: false);
        Match.IsTrainingMode = false;
        ShaderManager.ResumeFromLogicOnlyMode();
        Match.CurrentMatchMode = string.IsNullOrWhiteSpace(matchMode) ? "1v1_Online" : matchMode;
        SceneManager.LoadMatchScene();

        int sw = PhysicsEngine.LogicalWidth;
        Vector2 spawnP1 = new Vector2(sw * 0.15f, PhysicsEngine.GroundY * 0.9f);
        Vector2 spawnP2 = new Vector2(sw * 0.85f, PhysicsEngine.GroundY * 0.9f);

        Player p1 = Player.Create("Player 1", 0, spawnP1, Config, isAI: false, services: this);
        Player p2 = Player.Create("Player 2", 1, spawnP2, Config, isAI: false, services: this);
        p1.SetOpponent(p2);
        p2.SetOpponent(p1);

        string initialId = SelectedLobbyFighterId;
        if (!Array.Exists(FilteredFighters, f => string.Equals(f, initialId, StringComparison.OrdinalIgnoreCase)) &&
            FilteredFighters.Length > 0)
        {
            initialId = FilteredFighters[0];
        }

        SteamLobbyManager lobby = SteamWrapper.LobbyManager;
        Character localChar = Lua.CreateCharacter(initialId, slot: lobby.LocalSlot);
        if (lobby.LocalSlot == 0)
            p1.ChangeCharacter(localChar);
        else
            p2.ChangeCharacter(localChar);

        Player1 = p1;
        Player2 = p2;
        PruneUnusedCharacterSpriteSheets();

        lobby.SetLocalSelection(
            localChar.CharacterId,
            localChar.ScriptHash,
            localChar.BaseScriptHash,
            ready: false,
            workshopId: localChar.WorkshopId);

        GameState.SetState(State.ChoiceMenu);
    }

    public void StartVerifiedOnlineMatch(uint matchSeed, int inputDelayFrames, bool rollbackEnabled)
    {
        if (Player1 == null || Player2 == null) return;

        SteamLobbyManager lobby = SteamWrapper.LobbyManager;
        int localSlot = lobby.LocalSlot;
        int peerSlot = lobby.PeerSlot;
        Player localPlayer = localSlot == 0 ? Player1 : Player2;
        Player peerPlayer = peerSlot == 0 ? Player1 : Player2;
        bool is2v2 = lobby.Is2v2Lobby;

        if (localPlayer.PrimaryCharacter == null && !string.IsNullOrEmpty(lobby.LocalCharId))
        {
            localPlayer.ChangeCharacter(Lua.CreateCharacter(lobby.LocalCharId, slot: localSlot));
        }

        if (is2v2 && localPlayer.PartnerCharacter == null && !string.IsNullOrEmpty(lobby.LocalPartnerCharId))
        {
            localPlayer.SetPartnerCharacter(Lua.CreateCharacter(lobby.LocalPartnerCharId, slot: localSlot + 2));
        }

        if (!string.IsNullOrEmpty(lobby.PeerCustomScriptPath) &&
            File.Exists(lobby.PeerCustomScriptPath))
        {
            bool applyStored = lobby.PeerCustomBalanceGenome == null && BalanceOverrideStore.IsEnabled;
            Character peerChar = Lua.CreateCharacterFromPath(lobby.PeerCustomScriptPath, peerSlot, applyStoredBalance: applyStored);
            if (lobby.PeerCustomBalanceGenome != null)
                CharacterLoader.ApplyGenome(peerChar, lobby.PeerCustomBalanceGenome);
            peerPlayer.ChangeCharacter(peerChar);
        }
        else if (peerPlayer.PrimaryCharacter == null && !string.IsNullOrEmpty(lobby.PeerCharId))
        {
            peerPlayer.ChangeCharacter(Lua.CreateCharacter(lobby.PeerCharId, slot: peerSlot));
        }

        if (is2v2)
        {
            if (!string.IsNullOrEmpty(lobby.PeerPartnerCustomScriptPath) &&
                File.Exists(lobby.PeerPartnerCustomScriptPath))
            {
                bool applyPartnerStored = lobby.PeerPartnerCustomBalanceGenome == null && BalanceOverrideStore.IsEnabled;
                Character peerPartner = Lua.CreateCharacterFromPath(lobby.PeerPartnerCustomScriptPath, peerSlot + 2, applyStoredBalance: applyPartnerStored);
                if (lobby.PeerPartnerCustomBalanceGenome != null)
                    CharacterLoader.ApplyGenome(peerPartner, lobby.PeerPartnerCustomBalanceGenome);
                peerPlayer.SetPartnerCharacter(peerPartner);
            }
            else if (peerPlayer.PartnerCharacter == null && !string.IsNullOrEmpty(lobby.PeerPartnerCharId))
            {
                peerPlayer.SetPartnerCharacter(Lua.CreateCharacter(lobby.PeerPartnerCharId, slot: peerSlot + 2));
            }
        }

        if (Player1.PrimaryCharacter == null || Player2.PrimaryCharacter == null)
            return;
        if (is2v2 && (Player1.PartnerCharacter == null || Player2.PartnerCharacter == null))
            return;

        Match.IsTrainingMode = false;
        ShaderManager.ResumeFromLogicOnlyMode();
        SceneManager.LoadMatchScene();
        Match.ResetMatch(Player1, Player2, Projectiles, Identity, matchSeed);
        Match.Telemetry.SetSlotIdentity(localSlot, Identity.SteamId, Identity.DisplayName);
        Match.Telemetry.SetSlotIdentity(peerSlot, lobby.PeerSteamId, lobby.PeerPersonaName);
        PruneUnusedCharacterSpriteSheets();

        OnlineSession.Begin(lobby.PeerSteamId, localSlot, inputDelayFrames, rollbackEnabled);
        GameState.SetState(State.Playing);
    }

    private void FinalizeMatchTelemetryIfNeeded()
    {
        if (Player1 != null && Player2 != null && !Match.Telemetry.HasRecordedCurrentMatch)
        {
            LeaderboardDatabase.RecordMatch(Match.Telemetry.FinalizeMatch(Player1, Player2));
        }
    }

    public void CleanupMatchSession()
    {
        if (GameState.CurrentState == State.GameOver ||
            (GameState.CurrentState == State.MainMenu && !IsLobbySession))
        {
            DisposeMatchSession();
        }
    }

    public void PruneUnusedCharacterSpriteSheets()
    {
        var activePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Player1?.PrimaryCharacter?.CollectTexturePaths(activePaths);
        Player1?.PartnerCharacter?.CollectTexturePaths(activePaths);
        Player2?.PrimaryCharacter?.CollectTexturePaths(activePaths);
        Player2?.PartnerCharacter?.CollectTexturePaths(activePaths);
        CharacterLoader.UnloadUnusedSpriteSheets(activePaths);
    }

    public void DisposeMatchSession(bool unloadTextures = true)
    {
        IsLobbySession = false;
        Match.Telemetry.StopTracking();
        LeaderboardDatabase.Flush();
        if (Player1 != null || Player2 != null || Sound != null)
        {
            Sound?.Dispose();
            Sound = null;
            Player1?.Dispose();
            Player2?.Dispose();
            Player1 = null;
            Player2 = null;
            if (unloadTextures)
            {
                Character.UnloadAllSpriteSheets();
            }
            Projectiles.Clear();
            VFXManager.Clear();
            PostFXManager.ResetAll();
            Match.HitstopTimer = 0f;
            CameraManager.Reset();
        }
    }

    public void DisposeAll()
    {
        OnlineSession.Disconnect();
        SteamWrapper.Shutdown();
        GeneticBalanceTrainer.StopAndWait(1500);
        LeaderboardDatabase.Flush();
        MacroTacticalModel.SharedInstance.SaveWeights();
        Player1?.Dispose();
        Player2?.Dispose();
        Player1 = null;
        Player2 = null;
        GUIEngine.Dispose();
        UIRenderer.DisposeFont();
        VFXManager.Dispose();
        PostFXManager.Dispose();
        SceneManager.Dispose();
        ShaderManager.Dispose();
        SharedTextures.Dispose();
        Projectile.UnloadAllSprites();
        Character.UnloadAllSpriteSheets();
        Sound?.Dispose();
        Sound = null;
    }
}
