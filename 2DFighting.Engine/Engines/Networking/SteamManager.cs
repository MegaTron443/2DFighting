using System;
using Steamworks;

public sealed class SteamIdentityProvider : IPlayerIdentityProvider
{
    private SteamManager SteamManager;
    private readonly AppConfig? _fallbackConfig;

    public SteamIdentityProvider(SteamWrapper steamWrapper, AppConfig? fallbackConfig = null)
    {
        _fallbackConfig = fallbackConfig;
        SteamManager = steamWrapper.SteamManager;
    }

    public ulong SteamId
    {
        get
        {
            if (SteamManager.IsInitialized)
            {
                ulong liveId = SteamUser.GetSteamID().m_SteamID;
                if (liveId != 0UL) return liveId;
            }
            return SteamManager.LocalSteamId != 0UL
                ? SteamManager.LocalSteamId
                : (_fallbackConfig?.SteamId ?? 0UL);
        }
    }

    public string DisplayName
    {
        get
        {
            if (SteamManager.IsInitialized)
            {
                string persona = SteamFriends.GetPersonaName();
                if (!string.IsNullOrWhiteSpace(persona))
                    return persona.Trim();
            }
            return !string.IsNullOrWhiteSpace(SteamManager.LocalPersonaName)
                ? SteamManager.LocalPersonaName
                : Environment.UserName;
        }
    }
}

public class SteamManager
{
    public bool IsInitialized { get; private set; }
    public ulong LocalSteamId { get; private set; }
    public string LocalPersonaName { get; private set; } = Environment.UserName;
    public string StatusMessage { get; private set; } = "STEAM OFFLINE (LOCAL MODE)";
    private readonly SteamWrapper SteamWrapper;
    

    public SteamManager(SteamWrapper steamWrapper)
    {
        SteamWrapper = steamWrapper;
    }

    public void Initialize()
    {
        if (IsInitialized) return;

        try
        {
            if (!SteamAPI.Init())
            {
                StatusMessage = "STEAM NOT RUNNING (LOCAL MODE)";
                Console.WriteLine("[SteamManager] SteamAPI.Init() returned false; running in local/offline mode.");
                return;
            }

            IsInitialized = true;
            LocalSteamId = SteamUser.GetSteamID().m_SteamID;
            string persona = SteamFriends.GetPersonaName();
            LocalPersonaName = string.IsNullOrWhiteSpace(persona) ? Environment.UserName : persona.Trim();
            StatusMessage = $"STEAM CONNECTED ({LocalPersonaName})";

            SteamNetworkingUtils.InitRelayNetworkAccess();
            SteamWrapper.NetTransport.Initialize();
            SteamWrapper.LobbyManager.Initialize();
            SteamWrapper.SteamWorkshopManager.Initialize();
            SteamWrapper.LeaderboardSync.Initialize();
            SteamWrapper.RichPresence.Initialize();

            Console.WriteLine($"[SteamManager] Initialized Steamworks for '{LocalPersonaName}' ({LocalSteamId}).");
        }
        catch (DllNotFoundException ex)
        {
            IsInitialized = false;
            StatusMessage = "STEAM SDK DLL MISSING (LOCAL MODE)";
            Console.WriteLine($"[SteamManager] Steam native library not found: {ex.Message}");
        }
        catch (Exception ex)
        {
            IsInitialized = false;
            StatusMessage = "STEAM INIT FAILED (LOCAL MODE)";
            Console.WriteLine($"[SteamManager] Initialization failed: {ex.Message}");
        }
    }

    public void RunCallbacks()
    {
        if (!IsInitialized) return;

        SteamAPI.RunCallbacks();
        SteamWrapper.LeaderboardSync.Pump();
        SteamWrapper.LobbyManager.Tick();
    }

    public void Shutdown()
    {
        if (!IsInitialized) return;

        try
        {
            SteamWrapper.RichPresence.Clear();
            SteamWrapper.LobbyManager.Shutdown();
            SteamWrapper.SteamWorkshopManager.Shutdown();
            SteamWrapper.NetTransport.Shutdown();
            SteamWrapper.LeaderboardSync.Shutdown();
            SteamAPI.Shutdown();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SteamManager] Shutdown error: {ex.Message}");
        }
        finally
        {
            IsInitialized = false;
            StatusMessage = "STEAM SHUTDOWN";
        }
    }
}
