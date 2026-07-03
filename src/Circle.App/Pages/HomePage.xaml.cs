using Circle.App.Services;

namespace Circle.App.Pages;

public partial class HomePage : ContentPage
{
    private readonly AppStateService _state;
    private readonly SosService _sos;
    private readonly BootstrapService _bootstrap;

    public HomePage(AppStateService state, SosService sos, BootstrapService bootstrap)
    {
        _state = state;
        _sos = sos;
        _bootstrap = bootstrap;
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        StatusLabel.Text = _state.IsInitialized ? "Ready" : "Initializing...";
        GroupLabel.Text = _state.Settings.PrimaryGroupId?.ToString() ?? "No group";
    }

    private async void OnInviteClicked(object sender, EventArgs e)
        => await Shell.Current.GoToAsync("invite");

    private async void OnScanClicked(object sender, EventArgs e)
        => await Shell.Current.GoToAsync("scan");

    private async void OnSosClicked(object sender, EventArgs e)
    {
        if (_state.Settings.PrimaryGroupId is null || _state.Settings.LocalMemberId is null) return;
        try
        {
            var loc = await Geolocation.GetLastKnownLocationAsync();
            await _sos.SendSosAsync(_state.Settings.PrimaryGroupId.Value, _state.Settings.LocalMemberId.Value,
                loc?.Latitude, loc?.Longitude);
            await DisplayAlert("SOS", "Alert sent to family admins", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("SOS", ex.Message, "OK");
        }
    }

    private async void OnCheckInClicked(object sender, EventArgs e)
    {
        if (_state.Settings.LocalMemberId is null) return;
        var status = await DisplayPromptAsync("Check-in", "Where are you?", "OK", "Cancel", "Home");
        if (!string.IsNullOrWhiteSpace(status))
            await _sos.CheckInAsync(_state.Settings.LocalMemberId.Value, status);
    }

    private async void OnSyncClicked(object sender, EventArgs e)
    {
        await _bootstrap.ConnectP2PAsync();
        await DisplayAlert("P2P", "Peer sync initiated", "OK");
    }
}
