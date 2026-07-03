namespace Circle.Core.Dtos;

public record RegisterDeviceRequest(string DeviceName, string PublicKeyBase64, string DisplayName);

public record RegisterDeviceResponse(Guid DeviceId, string Token);

public record CreateGroupRequest(string Name, bool IsPrimaryFamily, Guid DeviceId);

public record CreateGroupResponse(Guid GroupId);

public record CreateInviteRequest(Guid DeviceId, int? TtlHours);

public record CreateInviteResponse(string InviteToken, string QrPayload, DateTimeOffset ExpiresAt);

public record JoinGroupRequest(string InviteToken, Guid DeviceId, string DisplayName, byte Role);

public record JoinGroupResponse(Guid GroupId, string GroupName, bool IsPrimaryFamily);

public record PeerEndpointDto(
    Guid DeviceId,
    Guid MemberId,
    string DisplayName,
    byte Role,
    string PublicKeyBase64,
    string? LastSeenEndpoint);

public record GroupPeersResponse(Guid GroupId, IReadOnlyList<PeerEndpointDto> Peers);

public record WebRtcConfigResponse(IReadOnlyList<string> StunServers, IReadOnlyList<string> TurnServers);
