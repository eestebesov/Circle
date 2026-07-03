using Circle.Core.Dtos;

namespace Circle.Core.Contracts;

public interface ILinkServerClient
{
    Task<RegisterDeviceResponse> RegisterDeviceAsync(RegisterDeviceRequest request, CancellationToken ct = default);
    Task<CreateGroupResponse> CreateGroupAsync(CreateGroupRequest request, string token, CancellationToken ct = default);
    Task<CreateInviteResponse> CreateInviteAsync(Guid groupId, CreateInviteRequest request, string token, CancellationToken ct = default);
    Task<JoinGroupResponse> JoinGroupAsync(JoinGroupRequest request, CancellationToken ct = default);
    Task<GroupPeersResponse> GetPeersAsync(Guid groupId, string token, CancellationToken ct = default);
    Task<WebRtcConfigResponse> GetWebRtcConfigAsync(CancellationToken ct = default);
}
