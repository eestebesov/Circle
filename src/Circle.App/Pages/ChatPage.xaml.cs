using Circle.App.Services;

namespace Circle.App.Pages;

public partial class ChatPage : ContentPage
{
    private readonly ChatService _chat;
    private readonly AppStateService _state;

    public ChatPage(ChatService chat, AppStateService state)
    {
        _chat = chat;
        _state = state;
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
        var msgs = await _chat.GetMessagesAsync(_state.Settings.PrimaryGroupId.Value, null);
        MessagesView.ItemsSource = msgs.Select(m => $"[{m.SentAt:t}] {m.Text}").ToList();
    }

    private async void OnSendClicked(object sender, EventArgs e)
    {
        if (_state.Settings.PrimaryGroupId is null || _state.Settings.LocalMemberId is null) return;
        if (string.IsNullOrWhiteSpace(MessageEntry.Text)) return;
        await _chat.SendTextAsync(_state.Settings.PrimaryGroupId.Value, _state.Settings.LocalMemberId.Value, MessageEntry.Text, null);
        MessageEntry.Text = string.Empty;
        await RefreshAsync();
    }
}
