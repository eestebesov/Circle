using Circle.App.Services;
using Circle.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Circle.App;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    }

    protected override async void OnStart()
    {
        base.OnStart();
        var bootstrap = Handler?.MauiContext?.Services.GetService<BootstrapService>();
        var dbFactory = Handler?.MauiContext?.Services.GetService<IDbContextFactory<CircleDbContext>>();
        if (bootstrap is null || dbFactory is null) return;

        await bootstrap.InitializeAsync("Me");
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.Database.EnsureCreatedAsync();
        await bootstrap.ConnectP2PAsync();
    }
}
