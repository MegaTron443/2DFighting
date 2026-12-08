using System;
using System.Collections.Generic;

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
}
