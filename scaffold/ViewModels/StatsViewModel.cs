using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Localization;
using FinTrack.Models;
using FinTrack.Services;

namespace FinTrack.ViewModels;

public partial class StatsViewModel(IStatisticsService statistics) : ObservableObject
{
    private int _loadVersion;

    [ObservableProperty]
    private DateTime currentMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    [ObservableProperty]
    private bool showIncome;

    [ObservableProperty]
    private decimal total;

    public ObservableCollection<CategoryStat> Categories { get; } = [];

    public IReadOnlyList<MonthStat> Trend { get; private set; } = [];

    /// <summary>Доходи/витрати по днях обраного місяця.</summary>
    public IReadOnlyList<DayStat> Daily { get; private set; } = [];

    public bool HasDaily => Daily.Any(d => d.Income > 0 || d.Expense > 0);

    public bool ShowExpense
    {
        get => !ShowIncome;
        set => ShowIncome = !value;
    }

    public bool IsEmpty => Categories.Count == 0;

    public bool HasData => !IsEmpty;

    public string MonthTitle => Loc.MonthTitle(CurrentMonth);

    /// <summary>Викликається після оновлення даних — сторінка перемальовує діаграми.</summary>
    public event EventHandler? DataLoaded;

    partial void OnCurrentMonthChanged(DateTime value) => OnPropertyChanged(nameof(MonthTitle));

    partial void OnShowIncomeChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowExpense));
        _ = LoadAsync();
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadAsync()
    {
        var version = ++_loadVersion;

        var from = CurrentMonth;
        var to = from.AddMonths(1);
        var type = ShowIncome ? TransactionType.Income : TransactionType.Expense;

        var breakdown = await statistics.GetCategoryBreakdownAsync(from, to, type);
        var trend = await statistics.GetMonthlyTrendAsync(from, 6);
        var daily = await statistics.GetDailyAsync(from, to);

        if (version != _loadVersion)
            return;

        Categories.Clear();
        foreach (var item in breakdown)
            Categories.Add(item);

        Trend = trend;
        Daily = daily;
        Total = breakdown.Sum(c => c.Amount);

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasData));
        OnPropertyChanged(nameof(HasDaily));
        OnPropertyChanged(nameof(MonthTitle));
        DataLoaded?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void SelectExpense() => ShowIncome = false;

    [RelayCommand]
    private void SelectIncome() => ShowIncome = true;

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
}
