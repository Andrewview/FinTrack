using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Helpers;
using FinTrack.Localization;
using FinTrack.Models;
using FinTrack.Services;

namespace FinTrack.ViewModels;

public partial class BudgetsViewModel(IBudgetService budgets) : ObservableObject
{
    public ObservableCollection<BudgetStatus> Items { get; } = [];

    public string MonthTitle => Loc.MonthTitle(DateTime.Today);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadAsync()
    {
        var list = await budgets.GetStatusesAsync(DateTime.Today);

        Items.Clear();
        foreach (var item in list)
            Items.Add(item);

        OnPropertyChanged(nameof(MonthTitle));
    }

    [RelayCommand]
    private async Task SetLimitAsync(BudgetStatus item)
    {
        var current = item.HasLimit
            ? item.Limit!.Value.ToString("0.##", CultureInfo.InvariantCulture)
            : string.Empty;

        var answer = await Shell.Current.DisplayPromptAsync(
            Loc.T("SetLimitTitle"),
            Loc.T("SetLimitMsg", item.Name, item.Currency),
            Loc.T("Save"), Loc.T("Cancel"),
            placeholder: "0",
            maxLength: 12,
            keyboard: Keyboard.Numeric,
            initialValue: current);

        if (answer is null)
            return; // користувач натиснув «Скасувати»

        if (string.IsNullOrWhiteSpace(answer))
        {
            await budgets.SetLimitAsync(item.CategoryId, null); // порожнє поле — прибрати ліміт
        }
        else if (AmountParser.TryParse(answer, out var limit) && limit > 0)
        {
            await budgets.SetLimitAsync(item.CategoryId, limit);
        }
        else
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("ErrAmount"), Loc.T("Ok"));
            return;
        }

        await LoadAsync();
    }
}
