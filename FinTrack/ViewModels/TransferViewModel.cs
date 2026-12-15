using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Helpers;
using FinTrack.Localization;
using FinTrack.Models;
using FinTrack.Services;

namespace FinTrack.ViewModels;

/// <summary>Створення/редагування переказу між рахунками. Параметр навігації ?id=... вмикає режим редагування.</summary>
public partial class TransferViewModel(
    ITransferService transfers,
    ITransactionService transactions,
    ICurrencyService currencies) : ObservableObject, IQueryAttributable
{
    private int _editId;
    private bool _initialized;
    private bool _amountToEdited;
    private bool _settingAmountTo;

    [ObservableProperty]
    private string title = Loc.T("NewTransfer");

    [ObservableProperty]
    private Account? fromAccount;

    [ObservableProperty]
    private Account? toAccount;

    [ObservableProperty]
    private string amountFromText = string.Empty;

    [ObservableProperty]
    private string amountToText = string.Empty;

    [ObservableProperty]
    private DateTime date = DateTime.Today;

    [ObservableProperty]
    private string? note;

    public ObservableCollection<Account> Accounts { get; } = [];

    /// <summary>Друге поле суми потрібне лише коли рахунки в різних валютах.</summary>
    public bool NeedsReceivedAmount =>
        FromAccount is not null && ToAccount is not null
        && !string.Equals(FromAccount.Currency, ToAccount.Currency, StringComparison.OrdinalIgnoreCase);

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var value) && int.TryParse(value?.ToString(), out var id))
            _editId = id;
    }

    partial void OnFromAccountChanged(Account? value) => AccountsChanged();
    partial void OnToAccountChanged(Account? value) => AccountsChanged();
    partial void OnAmountFromTextChanged(string value) => _ = RecalculateReceivedAsync();

    partial void OnAmountToTextChanged(string value)
    {
        // Якщо користувач сам змінив суму зарахування — більше її не перераховуємо автоматично.
        if (!_settingAmountTo)
            _amountToEdited = true;
    }

    private void AccountsChanged()
    {
        OnPropertyChanged(nameof(NeedsReceivedAmount));
        _ = RecalculateReceivedAsync();
    }

    private async Task RecalculateReceivedAsync()
    {
        if (_amountToEdited || FromAccount is null || ToAccount is null || !NeedsReceivedAmount)
            return;

        if (!AmountParser.TryParse(AmountFromText, out var amount) || amount <= 0)
            return;

        var converted = await currencies.ConvertAsync(amount, FromAccount.Currency, ToAccount.Currency);

        _settingAmountTo = true;
        try
        {
            AmountToText = Math.Round(converted, 2).ToString("0.##", CultureInfo.CurrentCulture);
        }
        finally
        {
            _settingAmountTo = false;
        }
    }

    [RelayCommand]
    private async Task InitAsync()
    {
        if (_initialized)
            return;
        _initialized = true;

        foreach (var account in await transactions.GetAccountsAsync())
            Accounts.Add(account);

        if (Accounts.Count < 2)
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("NeedTwoAccounts"), Loc.T("Ok"));
            await Shell.Current.GoToAsync("..");
            return;
        }

        var existing = _editId != 0 ? await transfers.GetByIdAsync(_editId) : null;
        if (existing is not null)
        {
            Title = Loc.T("EditTransfer");
            _amountToEdited = true; // сума зарахування вже збережена — не перезаписуємо її курсом
            FromAccount = Accounts.FirstOrDefault(a => a.Id == existing.FromAccountId);
            ToAccount = Accounts.FirstOrDefault(a => a.Id == existing.ToAccountId);
            AmountFromText = existing.AmountFrom.ToString("0.##", CultureInfo.CurrentCulture);
            AmountToText = existing.AmountTo.ToString("0.##", CultureInfo.CurrentCulture);
            Date = existing.Date;
            Note = existing.Note;
        }
        else
        {
            FromAccount = Accounts[0];
            ToAccount = Accounts[1];
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (FromAccount is null || ToAccount is null || FromAccount.Id == ToAccount.Id)
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("ErrTransferAccounts"), Loc.T("Ok"));
            return;
        }

        if (!AmountParser.TryParse(AmountFromText, out var amountFrom) || amountFrom <= 0)
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("ErrAmount"), Loc.T("Ok"));
            return;
        }

        var amountTo = amountFrom;
        if (NeedsReceivedAmount && (!AmountParser.TryParse(AmountToText, out amountTo) || amountTo <= 0))
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("ErrAmount"), Loc.T("Ok"));
            return;
        }

        await transfers.SaveAsync(new Transfer
        {
            Id = _editId,
            FromAccountId = FromAccount.Id,
            ToAccountId = ToAccount.Id,
            AmountFrom = amountFrom,
            AmountTo = amountTo,
            Date = Date,
            Note = string.IsNullOrWhiteSpace(Note) ? null : Note.Trim(),
        });

        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private Task CancelAsync() => Shell.Current.GoToAsync("..");
}
