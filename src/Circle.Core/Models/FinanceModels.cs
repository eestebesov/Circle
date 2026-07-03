namespace Circle.Core.Models;

public class FinanceCategory
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public int SortOrder { get; set; }
}

public class FinanceRecord
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public Enums.FinanceType Type { get; set; }
    public Guid? CategoryId { get; set; }
    public decimal? Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid? ForMemberId { get; set; }
    public Guid CreatedByMemberId { get; set; }
    public DateTimeOffset? DueAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public bool IsCompleted { get; set; }
    public Guid? CompletedByMemberId { get; set; }
    public Enums.SyncState SyncState { get; set; } = Enums.SyncState.Pending;
    public long VectorClock { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class ReceiptQueueItem
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string? MimeType { get; set; }
    public Enums.ReceiptQueueStatus Status { get; set; } = Enums.ReceiptQueueStatus.Pending;
    public Guid? SuggestedCategoryId { get; set; }
    public decimal? SuggestedAmount { get; set; }
    public Guid? ProcessedFinanceRecordId { get; set; }
    public DateTimeOffset ReceivedAt { get; set; } = DateTimeOffset.UtcNow;
}
