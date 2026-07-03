namespace Circle.Core.Models;

public class ShoppingListItem
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Quantity { get; set; }
    public Guid? AssignedMemberId { get; set; }
    public bool IsPurchased { get; set; }
    public Guid? PurchasedByMemberId { get; set; }
    public Enums.SyncState SyncState { get; set; } = Enums.SyncState.Pending;
    public long VectorClock { get; set; }
}

public class ChoreItem
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public string Title { get; set; } = string.Empty;
    public Guid? AssignedMemberId { get; set; }
    public DateTimeOffset? DueAt { get; set; }
    public bool RequiresPhotoProof { get; set; }
    public bool IsCompleted { get; set; }
    public Guid? CompletedByMemberId { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string? ProofMediaPath { get; set; }
    public Enums.SyncState SyncState { get; set; } = Enums.SyncState.Pending;
    public long VectorClock { get; set; }
}

public class SosAlert
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public Guid SenderMemberId { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateTimeOffset SentAt { get; set; } = DateTimeOffset.UtcNow;
    public Enums.SyncState SyncState { get; set; } = Enums.SyncState.Pending;
}

public class ForwardOutboxEntry
{
    public Guid Id { get; set; }
    public Guid TargetDeviceId { get; set; }
    public Guid GroupId { get; set; }
    public byte[] EncryptedPayload { get; set; } = [];
    public Enums.EnvelopeType EnvelopeType { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpiresAt { get; set; }
    public long SizeBytes { get; set; }
}
