namespace Circle.Core.Models;

public class ChatMessage
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public Guid SenderMemberId { get; set; }
    public Guid? RecipientMemberId { get; set; }
    public Enums.ChatMessageKind Kind { get; set; }
    public string? Text { get; set; }
    public string? MediaLocalPath { get; set; }
    public string? MediaMimeType { get; set; }
    public DateTimeOffset SentAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DeliveredAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
    public Enums.SyncState SyncState { get; set; } = Enums.SyncState.Pending;
    public long VectorClock { get; set; }
}
