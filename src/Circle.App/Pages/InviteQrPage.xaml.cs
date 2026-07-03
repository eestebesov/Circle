using Circle.App.Services;
using ZXing.Net.Maui;

namespace Circle.App.Pages;

public partial class InviteQrPage : ContentPage
{
    private readonly InviteService _invite;
    private readonly AppStateService _state;

    public InviteQrPage(InviteService invite, AppStateService state)
    {
        _invite = invite;
        _state = state;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_state.Settings.PrimaryGroupId is null) return;
        var resp = await _invite.CreateInviteAsync(_state.Settings.PrimaryGroupId.Value);
        if (resp is null) return;
        QrGenerator.Value = resp.QrPayload;
        TokenLabel.Text = $"Expires: {resp.ExpiresAt:g}";
    }
}
