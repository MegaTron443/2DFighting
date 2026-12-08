using System;
using System.Diagnostics;

public sealed class OnlineMatchSession
{
    public const int DefaultInputDelayFrames = 2;
    public const bool DefaultRollbackEnabled = true;
    public const int MaxRollbackFrames = 8;
    public const int MaxStallTicks = 300;
    public const int MatchOverDrainMaxTicks = 45;
    public const int MatchOverLingerTicks = 12;
    private const int MaxInputsPerBundle = 8;
    private const int InputRingSize = 256;
    private const int SnapshotRingSize = MaxRollbackFrames + 2;
    private const int ChecksumIntervalTicks = 60;
    private const int MaxChecksumsTracked = 32;

    private struct InputSlot
    {
        public int Tick;
        public ushort Bitmask;
        public bool HasConfirmed;
        public ushort AppliedBitmask;
        public bool WasSimulated;
    }

    private readonly INetTransport _netTransport;
    private readonly InputSlot[] _localInputs = new InputSlot[InputRingSize];
    private readonly InputSlot[] _remoteInputs = new InputSlot[InputRingSize];
    private readonly SimulationSnapshot[] _snapshots = new SimulationSnapshot[SnapshotRingSize];
    private readonly NetTickInput[] _sendBundleScratch = new NetTickInput[MaxInputsPerBundle];
    private readonly (int tick, uint checksum)[] _localChecksums = new (int, uint)[MaxChecksumsTracked];
    private readonly (int tick, uint checksum)[] _remoteChecksums = new (int, uint)[MaxChecksumsTracked];

    private ushort _prevLocalApplied;
    private ushort _prevRemoteApplied;
    private ushort _lastConfirmedRemoteMask;
    private int _latestRemoteConfirmedTick = -1;
    private int _contiguousRemoteConfirmedTick = -1;
    private int _latestLocalInputTick = -1;
    private int _peerAckTick = -1;
    private int _pendingRollbackTick = -1;
    private int _pingIntervalCounter = 0;
    private int _lastPublishedChecksumTick = -1;
    private int _matchOverTick = -1;
    private int _matchOverAckSendCount = 0;
    private int _matchOverDrainTicks = 0;
    private int _matchOverLingerTicks = 0;

    public bool IsActive { get; private set; }
    public ulong PeerSteamId { get; private set; }
    public int LocalSlot { get; private set; }
    public int RemoteSlot => LocalSlot == 0 ? 1 : 0;
    public int InputDelayFrames { get; private set; } = DefaultInputDelayFrames;
    public bool RollbackEnabled { get; private set; } = DefaultRollbackEnabled;

    public int CurrentTick { get; private set; }
    public int PingMs { get; private set; }
    public int RollbackCount { get; private set; }
    public bool IsStalledWaitingForPeer { get; private set; }
    public int ConsecutiveStallTicks { get; private set; }
    public bool DesyncDetected { get; private set; }
    public int DesyncCount { get; private set; }
    public bool IsMatchConfirmedOver { get; private set; }
    public bool PeerDisconnected { get; private set; }
    public string DisconnectReason { get; private set; } = "";
    public Func<int, ushort>? LocalInputOverride { get; set; }

    public OnlineMatchSession(INetTransport netTransport)
    {
        _netTransport = netTransport;
        for (int i = 0; i < _snapshots.Length; i++)
            _snapshots[i] = new SimulationSnapshot();
    }

