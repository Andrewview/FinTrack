using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Helpers;
using FinTrack.Localization;
using FinTrack.Models;
using FinTrack.Services;

namespace FinTrack.ViewModels;

/// <summary>
/// Додавання/редагування операції. Якщо у навігації передано ?id=..., відкривається режим редагування.
/// Після збереження витрати перевіряється бюджет категорії.
/// </summary>
public partial class AddTransactionViewModel(ITransactionService service, IBudgetService budgets)
    : ObservableObject, IQueryAttributable
{
    private int _editId;
    private bool _initialized;

    [ObservableProperty]
    private string title = Loc.T("NewTransaction");

    [ObservableProperty]
    private string amountText = string.Empty;

    [ObservableProperty]
    private string? note;

    [ObservableProperty]
    private DateTime date = DateTime.Today;

    [ObservableProperty]
    private bool isIncome;

    [ObservableProperty]
    private Category? selectedCategory;

    [ObservableProperty]
    private Account? selectedAccount;

    public ObservableCollection<Category> Categories { get; } = [];
    public ObservableCollection<Account> Accounts { get; } = [];

    // Для двох RadioButton: «Витрата» / «Дохід»
    public bool IsExpense
    {
        get => !IsIncome;
        set => IsIncome = !value;
    }

    partial void OnIsIncomeChanged(bool value)
    {
        OnPropertyChanged(nameof(IsExpense));
        _ = ReloadCategoriesAsync();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var value) && int.TryParse(value?.ToString(), out var id))
            _editId = id;
    }

    [RelayCommand]
    private async Task InitAsync()
    {
        if (_initialized) return;
        _initialized = true;

        foreach (var account in await service.GetAccountsAsync())
            Accounts.Add(account);

        FinanceTransaction? existing = null;
        if (_editId != 0)
        {
            existing = await service.GetByIdAsync(_editId);
            if (existing is not null)
            {
                Title = Loc.T("EditTransaction");
                AmountText = existing.Amount.ToString("0.##", CultureInfo.CurrentCulture);
                Note = existing.Note;
                Date = existing.Date;
                IsIncome = existing.Type == TransactionType.Income;
            }
        }

        await ReloadCategoriesAsync();

        if (existing is not null)
        {
            SelectedCategory = Categories.FirstOrDefault(c => c.Id == existing.CategoryId);
            SelectedAccount = Accounts.FirstOrDefault(a => a.Id == existing.AccountId);
        }
        else
        {
            SelectedAccount = Accounts.FirstOrDefault();
        }
    }

    private async Task ReloadCategoriesAsync()
    {
        var type = IsIncome ? TransactionType.Income : TransactionType.Expense;
        var items = await service.GetCategoriesAsync(type);

        Categories.Clear();
        foreach (var c in items)
            Categories.Add(c);

        SelectedCategory = Categories.FirstOrDefault();
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (!AmountParser.TryParse(AmountText, out var amount) || amount <= 0)
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("ErrAmount"), Loc.T("Ok"));
            return;
        }

        if (SelectedCategory is null || SelectedAccount is null)
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("ErrCategoryAccount"), Loc.T("Ok"));
            return;
        }

        var transaction = new FinanceTransaction
        {
            Id = _editId,
            Amount = amount,
            Type = IsIncome ? TransactionType.Income : TransactionType.Expense,
            CategoryId = SelectedCategory.Id,
            AccountId = SelectedAccount.Id,
            Date = Date,
            Note = string.IsNullOrWhiteSpace(Note) ? null : Note.Trim(),
        };

        await service.SaveAsync(transaction);
        await NotifyIfBudgetExceededAsync(transaction);
        await Shell.Current.GoToAsync("..");
    }

    /// <summary>Показує попередження, якщо витрати категорії за місяць дійшли до 80% ліміту або перевищили його.</summary>
    private async Task NotifyIfBudgetExceededAsync(FinanceTransaction transaction)
    {
        if (transaction.Type != TransactionType.Expense)
            return;

        var status = await budgets.GetStatusAsync(transaction.CategoryId, transaction.Date);
        if (status is not { HasLimit: true })
            return;

        if (status.IsExceeded)
        {
            await Shell.Current.DisplayAlertAsync(
                Loc.T("BudgetExceededTitle"),
                Loc.T("BudgetExceededMsg", status.Name, status.Spent, status.Limit!.Value),
                Loc.T("Ok"));
        }
        else if (status.Ratio >= 0.8)
        {
            await Shell.Current.DisplayAlertAsync(
                Loc.T("BudgetWarningTitle"),
                Loc.T("BudgetWarningMsg", status.Name, status.Ratio, status.Spent, status.Limit!.Value),
                Loc.T("Ok"));
        }
    }

    [RelayCommand]
    private Task CancelAsync() => Shell.Current.GoToAsync("..");
}
