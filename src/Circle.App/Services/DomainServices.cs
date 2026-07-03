using System.Text.Json;
using Circle.Core.Contracts;
using Circle.Core.Data;
using Circle.Core.Dtos;
using Circle.Core.Enums;
using Circle.Core.Models;
using Circle.Core.Protocol;
using Circle.P2P;
using Microsoft.EntityFrameworkCore;
using Plugin.LocalNotification;
using Plugin.LocalNotification.EventArgs;

namespace Circle.App.Services;

public class InviteService(AppStateService state, ILinkServerClient linkClient)
{
    public async Task<CreateInviteResponse?> CreateInviteAsync(Guid groupId, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(state.Settings.DeviceToken)) return null;
        return await linkClient.CreateInviteAsync(groupId,
            new CreateInviteRequest(state.Settings.DeviceId, 24),
            state.Settings.DeviceToken, ct);
    }

    public async Task<JoinGroupResponse?> JoinByTokenAsync(string inviteToken, string displayName, MemberRole role, CancellationToken ct = default)
        => await linkClient.JoinGroupAsync(new JoinGroupRequest(inviteToken, state.Settings.DeviceId, displayName, (byte)role), ct);
}

public class ScheduleService(IDbContextFactory<CircleDbContext> dbFactory, P2PSyncService sync, AppStateService state)
{
    public async Task<List<ScheduleEvent>> GetEventsAsync(Guid groupId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.ScheduleEvents.Where(e => e.GroupId == groupId).OrderBy(e => e.StartAt).ToListAsync(ct);
    }

    public async Task SaveEventAsync(ScheduleEvent ev, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        ev.SyncState = SyncState.Pending;
        ev.UpdatedAt = DateTimeOffset.UtcNow;
        db.ScheduleEvents.Add(ev);
        await db.SaveChangesAsync(ct);

        if (state.Settings.PrimaryGroupId is not null)
        {
            var envelope = new P2PEnvelope
            {
                Type = EnvelopeType.ScheduleEvent,
                GroupId = ev.GroupId,
                PayloadJson = JsonSerializer.Serialize(ev)
            };
            await sync.BroadcastEnvelopeAsync(envelope, ev.GroupId, ct);
        }
    }
}

public class AlarmService(IDbContextFactory<CircleDbContext> dbFactory, P2PSyncService sync, AppStateService state)
{
    public async Task ScheduleAlarmAsync(ScheduleEvent ev, Guid memberId, CancellationToken ct = default)
    {
        if (!ev.IncludeAlarm) return;

        var request = new NotificationRequest
        {
            NotificationId = ev.Id.GetHashCode(),
            Title = ev.Title,
            Description = "Wake up and confirm",
            CategoryType = NotificationCategoryType.Alarm,
            Schedule = new NotificationRequestSchedule
            {
                NotifyTime = ev.StartAt.LocalDateTime,
                RepeatType = ev.Repeat switch
                {
                    RepeatType.Daily => NotificationRepeat.Daily,
                    RepeatType.Weekly => NotificationRepeat.Weekly,
                    _ => NotificationRepeat.No
                }
            },
            Android = { ChannelId = "circle_alarms", AutoCancel = true },
            iOS = { HideForegroundAlert = false }
        };

        await LocalNotificationCenter.Current.Show(request);

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.WakeUpConfirmations.Add(new WakeUpConfirmation
        {
            Id = Guid.NewGuid(),
            ScheduleEventId = ev.Id,
            MemberId = memberId,
            ScheduledAt = ev.StartAt
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task ConfirmWakeUpAsync(Guid scheduleEventId, Guid memberId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var conf = await db.WakeUpConfirmations
            .FirstOrDefaultAsync(w => w.ScheduleEventId == scheduleEventId && w.MemberId == memberId, ct);
        if (conf is null) return;
        conf.ConfirmedAt = DateTimeOffset.UtcNow;

        var envelope = new P2PEnvelope
        {
            Type = EnvelopeType.WakeUpConfirmed,
            PayloadJson = JsonSerializer.Serialize(conf)
        };
        if (state.Settings.PrimaryGroupId is not null)
            await sync.BroadcastEnvelopeAsync(envelope, state.Settings.PrimaryGroupId.Value, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task HandleMissedWakeUpAsync(Guid scheduleEventId, Guid childMemberId, Guid adminMemberId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var conf = await db.WakeUpConfirmations
            .FirstOrDefaultAsync(w => w.ScheduleEventId == scheduleEventId && w.MemberId == childMemberId, ct);
        if (conf is null || conf.ConfirmedAt is not null) return;

        conf.Missed = true;
        conf.NotifiedAdminMemberId = adminMemberId;

        await LocalNotificationCenter.Current.Show(new NotificationRequest
        {
            NotificationId = Random.Shared.Next(1, 99999),
            Title = "Wake-up missed",
            Description = "Child did not confirm wake up"
        });

        var envelope = new P2PEnvelope
        {
            Type = EnvelopeType.WakeUpMissed,
            PayloadJson = JsonSerializer.Serialize(conf)
        };
        if (state.Settings.PrimaryGroupId is not null)
            await sync.BroadcastEnvelopeAsync(envelope, state.Settings.PrimaryGroupId.Value, ct);
        await db.SaveChangesAsync(ct);
    }
}
