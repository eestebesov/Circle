using Circle.Core.Enums;
using Circle.LinkServer.Data;
using Circle.LinkServer.Services;
using Microsoft.EntityFrameworkCore;

namespace Circle.Core.Tests;

public class LinkServerServiceTests
{
    private static LinkServerService CreateService(out LinkDbContext db)
    {
        var options = new DbContextOptionsBuilder<LinkDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        db = new LinkDbContext(options);
        db.Database.OpenConnection();
        db.Database.EnsureCreated();
        return new LinkServerService(db);
    }

    [Fact]
    public async Task InviteAndJoin_Works()
    {
        var svc = CreateService(out var db);
        var reg = await svc.RegisterDeviceAsync(new("PhoneA", "pubA", "Parent"), CancellationToken.None);
        var group = await svc.CreateGroupAsync(new("Family", true, reg.DeviceId), CancellationToken.None);
        var invite = await svc.CreateInviteAsync(group.GroupId, reg.DeviceId, 24, CancellationToken.None);

        var regB = await svc.RegisterDeviceAsync(new("PhoneB", "pubB", "Child"), CancellationToken.None);
        var joined = await svc.JoinGroupAsync(new(invite.InviteToken, regB.DeviceId, "Child", (byte)MemberRole.Child), CancellationToken.None);

        Assert.Equal(group.GroupId, joined.GroupId);
        Assert.True(joined.IsPrimaryFamily);
        Assert.Equal(2, await db.GroupMembers.CountAsync(m => m.GroupId == group.GroupId));
    }
}
