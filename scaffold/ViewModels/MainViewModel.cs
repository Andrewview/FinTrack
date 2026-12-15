using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Helpers;
using FinTrack.Localization;
using FinTrack.Models;
using FinTrack.Services;

namespace FinTrack.ViewModels;

public partial class MainViewModel(
    ITransactionService service,
    ITransferService transfers,
    ICurrencyService currencies) : ObservableObject
{
    private int _loadVersion;
    private bool _suppressReload;

    [ObservableProperty]
    private DateTime currentMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    [ObservableProperty]
    private decimal balance;

    [ObservableProperty]
    private decimal totalIncome;

    [ObservableProperty]
    private decimal totalExpense;

    [ObservableProperty]
    private string baseCurrency = CurrencyService.DefaultBase;

    // --- Пошук і фільтри ---

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private bool showFilters;

    [ObservableProperty]
    private bool allTime;

    [ObservableProperty]
    private Category? filterCategory;

    [ObservableProperty]
    private Account? filterAccount;

    [ObservableProperty]
    private string minAmountText = string.Empty;

    [ObservableProperty]
    private string maxAmountText = string.Empty;

    [ObservableProperty]
    private int resultCount;

    public ObservableCollection<TransactionItem> Transactions { get; } = [];
    public ObservableCollection<Category> FilterCategories { get; } = [];
    public ObservableCollection<Account> FilterAccounts { get; } = [];

    public string MonthTitle => Loc.MonthTitle(CurrentMonth);
    public string BalanceText => $"{Balance:N2} {BaseCurrency}";
    public string IncomeText => $"+{TotalIncome:N2} {BaseCurrency}";
    public string ExpenseText => $"−{TotalExpense:N2} {BaseCurrency}";

    /// <summary>Чи діє зараз хоч якась умова пошуку — тоді показуємо лічильник знайденого.</summary>
    public bool IsFiltering => BuildFilter().HasCriteria || AllTime;

    public string FoundText => Loc.T("FoundCount", ResultCount);

    // --- Порожній стан: різний для «даних ще немає» та «за пошуком нічого немає» ---

    private bool HasCriteria => BuildFilter().HasCriteria;

    public string EmptyIcon => HasCriteria ? Icons.SearchOff : Icons.Receipt;
    public string EmptyTitle => Loc.T(HasCriteria ? "EmptyNoResultsTitle" : "EmptyTransactionsTitle");
    public string EmptyMessage => Loc.T(HasCriteria ? "EmptyNoResultsHint" : "EmptyTransactionsHint");
    public string EmptyActionText => Loc.T(HasCriteria ? "ResetFilters" : "EmptyAddFirst");
    public ICommand EmptyActionCommand => HasCriteria ? ResetFiltersCommand : AddCommand;

    private void RaiseEmptyStateChanged()
    {
        OnPropertyChanged(nameof(EmptyIcon));
        OnPropertyChanged(nameof(EmptyTitle));
        OnPropertyChanged(nameof(EmptyMessage));
        OnPropertyChanged(nameof(EmptyActionText));
        OnPropertyChanged(nameof(EmptyActionCommand));
    }

    /// <summary>Місяць можна гортати лише коли не вибрано «За весь час».</summary>
    public bool CanBrowseMonths => !AllTime;

    partial void OnCurrentMonthChanged(DateTime value) => OnPropertyChanged(nameof(MonthTitle));
    partial void OnBalanceChanged(decimal value) => OnPropertyChanged(nameof(BalanceText));
    partial void OnTotalIncomeChanged(decimal value) => OnPropertyChanged(nameof(IncomeText));
    partial void OnTotalExpenseChanged(decimal value) => OnPropertyChanged(nameof(ExpenseText));
    partial void OnBaseCurrencyChanged(string value)
    {
        OnPropertyChanged(nameof(BalanceText));
        OnPropertyChanged(nameof(IncomeText));
        OnPropertyChanged(nameof(ExpenseText));
    }

    partial void OnResultCountChanged(int value) => OnPropertyChanged(nameof(FoundText));

    partial void OnAllTimeChanged(bool value)
    {
        OnPropertyChanged(nameof(CanBrowseMonths));
        ReloadAfterFilterChange();
    }

    partial void OnSearchTextChanged(string value) => ReloadAfterFilterChange();
    partial void OnFilterCategoryChanged(Category? value) => ReloadAfterFilterChange();
    partial void OnFilterAccountChanged(Account? value) => ReloadAfterFilterChange();
    partial void OnMinAmountTextChanged(string value) => ReloadAfterFilterChange();
    partial void OnMaxAmountTextChanged(string value) => ReloadAfterFilterChange();

    private void ReloadAfterFilterChange()
    {
        if (_suppressReload)
            return;

        OnPropertyChanged(nameof(IsFiltering));
        RaiseEmptyStateChanged();
        _ = LoadAsync();
    }

    private TransactionFilter BuildFilter(DateTime? from = null, DateTime? to = null)
    {
        decimal? min = AmountParser.TryParse(MinAmountText, out var minValue) ? minValue : null;
        decimal? max = AmountParser.TryParse(MaxAmountText, out var maxValue) ? maxValue : null;

        return new TransactionFilter(
            from, to,
            string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim(),
            FilterCategory is { Id: > 0 } category ? category.Id : null,
            FilterAccount is { Id: > 0 } account ? account.Id : null,
            min, max);
    }

    /// <summary>Викликається при появі сторінки: оновлює списки для фільтрів (могли змінитися категорії/рахунки) і дані.</summary>
    [RelayCommand]
    private async Task AppearingAsync()
    {
        await RefreshFilterOptionsAsync();
        await LoadAsync();
    }

    private async Task RefreshFilterOptionsAsync()
    {
        var categories = await service.GetCategoriesAsync();
        var accounts = await service.GetAccountsAsync();

        var selectedCategoryId = FilterCategory?.Id ?? 0;
        var selectedAccountId = FilterAccount?.Id ?? 0;

        _suppressReload = true;
        try
        {
            FilterCategories.Clear();
            FilterCategories.Add(new Category { Id = 0, Name = Loc.T("AllCategories"), Icon = string.Empty });
            foreach (var c in categories)
                FilterCategories.Add(c);

            FilterAccounts.Clear();
            FilterAccounts.Add(new Account { Id = 0, Name = Loc.T("AllAccounts"), Currency = string.Empty });
            foreach (var a in accounts)
                FilterAccounts.Add(a);

            // Якщо вибрана раніше категорія чи рахунок зникли — повертаємося до «Усі».
            FilterCategory = FilterCategories.FirstOrDefault(c => c.Id == selectedCategoryId) ?? FilterCategories[0];
            FilterAccount = FilterAccounts.FirstOrDefault(a => a.Id == selectedAccountId) ?? FilterAccounts[0];
        }
        finally
        {
            _suppressReload = false;
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadAsync()
    {
        // Якщо користувач швидко перемикає місяці чи друкує пошук, відповідь «застарілого» запиту ігноруємо.
        var version = ++_loadVersion;

        var from = CurrentMonth;
        var to = from.AddMonths(1);

        var filter = AllTime ? BuildFilter() : BuildFilter(from, to);

        var items = await service.SearchAsync(filter);
        var summary = await service.GetSummaryAsync(from, to);
        var currency = await currencies.GetBaseCurrencyAsync();

        if (version != _loadVersion)
            return;

        Transactions.Clear();
        foreach (var item in items)
            Transactions.Add(item);

        ResultCount = items.Count;
        BaseCurrency = currency;
        Balance = summary.Balance;
        TotalIncome = summary.Income;
        TotalExpense = summary.Expense;
        OnPropertyChanged(nameof(MonthTitle)); // мова могла змінитися
        OnPropertyChanged(nameof(FoundText));
        OnPropertyChanged(nameof(IsFiltering));
        RaiseEmptyStateChanged();
    }

    [RelayCommand]
    private void ToggleFilters() => ShowFilters = !ShowFilters;

    [RelayCommand]
    private void ResetFilters()
    {
        _suppressReload = true;
        try
        {
            SearchText = string.Empty;
            MinAmountText = string.Empty;
            MaxAmountText = string.Empty;
            AllTime = false;
            FilterCategory = FilterCategories.FirstOrDefault();
            FilterAccount = FilterAccounts.FirstOrDefault();
        }
        finally
        {
            _suppressReload = false;
        }

        ReloadAfterFilterChange();
    }

    [RelayCommand]
    private async Task PreviousMonthAsync()
    {
        CurrentMonth = CurrentMonth.AddMonths(-1);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task NextMonthAsync()
    {
        CurrentMonth = CurrentMonth.AddMonths(1);
        await LoadAsync();
    }

    [RelayCommand]
    private Task AddAsync() => Shell.Current.GoToAsync(Routes.AddTransaction);

    [RelayCommand]
    private Task AddTransferAsync() => Shell.Current.GoToAsync(Routes.TransferEdit);

    [RelayCommand]
    private Task EditAsync(TransactionItem item) =>
        item.IsTransfer
            ? Shell.Current.GoToAsync($"{Routes.TransferEdit}?id={item.Id}")
            : Shell.Current.GoToAsync($"{Routes.AddTransaction}?id={item.Id}");

    [RelayCommand]
    private async Task DeleteAsync(TransactionItem item)
    {
        var confirmed = await Shell.Current.DisplayAlertAsync(
            Loc.T(item.IsTransfer ? "DeleteTransferTitle" : "DeleteTransactionTitle"),
            item.IsTransfer
                ? $"{item.AccountName} → {item.ToAccountName}: {item.AmountText}"
                : $"{item.CategoryName}: {item.AmountText}",
            Loc.T("Delete"), Loc.T("Cancel"));

        if (!confirmed) return;

        if (item.IsTransfer)
            await transfers.DeleteAsync(item.Id);
        else
            await service.DeleteAsync(item.Id);

        await LoadAsync();
    }
}
