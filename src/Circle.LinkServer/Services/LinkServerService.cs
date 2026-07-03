using System.Security.Cryptography;
using Circle.Core.Dtos;
using Circle.LinkServer.Data;
using Microsoft.EntityFrameworkCore;

namespace Circle.LinkServer.Services;

public class LinkServerService(LinkDbContext db)
{
    public async Task<RegisterDeviceResponse> RegisterDeviceAsync(RegisterDeviceRequest request, CancellationToken ct)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var device = new LinkDevice
        {
            Id = Guid.NewGuid(),
            DeviceName = request.DeviceName,
            PublicKeyBase64 = request.PublicKeyBase64,
            DisplayName = request.DisplayName,
            Token = token,
            RegisteredAt = DateTimeOffset.UtcNow
        };
        db.Devices.Add(device);
        await db.SaveChangesAsync(ct);
        return new RegisterDeviceResponse(device.Id, token);
    }

    public async Task<LinkDevice?> GetDeviceByTokenAsync(string token, CancellationToken ct)
        => await db.Devices.FirstOrDefaultAsync(d => d.Token == token, ct);

    public async Task<CreateGroupResponse> CreateGroupAsync(CreateGroupRequest request, CancellationToken ct)
    {
        var group = new LinkGroup
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            IsPrimaryFamily = request.IsPrimaryFamily,
            CreatedByDeviceId = request.DeviceId,
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Groups.Add(group);

        var device = await db.Devices.FindAsync([request.DeviceId], ct)
            ?? throw new InvalidOperationException("Device not found");

        db.GroupMembers.Add(new LinkGroupMember
        {
            Id = Guid.NewGuid(),
            GroupId = group.Id,
            DeviceId = device.Id,
            DisplayName = device.DisplayName,
            Role = 0,
            JoinedAt = DateTimeOffset.UtcNow
        });

        await db.SaveChangesAsync(ct);
        return new CreateGroupResponse(group.Id);
    }

    public async Task<CreateInviteResponse> CreateInviteAsync(Guid groupId, Guid deviceId, int? ttlHours, CancellationToken ct)
    {
        var member = await db.GroupMembers.FirstOrDefaultAsync(m => m.GroupId == groupId && m.DeviceId == deviceId, ct)
            ?? throw new UnauthorizedAccessException();

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        var ttl = ttlHours ?? 24;
        var expires = DateTimeOffset.UtcNow.AddHours(ttl);
        var invite = new LinkInvite
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            Token = token,
            CreatedByDeviceId = deviceId,
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = expires
        };
        db.Invites.Add(invite);
        await db.SaveChangesAsync(ct);

        var qrPayload = $"circle://join?token={token}&group={groupId}";
        return new CreateInviteResponse(token, qrPayload, expires);
    }

    public async Task<JoinGroupResponse> JoinGroupAsync(JoinGroupRequest request, CancellationToken ct)
    {
        var invite = await db.Invites.Include(i => i.Group)
            .FirstOrDefaultAsync(i => i.Token == request.InviteToken && !i.IsUsed, ct)
            ?? throw new InvalidOperationException("Invalid invite");

        if (invite.ExpiresAt < DateTimeOffset.UtcNow)
            throw new InvalidOperationException("Invite expired");

        if (await db.GroupMembers.AnyAsync(m => m.GroupId == invite.GroupId && m.DeviceId == request.DeviceId, ct))
            throw new InvalidOperationException("Already a member");

        var device = await db.Devices.FindAsync([request.DeviceId], ct)
            ?? throw new InvalidOperationException("Device not found");

        device.DisplayName = request.DisplayName;
        db.GroupMembers.Add(new LinkGroupMember
        {
            Id = Guid.NewGuid(),
            GroupId = invite.GroupId,
            DeviceId = request.DeviceId,
            DisplayName = request.DisplayName,
            Role = request.Role,
            JoinedAt = DateTimeOffset.UtcNow
        });

        invite.IsUsed = true;
        await db.SaveChangesAsync(ct);

        return new JoinGroupResponse(invite.GroupId, invite.Group!.Name, invite.Group.IsPrimaryFamily);
    }

    public async Task<GroupPeersResponse> GetPeersAsync(Guid groupId, Guid deviceId, CancellationToken ct)
    {
        var isMember = await db.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.DeviceId == deviceId, ct);
        if (!isMember) throw new UnauthorizedAccessException();

        var peers = await db.GroupMembers
            .Where(m => m.GroupId == groupId)
            .Include(m => m.Device)
            .Select(m => new PeerEndpointDto(
                m.DeviceId,
                m.Id,
                m.DisplayName,
                m.Role,
                m.Device!.PublicKeyBase64,
                m.Device.LastSeenEndpoint))
            .ToListAsync(ct);

        return new GroupPeersResponse(groupId, peers);
    }
}
