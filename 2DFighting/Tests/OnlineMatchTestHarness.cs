using System;
using System.IO;
using System.Numerics;

public sealed class SimulatedPeer : IDisposable
{
    public string Name { get; }
    public ulong LocalId { get; }
    public ulong PeerId { get; }
    public int LocalSlot { get; }
    public LoopbackEndpoint Transport { get; }
    public EngineServices Services { get; }
    public State CurrentUiState { get; set; } = State.Playing;
    public State PreviousUiState { get; set; } = State.MainMenu;
    public Func<int, ushort>? InputGenerator { get; set; }

    public SimulatedPeer(
        string name,
        ulong localId,
        ulong peerId,
        int localSlot,
        LoopbackEndpoint transport,
        AppConfig config)
    {
        Name = name;
        LocalId = localId;
        PeerId = peerId;
        LocalSlot = localSlot;
        Transport = transport;
        Services = new EngineServices(config, transport);

        RunInPeerContext(() =>
        {
            Services.Lua.Initialize();
            Services.ModManager.Initialize();
            string cacheDir = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "TestCache",
                name);
            Directory.CreateDirectory(cacheDir);
            BalanceOverrideStore.Initialize(cacheDir);
        });
    }

    public void StartOnlineMatch(
        uint matchSeed,
        int inputDelayFrames = OnlineMatchSession.DefaultInputDelayFrames,
        bool rollbackEnabled = OnlineMatchSession.DefaultRollbackEnabled,
        string p1CharId = "brawler",
        string p2CharId = "brawler")
    {
        CurrentUiState = State.Playing;
        PreviousUiState = State.ChoiceMenu;

        RunInPeerContext(() =>
        {
            int sw = PhysicsEngine.LogicalWidth;
            Vector2 spawnP1 = new Vector2(sw * 0.15f, PhysicsEngine.GroundY * 0.9f);
            Vector2 spawnP2 = new Vector2(sw * 0.85f, PhysicsEngine.GroundY * 0.9f);

            Player p1 = Player.Create("Player 1", 0, spawnP1, Services.Config, isAI: false, services: Services);
            Player p2 = Player.Create("Player 2", 1, spawnP2, Services.Config, isAI: false, services: Services);
            p1.SetOpponent(p2);
            p2.SetOpponent(p1);

            p1.ChangeCharacter(Services.Lua.CreateHeadlessCharacter(p1CharId));
            p2.ChangeCharacter(Services.Lua.CreateHeadlessCharacter(p2CharId));

            Services.Player1 = p1;
            Services.Player2 = p2;
            Services.Match.IsTrainingMode = false;
            Services.Match.CurrentMatchMode = "1v1_Online";
            Services.Match.ResetMatch(p1, p2, Services.Projectiles, Services.Identity, matchSeed);

            Services.OnlineSession.LocalInputOverride = tick =>
                InputGenerator != null ? InputGenerator(tick) : (ushort)0;

            Services.OnlineSession.Begin(PeerId, LocalSlot, inputDelayFrames, rollbackEnabled);
            Services.SteamWrapper.LobbyManager.ConfigureTestLobbyState(
                isHost: LocalSlot == 0,
                peerSteamId: PeerId,
                state: LobbySearchState.Playing);
        });
    }

    public void StepTickAndSync()
    {
        RunInPeerContext(() =>
        {
            if (GameState.CurrentState == State.Playing && Services.OnlineSession.IsActive)
            {
                GameData data = Services.CreateGameData();
                Services.OnlineSession.StepFixedTick(data);
            }
            Services.SyncSessionForCurrentState();
        });
    }

    public void SyncStateOnly()
    {
        RunInPeerContext(() =>
        {
            Services.SyncSessionForCurrentState();
        });
    }

    public T RunInPeerContext<T>(Func<T> action)
    {
        State savedCurrent = GameState.CurrentState;
        State savedPrev = GameState.PreviousState;
        PhysicsEngine.BindHeadlessInstance(Services.Physics);
        try
        {
            GameState.SetState(PreviousUiState);
            GameState.SetState(CurrentUiState);
            T result = action();
            PreviousUiState = GameState.PreviousState;
            CurrentUiState = GameState.CurrentState;
            return result;
        }
        finally
        {
            PhysicsEngine.BindHeadlessInstance(null);
            GameState.SetState(savedPrev);
            GameState.SetState(savedCurrent);
        }
    }

    public void RunInPeerContext(Action action)
    {
        RunInPeerContext(() =>
        {
            action();
            return 0;
        });
    }

    public uint ComputeChecksum()
    {
        return RunInPeerContext(() =>
        {
            if (Services.Player1 == null || Services.Player2 == null)
                return 0u;
            return SimulationSnapshot.ComputeStateChecksum(
                Services.Player1,
                Services.Player2,
                Services.Match,
                Services.Projectiles);
        });
    }

    public void Dispose()
    {
        RunInPeerContext(() =>
        {
            Services.OnlineSession.Disconnect();
            Services.DisposeMatchSession(unloadTextures: false);
        });
    }
}

public sealed class OnlineMatchTestHarness : IDisposable
{
    public LoopbackNetwork Network { get; }
    public SimulatedPeer Host { get; }
    public SimulatedPeer Guest { get; }

    public OnlineMatchTestHarness()
    {
        string cfgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
        AppConfig config = File.Exists(cfgPath) ? AppConfig.Load(cfgPath) : new AppConfig();

        Network = new LoopbackNetwork();
        Host = new SimulatedPeer("Host", LoopbackNetwork.HostId, LoopbackNetwork.GuestId, localSlot: 0, Network.HostTransport, config);
        Guest = new SimulatedPeer("Guest", LoopbackNetwork.GuestId, LoopbackNetwork.HostId, localSlot: 1, Network.GuestTransport, config);
    }

    public void StartBoth(
        uint matchSeed = 12345u,
        int inputDelayFrames = OnlineMatchSession.DefaultInputDelayFrames,
        bool rollbackEnabled = OnlineMatchSession.DefaultRollbackEnabled,
        string p1CharId = "brawler",
        string p2CharId = "brawler")
    {
        Host.StartOnlineMatch(matchSeed, inputDelayFrames, rollbackEnabled, p1CharId, p2CharId);
        Guest.StartOnlineMatch(matchSeed, inputDelayFrames, rollbackEnabled, p1CharId, p2CharId);
    }

    public void StepBothOnce(bool hostFirst = true)
    {
        if (hostFirst)
        {
            Host.StepTickAndSync();
            Guest.StepTickAndSync();
        }
        else
        {
            Guest.StepTickAndSync();
            Host.StepTickAndSync();
        }
        Network.AdvanceTick();
    }

    public bool BothReachedGameOver =>
        Host.CurrentUiState == State.GameOver && Guest.CurrentUiState == State.GameOver;

    public void Dispose()
    {
        Host.Dispose();
        Guest.Dispose();
    }
}
