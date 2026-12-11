if (args.Length > 0)
{
    if (string.Equals(args[0], "--run-online-tests", StringComparison.OrdinalIgnoreCase))
    {
        return OnlineMatchTests.RunAll();
    }
    if (string.Equals(args[0], "--run-ga-tests", StringComparison.OrdinalIgnoreCase))
    {
        return GeneticBalanceTests.RunAll();
    }
    if (string.Equals(args[0], "--run-sound-tests", StringComparison.OrdinalIgnoreCase))
    {
        return SoundBankTests.RunAll();
    }
    if (string.Equals(args[0], "--run-token-tests", StringComparison.OrdinalIgnoreCase))
    {
        return TokenIrTests.RunAll();
    }
    if (string.Equals(args[0], "--run-avalonia-tests", StringComparison.OrdinalIgnoreCase))
    {
        return AvaloniaUiTests.RunAll();
    }
    if (string.Equals(args[0], "--run-all-tests", StringComparison.OrdinalIgnoreCase))
    {
        int onlineExit = OnlineMatchTests.RunAll();
        int gaExit = GeneticBalanceTests.RunAll();
        int soundExit = SoundBankTests.RunAll();
        int tokenExit = TokenIrTests.RunAll();
        int avaloniaExit = AvaloniaUiTests.RunAll();
        return (onlineExit == 0 && gaExit == 0 && soundExit == 0 && tokenExit == 0 && avaloniaExit == 0) ? 0 : 1;
    }
}

return GameHost.Run("config.json");
