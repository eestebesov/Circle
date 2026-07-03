using System.Text.Json;
using Circle.Core.Data;
using Circle.Core.Enums;
using Circle.Core.Models;
using Circle.Core.Protocol;
using Microsoft.EntityFrameworkCore;

namespace Circle.P2P;

public class P2PSyncService(CircleDbContext db, P2PMessageBus bus, StoreForwardService storeForward)
{
    private readonly VectorClockState _clock = new();
    private byte[] _groupKey = [];
    private Guid _localDeviceId;
    private HashSet<Guid> _onlinePeers = [];

    public void Configure(Guid localDeviceId, byte[] groupKey, IEnumerable<Guid> onlinePeerDeviceIds)
    {
        _localDeviceId = localDeviceId;
        _groupKey = groupKey;
        _onlinePeers = onlinePeerDeviceIds.ToHashSet();
        bus.EnvelopeReceived += HandleEnvelopeAsync;
    }

    public async Task BroadcastEnvelopeAsync(P2PEnvelope envelope, Guid groupId, CancellationToken ct = default)
    {
        envelope.VectorClock = _clock.Next();
        envelope.SenderDeviceId = _localDeviceId;
        envelope.GroupId = groupId;

        foreach (var peerId in _onlinePeers.Where(p => p != _localDeviceId))
        {
            envelope.TargetDeviceId = peerId;
            await bus.PublishAsync(envelope, ct);
        }
    }

    public async Task RelayToOfflinePeersAsync(P2PEnvelope envelope, Guid groupId, IEnumerable<Guid> offlineDeviceIds, CancellationToken ct = default)
    {
        foreach (var offlineId in offlineDeviceIds)
            await storeForward.EnqueueForOfflinePeerAsync(offlineId, groupId, _groupKey, envelope, ct);
    }

    public async Task DeliverPendingForSelfAsync(Guid groupId, CancellationToken ct = default)
    {
        var pending = await storeForward.DequeueForPeerAsync(_localDeviceId, _groupKey, ct);
        foreach (var envelope in pending)
            await ApplyEnvelopeAsync(envelope, ct);
    }

    private async Task HandleEnvelopeAsync(P2PEnvelope envelope)
    {
        _clock.Merge(envelope.VectorClock);
        await ApplyEnvelopeAsync(envelope);
    }

    private async Task ApplyEnvelopeAsync(P2PEnvelope envelope, CancellationToken ct = default)
    {
        switch (envelope.Type)
        {
            case EnvelopeType.ChatMessage:
                var chat = JsonSerializer.Deserialize<ChatMessage>(envelope.PayloadJson);
                if (chat is not null) { chat.SyncState = SyncState.Synced; db.ChatMessages.Add(chat); }
                break;
            case EnvelopeType.ScheduleEvent:
                var ev = JsonSerializer.Deserialize<ScheduleEvent>(envelope.PayloadJson);
                if (ev is not null) { ev.SyncState = SyncState.Synced; db.ScheduleEvents.Add(ev); }
                break;
            case EnvelopeType.FinanceRecord:
            case EnvelopeType.PaymentTask:
                var fin = JsonSerializer.Deserialize<FinanceRecord>(envelope.PayloadJson);
                if (fin is not null) { fin.SyncState = SyncState.Synced; db.FinanceRecords.Add(fin); }
                break;
            case EnvelopeType.ShoppingListItem:
                var shop = JsonSerializer.Deserialize<ShoppingListItem>(envelope.PayloadJson);
                if (shop is not null) { shop.SyncState = SyncState.Synced; db.ShoppingList.Add(shop); }
                break;
            case EnvelopeType.ChoreItem:
                var chore = JsonSerializer.Deserialize<ChoreItem>(envelope.PayloadJson);
                if (chore is not null) { chore.SyncState = SyncState.Synced; db.Chores.Add(chore); }
                break;
            case EnvelopeType.SosAlert:
                var sos = JsonSerializer.Deserialize<SosAlert>(envelope.PayloadJson);
                if (sos is not null) { sos.SyncState = SyncState.Synced; db.SosAlerts.Add(sos); }
                break;
            case EnvelopeType.WakeUpConfirmed:
            case EnvelopeType.WakeUpMissed:
                var wake = JsonSerializer.Deserialize<WakeUpConfirmation>(envelope.PayloadJson);
                if (wake is not null) db.WakeUpConfirmations.Add(wake);
                break;
            case EnvelopeType.ReceiptQueueItem:
                var receipt = JsonSerializer.Deserialize<ReceiptQueueItem>(envelope.PayloadJson);
                if (receipt is not null) db.ReceiptQueue.Add(receipt);
                break;
            case EnvelopeType.CheckIn:
                break;
        }
        await db.SaveChangesAsync(ct);
    }
}
