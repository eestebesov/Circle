using Circle.App.Services;
using Circle.Core.Models;

namespace Circle.App.Pages;

public partial class ChoresPage : ContentPage
{
    private readonly ChoreService _chores;
    private readonly AppStateService _state;
    private List<ChoreItem> _items = [];

    public ChoresPage(ChoreService chores, AppStateService state)
    {
        _chores = chores;
        _state = state;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_state.Settings.PrimaryGroupId is null) return;
        _items = await _chores.GetChoresAsync(_state.Settings.PrimaryGroupId.Value);
        ChoresView.ItemsSource = _items.Select(c =>
            $"{c.Title} — due {c.DueAt:g} {(c.IsCompleted ? "[done]" : "")}").ToList();
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        if (_state.Settings.PrimaryGroupId is null) return;
        var title = await DisplayPromptAsync("Chore", "Task", "Add", "Cancel");
        if (string.IsNullOrWhiteSpace(title)) return;
        await _chores.AddChoreAsync(new ChoreItem
        {
            Id = Guid.NewGuid(),
            GroupId = _state.Settings.PrimaryGroupId.Value,
            Title = title,
            DueAt = DateTimeOffset.Now.AddDays(1)
        });
        OnAppearing();
    }

    private async void OnCompleteClicked(object sender, EventArgs e)
    {
        if (_items.Count == 0 || _state.Settings.LocalMemberId is null) return;
        await _chores.CompleteChoreAsync(_items[0].Id, _state.Settings.LocalMemberId.Value);
        OnAppearing();
    }
}
