using Circle.Core.Dtos;
using Circle.LinkServer.Data;
using Circle.LinkServer.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddDbContext<LinkDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("LinkDb") ?? "Data Source=linkserver.db"));
builder.Services.AddScoped<LinkServerService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LinkDbContext>();
    await db.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapPost("/api/devices/register", async (RegisterDeviceRequest req, LinkServerService svc, CancellationToken ct) =>
    Results.Ok(await svc.RegisterDeviceAsync(req, ct)));

app.MapPost("/api/groups", async (CreateGroupRequest req, HttpRequest http, LinkServerService svc, CancellationToken ct) =>
{
    if (!await AuthorizeAsync(http, svc, ct)) return Results.Unauthorized();
    return Results.Ok(await svc.CreateGroupAsync(req, ct));
});

app.MapPost("/api/groups/{groupId:guid}/invite", async (Guid groupId, CreateInviteRequest req, HttpRequest http, LinkServerService svc, CancellationToken ct) =>
{
    var device = await AuthorizeDeviceAsync(http, svc, ct);
    if (device is null) return Results.Unauthorized();
    return Results.Ok(await svc.CreateInviteAsync(groupId, req.DeviceId, req.TtlHours, ct));
});

app.MapPost("/api/groups/join", async (JoinGroupRequest req, LinkServerService svc, CancellationToken ct) =>
{
    try { return Results.Ok(await svc.JoinGroupAsync(req, ct)); }
    catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
});

app.MapGet("/api/groups/{groupId:guid}/peers", async (Guid groupId, HttpRequest http, LinkServerService svc, CancellationToken ct) =>
{
    var device = await AuthorizeDeviceAsync(http, svc, ct);
    if (device is null) return Results.Unauthorized();
    return Results.Ok(await svc.GetPeersAsync(groupId, device.Id, ct));
});

app.MapGet("/api/config/webrtc", () => Results.Ok(new WebRtcConfigResponse(
    ["stun:stun.l.google.com:19302", "stun:stun1.l.google.com:19302"],
    [])));

app.Run();

static async Task<bool> AuthorizeAsync(HttpRequest http, LinkServerService svc, CancellationToken ct)
    => await AuthorizeDeviceAsync(http, svc, ct) is not null;

static async Task<Circle.LinkServer.Data.LinkDevice?> AuthorizeDeviceAsync(HttpRequest http, LinkServerService svc, CancellationToken ct)
{
    if (!http.Headers.TryGetValue("X-Device-Token", out var token)) return null;
    return await svc.GetDeviceByTokenAsync(token.ToString(), ct);
}
