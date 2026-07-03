namespace Circle.LinkServer.Data;

public class LinkDevice
{
    public Guid Id { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string PublicKeyBase64 { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public DateTimeOffset RegisteredAt { get; set; }
    public DateTimeOffset? LastSeenAt { get; set; }
    public string? LastSeenEndpoint { get; set; }
}

public class LinkGroup
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsPrimaryFamily { get; set; }
    public Guid CreatedByDeviceId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public ICollection<LinkGroupMember> Members { get; set; } = [];
    public ICollection<LinkInvite> Invites { get; set; } = [];
}

public class LinkGroupMember
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public Guid DeviceId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public byte Role { get; set; }
    public DateTimeOffset JoinedAt { get; set; }
    public LinkGroup? Group { get; set; }
    public LinkDevice? Device { get; set; }
}

public class LinkInvite
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public string Token { get; set; } = string.Empty;
    public Guid CreatedByDeviceId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public bool IsUsed { get; set; }
    public LinkGroup? Group { get; set; }
}
