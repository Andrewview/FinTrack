using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Localization;
using FinTrack.Models;
using FinTrack.Services;

namespace FinTrack.ViewModels;

public partial class CategoriesViewModel(ICategoryService service) : ObservableObject
{
    private int _loadVersion;

    [ObservableProperty]
    private bool showIncome;

    public bool ShowExpense
    {
        get => !ShowIncome;
        set => ShowIncome = !value;
    }

    public ObservableCollection<Category> Items { get; } = [];

    partial void OnShowIncomeChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowExpense));
        _ = LoadAsync();
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadAsync()
    {
        var version = ++_loadVersion;
        var list = await service.GetAsync(ShowIncome ? TransactionType.Income : TransactionType.Expense);

        if (version != _loadVersion)
            return;

        Items.Clear();
        foreach (var item in list)
            Items.Add(item);
    }

    [RelayCommand]
    private Task AddAsync() =>
        Shell.Current.GoToAsync($"{Routes.CategoryEdit}?type={(ShowIncome ? 1 : 0)}");

    [RelayCommand]
    private Task EditAsync(Category category) =>
        Shell.Current.GoToAsync($"{Routes.CategoryEdit}?id={category.Id}");

    [RelayCommand]
    private async Task DeleteAsync(Category category)
    {
        var confirmed = await Shell.Current.DisplayAlertAsync(
            Loc.T("DeleteCategoryTitle"), category.Display, Loc.T("Delete"), Loc.T("Cancel"));
        if (!confirmed)
            return;

        if (await service.TryDeleteAsync(category.Id) == DeleteResult.InUse)
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("CategoryInUse"), Loc.T("Ok"));
            return;
        }

        await LoadAsync();
    }
}