    public void Begin(ulong peerSteamId, int localSlot, int inputDelayFrames = DefaultInputDelayFrames, bool rollbackEnabled = DefaultRollbackEnabled)
    {
        if (PeerSteamId != 0UL && PeerSteamId != peerSteamId)
        {
            _netTransport.CloseSessionWithPeer(PeerSteamId);
        }

        PeerSteamId = peerSteamId;
        LocalSlot = localSlot;
        InputDelayFrames = Math.Clamp(inputDelayFrames, 0, 6);
        RollbackEnabled = rollbackEnabled;
        CurrentTick = 0;
        PingMs = 0;
        RollbackCount = 0;
        IsStalledWaitingForPeer = false;
        ConsecutiveStallTicks = 0;
        DesyncDetected = false;
        DesyncCount = 0;
        IsMatchConfirmedOver = false;
        PeerDisconnected = false;
        DisconnectReason = "";
        _prevLocalApplied = 0;
        _prevRemoteApplied = 0;
        _lastConfirmedRemoteMask = 0;
        _latestRemoteConfirmedTick = InputDelayFrames - 1;
        _contiguousRemoteConfirmedTick = InputDelayFrames - 1;
        _latestLocalInputTick = InputDelayFrames - 1;
        _peerAckTick = -1;
        _pendingRollbackTick = -1;
        _pingIntervalCounter = 0;
        _lastPublishedChecksumTick = -1;
        _matchOverTick = -1;
        _matchOverAckSendCount = 0;
        _matchOverDrainTicks = 0;
        _matchOverLingerTicks = 0;

        Array.Clear(_localInputs);
        Array.Clear(_remoteInputs);
        Array.Clear(_localChecksums);
        Array.Clear(_remoteChecksums);

        // Pre-seed initial input delay frames cleanly with neutral inputs so tick 0..Delay-1 never stall
        for (int t = 0; t < InputDelayFrames; t++)
        {
            SetConfirmedInput(_localInputs, t, 0);
            SetConfirmedInput(_remoteInputs, t, 0);
        }

        IsActive = peerSteamId != 0UL;
    }

    public void NotifyPeerDisconnected(string reason)
    {
        if (!IsActive && PeerDisconnected)
            return;

        PeerDisconnected = true;
        DisconnectReason = string.IsNullOrWhiteSpace(reason) ? "OPPONENT DISCONNECTED" : reason;
        IsActive = false;
        IsStalledWaitingForPeer = false;
    }

    public void Disconnect()
    {
        ulong prevPeer = PeerSteamId;
        IsActive = false;
        IsStalledWaitingForPeer = false;
        ConsecutiveStallTicks = 0;
        IsMatchConfirmedOver = false;
        _matchOverTick = -1;
        _matchOverAckSendCount = 0;
        _matchOverDrainTicks = 0;
        _matchOverLingerTicks = 0;
        PeerSteamId = 0UL;
        if (prevPeer != 0UL)
        {
            _netTransport.CloseSessionWithPeer(prevPeer);
        }
    }

    public void PollNonMatchTraffic(EngineServices services)
    {
        if (IsActive) return;
        _netTransport.PollAll(null, services);
    }

    public void SampleHardwareEdgesForRenderFrame(EngineServices services)
    {
        if (!IsActive || GameState.CurrentState != State.Playing) return;
        Player? localPlayer = LocalSlot == 0 ? services.Player1 : services.Player2;
        localPlayer?.LatchOnlineHardwareEdges(bindingsIndex: 0);
    }

