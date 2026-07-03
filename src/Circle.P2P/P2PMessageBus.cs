using System.Text.Json;
using Circle.Core.Constants;
using Circle.Core.Crypto;
using Circle.Core.Data;
using Circle.Core.Enums;
using Circle.Core.Protocol;
using Microsoft.EntityFrameworkCore;

namespace Circle.P2P;

public interface IP2PTransport
{
    Task SendAsync(Guid targetDeviceId, byte[] payload, CancellationToken ct = default);
    event Func<Guid, byte[], Task>? MessageReceived;
    Task StartAsync(CancellationToken ct = default);
}

public class P2PMessageBus
{
    private readonly IP2PTransport _transport;

    public P2PMessageBus(IP2PTransport transport)
    {
        _transport = transport;
        _transport.MessageReceived += OnRawMessage;
    }

    public event Func<P2PEnvelope, Task>? EnvelopeReceived;

    public async Task PublishAsync(P2PEnvelope envelope, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(envelope);
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);
        if (envelope.TargetDeviceId.HasValue)
            await _transport.SendAsync(envelope.TargetDeviceId.Value, bytes, ct);
    }

    private async Task OnRawMessage(Guid senderDeviceId, byte[] payload)
    {
        var json = System.Text.Encoding.UTF8.GetString(payload);
        var envelope = JsonSerializer.Deserialize<P2PEnvelope>(json);
        if (envelope is null) return;
        if (EnvelopeReceived is not null)
            await EnvelopeReceived.Invoke(envelope);
    }
}

public class InMemoryP2PTransport : IP2PTransport
{
    private static readonly Dictionary<Guid, InMemoryP2PTransport> Registry = new();
    private readonly Guid _deviceId;

    public InMemoryP2PTransport(Guid deviceId)
    {
        _deviceId = deviceId;
        Registry[deviceId] = this;
    }

    public event Func<Guid, byte[], Task>? MessageReceived;

    public Task StartAsync(CancellationToken ct = default) => Task.CompletedTask;

    public async Task SendAsync(Guid targetDeviceId, byte[] payload, CancellationToken ct = default)
    {
        if (Registry.TryGetValue(targetDeviceId, out var target) && target.MessageReceived is not null)
            await target.MessageReceived.Invoke(_deviceId, payload);
    }
}
