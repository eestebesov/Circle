using System.Net.Http.Json;
using Circle.Core.Contracts;
using Circle.Core.Dtos;

namespace Circle.Core.Services;

public class LinkServerClient(HttpClient http) : ILinkServerClient
{
    public async Task<RegisterDeviceResponse> RegisterDeviceAsync(RegisterDeviceRequest request, CancellationToken ct = default)
    {
        var res = await http.PostAsJsonAsync("/api/devices/register", request, ct);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<RegisterDeviceResponse>(ct) ?? throw new InvalidOperationException();
    }

    public async Task<CreateGroupResponse> CreateGroupAsync(CreateGroupRequest request, string token, CancellationToken ct = default)
    {
        using var msg = new HttpRequestMessage(HttpMethod.Post, "/api/groups") { Content = JsonContent.Create(request) };
        msg.Headers.Add("X-Device-Token", token);
        var res = await http.SendAsync(msg, ct);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<CreateGroupResponse>(ct) ?? throw new InvalidOperationException();
    }

    public async Task<CreateInviteResponse> CreateInviteAsync(Guid groupId, CreateInviteRequest request, string token, CancellationToken ct = default)
    {
        using var msg = new HttpRequestMessage(HttpMethod.Post, $"/api/groups/{groupId}/invite") { Content = JsonContent.Create(request) };
        msg.Headers.Add("X-Device-Token", token);
        var res = await http.SendAsync(msg, ct);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<CreateInviteResponse>(ct) ?? throw new InvalidOperationException();
    }

    public async Task<JoinGroupResponse> JoinGroupAsync(JoinGroupRequest request, CancellationToken ct = default)
    {
        var res = await http.PostAsJsonAsync("/api/groups/join", request, ct);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<JoinGroupResponse>(ct) ?? throw new InvalidOperationException();
    }

    public async Task<GroupPeersResponse> GetPeersAsync(Guid groupId, string token, CancellationToken ct = default)
    {
        using var msg = new HttpRequestMessage(HttpMethod.Get, $"/api/groups/{groupId}/peers");
        msg.Headers.Add("X-Device-Token", token);
        var res = await http.SendAsync(msg, ct);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<GroupPeersResponse>(ct) ?? throw new InvalidOperationException();
    }

    public async Task<WebRtcConfigResponse> GetWebRtcConfigAsync(CancellationToken ct = default)
        => await http.GetFromJsonAsync<WebRtcConfigResponse>("/api/config/webrtc", ct) ?? throw new InvalidOperationException();
}
