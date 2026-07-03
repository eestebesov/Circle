namespace Circle.Core.Models;

public class ScheduleEvent
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public Guid CreatedByMemberId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset StartAt { get; set; }
    public TimeSpan? Duration { get; set; }
    public Enums.RepeatType Repeat { get; set; }
    public string TargetMemberIdsJson { get; set; } = "[]";
    public bool ForAllMembers { get; set; }
    public bool IncludeAlarm { get; set; }
    public int? ReminderMinutesBefore { get; set; }
    public int WakeUpGraceMinutes { get; set; } = 15;
    public bool IsImportantDate { get; set; }
    public Enums.SyncState SyncState { get; set; } = Enums.SyncState.Pending;
    public long VectorClock { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class WakeUpConfirmation
{
    public Guid Id { get; set; }
    public Guid ScheduleEventId { get; set; }
    public Guid MemberId { get; set; }
    public DateTimeOffset ScheduledAt { get; set; }
    public DateTimeOffset? ConfirmedAt { get; set; }
    public bool Missed { get; set; }
    public Guid? NotifiedAdminMemberId { get; set; }
}
