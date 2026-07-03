using Circle.App.Services;
using Circle.Core.Models;

namespace Circle.App.Pages;

public partial class ShoppingPage : ContentPage
{
    private readonly ShoppingService _shopping;
    private readonly AppStateService _state;
    private List<ShoppingListItem> _items = [];

    public ShoppingPage(ShoppingService shopping, AppStateService state)
    {
        _shopping = shopping;
        _state = state;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_state.Settings.PrimaryGroupId is null) return;
        _items = await _shopping.GetItemsAsync(_state.Settings.PrimaryGroupId.Value);
        ListView.ItemsSource = _items.Select(i => $"{(i.IsPurchased ? "[x]" : "[ ]")} {i.Title} {i.Quantity}").ToList();
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        if (_state.Settings.PrimaryGroupId is null) return;
        var title = await DisplayPromptAsync("Shopping", "Item", "Add", "Cancel");
        if (string.IsNullOrWhiteSpace(title)) return;
        await _shopping.AddItemAsync(new ShoppingListItem
        {
            Id = Guid.NewGuid(),
            GroupId = _state.Settings.PrimaryGroupId.Value,
            Title = title
        });
        OnAppearing();
    }

    private async void OnToggleClicked(object sender, EventArgs e)
    {
        if (_items.Count == 0 || _state.Settings.LocalMemberId is null) return;
        await _shopping.TogglePurchasedAsync(_items[0].Id, _state.Settings.LocalMemberId.Value);
        OnAppearing();
    }
}
