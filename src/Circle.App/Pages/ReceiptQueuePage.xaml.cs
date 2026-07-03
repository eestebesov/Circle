using Circle.App.Services;
using Circle.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Circle.App.Pages;

public partial class ReceiptQueuePage : ContentPage
{
    private readonly ReceiptQueueService _queue;
    private readonly FinanceService _finance;
    private readonly AppStateService _state;
    private readonly IShareIntentService _share;

    public ReceiptQueuePage(ReceiptQueueService queue, FinanceService finance, AppStateService state, IShareIntentService share)
    {
        _queue = queue;
        _finance = finance;
        _state = state;
        _share = share;
        _share.FileReceived += OnFileReceived;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        if (_state.Settings.PrimaryGroupId is null) return;
        var items = await _queue.GetPendingAsync(_state.Settings.PrimaryGroupId.Value);
        QueueView.ItemsSource = items.Select(i => $"{i.ReceivedAt:g} — {Path.GetFileName(i.FilePath)}").ToList();
        _pendingIds = items.Select(i => i.Id).ToList();
    }

    private List<Guid> _pendingIds = [];

    private async void OnFileReceived(string path, string? mimeType)
    {
        if (_state.Settings.PrimaryGroupId is null) return;
        await _queue.EnqueueFileAsync(_state.Settings.PrimaryGroupId.Value, path, mimeType);
        await RefreshAsync();
    }

    private async void OnCaptureClicked(object sender, EventArgs e)
    {
        if (MediaPicker.Default.IsCaptureSupported)
        {
            var photo = await MediaPicker.Default.CapturePhotoAsync();
            if (photo is null) return;
            var local = Path.Combine(FileSystem.CacheDirectory, photo.FileName);
            await using var src = await photo.OpenReadAsync();
            await using var dst = File.OpenWrite(local);
            await src.CopyToAsync(dst);
            OnFileReceived(local, "image/jpeg");
        }
    }

    private async void OnProcessFirstClicked(object sender, EventArgs e)
    {
        if (_pendingIds.Count == 0 || _state.Settings.LocalMemberId is null || _state.Settings.PrimaryGroupId is null) return;
        var itemId = _pendingIds[0];
        var amountStr = await DisplayPromptAsync("Receipt", "Amount", "OK", "Cancel", keyboard: Keyboard.Numeric);
        if (!decimal.TryParse(amountStr, out var amount)) return;

        await using var db = await Handler!.MauiContext!.Services.GetRequiredService<IDbContextFactory<CircleDbContext>>().CreateDbContextAsync();
        var cat = await db.FinanceCategories.FirstOrDefaultAsync(c => c.GroupId == _state.Settings.PrimaryGroupId.Value);
        if (cat is null) return;

        await _queue.ProcessItemAsync(itemId, cat.Id, amount, _finance, _state.Settings.LocalMemberId.Value);
        await RefreshAsync();
    }
}
