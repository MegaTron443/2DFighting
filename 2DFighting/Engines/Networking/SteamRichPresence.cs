using System;
using Steamworks;

public class SteamRichPresence
{
    private readonly SteamWrapper _steamWrapper;
    private SteamManager SteamManager => _steamWrapper.SteamManager;
    private SteamLobbyManager LobbyManager => _steamWrapper.LobbyManager;

    private string _lastStatus = string.Empty;
    private string _lastConnect = string.Empty;

    public SteamRichPresence(SteamWrapper steamWrapper)
    {
        _steamWrapper = steamWrapper;
    }

    public void Initialize()
    {
        _lastStatus = string.Empty;
        _lastConnect = string.Empty;
    }

    public void UpdateForSession(EngineServices services)
    {
        if (!SteamManager.IsInitialized) return;

        string status = ComputeStatusString(services);
        string connect = LobbyManager.IsInMatchLobby && LobbyManager.CurrentLobbyId != 0UL
            ? $"+connect_lobby {LobbyManager.CurrentLobbyId}"
            : string.Empty;

        if (!string.Equals(status, _lastStatus, StringComparison.Ordinal))
        {
            _lastStatus = status;
            SteamFriends.SetRichPresence("status", status);
            SteamFriends.SetRichPresence("steam_display", "#StatusFull");
        }

        if (!string.Equals(connect, _lastConnect, StringComparison.Ordinal))
        {
            _lastConnect = connect;
            SteamFriends.SetRichPresence("connect", connect);
        }
    }

    public void Clear()
    {
        if (!SteamManager.IsInitialized) return;
        _lastStatus = string.Empty;
        _lastConnect = string.Empty;
        SteamFriends.ClearRichPresence();
    }

    private string ComputeStatusString(EngineServices services)
    {
        switch (GameState.CurrentState)
        {
            case State.MainMenu:
                if (LobbyManager.State == LobbySearchState.Searching ||
                    LobbyManager.State == LobbySearchState.Hosting)
                {
                    return string.Equals(LobbyManager.QueuedMode, "2v2", StringComparison.OrdinalIgnoreCase)
                        ? "Queuing 2v2"
                        : "Queuing 1v1";
                }
                if (services.CameraManager.CurrentLobbyRoom == LobbyRoom.BottomTraining)
                    return "In Training Lab";
                return "In Lobby (Sparring)";

            case State.ChoiceMenu:
                return LobbyManager.IsInMatchLobby
                    ? "Online Lobby: Selecting Fighter"
                    : "Selecting Fighter";

            case State.Playing:
                string p1Name = services.Player1?.CurrentCharacter?.Name ?? "Fighter 1";
                string p2Name = services.Player2?.CurrentCharacter?.Name ?? "Fighter 2";
                if (services.OnlineSession.IsActive)
                    return $"Online Match: {p1Name} vs {p2Name}";
                if (services.Match.IsTrainingMode)
                    return $"AI Training: {p1Name} vs {p2Name}";
                return $"In Match: {p1Name} vs {p2Name}";

            case State.Paused:
                return "Match Paused";

            case State.GameOver:
                return "Post-Match Results";

            case State.Settings:
                return "Configuring Settings";

            default:
                return "In Menus";
        }
    }
}
