using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Circle.App.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Circle.App;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
[IntentFilter([Intent.ActionSend], Categories = [Intent.CategoryDefault], DataMimeType = "image/*")]
[IntentFilter([Intent.ActionSend], Categories = [Intent.CategoryDefault], DataMimeType = "application/pdf")]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        HandleShareIntent(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        HandleShareIntent(intent);
    }

    private void HandleShareIntent(Intent? intent)
    {
        if (intent?.Action != Intent.ActionSend) return;
        var share = IPlatformApplication.Current?.Services.GetService<IShareIntentService>();
        if (share is null) return;

        try
        {
            if (intent.Type?.StartsWith("image/", StringComparison.Ordinal) == true && intent.GetParcelableExtra(Intent.ExtraStream) is Android.Net.Uri uri)
            {
                var path = CopyToCache(uri, "shared_receipt.jpg");
                share.NotifyFileReceived(path, intent.Type);
            }
            else if (intent.Type == "application/pdf" && intent.GetParcelableExtra(Intent.ExtraStream) is Android.Net.Uri pdfUri)
            {
                var path = CopyToCache(pdfUri, "shared_receipt.pdf");
                share.NotifyFileReceived(path, intent.Type);
            }
        }
        catch { /* share handling best-effort */ }
    }

    private string CopyToCache(Android.Net.Uri uri, string fileName)
    {
        var dest = Path.Combine(CacheDir?.AbsolutePath ?? FileSystem.CacheDirectory, fileName);
        using var input = ContentResolver!.OpenInputStream(uri)!;
        using var output = File.OpenWrite(dest);
        input.CopyTo(output);
        return dest;
    }
}
