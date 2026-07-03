using System.Text.Json;
using Circle.Core.Data;
using Circle.Core.Enums;
using Circle.Core.Models;
using Circle.Core.Protocol;
using Circle.P2P;
using Microsoft.EntityFrameworkCore;

namespace Circle.App.Services;

public class ShoppingService(IDbContextFactory<CircleDbContext> dbFactory, P2PSyncService sync)
{
    public async Task<List<ShoppingListItem>> GetItemsAsync(Guid groupId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.ShoppingList.Where(s => s.GroupId == groupId).OrderBy(s => s.Title).ToListAsync(ct);
    }

    public async Task AddItemAsync(ShoppingListItem item, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.ShoppingList.Add(item);
        await db.SaveChangesAsync(ct);
        await sync.BroadcastEnvelopeAsync(new P2PEnvelope
        {
            Type = EnvelopeType.ShoppingListItem,
            PayloadJson = JsonSerializer.Serialize(item)
        }, item.GroupId, ct);
    }

    public async Task TogglePurchasedAsync(Guid itemId, Guid memberId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var item = await db.ShoppingList.FindAsync([itemId], ct);
        if (item is null) return;
        item.IsPurchased = !item.IsPurchased;
        item.PurchasedByMemberId = item.IsPurchased ? memberId : null;
        await db.SaveChangesAsync(ct);
        await sync.BroadcastEnvelopeAsync(new P2PEnvelope
        {
            Type = EnvelopeType.ShoppingListItem,
            PayloadJson = JsonSerializer.Serialize(item)
        }, item.GroupId, ct);
    }
}

public class ChoreService(IDbContextFactory<CircleDbContext> dbFactory, P2PSyncService sync)
{
    public async Task<List<ChoreItem>> GetChoresAsync(Guid groupId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Chores.Where(c => c.GroupId == groupId).OrderBy(c => c.DueAt).ToListAsync(ct);
    }

    public async Task AddChoreAsync(ChoreItem chore, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.Chores.Add(chore);
        await db.SaveChangesAsync(ct);
        await sync.BroadcastEnvelopeAsync(new P2PEnvelope
        {
            Type = EnvelopeType.ChoreItem,
            PayloadJson = JsonSerializer.Serialize(chore)
        }, chore.GroupId, ct);
    }

    public async Task CompleteChoreAsync(Guid choreId, Guid memberId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var chore = await db.Chores.FindAsync([choreId], ct);
        if (chore is null) return;
        chore.IsCompleted = true;
        chore.CompletedAt = DateTimeOffset.UtcNow;
        chore.CompletedByMemberId = memberId;
        await db.SaveChangesAsync(ct);
        await sync.BroadcastEnvelopeAsync(new P2PEnvelope
        {
            Type = EnvelopeType.ChoreItem,
            PayloadJson = JsonSerializer.Serialize(chore)
        }, chore.GroupId, ct);
    }
}

public class SosService(IDbContextFactory<CircleDbContext> dbFactory, P2PSyncService sync, AppStateService state)
{
    public async Task SendSosAsync(Guid groupId, Guid memberId, double? lat, double? lon, CancellationToken ct = default)
    {
        var alert = new SosAlert
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            SenderMemberId = memberId,
            Latitude = lat,
            Longitude = lon
        };
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.SosAlerts.Add(alert);
        await db.SaveChangesAsync(ct);
        await sync.BroadcastEnvelopeAsync(new P2PEnvelope
        {
            Type = EnvelopeType.SosAlert,
            PayloadJson = JsonSerializer.Serialize(alert)
        }, groupId, ct);
    }

    public async Task CheckInAsync(Guid memberId, string status, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var member = await db.Members.FindAsync([memberId], ct);
        if (member is null) return;
        member.LastCheckIn = status;
        member.LastCheckInAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        if (state.Settings.PrimaryGroupId is not null)
        {
            await sync.BroadcastEnvelopeAsync(new P2PEnvelope
            {
                Type = EnvelopeType.CheckIn,
                PayloadJson = JsonSerializer.Serialize(new { memberId, status })
            }, state.Settings.PrimaryGroupId.Value, ct);
        }
    }
}

public interface IShareIntentService
{
    event Action<string, string?>? FileReceived;
    void NotifyFileReceived(string path, string? mimeType);
}

public class ShareIntentService : IShareIntentService
{
    public event Action<string, string?>? FileReceived;
    public void NotifyFileReceived(string path, string? mimeType) => FileReceived?.Invoke(path, mimeType);
}
