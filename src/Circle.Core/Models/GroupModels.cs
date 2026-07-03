namespace Circle.Core.Models;

public class CircleGroup
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsPrimaryFamily { get; set; }
    public bool FinanceVisibleToAdults { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public byte[]? GroupKeyEncrypted { get; set; }

    public ICollection<GroupMember> Members { get; set; } = [];
}

public class GroupMember
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public Guid DeviceId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public Enums.MemberRole Role { get; set; }
    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? LastCheckIn { get; set; }
    public DateTimeOffset? LastCheckInAt { get; set; }

    public CircleGroup? Group { get; set; }
}

public class LocalDevice
{
    public Guid Id { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string PublicKeyBase64 { get; set; } = string.Empty;
    public string? PrivateKeyBase64 { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public DateTimeOffset RegisteredAt { get; set; } = DateTimeOffset.UtcNow;
}
