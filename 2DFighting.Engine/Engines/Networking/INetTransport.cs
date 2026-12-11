using System;

public interface INetTransport
{
    bool IsPeerSessionActive(ulong peerSteamId);
    void CloseSessionWithPeer(ulong peerSteamId);
    void SendInputBundle(
        ulong peerSteamId,
        int latestTick,
        int ackTick,
        int checksumTick,
        uint checksumValue,
        ReadOnlySpan<NetTickInput> recentInputs);
    void SendPing(ulong peerSteamId, long timestampMs);
    void SendPong(ulong peerSteamId, long echoTimestampMs);
    void SendDesyncNotice(ulong peerSteamId, int tick, uint localChecksum, uint remoteChecksum);
    void PollAll(OnlineMatchSession? onlineSession, EngineServices? services);
}
