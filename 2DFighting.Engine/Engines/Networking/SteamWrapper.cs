public class SteamWrapper
{
    public SteamManager SteamManager { get; private set; }
    public SteamWorkshopManager SteamWorkshopManager { get; private set; }
    public SteamNetTransport NetTransport { get; private set; }
    public SteamLobbyManager LobbyManager { get; private set; }
    public SteamLeaderboardSync LeaderboardSync { get; private set; }
    public SteamRichPresence RichPresence { get; private set; }

    public SteamWrapper(EngineServices engineServices)
    {
        SteamManager = new SteamManager(this, engineServices.Config);
        NetTransport = new SteamNetTransport(this);
        LobbyManager = new SteamLobbyManager(this, engineServices);
        SteamWorkshopManager = new SteamWorkshopManager(this, engineServices);
        LeaderboardSync = new SteamLeaderboardSync(this);
        RichPresence = new SteamRichPresence(this);
    }

    public void Initialize() => SteamManager.Initialize();
    public void RunCallbacks() => SteamManager.RunCallbacks();
    public void Shutdown() => SteamManager.Shutdown();
}