    public void StepFixedTick(GameData data)
    {
        if (!IsActive || data.Player1 == null || data.Player2 == null || data.Services == null)
            return;

        _netTransport.PollAll(this, data.Services);

        if (PeerDisconnected)
        {
            IsActive = false;
            return;
        }

        Player p1 = data.Player1;
        Player p2 = data.Player2;
        Player localPlayer = LocalSlot == 0 ? p1 : p2;
        PhysicsEngine physics = data.Services.Physics;
        MatchManager match = data.Services.Match;
        ProjectileManager projectiles = data.Services.Projectiles;

        bool postMatchConfirmed = match.IsMatchOver && _matchOverTick >= 0 && _contiguousRemoteConfirmedTick >= _matchOverTick;

        if (!postMatchConfirmed && ++_pingIntervalCounter >= 30)
        {
            _pingIntervalCounter = 0;
            _netTransport.SendPing(PeerSteamId, Stopwatch.GetTimestamp());
        }

        // 1. Sample local input and schedule at CurrentTick + InputDelayFrames (neutral once match ended)
        int targetInputTick = CurrentTick + InputDelayFrames;
        if (targetInputTick > _latestLocalInputTick)
        {
            _latestLocalInputTick = targetInputTick;
        }

        if (!_localInputs[targetInputTick % InputRingSize].HasConfirmed ||
            _localInputs[targetInputTick % InputRingSize].Tick != targetInputTick)
        {
            ushort mask = match.IsMatchOver
                ? (ushort)0
                : (LocalInputOverride != null
                    ? LocalInputOverride(targetInputTick)
                    : localPlayer.SampleHardwareInputBitmask(bindingsIndex: 0));
            SetConfirmedInput(_localInputs, targetInputTick, mask);
        }

        // Send redundant recent inputs (or enter drain/linger once match-over is confirmed)
        if (!postMatchConfirmed)
        {
            SendRecentInputBundle(_latestLocalInputTick);
        }

        // 2. Execute Phase B rollback if any previously predicted remote input turned out to differ
        if (RollbackEnabled && _pendingRollbackTick >= 0 && _pendingRollbackTick < CurrentTick)
        {
            PerformRollback(data, p1, p2, physics, match, projectiles);
        }
        _pendingRollbackTick = -1;

        PublishAndCompareConfirmedChecksums();

        // Re-check confirmed match-over after any rollback resolution
        if (match.IsMatchOver && _matchOverTick >= 0 && _contiguousRemoteConfirmedTick >= _matchOverTick)
        {
            IsStalledWaitingForPeer = false;
            ConsecutiveStallTicks = 0;

            bool needPeerAckOrSend = _matchOverAckSendCount < 2 || _peerAckTick < _matchOverTick;
            if (needPeerAckOrSend && _matchOverDrainTicks < MatchOverDrainMaxTicks)
            {
                SendRecentInputBundle(_latestLocalInputTick);
                _matchOverAckSendCount++;
                _matchOverDrainTicks++;
            }
            else
            {
                _matchOverLingerTicks++;
                if (_matchOverLingerTicks >= MatchOverLingerTicks || _matchOverDrainTicks >= MatchOverDrainMaxTicks)
                {
                    IsMatchConfirmedOver = true;
                    IsActive = false;
                }
            }
            return;
        }

        // 3. Check synchronization window for CurrentTick using contiguous confirmed frontier
        bool remoteConfirmedForCurrent = TryGetConfirmedMask(_remoteInputs, CurrentTick, out ushort confirmedRemoteMask);

        if (!remoteConfirmedForCurrent)
        {
            int framesAhead = CurrentTick - (_contiguousRemoteConfirmedTick + 1);
            if (!RollbackEnabled || framesAhead >= MaxRollbackFrames)
            {
                IsStalledWaitingForPeer = true;
                ConsecutiveStallTicks++;
                if (ConsecutiveStallTicks >= MaxStallTicks)
                {
                    NotifyPeerDisconnected("CONNECTION TO OPPONENT TIMED OUT");
                }
                return;
            }
        }
        IsStalledWaitingForPeer = false;
        ConsecutiveStallTicks = 0;

        // 4. Snapshot exact deterministic state BEFORE simulating CurrentTick
        ushort localMaskForTick = GetConfirmedOrLast(_localInputs, CurrentTick, 0);
        ushort remoteMaskForTick = remoteConfirmedForCurrent ? confirmedRemoteMask : _lastConfirmedRemoteMask;

        ushort p1Prev = LocalSlot == 0 ? _prevLocalApplied : _prevRemoteApplied;
        ushort p2Prev = LocalSlot == 0 ? _prevRemoteApplied : _prevLocalApplied;
        _snapshots[CurrentTick % SnapshotRingSize].Capture(CurrentTick, p1, p2, match, projectiles, p1Prev, p2Prev);

        RecordAppliedMask(_localInputs, CurrentTick, localMaskForTick);
        RecordAppliedMask(_remoteInputs, CurrentTick, remoteMaskForTick);

        // 5. Apply P1 and P2 network inputs and advance 1 deterministic 60Hz tick
        bool wasMatchOver = match.IsMatchOver;
        ApplyInputsAndStep(p1, p2, localMaskForTick, remoteMaskForTick, p1Prev, p2Prev, physics, data, suppressPresentation: false);
        if (!wasMatchOver && match.IsMatchOver && _matchOverTick < 0)
        {
            _matchOverTick = CurrentTick;
        }

        _prevLocalApplied = localMaskForTick;
        _prevRemoteApplied = remoteMaskForTick;

        // 6. Store local state checksum periodically (compared only once confirmed by remote inputs)
        if (CurrentTick > 0 && (CurrentTick % ChecksumIntervalTicks) == 0)
        {
            uint checksum = SimulationSnapshot.ComputeStateChecksum(p1, p2, match, projectiles);
            StoreChecksum(_localChecksums, CurrentTick, checksum);
        }

        CurrentTick++;
        PublishAndCompareConfirmedChecksums();
    }

