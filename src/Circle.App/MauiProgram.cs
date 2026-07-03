using Circle.App.Services;
using Circle.Core.Contracts;
using Circle.Core.Data;
using Circle.Core.Services;
using Circle.P2P;
using CommunityToolkit.Maui;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Plugin.LocalNotification;
using ZXing.Net.Maui.Controls;

namespace Circle.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseBarcodeReader()
            .UseLocalNotification()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "circle.db");
        builder.Services.AddDbContextFactory<CircleDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));

        builder.Services.AddSingleton<AppStateService>();
        builder.Services.AddSingleton<WebRtcPeerManager>();
        builder.Services.AddSingleton<IShareIntentService, ShareIntentService>();

        builder.Services.AddSingleton<IP2PTransport>(sp =>
        {
            var state = sp.GetRequiredService<AppStateService>();
            var peerManager = sp.GetRequiredService<WebRtcPeerManager>();
            var deviceId = state.Settings.DeviceId != Guid.Empty ? state.Settings.DeviceId : Guid.NewGuid();
            return peerManager.GetOrCreateTransport(deviceId);
        });
        builder.Services.AddSingleton<P2PMessageBus>();
        builder.Services.AddSingleton<StoreForwardService>();
        builder.Services.AddSingleton<P2PSyncService>();

        builder.Services.AddHttpClient<ILinkServerClient, LinkServerClient>(c =>
            c.BaseAddress = new Uri(AppSettings.LinkServerBaseUrl));

        builder.Services.AddSingleton<BootstrapService>();
        builder.Services.AddSingleton<InviteService>();
        builder.Services.AddSingleton<ScheduleService>();
        builder.Services.AddSingleton<AlarmService>();
        builder.Services.AddSingleton<ChatService>();
        builder.Services.AddSingleton<FinanceService>();
        builder.Services.AddSingleton<ReceiptQueueService>();
        builder.Services.AddSingleton<ShoppingService>();
        builder.Services.AddSingleton<ChoreService>();
        builder.Services.AddSingleton<SosService>();

        builder.Services.AddTransient<Pages.HomePage>();
        builder.Services.AddTransient<Pages.GroupsPage>();
        builder.Services.AddTransient<Pages.InviteQrPage>();
        builder.Services.AddTransient<Pages.ScanQrPage>();
        builder.Services.AddTransient<Pages.SchedulePage>();
        builder.Services.AddTransient<Pages.ChatPage>();
        builder.Services.AddTransient<Pages.FinancePage>();
        builder.Services.AddTransient<Pages.ReceiptQueuePage>();
        builder.Services.AddTransient<Pages.ShoppingPage>();
        builder.Services.AddTransient<Pages.ChoresPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
