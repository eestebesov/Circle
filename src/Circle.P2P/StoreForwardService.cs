using System.Text.Json;
using Circle.Core.Constants;
using Circle.Core.Crypto;
using Circle.Core.Data;
using Circle.Core.Enums;
using Circle.Core.Protocol;
using Microsoft.EntityFrameworkCore;

namespace Circle.P2P;

public class StoreForwardService(CircleDbContext db)
{
    public async Task EnqueueForOfflinePeerAsync(
        Guid targetDeviceId,
        Guid groupId,
        byte[] groupKey,
        P2PEnvelope envelope,
        CancellationToken ct = default)
    {
        var plaintext = System.Text.Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope));
        var encrypted = DeviceKeyService.EncryptGroupPayload(groupKey, plaintext);

        var currentSize = await db.ForwardOutbox
            .Where(e => e.TargetDeviceId == targetDeviceId)
            .SumAsync(e => e.SizeBytes, ct);

        if (currentSize + encrypted.Length > StoreForwardLimits.MaxBytesPerPeer)
            await PruneOldestAsync(targetDeviceId, encrypted.Length, ct);

        db.ForwardOutbox.Add(new Core.Models.ForwardOutboxEntry
        {
            Id = Guid.NewGuid(),
            TargetDeviceId = targetDeviceId,
            GroupId = groupId,
            EncryptedPayload = encrypted,
            EnvelopeType = envelope.Type,
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(StoreForwardLimits.TtlDays),
            SizeBytes = encrypted.Length
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<P2PEnvelope>> DequeueForPeerAsync(
        Guid targetDeviceId,
        byte[] groupKey,
        CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var entries = (await db.ForwardOutbox
            .Where(e => e.TargetDeviceId == targetDeviceId)
            .ToListAsync(ct))
            .Where(e => e.ExpiresAt > now)
            .OrderBy(e => e.CreatedAt)
            .ToList();

        var result = new List<P2PEnvelope>();
        foreach (var entry in entries)
        {
            try
            {
                var plain = DeviceKeyService.DecryptGroupPayload(groupKey, entry.EncryptedPayload);
                var json = System.Text.Encoding.UTF8.GetString(plain);
                var envelope = JsonSerializer.Deserialize<P2PEnvelope>(json);
                if (envelope is not null) result.Add(envelope);
            }
            catch { /* skip corrupted */ }
        }

        db.ForwardOutbox.RemoveRange(entries);
        await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task PurgeExpiredAsync(CancellationToken ct = default)
    {
        var expired = (await db.ForwardOutbox.ToListAsync(ct))
            .Where(e => e.ExpiresAt <= DateTimeOffset.UtcNow)
            .ToList();
        db.ForwardOutbox.RemoveRange(expired);
        await db.SaveChangesAsync(ct);
    }

    private async Task PruneOldestAsync(Guid targetDeviceId, long neededBytes, CancellationToken ct)
    {
        var entries = (await db.ForwardOutbox
            .Where(e => e.TargetDeviceId == targetDeviceId)
            .ToListAsync(ct))
            .OrderBy(e => e.CreatedAt)
            .ToList();

        long freed = 0;
        foreach (var e in entries)
        {
            db.ForwardOutbox.Remove(e);
            freed += e.SizeBytes;
            if (freed >= neededBytes) break;
        }
        await db.SaveChangesAsync(ct);
    }
}
