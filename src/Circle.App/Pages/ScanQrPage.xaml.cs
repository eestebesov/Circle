using Circle.App.Services;
using Circle.Core.Enums;
using ZXing.Net.Maui;

namespace Circle.App.Pages;

public partial class ScanQrPage : ContentPage
{
    private readonly InviteService _invite;

    public ScanQrPage(InviteService invite)
    {
        _invite = invite;
        InitializeComponent();
        Scanner.Options = new BarcodeReaderOptions { Formats = BarcodeFormat.QrCode, AutoRotate = true };
        Scanner.BarcodesDetected += OnBarcodeDetected;
    }

    private async void OnBarcodeDetected(object? sender, BarcodeDetectionEventArgs e)
    {
        var code = e.Results?.FirstOrDefault()?.Value;
        if (string.IsNullOrEmpty(code)) return;
        Scanner.IsDetecting = false;

        string token = code;
        if (code.StartsWith("circle://join?", StringComparison.OrdinalIgnoreCase))
        {
            var q = code[(code.IndexOf('?') + 1)..];
            foreach (var part in q.Split('&'))
            {
                var kv = part.Split('=', 2);
                if (kv.Length == 2 && kv[0] == "token")
                    token = Uri.UnescapeDataString(kv[1]);
            }
        }

        var name = await DisplayPromptAsync("Join", "Your display name", "Join", "Cancel", "Name");
        if (string.IsNullOrWhiteSpace(name)) { Scanner.IsDetecting = true; return; }

        try
        {
            var result = await _invite.JoinByTokenAsync(token, name, MemberRole.Adult);
            await DisplayAlert("Joined", $"Group: {result?.GroupName}", "OK");
            await Shell.Current.GoToAsync("//home");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
            Scanner.IsDetecting = true;
        }
    }
}
