using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Helpers;
using FinTrack.Localization;
using FinTrack.Models;
using FinTrack.Services;

namespace FinTrack.ViewModels;

/// <summary>Створення/редагування рахунку. Параметр навігації ?id=... вмикає режим редагування.</summary>
public partial class AccountEditViewModel(IAccountService service) : ObservableObject, IQueryAttributable
{
    private int _editId;
    private bool _initialized;

    [ObservableProperty]
    private string title = Loc.T("NewAccount");

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string initialBalanceText = "0";

    [ObservableProperty]
    private string currency = "UAH";

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var id) && int.TryParse(id?.ToString(), out var editId))
            _editId = editId;
    }

    [RelayCommand]
    private async Task InitAsync()
    {
        if (_initialized || _editId == 0)
            return;
        _initialized = true;

        var account = await service.GetByIdAsync(_editId);
        if (account is null)
            return;

        Title = Loc.T("EditAccount");
        Name = account.Name;
        InitialBalanceText = account.InitialBalance.ToString("0.##", CultureInfo.CurrentCulture);
        Currency = account.Currency;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("ErrName"), Loc.T("Ok"));
            return;
        }

        if (!AmountParser.TryParse(InitialBalanceText, out var balance))
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("ErrBalance"), Loc.T("Ok"));
            return;
        }

        var account = _editId == 0
            ? new Account()
            : await service.GetByIdAsync(_editId) ?? new Account();

        var currency = string.IsNullOrWhiteSpace(Currency)
            ? CurrencyService.DefaultBase
            : CurrencyService.Normalize(Currency);

        // Суми за рахунком зберігаються в його валюті, тож змінити її після появи операцій не можна.
        if (_editId != 0
            && !string.Equals(currency, account.Currency, StringComparison.OrdinalIgnoreCase)
            && await service.HasOperationsAsync(_editId))
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("CurrencyLocked"), Loc.T("Ok"));
            return;
        }

        account.Name = Name.Trim();
        account.InitialBalance = balance;
        account.Currency = currency;

        await service.SaveAsync(account);
        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private Task CancelAsync() => Shell.Current.GoToAsync("..");
}
