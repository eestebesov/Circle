using Circle.Core.Contracts;
using Circle.Core.Crypto;
using Circle.Core.Data;
using Circle.Core.Dtos;
using Circle.Core.Enums;
using Circle.Core.Models;
using Circle.Core.Services;
using Circle.P2P;
using Microsoft.EntityFrameworkCore;

namespace Circle.App.Services;

public class BootstrapService(
    AppStateService state,
    ILinkServerClient linkClient,
    IDbContextFactory<CircleDbContext> dbFactory,
    WebRtcPeerManager peerManager,
    P2PSyncService sync)
{
    public async Task<bool> InitializeAsync(string displayName, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        var device = await db.Devices.FirstOrDefaultAsync(ct);
        var savedToken = Preferences.Default.Get("DeviceToken", string.Empty);

        if (device is null)
        {
            var (pub, priv) = DeviceKeyService.GenerateKeyPair();
            var reg = await linkClient.RegisterDeviceAsync(new RegisterDeviceRequest(
                DeviceInfo.Name, pub, displayName), ct);

            device = new LocalDevice
            {
                Id = reg.DeviceId,
                DeviceName = DeviceInfo.Name,
                PublicKeyBase64 = pub,
                PrivateKeyBase64 = priv,
                DisplayName = displayName
            };
            db.Devices.Add(device);
            await db.SaveChangesAsync(ct);

            state.Settings.DeviceId = reg.DeviceId;
            state.Settings.DeviceToken = reg.Token;
            Preferences.Default.Set("DeviceToken", reg.Token);

            var groupResp = await linkClient.CreateGroupAsync(
                new CreateGroupRequest("Family", true, reg.DeviceId), reg.Token, ct);

            var group = new CircleGroup
            {
                Id = groupResp.GroupId,
                Name = "Family",
                IsPrimaryFamily = true,
                GroupKeyEncrypted = DeviceKeyService.GenerateGroupKey()
            };
            db.Groups.Add(group);
            db.Members.Add(new GroupMember
            {
                Id = Guid.NewGuid(),
                GroupId = group.Id,
                DeviceId = device.Id,
                DisplayName = displayName,
                Role = MemberRole.Admin
            });
            await db.SaveChangesAsync(ct);
            await FinanceCategorySeeder.SeedDefaultsAsync(db, group.Id, state.Settings.UseRussian, ct);

            state.Settings.PrimaryGroupId = group.Id;
            state.Settings.GroupKey = group.GroupKeyEncrypted ?? DeviceKeyService.GenerateGroupKey();
            state.Settings.LocalMemberId = db.Members.First(m => m.DeviceId == device.Id).Id;
        }
        else
        {
            state.Settings.DeviceId = device.Id;
            state.Settings.DeviceToken = savedToken;
            var group = await db.Groups.FirstOrDefaultAsync(g => g.IsPrimaryFamily, ct);
            if (group is not null)
            {
                state.Settings.PrimaryGroupId = group.Id;
                state.Settings.GroupKey = group.GroupKeyEncrypted ?? DeviceKeyService.GenerateGroupKey();
                var member = await db.Members.FirstOrDefaultAsync(m => m.DeviceId == device.Id && m.GroupId == group.Id, ct);
                state.Settings.LocalMemberId = member?.Id;
            }
        }

        state.IsInitialized = true;
        return true;
    }

    public async Task ConnectP2PAsync(CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(state.Settings.DeviceToken) || state.Settings.PrimaryGroupId is null)
            return;

        var peers = await linkClient.GetPeersAsync(state.Settings.PrimaryGroupId.Value, state.Settings.DeviceToken, ct);
        var config = await linkClient.GetWebRtcConfigAsync(ct);
        await peerManager.ConnectToPeersAsync(state.Settings.DeviceId, peers.Peers, config, ct);

        var onlineIds = peers.Peers.Select(p => p.DeviceId).ToList();
        sync.Configure(state.Settings.DeviceId, state.Settings.GroupKey, onlineIds);
        await sync.DeliverPendingForSelfAsync(state.Settings.PrimaryGroupId.Value, ct);
    }
}
