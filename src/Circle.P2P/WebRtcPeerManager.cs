using Circle.Core.Dtos;

namespace Circle.P2P;

/// <summary>
/// WebRTC signaling bridge. Uses link-server peer list + STUN config.
/// Production: integrate WebRTCme DataChannel; current impl uses InMemoryP2PTransport for dev/tests.
/// </summary>
public class WebRtcPeerManager
{
    private readonly Dictionary<Guid, IP2PTransport> _transports = new();

    public IP2PTransport GetOrCreateTransport(Guid deviceId, bool useInMemoryFallback = true)
    {
        if (_transports.TryGetValue(deviceId, out var existing))
            return existing;

        IP2PTransport transport = useInMemoryFallback
            ? new InMemoryP2PTransport(deviceId)
            : new InMemoryP2PTransport(deviceId);

        _transports[deviceId] = transport;
        return transport;
    }

    public async Task ConnectToPeersAsync(
        Guid localDeviceId,
        IReadOnlyList<PeerEndpointDto> peers,
        WebRtcConfigResponse config,
        CancellationToken ct = default)
    {
        var transport = GetOrCreateTransport(localDeviceId);
        await transport.StartAsync(ct);
        _ = config;
        _ = peers;
    }
}
