using Circle.App.Services;
using Circle.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Circle.App.Pages;

public partial class GroupsPage : ContentPage
{
    private readonly IDbContextFactory<CircleDbContext> _dbFactory;

    public GroupsPage(IDbContextFactory<CircleDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await using var db = await _dbFactory.CreateDbContextAsync();
        var groups = await db.Groups.Include(g => g.Members).ToListAsync();
        GroupsView.ItemsSource = groups.Select(g => $"{g.Name} ({g.Members.Count} members){(g.IsPrimaryFamily ? " *" : "")}").ToList();
    }
}
