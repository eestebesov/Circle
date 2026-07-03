using Circle.Core.Data;
using Circle.Core.Enums;
using Circle.Core.Models;
using Circle.Core.Protocol;
using Circle.P2P;
using Microsoft.EntityFrameworkCore;

namespace Circle.Core.Tests;

public class StoreForwardTests
{
    [Fact]
    public async Task EnqueueAndDequeue_RoundTrip()
    {
        var options = new DbContextOptionsBuilder<CircleDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var db = new CircleDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var sf = new StoreForwardService(db);
        var key = Circle.Core.Crypto.DeviceKeyService.GenerateGroupKey();
        var target = Guid.NewGuid();
        var envelope = new P2PEnvelope { Type = EnvelopeType.ChatMessage, PayloadJson = "{\"text\":\"hi\"}" };

        await sf.EnqueueForOfflinePeerAsync(target, Guid.NewGuid(), key, envelope);
        var items = await sf.DequeueForPeerAsync(target, key);
        Assert.Single(items);
        Assert.Equal(EnvelopeType.ChatMessage, items[0].Type);
    }
}

public class P2PMessageBusTests
{
    [Fact]
    public async Task InMemoryTransport_DeliversMessage()
    {
        var senderId = Guid.NewGuid();
        var receiverId = Guid.NewGuid();
        var senderTransport = new InMemoryP2PTransport(senderId);
        var receiverTransport = new InMemoryP2PTransport(receiverId);
        var receiverBus = new P2PMessageBus(receiverTransport);

        P2PEnvelope? received = null;
        receiverBus.EnvelopeReceived += env => { received = env; return Task.CompletedTask; };

        var senderBus = new P2PMessageBus(senderTransport);
        await senderBus.PublishAsync(new P2PEnvelope
        {
            TargetDeviceId = receiverId,
            Type = EnvelopeType.ChatMessage,
            PayloadJson = "{}"
        });

        await Task.Delay(50);
        Assert.NotNull(received);
    }
}
