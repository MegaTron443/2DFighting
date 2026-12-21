using System;
using System.Reflection;

static bool HasArg(string[] arguments, string flag)
{
    foreach (string arg in arguments)
    {
        if (string.Equals(arg, flag, StringComparison.OrdinalIgnoreCase))
            return true;
    }
    return false;
}

if (HasArg(args, "--no-steam"))
{
    SteamManager.RuntimeDisabled = true;
}

if (HasArg(args, "--version"))
{
    var asm = typeof(GameHost).Assembly;
    string version = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                     ?? asm.GetName().Version?.ToString()
                     ?? "1.0.0";
    Console.WriteLine($"2DFighting {version} | SteamworksCompiled={SteamManager.IsCompiledWithSteamworks}");
    return 0;
}

if (HasArg(args, "--self-check"))
{
    return GameHost.RunSelfCheck("config.json");
}

#if ENABLE_TEST_RUNNER
if (HasArg(args, "--run-online-tests")) return OnlineMatchTests.RunAll();
if (HasArg(args, "--run-ga-tests")) return GeneticBalanceTests.RunAll();
if (HasArg(args, "--run-sound-tests")) return SoundBankTests.RunAll();
if (HasArg(args, "--run-token-tests")) return TokenIrTests.RunAll();
if (HasArg(args, "--run-avalonia-tests")) return AvaloniaUiTests.RunAll();
if (HasArg(args, "--run-gui-tests")) return RaylibGuiTests.RunAll();
if (HasArg(args, "--run-all-tests"))
{
    int onlineExit = OnlineMatchTests.RunAll();
    int gaExit = GeneticBalanceTests.RunAll();
    int soundExit = SoundBankTests.RunAll();
    int tokenExit = TokenIrTests.RunAll();
    int avaloniaExit = AvaloniaUiTests.RunAll();
    int guiExit = RaylibGuiTests.RunAll();
    return (onlineExit == 0 && gaExit == 0 && soundExit == 0 && tokenExit == 0 && avaloniaExit == 0 && guiExit == 0) ? 0 : 1;
}
#else
if (HasArg(args, "--run-online-tests") ||
    HasArg(args, "--run-ga-tests") ||
    HasArg(args, "--run-sound-tests") ||
    HasArg(args, "--run-token-tests") ||
    HasArg(args, "--run-avalonia-tests") ||
    HasArg(args, "--run-gui-tests") ||
    HasArg(args, "--run-all-tests"))
{
    Console.Error.WriteLine("Test runner is excluded from release builds (compiled with IncludeTestRunner=false).");
    return 2;
}
#endif

return GameHost.Run("config.json");
