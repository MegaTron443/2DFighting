using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using MoonSharp.Interpreter;

public static class OnlineMatchTests
{
    public static int RunAll()
    {
        PhysicsEngine.IsHeadlessThread = false;

        var tests = new (string Name, Func<(bool Passed, string Details)> Run)[]
        {
            ("RollbackAcrossFinalRoundTransition_DoesNotSkipGameOverOrResumeCombat", Test1_RollbackAcrossFinalRoundTransition),
            ("AsymmetricLatencyEndOfMatch_BothPeersReachGameOverWithoutStallOr5003", Test2_AsymmetricLatencyEndOfMatch),
            ("SpeculativeChecksumDuringRollback_DoesNotTriggerFalseDesync", Test3_SpeculativeChecksumDuringRollback),
            ("PeerLeavesLobbyDuringActiveMatch_HostDoesNotReopenQueuingLobbyOrHang", Test4_PeerLeavesLobbyDuringActiveMatch),
            ("HardDisconnectTimeout_StalledPeerRecoversCleanlyInsteadOfFreezingForever", Test5_HardDisconnectTimeout),
            ("PacketLossRecoveryViaAckTick_And_FullRealLuaMatchToGameOver", Test6_PacketLossRecoveryAndFullMatch),
            ("LuaDeterminism_PreludeGlobals_And_PriestAbyssalHeresyRollback", Test7_LuaDeterminismPreludeAndAbyssalRollback),
            ("ProjectileSpriteResolution_And_RollbackMaterialPreservation", Test8_ProjectileSpriteResolutionAndRollbackMaterialPreservation),
        };

        int failed = 0;
        foreach (var (name, run) in tests)
        {
            try
            {
                var (passed, details) = run();
                if (passed)
                {
                    Console.WriteLine($"[PASS] {name}: {details}");
                }
                else
                {
                    failed++;
                    Console.WriteLine($"[FAIL] {name}: {details}");
                }
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine($"[FAIL] {name}: Exception: {ex}");
            }
        }

        Console.WriteLine($"\nSummary: {tests.Length - failed}/{tests.Length} passed, {failed} failed.");
        return failed == 0 ? 0 : 1;
    }

    private static void FailIf(List<string> errors, bool condition, string message)
    {
        if (condition) errors.Add(message);
    }

    private static ushort AttackScriptForHost(int tick)
    {
        // Hold Right continuously to close distance and cycle high-damage non-overlapping moves:
        // - KeyRight (plasma_shot, 14-18 dmg, full screen): phase 0
        // - KeyTop (quick_jab, 10 dmg): phase 25, 80
        // - KeyTop | KeyBottom (guard_crush, 28-38 dmg): phase 45
        // - KeyBottom (low_sweep, 18 dmg): phase 65
        ushort bits = (ushort)NetInputBits.Right;
        int phase = tick % 90;
        if (phase == 0)
            bits |= (ushort)NetInputBits.KeyRight;
        else if (phase == 25 || phase == 80)
            bits |= (ushort)NetInputBits.KeyTop;
        else if (phase == 45)
            bits |= (ushort)(NetInputBits.KeyTop | NetInputBits.KeyBottom);
        else if (phase == 65)
            bits |= (ushort)NetInputBits.KeyBottom;
        return bits;
    }

