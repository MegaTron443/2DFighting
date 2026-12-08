using System;
using System.Collections.Generic;

public enum LoopbackPacketKind
{
    InputBundle,
    Ping,
    Pong,
    DesyncNotice
}

public sealed class LoopbackPacket
{
    public ulong SenderId { get; init; }
    public ulong RecipientId { get; init; }
    public int DeliverAtNetTick { get; set; }
    public LoopbackPacketKind Kind { get; init; }
    public int LatestTick { get; init; }
    public int AckTick { get; init; }
    public int ChecksumTick { get; init; }
    public uint ChecksumValue { get; init; }
    public NetTickInput[] Inputs { get; init; } = Array.Empty<NetTickInput>();
    public long Timestamp { get; init; }
    public uint LocalChecksum { get; init; }
    public uint RemoteChecksum { get; init; }
}

public sealed class LoopbackNetwork
{
    public const ulong HostId = 76561198000000001UL;
    public const ulong GuestId = 76561198000000002UL;

    private readonly List<LoopbackPacket> _inFlight = new();
    private readonly List<LoopbackPacket> _heldHostToGuest = new();
    private readonly List<LoopbackPacket> _heldGuestToHost = new();
    private readonly HashSet<(ulong ownerId, ulong peerId)> _closedBy = new();

    public int NetworkTick { get; private set; }
    public int HostToGuestDelayTicks { get; set; } = 1;
    public int GuestToHostDelayTicks { get; set; } = 1;
    public bool HoldHostToGuest { get; set; }
    public bool HoldGuestToHost { get; set; }
    public Func<LoopbackPacket, bool>? DropPredicate { get; set; }

    public int PostDisconnectSendsFromHost { get; private set; }
    public int PostDisconnectSendsFromGuest { get; private set; }
    public int TotalPostDisconnectSends => PostDisconnectSendsFromHost + PostDisconnectSendsFromGuest;

    public LoopbackEndpoint HostTransport { get; }
    public LoopbackEndpoint GuestTransport { get; }

    public LoopbackNetwork()
    {
        HostTransport = new LoopbackEndpoint(this, HostId);
        GuestTransport = new LoopbackEndpoint(this, GuestId);
    }

    public void AdvanceTick()
    {
        NetworkTick++;
    }

    public void ReleaseHeldPackets()
    {
        HoldHostToGuest = false;
        HoldGuestToHost = false;

        foreach (LoopbackPacket pkt in _heldHostToGuest)
        {
            pkt.DeliverAtNetTick = Math.Min(pkt.DeliverAtNetTick, NetworkTick);
            _inFlight.Add(pkt);
        }
        _heldHostToGuest.Clear();

        foreach (LoopbackPacket pkt in _heldGuestToHost)
        {
            pkt.DeliverAtNetTick = Math.Min(pkt.DeliverAtNetTick, NetworkTick);
            _inFlight.Add(pkt);
        }
        _heldGuestToHost.Clear();
    }

    internal void MarkSessionClosed(ulong ownerId, ulong peerId)
    {
        if (ownerId == 0UL || peerId == 0UL) return;
        _closedBy.Add((ownerId, peerId));
    }

    internal bool IsSessionClosedBy(ulong ownerId, ulong peerId) =>
        _closedBy.Contains((ownerId, peerId));

    internal void Enqueue(LoopbackPacket packet)
    {
        if (packet.Kind == LoopbackPacketKind.InputBundle || packet.Kind == LoopbackPacketKind.Ping)
        {
            if (_closedBy.Contains((packet.RecipientId, packet.SenderId)))
            {
                if (packet.SenderId == HostId) PostDisconnectSendsFromHost++;
                else if (packet.SenderId == GuestId) PostDisconnectSendsFromGuest++;
                return;
            }
        }

        if (DropPredicate != null && DropPredicate(packet))
            return;

        bool isHostToGuest = packet.SenderId == HostId && packet.RecipientId == GuestId;
        bool isGuestToHost = packet.SenderId == GuestId && packet.RecipientId == HostId;

        int delay = isHostToGuest ? HostToGuestDelayTicks : GuestToHostDelayTicks;
        packet.DeliverAtNetTick = NetworkTick + Math.Max(0, delay);

        if (isHostToGuest && HoldHostToGuest)
        {
            _heldHostToGuest.Add(packet);
            return;
        }
        if (isGuestToHost && HoldGuestToHost)
        {
            _heldGuestToHost.Add(packet);
            return;
        }

        _inFlight.Add(packet);
    }