    private void PerformRollback(
        GameData data,
        Player p1,
        Player p2,
        PhysicsEngine physics,
        MatchManager match,
        ProjectileManager projectiles)
    {
        int earliestAvailableSnap = Math.Max(0, CurrentTick - MaxRollbackFrames);
        int restoreTick = Math.Max(_pendingRollbackTick, earliestAvailableSnap);

        SimulationSnapshot snap = _snapshots[restoreTick % SnapshotRingSize];
        if (snap.Tick != restoreTick)
            return;

        snap.Restore(p1, p2, match, projectiles);
        if (!match.IsMatchOver)
        {
            _matchOverTick = -1;
            _matchOverAckSendCount = 0;
            _matchOverDrainTicks = 0;
            _matchOverLingerTicks = 0;
        }
        else if (_matchOverTick < 0 || _matchOverTick > restoreTick)
        {
            _matchOverTick = restoreTick;
        }

        ushort prevP1 = snap.PrevP1Bitmask;
        ushort prevP2 = snap.PrevP2Bitmask;

        for (int t = restoreTick; t < CurrentTick; t++)
        {
            ushort localMask = GetConfirmedOrLast(_localInputs, t, 0);
            ushort remoteMask = TryGetConfirmedMask(_remoteInputs, t, out ushort confRemote)
                ? confRemote
                : _lastConfirmedRemoteMask;

            if (t > restoreTick)
            {
                _snapshots[t % SnapshotRingSize].Capture(t, p1, p2, match, projectiles, prevP1, prevP2);
            }

            RecordAppliedMask(_localInputs, t, localMask);
            RecordAppliedMask(_remoteInputs, t, remoteMask);

            bool wasOver = match.IsMatchOver;
            ApplyInputsAndStep(p1, p2, localMask, remoteMask, prevP1, prevP2, physics, data, suppressPresentation: true);
            if (!wasOver && match.IsMatchOver && _matchOverTick < 0)
            {
                _matchOverTick = t;
            }

            prevP1 = LocalSlot == 0 ? localMask : remoteMask;
            prevP2 = LocalSlot == 0 ? remoteMask : localMask;

            if (t > 0 && (t % ChecksumIntervalTicks) == 0)
            {
                uint checksum = SimulationSnapshot.ComputeStateChecksum(p1, p2, match, projectiles);
                StoreChecksum(_localChecksums, t, checksum);
            }
        }

        _prevLocalApplied = LocalSlot == 0 ? prevP1 : prevP2;
        _prevRemoteApplied = LocalSlot == 0 ? prevP2 : prevP1;
        RollbackCount++;
    }

    private void PublishAndCompareConfirmedChecksums()
    {
        int confirmedHorizon = Math.Min(CurrentTick - 1, _contiguousRemoteConfirmedTick);
        int nextCheck = _lastPublishedChecksumTick < 0
            ? ChecksumIntervalTicks
            : _lastPublishedChecksumTick + ChecksumIntervalTicks;

        while (nextCheck <= confirmedHorizon)
        {
            _lastPublishedChecksumTick = nextCheck;
            CompareChecksumIfBothPresent(nextCheck);
            nextCheck += ChecksumIntervalTicks;
        }
    }

