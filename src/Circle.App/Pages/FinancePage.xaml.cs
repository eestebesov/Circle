using Circle.App.Services;
using Circle.Core.Enums;
using Circle.Core.Models;

namespace Circle.App.Pages;

public partial class FinancePage : ContentPage
{
    private readonly FinanceService _finance;
    private readonly AppStateService _state;

    public FinancePage(FinanceService finance, AppStateService state)
    {
        _finance = finance;
        _state = state;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_state.Settings.PrimaryGroupId is null) return;
        var records = await _finance.GetRecordsAsync(_state.Settings.PrimaryGroupId.Value, MemberRole.Admin, false);
        RecordsView.ItemsSource = records.Select(r =>
            $"{r.Type}: {r.Description} {(r.Amount.HasValue ? r.Amount.Value.ToString("C") : "—")} {(r.IsCompleted ? "[done]" : "[pending]")}").ToList();
    }

    private async void OnAddPaymentTaskClicked(object sender, EventArgs e)
    {
        if (_state.Settings.PrimaryGroupId is null || _state.Settings.LocalMemberId is null) return;
        var desc = await DisplayPromptAsync("Payment", "Pay for what?", "Save", "Cancel");
        if (string.IsNullOrWhiteSpace(desc)) return;

        var record = new FinanceRecord
        {
            Id = Guid.NewGuid(),
            GroupId = _state.Settings.PrimaryGroupId.Value,
            Type = FinanceType.PaymentTask,
            Description = desc,
            CreatedByMemberId = _state.Settings.LocalMemberId.Value,
            DueAt = DateTimeOffset.Now.AddDays(7)
        };
        await _finance.SaveRecordAsync(record);
        OnAppearing();
    }

    private async void OnAddExpenseClicked(object sender, EventArgs e)
    {
        if (_state.Settings.PrimaryGroupId is null || _state.Settings.LocalMemberId is null) return;
        var desc = await DisplayPromptAsync("Expense", "Description", "Save", "Cancel");
        if (string.IsNullOrWhiteSpace(desc)) return;
        var amountStr = await DisplayPromptAsync("Expense", "Amount", "Save", "Cancel", keyboard: Keyboard.Numeric);
        decimal? amount = decimal.TryParse(amountStr, out var a) ? a : null;

        await _finance.SaveRecordAsync(new FinanceRecord
        {
            Id = Guid.NewGuid(),
            GroupId = _state.Settings.PrimaryGroupId.Value,
            Type = FinanceType.Expense,
            Description = desc,
            Amount = amount,
            CreatedByMemberId = _state.Settings.LocalMemberId.Value,
            IsCompleted = true,
            CompletedAt = DateTimeOffset.UtcNow
        });
        OnAppearing();
    }
}