    internal void DeliverReadyFor(ulong recipientId, OnlineMatchSession? onlineSession, EngineServices? services, LoopbackEndpoint endpoint)
    {
        for (int i = 0; i < _inFlight.Count;)
        {
            LoopbackPacket pkt = _inFlight[i];
            if (pkt.RecipientId != recipientId || pkt.DeliverAtNetTick > NetworkTick)
            {
                i++;
                continue;
            }

            _inFlight.RemoveAt(i);

            if (_closedBy.Contains((recipientId, pkt.SenderId)))
                continue;

            switch (pkt.Kind)
            {
                case LoopbackPacketKind.InputBundle:
                    onlineSession?.OnRemoteInputBundle(
                        pkt.SenderId,
                        pkt.LatestTick,
                        pkt.AckTick,
                        pkt.ChecksumTick,
                        pkt.ChecksumValue,
                        pkt.Inputs);
                    break;

                case LoopbackPacketKind.Ping:
                    endpoint.SendPong(pkt.SenderId, pkt.Timestamp);
                    break;

                case LoopbackPacketKind.Pong:
                    onlineSession?.OnPongReceived(pkt.SenderId, pkt.Timestamp);
                    break;

                case LoopbackPacketKind.DesyncNotice:
                    onlineSession?.OnPeerDesyncNotice(pkt.SenderId, pkt.LatestTick, pkt.LocalChecksum, pkt.RemoteChecksum);
                    break;
            }
        }
    }
}

public sealed class LoopbackEndpoint : INetTransport
{
    private readonly LoopbackNetwork _network;
    private readonly ulong _localId;

    public LoopbackEndpoint(LoopbackNetwork network, ulong localId)
    {
        _network = network;
        _localId = localId;
    }

    public bool IsPeerSessionActive(ulong peerSteamId) =>
        peerSteamId != 0UL && !_network.IsSessionClosedBy(_localId, peerSteamId);

    public void CloseSessionWithPeer(ulong peerSteamId)
    {
        _network.MarkSessionClosed(_localId, peerSteamId);
    }

    public void SendInputBundle(
        ulong peerSteamId,
        int latestTick,
        int ackTick,
        int checksumTick,
        uint checksumValue,
        ReadOnlySpan<NetTickInput> recentInputs)
    {
        if (peerSteamId == 0UL) return;

        int maxCopy = Math.Min(8, recentInputs.Length);
        var copy = new NetTickInput[maxCopy];
        for (int i = 0; i < maxCopy; i++)
            copy[i] = recentInputs[i];

        _network.Enqueue(new LoopbackPacket
        {
            SenderId = _localId,
            RecipientId = peerSteamId,
            Kind = LoopbackPacketKind.InputBundle,
            LatestTick = latestTick,
            AckTick = ackTick,
            ChecksumTick = checksumTick,
            ChecksumValue = checksumValue,
            Inputs = copy
        });
    }

    public void SendPing(ulong peerSteamId, long timestampMs)
    {
        if (peerSteamId == 0UL) return;
        _network.Enqueue(new LoopbackPacket
        {
            SenderId = _localId,
            RecipientId = peerSteamId,
            Kind = LoopbackPacketKind.Ping,
            Timestamp = timestampMs
        });
    }

    public void SendPong(ulong peerSteamId, long echoTimestampMs)
    {
        if (peerSteamId == 0UL) return;
        _network.Enqueue(new LoopbackPacket
        {
            SenderId = _localId,
            RecipientId = peerSteamId,
            Kind = LoopbackPacketKind.Pong,
            Timestamp = echoTimestampMs
        });
    }

    public void SendDesyncNotice(ulong peerSteamId, int tick, uint localChecksum, uint remoteChecksum)
    {
        if (peerSteamId == 0UL) return;
        _network.Enqueue(new LoopbackPacket
        {
            SenderId = _localId,
            RecipientId = peerSteamId,
            Kind = LoopbackPacketKind.DesyncNotice,
            LatestTick = tick,
            LocalChecksum = localChecksum,
            RemoteChecksum = remoteChecksum
        });
    }

    public void PollAll(OnlineMatchSession? onlineSession, EngineServices? services)
    {
        _network.DeliverReadyFor(_localId, onlineSession, services, this);
    }
}
