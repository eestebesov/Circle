using Circle.App.Services;
using Circle.Core.Enums;
using Circle.Core.Models;

namespace Circle.App.Pages;

public partial class SchedulePage : ContentPage
{
    private readonly ScheduleService _schedule;
    private readonly AlarmService _alarm;
    private readonly AppStateService _state;

    public SchedulePage(ScheduleService schedule, AlarmService alarm, AppStateService state)
    {
        _schedule = schedule;
        _alarm = alarm;
        _state = state;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_state.Settings.PrimaryGroupId is null) return;
        var events = await _schedule.GetEventsAsync(_state.Settings.PrimaryGroupId.Value);
        EventsView.ItemsSource = events.Select(e =>
            $"{e.StartAt:g} — {e.Title}{(e.IncludeAlarm ? " [alarm]" : "")}").ToList();
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        if (_state.Settings.PrimaryGroupId is null || _state.Settings.LocalMemberId is null) return;
        var title = await DisplayPromptAsync("Schedule", "Event title", "Save", "Cancel");
        if (string.IsNullOrWhiteSpace(title)) return;

        var ev = new ScheduleEvent
        {
            Id = Guid.NewGuid(),
            GroupId = _state.Settings.PrimaryGroupId.Value,
            CreatedByMemberId = _state.Settings.LocalMemberId.Value,
            Title = title,
            StartAt = DateTimeOffset.Now.AddHours(1),
            ForAllMembers = true,
            IncludeAlarm = await DisplayAlert("Alarm", "Include wake-up alarm?", "Yes", "No")
        };
        await _schedule.SaveEventAsync(ev);
        if (ev.IncludeAlarm)
            await _alarm.ScheduleAlarmAsync(ev, _state.Settings.LocalMemberId.Value);
        OnAppearing();
    }
}