    private void ApplyInputsAndStep(
        Player p1,
        Player p2,
        ushort localMask,
        ushort remoteMask,
        ushort prevP1,
        ushort prevP2,
        PhysicsEngine physics,
        GameData data,
        bool suppressPresentation)
    {
        ushort p1Mask = LocalSlot == 0 ? localMask : remoteMask;
        ushort p2Mask = LocalSlot == 0 ? remoteMask : localMask;

        p1.ApplyNetworkInputBitmask(p1Mask, prevP1);
        p2.ApplyNetworkInputBitmask(p2Mask, prevP2);

        physics.StepDeterministicTick(p1, p2, data, suppressPresentation);
    }

    private void SendRecentInputBundle(int latestTick)
    {
        int count = 0;

        // If peer's contiguous ACK fell behind a packet loss gap, include oldest unacked ticks first
        if (_peerAckTick >= 0 && latestTick - _peerAckTick > 4)
        {
            int gapStart = Math.Max(0, _peerAckTick + 1);
            int gapCount = Math.Min(4, latestTick - gapStart + 1);
            for (int i = 0; i < gapCount && count < MaxInputsPerBundle; i++)
            {
                int tick = gapStart + i;
                ref InputSlot slot = ref _localInputs[tick % InputRingSize];
                if (slot.HasConfirmed && slot.Tick == tick)
                {
                    _sendBundleScratch[count++] = new NetTickInput
                    {
                        Tick = tick,
                        InputBitmask = slot.Bitmask
                    };
                }
            }
        }

        for (int i = 0; i < MaxInputsPerBundle && count < MaxInputsPerBundle; i++)
        {
            int tick = latestTick - i;
            if (tick < 0) break;

            bool alreadyAdded = false;
            for (int j = 0; j < count; j++)
            {
                if (_sendBundleScratch[j].Tick == tick)
                {
                    alreadyAdded = true;
                    break;
                }
            }
            if (alreadyAdded) continue;

            ref InputSlot slot = ref _localInputs[tick % InputRingSize];
            if (slot.HasConfirmed && slot.Tick == tick)
            {
                _sendBundleScratch[count++] = new NetTickInput
                {
                    Tick = tick,
                    InputBitmask = slot.Bitmask
                };
            }
        }

        int latestChecksumTick = -1;
        uint latestChecksumVal = 0u;
        for (int i = 0; i < _localChecksums.Length; i++)
        {
            int cTick = _localChecksums[i].tick;
            if (cTick > latestChecksumTick && cTick <= _lastPublishedChecksumTick)
            {
                latestChecksumTick = cTick;
                latestChecksumVal = _localChecksums[i].checksum;
            }
        }

        _netTransport.SendInputBundle(
            PeerSteamId,
            latestTick,
            _contiguousRemoteConfirmedTick,
            latestChecksumTick,
            latestChecksumVal,
            _sendBundleScratch.AsSpan(0, count));
    }

    public void OnRemoteInputBundle(
        ulong senderId,
        int latestTick,
        int ackTick,
        int checksumTick,
        uint checksumValue,
        ReadOnlySpan<NetTickInput> inputs)
    {
        if (!IsActive || senderId != PeerSteamId) return;
        _ = latestTick;
        if (ackTick > _peerAckTick)
        {
            _peerAckTick = ackTick;
        }

        for (int i = 0; i < inputs.Length; i++)
        {
            int t = inputs[i].Tick;
            ushort mask = inputs[i].InputBitmask;
            if (t < 0) continue;

            ref InputSlot slot = ref _remoteInputs[t % InputRingSize];
            bool alreadySameTickConfirmed = slot.HasConfirmed && slot.Tick == t;

            if (!alreadySameTickConfirmed)
            {
                bool mispredicted = slot.WasSimulated && slot.Tick == t && slot.AppliedBitmask != mask;
                slot.Tick = t;
                slot.Bitmask = mask;
                slot.HasConfirmed = true;

                if (t >= _latestRemoteConfirmedTick)
                {
                    _latestRemoteConfirmedTick = t;
                    _lastConfirmedRemoteMask = mask;
                }

                if (mispredicted && t < CurrentTick)
                {
                    if (_pendingRollbackTick < 0 || t < _pendingRollbackTick)
                        _pendingRollbackTick = t;
                }
            }
        }

        while (true)
        {
            int next = _contiguousRemoteConfirmedTick + 1;
            ref InputSlot nextSlot = ref _remoteInputs[next % InputRingSize];
            if (nextSlot.HasConfirmed && nextSlot.Tick == next)
                _contiguousRemoteConfirmedTick = next;
            else
                break;
        }

        if (checksumTick > 0)
        {
            StoreChecksum(_remoteChecksums, checksumTick, checksumValue);
            if (checksumTick <= _lastPublishedChecksumTick)
            {
                CompareChecksumIfBothPresent(checksumTick);
            }
        }
    }