    private static (bool Passed, string Details) Test1_RollbackAcrossFinalRoundTransition()
    {
        using var harness = new OnlineMatchTestHarness();
        harness.Network.HostToGuestDelayTicks = 2;
        harness.Network.GuestToHostDelayTicks = 2;

        harness.Host.InputGenerator = AttackScriptForHost;
        harness.Guest.InputGenerator = _ => 0;

        harness.StartBoth(matchSeed: 424242u, inputDelayFrames: 2, rollbackEnabled: true);

        bool enteredFinalTransition = false;
        int lastHostP1Rounds = 0;
        for (int step = 0; step < 5000; step++)
        {
            harness.StepBothOnce();

            var hostP1 = harness.Host.Services.Player1;
            if (hostP1 != null)
            {
                lastHostP1Rounds = hostP1.RoundsWon;
            }
            if (hostP1 != null &&
                hostP1.RoundsWon >= MatchManager.RoundsToWin &&
                harness.Host.Services.Match.RoundTransitionTimer > 0f &&
                harness.Host.Services.Match.RoundTransitionTimer <= 0.12f)
            {
                enteredFinalTransition = true;
                break;
            }
        }

        if (!enteredFinalTransition)
        {
            return (false, $"Setup failed: did not reach final round transition within 5000 ticks (P1 RoundsWon={lastHostP1Rounds}, Transition={harness.Host.Services.Match.RoundTransitionTimer:F3}).");
        }

        harness.Guest.InputGenerator = _ => (ushort)NetInputBits.Left;
        harness.Network.HoldGuestToHost = true;

        int preReleaseHostTick = harness.Host.Services.OnlineSession.CurrentTick;
        int extraTicks = 0;
        for (int i = 0; i < 8; i++)
        {
            harness.StepBothOnce();
            if (harness.Host.Services.Player1 != null)
            {
                lastHostP1Rounds = harness.Host.Services.Player1.RoundsWon;
            }
            extraTicks++;
            if (harness.Host.Services.Match.RoundTransitionTimer <= 0f)
            {
                // Advance 1 more tick while held so Host speculatively crosses final transition
                harness.StepBothOnce();
                if (harness.Host.Services.Player1 != null)
                {
                    lastHostP1Rounds = harness.Host.Services.Player1.RoundsWon;
                }
                extraTicks++;
                break;
            }
        }

        harness.Network.ReleaseHeldPackets();

        for (int i = 0; i < 120 && !harness.BothReachedGameOver; i++)
        {
            harness.StepBothOnce();
            if (harness.Host.Services.Player1 != null)
            {
                lastHostP1Rounds = harness.Host.Services.Player1.RoundsWon;
            }
        }

        var errors = new List<string>();
        string hostWinner = harness.Host.Services.Match.MatchWinnerText;
        string guestWinner = harness.Guest.Services.Match.MatchWinnerText;

        FailIf(errors, harness.Host.Services.OnlineSession.RollbackCount <= 0,
            $"Expected Host RollbackCount > 0 (got {harness.Host.Services.OnlineSession.RollbackCount})");
        FailIf(errors, harness.Host.CurrentUiState != State.GameOver,
            $"Host stuck in {harness.Host.CurrentUiState} instead of State.GameOver (Transition={harness.Host.Services.Match.RoundTransitionTimer:F3}, P1Rounds={lastHostP1Rounds})");
        FailIf(errors, harness.Guest.CurrentUiState != State.GameOver,
            $"Guest stuck in {harness.Guest.CurrentUiState} instead of State.GameOver");
        FailIf(errors, !harness.Host.Services.Match.IsMatchOver,
            "Host Match.IsMatchOver was false");
        FailIf(errors, lastHostP1Rounds != MatchManager.RoundsToWin,
            $"Expected P1 RoundsWon == {MatchManager.RoundsToWin}, got {lastHostP1Rounds}");
        FailIf(errors, string.IsNullOrEmpty(hostWinner) || hostWinner != guestWinner,
            $"Winner mismatch: Host='{hostWinner}', Guest='{guestWinner}'");
        FailIf(errors, harness.Host.Services.OnlineSession.DesyncDetected || harness.Guest.Services.OnlineSession.DesyncDetected,
            $"DesyncDetected: Host={harness.Host.Services.OnlineSession.DesyncDetected}, Guest={harness.Guest.Services.OnlineSession.DesyncDetected}");
        FailIf(errors, harness.Network.TotalPostDisconnectSends > 0,
            $"PostDisconnectSends={harness.Network.TotalPostDisconnectSends}");

        return (errors.Count == 0,
            errors.Count == 0
                ? $"Host rolled back {harness.Host.Services.OnlineSession.RollbackCount}x at tick ~{preReleaseHostTick}+{extraTicks}, both reached GameOver ('{hostWinner}')."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test2_AsymmetricLatencyEndOfMatch()
    {
        using var harness = new OnlineMatchTestHarness();
        harness.Network.HostToGuestDelayTicks = 1;
        harness.Network.GuestToHostDelayTicks = 5;

        harness.Host.InputGenerator = AttackScriptForHost;
        harness.Guest.InputGenerator = tick => (tick % 37) == 0 ? (ushort)NetInputBits.Crouch : (ushort)0;

        harness.StartBoth(matchSeed: 777111u, inputDelayFrames: 2, rollbackEnabled: true);

        for (int step = 0; step < 5000 && !harness.BothReachedGameOver; step++)
        {
            int lead = harness.Guest.Services.OnlineSession.CurrentTick - harness.Host.Services.OnlineSession.CurrentTick;
            if (harness.Guest.CurrentUiState == State.Playing && lead < 5)
            {
                harness.Guest.StepTickAndSync();
            }
            harness.StepBothOnce(hostFirst: false);
        }

        var errors = new List<string>();

        FailIf(errors, harness.Host.CurrentUiState != State.GameOver,
            $"Host in {harness.Host.CurrentUiState} (stalled={harness.Host.Services.OnlineSession.IsStalledWaitingForPeer})");
        FailIf(errors, harness.Guest.CurrentUiState != State.GameOver,
            $"Guest in {harness.Guest.CurrentUiState} (stalled={harness.Guest.Services.OnlineSession.IsStalledWaitingForPeer})");
        FailIf(errors, harness.Host.Services.OnlineSession.IsStalledWaitingForPeer || harness.Guest.Services.OnlineSession.IsStalledWaitingForPeer,
            "A peer remained stalled waiting for peer");
        FailIf(errors, harness.Network.TotalPostDisconnectSends > 0,
            $"PostDisconnectSends={harness.Network.TotalPostDisconnectSends} (triggers Steam 5003!)");
        FailIf(errors, string.IsNullOrEmpty(harness.Host.Services.Match.MatchWinnerText) ||
                       harness.Host.Services.Match.MatchWinnerText != harness.Guest.Services.Match.MatchWinnerText,
            $"Winner mismatch: Host='{harness.Host.Services.Match.MatchWinnerText}', Guest='{harness.Guest.Services.Match.MatchWinnerText}'");
        FailIf(errors, harness.Host.Services.OnlineSession.DesyncDetected || harness.Guest.Services.OnlineSession.DesyncDetected,
            $"DesyncDetected: Host={harness.Host.Services.OnlineSession.DesyncDetected}, Guest={harness.Guest.Services.OnlineSession.DesyncDetected}");

        return (errors.Count == 0,
            errors.Count == 0
                ? $"Both reached GameOver cleanly with 0 post-disconnect sends (winner='{harness.Host.Services.Match.MatchWinnerText}')."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test3_SpeculativeChecksumDuringRollback()
    {
        using var harness = new OnlineMatchTestHarness();
        harness.Network.HostToGuestDelayTicks = 4;
        harness.Network.GuestToHostDelayTicks = 4;

        harness.Host.InputGenerator = AttackScriptForHost;
        harness.Guest.InputGenerator = tick => ((tick / 3) % 2 == 0) ? (ushort)NetInputBits.Left : (ushort)NetInputBits.KeyBottom;

        harness.StartBoth(matchSeed: 999333u, inputDelayFrames: 2, rollbackEnabled: true);

        for (int i = 0; i < 420; i++)
        {
            harness.StepBothOnce();
        }

        harness.Network.HostToGuestDelayTicks = 0;
        harness.Network.GuestToHostDelayTicks = 0;
        harness.Host.InputGenerator = _ => 0;
        harness.Guest.InputGenerator = _ => 0;
        for (int i = 0; i < 15; i++)
        {
            harness.StepBothOnce();
        }

        var errors = new List<string>();
        int totalRollbacks = harness.Host.Services.OnlineSession.RollbackCount + harness.Guest.Services.OnlineSession.RollbackCount;
        uint hostHash = harness.Host.ComputeChecksum();
        uint guestHash = harness.Guest.ComputeChecksum();

        FailIf(errors, totalRollbacks <= 0, $"Expected rollbacks > 0, got {totalRollbacks}");
        FailIf(errors, harness.Host.Services.OnlineSession.DesyncDetected || harness.Guest.Services.OnlineSession.DesyncDetected,
            $"False desync triggered! HostDesync={harness.Host.Services.OnlineSession.DesyncDetected}, GuestDesync={harness.Guest.Services.OnlineSession.DesyncDetected}");
        FailIf(errors, hostHash != guestHash,
            $"Checksum mismatch after rollback settle: Host=0x{hostHash:X8}, Guest=0x{guestHash:X8}");

        return (errors.Count == 0,
            errors.Count == 0
                ? $"Rollbacks={totalRollbacks}, zero false desyncs, checksums match (0x{hostHash:X8})."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test4_PeerLeavesLobbyDuringActiveMatch()
    {
        using var harness = new OnlineMatchTestHarness();
        harness.StartBoth(matchSeed: 12345u, inputDelayFrames: 2, rollbackEnabled: true);

        for (int i = 0; i < 20; i++)
        {
            harness.StepBothOnce();
        }

        var lobbyPre = new SteamLobbyManager(harness.Host.Services.SteamWrapper, harness.Host.Services);
        lobbyPre.ConfigureTestLobbyState(isHost: true, peerSteamId: LoopbackNetwork.GuestId, state: LobbySearchState.MatchedInLobby);
        lobbyPre.HandlePeerLeftLobby(LoopbackNetwork.GuestId);

        var hostLobby = harness.Host.Services.SteamWrapper.LobbyManager;
        harness.Host.RunInPeerContext(() =>
        {
            hostLobby.HandlePeerLeftLobby(LoopbackNetwork.GuestId);
        });
        harness.Host.SyncStateOnly();

        for (int i = 0; i < 10; i++)
        {
            harness.Host.StepTickAndSync();
            harness.Network.AdvanceTick();
        }

        var errors = new List<string>();
        FailIf(errors, lobbyPre.State != LobbySearchState.Hosting,
            $"Expected pre-match lobby to return to Hosting, got {lobbyPre.State}");
        FailIf(errors, hostLobby.State == LobbySearchState.Hosting,
            "Host lobby wrongly re-opened to Hosting ('queuing') while Host was in active match!");
        FailIf(errors, hostLobby.State != LobbySearchState.Idle,
            $"Expected Host lobby State.Idle after in-match departure, got {hostLobby.State}");
        FailIf(errors, !harness.Host.Services.OnlineSession.PeerDisconnected,
            "Host OnlineSession.PeerDisconnected was false");
        FailIf(errors, harness.Host.Services.OnlineSession.IsActive,
            "Host OnlineSession stayed active after peer left lobby");
        FailIf(errors, harness.Host.CurrentUiState != State.GameOver,
            $"Host remained in {harness.Host.CurrentUiState} instead of exiting to GameOver");
        FailIf(errors, harness.Host.Services.Match.MatchWinnerText != "OPPONENT DISCONNECTED",
            $"Unexpected MatchWinnerText: '{harness.Host.Services.Match.MatchWinnerText}'");
        FailIf(errors, harness.Network.PostDisconnectSendsFromHost > 0,
            $"Host sent {harness.Network.PostDisconnectSendsFromHost} packets after disconnect");

        return (errors.Count == 0,
            errors.Count == 0
                ? $"Host exited cleanly to GameOver ('{harness.Host.Services.Match.MatchWinnerText}'), lobby State=Idle, 0 stray sends."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test5_HardDisconnectTimeout()
    {
        using var harness = new OnlineMatchTestHarness();
        harness.StartBoth(matchSeed: 555666u, inputDelayFrames: 2, rollbackEnabled: true);

        for (int i = 0; i < 20; i++)
        {
            harness.StepBothOnce();
        }

        harness.Network.DropPredicate = pkt => pkt.SenderId == LoopbackNetwork.GuestId;

        bool sawStall = false;
        int timeoutLimit = 300 + 30;
        for (int i = 0; i < timeoutLimit; i++)
        {
            harness.Host.StepTickAndSync();
            harness.Network.AdvanceTick();
            if (harness.Host.Services.OnlineSession.IsStalledWaitingForPeer)
                sawStall = true;
            if (harness.Host.CurrentUiState == State.GameOver)
                break;
        }

        int sendsBeforeExtra = harness.Network.PostDisconnectSendsFromHost;
        for (int i = 0; i < 20; i++)
        {
            harness.Host.StepTickAndSync();
            harness.Network.AdvanceTick();
        }

        var errors = new List<string>();
        FailIf(errors, !sawStall, "Expected Host to enter IsStalledWaitingForPeer before timing out");
        FailIf(errors, !harness.Host.Services.OnlineSession.PeerDisconnected,
            "Host never timed out (PeerDisconnected == false, infinite stall!)");
        FailIf(errors, harness.Host.Services.OnlineSession.IsActive,
            "Host OnlineSession remained active after stall timeout (infinite stall!)");
        FailIf(errors, harness.Host.CurrentUiState != State.GameOver,
            $"Host remained stuck in {harness.Host.CurrentUiState} after peer dropped");
        FailIf(errors, string.IsNullOrEmpty(harness.Host.Services.Match.MatchWinnerText),
            "Host MatchWinnerText was empty on disconnect timeout");
        FailIf(errors, harness.Network.PostDisconnectSendsFromHost > sendsBeforeExtra,
            "Host kept sending packets after stall timeout disconnect");

        return (errors.Count == 0,
            errors.Count == 0
                ? $"Host stalled then timed out cleanly into GameOver ('{harness.Host.Services.Match.MatchWinnerText}')."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test6_PacketLossRecoveryAndFullMatch()
    {
        using var harness = new OnlineMatchTestHarness();
        harness.Network.HostToGuestDelayTicks = 2;
        harness.Network.GuestToHostDelayTicks = 2;

        int droppedGuestBundles = 0;
        harness.Network.DropPredicate = pkt =>
        {
            if (pkt.SenderId == LoopbackNetwork.GuestId &&
                pkt.Kind == LoopbackPacketKind.InputBundle &&
                pkt.LatestTick >= 82 && pkt.LatestTick <= 86)
            {
                droppedGuestBundles++;
                return true;
            }
            return false;
        };

        harness.Host.InputGenerator = AttackScriptForHost;
        harness.Guest.InputGenerator = tick => (tick % 41) == 0 ? (ushort)NetInputBits.Crouch : (ushort)0;

        harness.StartBoth(matchSeed: 888999u, inputDelayFrames: 2, rollbackEnabled: true);

        for (int step = 0; step < 5000 && !harness.BothReachedGameOver; step++)
        {
            harness.StepBothOnce();
        }

        var errors = new List<string>();
        FailIf(errors, droppedGuestBundles < 5, $"Expected >= 5 dropped Guest InputBundles, saw {droppedGuestBundles}");
        FailIf(errors, harness.Host.CurrentUiState != State.GameOver,
            $"Host stuck in {harness.Host.CurrentUiState} (stalled={harness.Host.Services.OnlineSession.IsStalledWaitingForPeer}, tick={harness.Host.Services.OnlineSession.CurrentTick})");
        FailIf(errors, harness.Guest.CurrentUiState != State.GameOver,
            $"Guest stuck in {harness.Guest.CurrentUiState} (stalled={harness.Guest.Services.OnlineSession.IsStalledWaitingForPeer}, tick={harness.Guest.Services.OnlineSession.CurrentTick})");
        FailIf(errors, string.IsNullOrEmpty(harness.Host.Services.Match.MatchWinnerText) ||
                       harness.Host.Services.Match.MatchWinnerText != harness.Guest.Services.Match.MatchWinnerText,
            $"Winner mismatch: Host='{harness.Host.Services.Match.MatchWinnerText}', Guest='{harness.Guest.Services.Match.MatchWinnerText}'");
        FailIf(errors, harness.Host.Services.OnlineSession.DesyncDetected || harness.Guest.Services.OnlineSession.DesyncDetected,
            $"DesyncDetected: Host={harness.Host.Services.OnlineSession.DesyncDetected}, Guest={harness.Guest.Services.OnlineSession.DesyncDetected}");
        FailIf(errors, harness.Network.TotalPostDisconnectSends > 0,
            $"PostDisconnectSends={harness.Network.TotalPostDisconnectSends}");

        return (errors.Count == 0,
            errors.Count == 0
                ? $"Recovered from {droppedGuestBundles} dropped bundles and finished full match cleanly ('{harness.Host.Services.Match.MatchWinnerText}')."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test7_LuaDeterminismPreludeAndAbyssalRollback()
    {
        var errors = new List<string>();
        bool prevHeadless = PhysicsEngine.IsHeadlessThread;
        bool prevSuppress = PhysicsEngine.SuppressPresentation;

        try
        {
            PhysicsEngine.IsHeadlessThread = true;
            PhysicsEngine.SuppressPresentation = true;

            // 1. Fresh headless LuaEngine WITHOUT Initialize() still installs deterministic math.random + shared prelude
            var dummyModMgr = new ModManager(null!);
            var rawLua = new LuaEngine(dummyModMgr, isHeadless: true);
            PhysicsEngine.SeedRng(424242u);
            double r1a = LuaEngine.DoStringSandboxed(rawLua.ScriptRuntime, "return math.random()", null, "det_test").Number;
            double r2a = LuaEngine.DoStringSandboxed(rawLua.ScriptRuntime, "return Clamp(12, 0, 5) + Lerp(10, 20, 0.5) + SmoothStep(1)", null, "prelude_test").Number;

            PhysicsEngine.SeedRng(424242u);
            double r1b = LuaEngine.DoStringSandboxed(rawLua.ScriptRuntime, "return math.random()", null, "det_test_b").Number;
            FailIf(errors, Math.Abs(r1a - r1b) > 1e-12, $"Headless math.random() not deterministic: {r1a} vs {r1b}");
            FailIf(errors, Math.Abs(r2a - 21.0) > 1e-6, $"Shared prelude helpers check failed: got {r2a}, expected 21");

            // 2. Audit all character Lua files: shared prelude usage, standardized callbacks, and headless load
            string charDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Scripts", "characters");
            string[] luaFiles = Directory.Exists(charDir) ? Directory.GetFiles(charDir, "*.lua") : Array.Empty<string>();
            Array.Sort(luaFiles, StringComparer.OrdinalIgnoreCase);
            FailIf(errors, luaFiles.Length < 8, $"Expected >= 8 character Lua scripts, found {luaFiles.Length}");

            var dupHelperRegex = new Regex(@"function\s+(Clamp|Lerp|SmoothStep|LerpPart|FacingDir|PlaySkillSfx)\b", RegexOptions.Compiled);
            var badHitSigRegex = new Regex(@"on_hit\s*=\s*function\s*\(\s*(?!player\s*,\s*target\b)", RegexOptions.Compiled);
            var badCounterRegex = new Regex(@"on_(counter|blockbreak)\s*=\s*function\s*\(\s*(?!player\s*,\s*target\s*\))", RegexOptions.Compiled);

            foreach (string file in luaFiles)
            {
                string fileName = Path.GetFileName(file);
                string charId = Path.GetFileNameWithoutExtension(file);
                string text = File.ReadAllText(file);

                if (dupHelperRegex.IsMatch(text))
                    errors.Add($"{fileName}: still defines duplicated local prelude helper.");
                if (badHitSigRegex.IsMatch(text))
                    errors.Add($"{fileName}: has non-standard on_hit signature (expected (player, target, ...)).");
                if (badCounterRegex.IsMatch(text))
                    errors.Add($"{fileName}: has non-standard on_counter/on_blockbreak signature (expected (player, target)).");

                Character ch = rawLua.CreateHeadlessCharacter(charId);
                if (ch == null || ch.Skills.Count == 0)
                    errors.Add($"{fileName}: failed headless creation via shared prelude.");
            }
        }
        finally
        {
            PhysicsEngine.IsHeadlessThread = prevHeadless;
            PhysicsEngine.SuppressPresentation = prevSuppress;
        }

        // 3. Snapshot + rollback resimulation of Priest's Abyssal_Heresy (math.random + projectile trajectory)
        using var harness = new OnlineMatchTestHarness();
        harness.Network.HostToGuestDelayTicks = 4;
        harness.Network.GuestToHostDelayTicks = 4;

        harness.Host.InputGenerator = tick => (tick % 40) < 2 ? (ushort)NetInputBits.KeyLeft : (ushort)NetInputBits.Right;
        harness.Guest.InputGenerator = tick => (tick % 25) < 4 ? (ushort)NetInputBits.Left : (ushort)0;

        harness.StartBoth(
            matchSeed: 771199u,
            inputDelayFrames: 1,
            rollbackEnabled: true,
            p1CharId: "priest",
            p2CharId: "brawler");

        for (int step = 0; step < 24 && !harness.BothReachedGameOver; step++)
        {
            harness.StepBothOnce();
        }

        // Flush in-flight input packets so both peers confirm up to the same tick while tentacles are active.
        harness.Network.HostToGuestDelayTicks = 0;
        harness.Network.GuestToHostDelayTicks = 0;
        harness.Host.InputGenerator = _ => 0;
        harness.Guest.InputGenerator = _ => 0;
        for (int i = 0; i < 10 && !harness.BothReachedGameOver; i++)
        {
            harness.StepBothOnce();
        }

        // Continue with latency & inputs to test mid-combat rollbacks across tentacle expiry and follow-up skills.
        harness.Network.HostToGuestDelayTicks = 4;
        harness.Network.GuestToHostDelayTicks = 4;
        harness.Host.InputGenerator = tick => (tick % 40) < 2 ? (ushort)NetInputBits.KeyLeft : (ushort)NetInputBits.Right;
        harness.Guest.InputGenerator = tick => (tick % 25) < 4 ? (ushort)NetInputBits.Left : (ushort)0;
        for (int step = 0; step < 150 && !harness.BothReachedGameOver; step++)
        {
            harness.StepBothOnce();
        }

        harness.Network.HostToGuestDelayTicks = 0;
        harness.Network.GuestToHostDelayTicks = 0;
        harness.Host.InputGenerator = _ => 0;
        harness.Guest.InputGenerator = _ => 0;
        for (int i = 0; i < 15 && !harness.BothReachedGameOver; i++)
        {
            harness.StepBothOnce();
        }

        uint hostHash = 0;
        uint guestHash = 0;
        ulong hostRng = 0;
        ulong guestRng = 0;
        int hostHp1 = 0, guestHp1 = 0;
        int hostProjCount = 0, guestProjCount = 0;
        harness.Host.RunInPeerContext(() =>
        {
            hostHash = SimulationSnapshot.ComputeStateChecksum(
                harness.Host.Services.Player1!,
                harness.Host.Services.Player2!,
                harness.Host.Services.Match,
                harness.Host.Services.Projectiles);
            hostRng = harness.Host.Services.Match.Rng.State;
            hostHp1 = harness.Host.Services.Player1!.Health;
            hostProjCount = harness.Host.Services.Projectiles.ActiveProjectiles.Count;
        });
        harness.Guest.RunInPeerContext(() =>
        {
            guestHash = SimulationSnapshot.ComputeStateChecksum(
                harness.Guest.Services.Player1!,
                harness.Guest.Services.Player2!,
                harness.Guest.Services.Match,
                harness.Guest.Services.Projectiles);
            guestRng = harness.Guest.Services.Match.Rng.State;
            guestHp1 = harness.Guest.Services.Player1!.Health;
            guestProjCount = harness.Guest.Services.Projectiles.ActiveProjectiles.Count;
        });

        int totalRollbacks = harness.Host.Services.OnlineSession.RollbackCount + harness.Guest.Services.OnlineSession.RollbackCount;
        FailIf(errors, totalRollbacks == 0, "Expected rollbacks during asymmetric/delayed Priest Abyssal_Heresy test.");
        FailIf(errors, harness.Host.Services.OnlineSession.DesyncDetected || harness.Guest.Services.OnlineSession.DesyncDetected,
            $"Desync detected during Priest Abyssal_Heresy rollback: Host={harness.Host.Services.OnlineSession.DesyncDetected}, Guest={harness.Guest.Services.OnlineSession.DesyncDetected}");
        FailIf(errors, hostHash != guestHash, $"Checksum mismatch after rollback: Host=0x{hostHash:X8}, Guest=0x{guestHash:X8}");
        FailIf(errors, hostRng != guestRng, $"Match RNG state diverged: Host=0x{hostRng:X16}, Guest=0x{guestRng:X16}");
        FailIf(errors, hostHp1 != guestHp1, $"Priest HP diverged (Abyssal self-cost): Host={hostHp1}, Guest={guestHp1}");
        FailIf(errors, hostProjCount != guestProjCount, $"Active projectile count diverged: Host={hostProjCount}, Guest={guestProjCount}");

        return (errors.Count == 0,
            errors.Count == 0
                ? $"Prelude + 8 Lua fighters valid; Priest Abyssal_Heresy rolled back {totalRollbacks}x with 0 desyncs (checksum=0x{hostHash:X8}, rng=0x{hostRng:X16})."
                : string.Join(" | ", errors));
    }

    private static (bool Passed, string Details) Test8_ProjectileSpriteResolutionAndRollbackMaterialPreservation()
    {
        var errors = new List<string>();
        string originalCwd = Environment.CurrentDirectory;
        bool prevSuppress = PhysicsEngine.SuppressPresentation;
        bool prevHeadless = PhysicsEngine.IsHeadlessThread;

        var services = new EngineServices(new AppConfig());
        try
        {
            services.ModManager.Initialize();

            Environment.CurrentDirectory = Path.GetTempPath();

            string? arrow = Projectile.ResolveSpritePath("Assets/Characters/vesper/Arrow.png", services.ModManager);
            string? rift = Projectile.ResolveSpritePath("Assets/Characters/chronos/Rift.png", services.ModManager);
            string? chakram = Projectile.ResolveSpritePath("Assets/Characters/phantom/Chackram_Projectile.png", services.ModManager);
            string? arrowNoMod = Projectile.ResolveSpritePath("Assets/Characters/vesper/Arrow.png", null);

            FailIf(errors, arrow == null || !File.Exists(arrow), "Arrow.png failed to resolve with ModManager when CWD != BaseDir.");
            FailIf(errors, rift == null || !File.Exists(rift), "Rift.png failed to resolve with ModManager when CWD != BaseDir.");
            FailIf(errors, chakram == null || !File.Exists(chakram), "Chackram_Projectile.png failed to resolve with ModManager when CWD != BaseDir.");
            FailIf(errors, arrowNoMod == null || !File.Exists(arrowNoMod), "Arrow.png failed to resolve via BaseDirectory fallback when CWD != BaseDir.");

            FailIf(errors, Projectile.ResolveSpritePath("../escape.png", services.ModManager) != null, "ModManager path traversal was not rejected.");
            FailIf(errors, Projectile.ResolveSpritePath("../escape.png", null) != null, "Fallback path traversal was not rejected.");

            PhysicsEngine.BindHeadlessInstance(services.Physics);
            PhysicsEngine.IsHeadlessThread = true;
            PhysicsEngine.SuppressPresentation = true;

            var p1 = new Player("P1", false, 0, new System.Numerics.Vector2(400f, 800f), new AppConfig(), null, services);
            var p2 = new Player("P2", false, 1, new System.Numerics.Vector2(1200f, 800f), new AppConfig(), p1, services);
            p1.ChangeCharacter(services.Lua.CreateCharacter("vesper", slot: 0));
            p2.ChangeCharacter(services.Lua.CreateCharacter("brawler", slot: 1));
            var p1Full = new Player("P1", false, 0, new System.Numerics.Vector2(400f, 800f), new AppConfig(), p2, services);
            p1Full.ChangeCharacter(services.Lua.CreateCharacter("vesper", slot: 0));

            DynValue tblVal = services.Lua.ScriptRuntime.DoString(@"
                return {
                    sprite_sheet = 'Assets/Characters/vesper/Arrow.png',
                    shader = 'vesper_arrow',
                    scroll_speed = 1.9,
                    color = { 45, 200, 255 },
                    x_offset_pct = 0.06,
                    speed_x_pct = 0.72
                }
            ");
            Projectile spawned = ProjectileFactory.CreateFromTable(p1Full, tblVal.Table, services.ModManager);
            FailIf(errors, spawned.SpritePath != "Assets/Characters/vesper/Arrow.png", $"Unexpected SpritePath: '{spawned.SpritePath}'");
            FailIf(errors, spawned.ModManager != services.ModManager, "Spawned projectile did not retain ModManager.");
            FailIf(errors, spawned.Material.ShaderId != "vesper_arrow", $"Material ShaderId lost during SuppressPresentation: '{spawned.Material.ShaderId}'");
            FailIf(errors, !spawned.Material.Vec3Uniforms.ContainsKey("u_AccentColor"), "u_AccentColor uniform lost during SuppressPresentation.");
            FailIf(errors, Math.Abs(spawned.Material.FloatUniforms.GetValueOrDefault("u_ScrollSpeed") - 1.9f) > 1e-4f, "u_ScrollSpeed uniform lost during SuppressPresentation.");

            Projectile cloned = spawned.CloneForSnapshot();
            FailIf(errors, cloned.SpritePath != spawned.SpritePath, "CloneForSnapshot dropped SpritePath.");
            FailIf(errors, cloned.ModManager != services.ModManager, "CloneForSnapshot dropped ModManager.");
            FailIf(errors, cloned.Material.ShaderId != "vesper_arrow", $"CloneForSnapshot dropped Material.ShaderId ('{cloned.Material.ShaderId}').");
            FailIf(errors, Math.Abs(cloned.Material.FloatUniforms.GetValueOrDefault("u_ScrollSpeed") - 1.9f) > 1e-4f, "CloneForSnapshot dropped u_ScrollSpeed uniform.");
        }
        finally
        {
            Environment.CurrentDirectory = originalCwd;
            PhysicsEngine.SuppressPresentation = prevSuppress;
            PhysicsEngine.IsHeadlessThread = prevHeadless;
            PhysicsEngine.BindHeadlessInstance(null);
            services.DisposeAll();
        }

        return (errors.Count == 0,
            errors.Count == 0
                ? "Verified off-CWD projectile sprite path resolution (ModManager + BaseDir fallback), path guards, and Material/ModManager preservation across SuppressPresentation + CloneForSnapshot."
                : string.Join(" | ", errors));
    }
}
