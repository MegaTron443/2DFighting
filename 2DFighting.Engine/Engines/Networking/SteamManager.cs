using System;
using System.IO;
using System.Runtime.CompilerServices;
#if ENABLE_STEAMWORKS
using Steamworks;
#endif

public sealed class SteamIdentityProvider : IPlayerIdentityProvider
{
    private readonly SteamManager SteamManager;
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
#if ENABLE_STEAMWORKS
            if (SteamManager.IsInitialized)
            {
                ulong liveId = TryGetNativeSteamId();
                if (liveId != 0UL) return liveId;
            }
#endif
            return SteamManager.LocalSteamId != 0UL
                ? SteamManager.LocalSteamId
                : (_fallbackConfig?.SteamId ?? 0UL);
        }
    }

    public string DisplayName
    {
        get
        {
#if ENABLE_STEAMWORKS
            if (SteamManager.IsInitialized)
            {
                string persona = TryGetNativePersonaName();
                if (!string.IsNullOrWhiteSpace(persona))
                    return persona;
            }
#endif
            return !string.IsNullOrWhiteSpace(SteamManager.LocalPersonaName)
                ? SteamManager.LocalPersonaName
                : Environment.UserName;
        }
    }

#if ENABLE_STEAMWORKS
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ulong TryGetNativeSteamId()
    {
        try
        {
            return SteamUser.GetSteamID().m_SteamID;
        }
        catch
        {
            return 0UL;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static string TryGetNativePersonaName()
    {
        try
        {
            string persona = SteamFriends.GetPersonaName();
            return string.IsNullOrWhiteSpace(persona) ? string.Empty : persona.Trim();
        }
        catch
        {
            return string.Empty;
        }
    }
#endif
}

public class SteamManager
{
#if ENABLE_STEAMWORKS
    public static bool IsCompiledWithSteamworks => true;
#else
    public static bool IsCompiledWithSteamworks => false;
#endif

    public static bool RuntimeDisabled { get; set; }

    public bool IsInitialized { get; private set; }
    public ulong LocalSteamId { get; private set; }
    public string LocalPersonaName { get; private set; } = Environment.UserName;
    public string StatusMessage { get; private set; } = IsCompiledWithSteamworks
        ? "STEAM OFFLINE (LOCAL MODE)"
        : "LOCAL MODE (STEAM NOT INCLUDED)";

    private readonly SteamWrapper SteamWrapper;
    private readonly AppConfig? _config;

    public SteamManager(SteamWrapper steamWrapper, AppConfig? config = null)
    {
        SteamWrapper = steamWrapper;
        _config = config;
        if (config != null && config.SteamId != 0UL)
        {
            LocalSteamId = config.SteamId;
        }
    }

    private bool IsDisabledAtRuntime()
    {
        if (RuntimeDisabled) return true;
        if (_config != null && !_config.EnableSteamworks) return true;
        return IsEnvVarDisabled();
    }

    private static bool IsEnvVarDisabled()
    {
        string? raw = Environment.GetEnvironmentVariable("TWODFIGHTING_DISABLE_STEAM");
        if (string.IsNullOrWhiteSpace(raw)) return false;
        return string.Equals(raw.Trim(), "1", StringComparison.Ordinal) ||
               string.Equals(raw.Trim(), "true", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(raw.Trim(), "yes", StringComparison.OrdinalIgnoreCase);
    }

    public void Initialize()
    {
        if (IsInitialized) return;

#if ENABLE_STEAMWORKS
        if (IsDisabledAtRuntime())
        {
            IsInitialized = false;
            StatusMessage = "STEAM DISABLED (LOCAL MODE)";
            Console.WriteLine("[SteamManager] Steamworks disabled at runtime; running in local/offline mode.");
            return;
        }

        try
        {
            TryInitializeNativeSteam();
        }
        catch (DllNotFoundException ex)
        {
            IsInitialized = false;
            StatusMessage = "STEAM UNAVAILABLE (LOCAL MODE)";
            Console.WriteLine($"[SteamManager] Steam native library not found: {ex.Message}");
        }
        catch (FileNotFoundException ex)
        {
            IsInitialized = false;
            StatusMessage = "STEAM UNAVAILABLE (LOCAL MODE)";
            Console.WriteLine($"[SteamManager] Steam assembly not found: {ex.Message}");
        }
        catch (BadImageFormatException ex)
        {
            IsInitialized = false;
            StatusMessage = "STEAM UNAVAILABLE (LOCAL MODE)";
            Console.WriteLine($"[SteamManager] Steam native architecture mismatch: {ex.Message}");
        }
        catch (TypeInitializationException ex)
        {
            IsInitialized = false;
            StatusMessage = "STEAM UNAVAILABLE (LOCAL MODE)";
            Console.WriteLine($"[SteamManager] Steam type init failed: {ex.InnerException?.Message ?? ex.Message}");
        }
        catch (Exception ex)
        {
            IsInitialized = false;
            StatusMessage = "STEAM UNAVAILABLE (LOCAL MODE)";
            Console.WriteLine($"[SteamManager] Initialization failed: {ex.Message}");
        }
#else
        IsInitialized = false;
        StatusMessage = IsDisabledAtRuntime()
            ? "STEAM DISABLED (LOCAL MODE)"
            : "LOCAL MODE (STEAM NOT INCLUDED)";
#endif
    }

    public void RunCallbacks()
    {
        if (!IsInitialized) return;
#if ENABLE_STEAMWORKS
        RunNativeCallbacks();
#endif
    }

    public void Shutdown()
    {
        if (!IsInitialized) return;
#if ENABLE_STEAMWORKS
        ShutdownNativeSteam();
#else
        IsInitialized = false;
        StatusMessage = "LOCAL MODE (STEAM NOT INCLUDED)";
#endif
    }

#if ENABLE_STEAMWORKS
    [MethodImpl(MethodImplOptions.NoInlining)]
    private void TryInitializeNativeSteam()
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

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void RunNativeCallbacks()
    {
        SteamAPI.RunCallbacks();
        SteamWrapper.LeaderboardSync.Pump();
        SteamWrapper.LobbyManager.Tick();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void ShutdownNativeSteam()
    {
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
#endif
}