    public void OnPongReceived(ulong senderId, long echoTimestampTicks)
    {
        if (!IsActive || senderId != PeerSteamId) return;
        long elapsedTicks = Stopwatch.GetTimestamp() - echoTimestampTicks;
        double ms = (elapsedTicks * 1000.0) / Stopwatch.Frequency;
        if (ms >= 0 && ms < 10000)
        {
            PingMs = (int)Math.Round(ms);
        }
    }

    public void OnPeerDesyncNotice(ulong senderId, int tick, uint peerChecksum, uint peerSawChecksum)
    {
        if (!IsActive || senderId != PeerSteamId) return;
        _ = tick;
        _ = peerChecksum;
        _ = peerSawChecksum;
        DesyncDetected = true;
        DesyncCount++;
    }

    private void CompareChecksumIfBothPresent(int tick)
    {
        int idx = (tick / ChecksumIntervalTicks) % MaxChecksumsTracked;
        if (_localChecksums[idx].tick == tick && _remoteChecksums[idx].tick == tick)
        {
            if (_localChecksums[idx].checksum != _remoteChecksums[idx].checksum)
            {
                DesyncDetected = true;
                DesyncCount++;
                _netTransport.SendDesyncNotice(PeerSteamId, tick, _localChecksums[idx].checksum, _remoteChecksums[idx].checksum);
            }
        }
    }

    private static void StoreChecksum((int tick, uint checksum)[] ring, int tick, uint checksum)
    {
        int idx = (tick / ChecksumIntervalTicks) % MaxChecksumsTracked;
        ring[idx] = (tick, checksum);
    }

    private static void SetConfirmedInput(InputSlot[] ring, int tick, ushort mask)
    {
        int idx = tick % InputRingSize;
        ring[idx] = new InputSlot
        {
            Tick = tick,
            Bitmask = mask,
            HasConfirmed = true,
            AppliedBitmask = ring[idx].Tick == tick ? ring[idx].AppliedBitmask : (ushort)0,
            WasSimulated = ring[idx].Tick == tick && ring[idx].WasSimulated
        };
    }

    private static void RecordAppliedMask(InputSlot[] ring, int tick, ushort appliedMask)
    {
        int idx = tick % InputRingSize;
        if (ring[idx].Tick != tick)
        {
            ring[idx].Tick = tick;
            ring[idx].Bitmask = 0;
            ring[idx].HasConfirmed = false;
        }
        ring[idx].AppliedBitmask = appliedMask;
        ring[idx].WasSimulated = true;
    }

    private static bool TryGetConfirmedMask(InputSlot[] ring, int tick, out ushort mask)
    {
        ref InputSlot slot = ref ring[tick % InputRingSize];
        if (slot.HasConfirmed && slot.Tick == tick)
        {
            mask = slot.Bitmask;
            return true;
        }
        mask = 0;
        return false;
    }

    private static ushort GetConfirmedOrLast(InputSlot[] ring, int tick, ushort fallback)
    {
        ref InputSlot slot = ref ring[tick % InputRingSize];
        return (slot.HasConfirmed && slot.Tick == tick) ? slot.Bitmask : fallback;
    }
}
