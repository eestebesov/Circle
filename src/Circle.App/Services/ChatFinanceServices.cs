using System.Text.Json;
using Circle.Core.Data;
using Circle.Core.Enums;
using Circle.Core.Models;
using Circle.Core.Protocol;
using Circle.Core.Services;
using Circle.P2P;
using Microsoft.EntityFrameworkCore;

namespace Circle.App.Services;

public class ChatService(IDbContextFactory<CircleDbContext> dbFactory, P2PSyncService sync, AppStateService state)
{
    public async Task<List<ChatMessage>> GetMessagesAsync(Guid groupId, Guid? recipientId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var q = db.ChatMessages.Where(m => m.GroupId == groupId);
        q = recipientId is null
            ? q.Where(m => m.RecipientMemberId == null)
            : q.Where(m => m.RecipientMemberId == recipientId || m.SenderMemberId == recipientId);
        return await q.OrderBy(m => m.SentAt).ToListAsync(ct);
    }

    public async Task SendTextAsync(Guid groupId, Guid senderId, string text, Guid? recipientId, CancellationToken ct = default)
    {
        var msg = new ChatMessage
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            SenderMemberId = senderId,
            RecipientMemberId = recipientId,
            Kind = ChatMessageKind.Text,
            Text = text,
            SyncState = SyncState.Pending
        };
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.ChatMessages.Add(msg);
        await db.SaveChangesAsync(ct);

        await sync.BroadcastEnvelopeAsync(new P2PEnvelope
        {
            Type = EnvelopeType.ChatMessage,
            PayloadJson = JsonSerializer.Serialize(msg)
        }, groupId, ct);
    }
}

public class FinanceService(IDbContextFactory<CircleDbContext> dbFactory, P2PSyncService sync, AppStateService state)
{
    public async Task<List<FinanceRecord>> GetRecordsAsync(Guid groupId, MemberRole role, bool financeVisibleToAdults, CancellationToken ct = default)
    {
        if (!RolePermissions.CanManageFinances(role, financeVisibleToAdults))
            return [];

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.FinanceRecords.Where(f => f.GroupId == groupId).OrderByDescending(f => f.UpdatedAt).ToListAsync(ct);
    }

    public async Task<List<FinanceCategory>> GetCategoriesAsync(Guid groupId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.FinanceCategories.Where(c => c.GroupId == groupId).OrderBy(c => c.SortOrder).ToListAsync(ct);
    }

    public async Task SaveRecordAsync(FinanceRecord record, CancellationToken ct = default)
    {
        record.SyncState = SyncState.Pending;
        record.UpdatedAt = DateTimeOffset.UtcNow;
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.FinanceRecords.Add(record);
        await db.SaveChangesAsync(ct);

        var type = record.Type == FinanceType.PaymentTask ? EnvelopeType.PaymentTask : EnvelopeType.FinanceRecord;
        await sync.BroadcastEnvelopeAsync(new P2PEnvelope
        {
            Type = type,
            PayloadJson = JsonSerializer.Serialize(record)
        }, record.GroupId, ct);
    }

    public async Task ConfirmPaymentAsync(Guid recordId, Guid memberId, decimal? amount, Guid? categoryId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var record = await db.FinanceRecords.FindAsync([recordId], ct);
        if (record is null) return;
        record.IsCompleted = true;
        record.CompletedAt = DateTimeOffset.UtcNow;
        record.CompletedByMemberId = memberId;
        if (amount.HasValue) record.Amount = amount;
        if (categoryId.HasValue) record.CategoryId = categoryId;
        record.Type = FinanceType.Expense;
        await db.SaveChangesAsync(ct);

        await sync.BroadcastEnvelopeAsync(new P2PEnvelope
        {
            Type = EnvelopeType.FinanceRecord,
            PayloadJson = JsonSerializer.Serialize(record)
        }, record.GroupId, ct);
    }
}

public class ReceiptQueueService(IDbContextFactory<CircleDbContext> dbFactory, P2PSyncService sync)
{
    public async Task EnqueueFileAsync(Guid groupId, string filePath, string? mimeType, CancellationToken ct = default)
    {
        var item = new ReceiptQueueItem
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            FilePath = filePath,
            MimeType = mimeType,
            Status = ReceiptQueueStatus.Pending
        };
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.ReceiptQueue.Add(item);
        await db.SaveChangesAsync(ct);

        await sync.BroadcastEnvelopeAsync(new P2PEnvelope
        {
            Type = EnvelopeType.ReceiptQueueItem,
            PayloadJson = JsonSerializer.Serialize(item)
        }, groupId, ct);
    }

    public async Task<List<ReceiptQueueItem>> GetPendingAsync(Guid groupId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.ReceiptQueue
            .Where(r => r.GroupId == groupId && r.Status == ReceiptQueueStatus.Pending)
            .OrderBy(r => r.ReceivedAt).ToListAsync(ct);
    }

    public async Task ProcessItemAsync(Guid itemId, Guid categoryId, decimal amount, FinanceService finance, Guid memberId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var item = await db.ReceiptQueue.FindAsync([itemId], ct);
        if (item is null) return;

        var record = new FinanceRecord
        {
            Id = Guid.NewGuid(),
            GroupId = item.GroupId,
            Type = FinanceType.Expense,
            CategoryId = categoryId,
            Amount = amount,
            Description = "Receipt",
            CreatedByMemberId = memberId,
            IsCompleted = true,
            CompletedAt = DateTimeOffset.UtcNow,
            CompletedByMemberId = memberId
        };
        item.Status = ReceiptQueueStatus.Processed;
        item.ProcessedFinanceRecordId = record.Id;
        await finance.SaveRecordAsync(record, ct);
        await db.SaveChangesAsync(ct);
    }
}
