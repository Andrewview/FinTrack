using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Localization;
using FinTrack.Models;
using FinTrack.Services;

namespace FinTrack.ViewModels;

/// <summary>
/// Створення/редагування категорії. Параметри навігації: ?id=... (редагування) або ?type=0|1 (нова категорія).
/// Тип існуючої категорії змінювати не можна — це зламало б історичні операції.
/// </summary>
public partial class CategoryEditViewModel(ICategoryService service) : ObservableObject, IQueryAttributable
{
    private int _editId;
    private bool _initialized;

    [ObservableProperty]
    private string title = Loc.T("NewCategory");

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string icon = "📦";

    [ObservableProperty]
    private string? selectedIcon;

    [ObservableProperty]
    private ColorOption? selectedColor = ColorOption.Defaults[0];

    [ObservableProperty]
    private bool isIncome;

    public bool IsExpense
    {
        get => !IsIncome;
        set => IsIncome = !value;
    }

    /// <summary>Вибір «Витрата/Дохід» показуємо лише для нової категорії.</summary>
    public bool CanChangeType => _editId == 0;

    public IReadOnlyList<string> IconOptions { get; } =
    [
        "🍔", "🛒", "☕", "🚌", "🚗", "🏠", "💡", "📱", "🎬", "🎮", "⚽", "💊",
        "👕", "🎓", "✈️", "🐶", "📦", "💼", "🎁", "💰",
    ];

    public IReadOnlyList<ColorOption> ColorOptions { get; } = ColorOption.Defaults;

    partial void OnIsIncomeChanged(bool value) => OnPropertyChanged(nameof(IsExpense));

    partial void OnSelectedIconChanged(string? value)
    {
        if (!string.IsNullOrEmpty(value))
            Icon = value;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var id) && int.TryParse(id?.ToString(), out var editId))
            _editId = editId;

        if (query.TryGetValue("type", out var type) && int.TryParse(type?.ToString(), out var typeValue))
            IsIncome = typeValue == (int)TransactionType.Income;

        OnPropertyChanged(nameof(CanChangeType));
    }

    [RelayCommand]
    private async Task InitAsync()
    {
        if (_initialized || _editId == 0)
            return;
        _initialized = true;

        var category = await service.GetByIdAsync(_editId);
        if (category is null)
            return;

        Title = Loc.T("EditCategory");
        Name = category.Name;
        Icon = category.Icon;
        IsIncome = category.Type == TransactionType.Income;
        SelectedColor = ColorOption.Defaults.FirstOrDefault(c => c.Hex == category.Color) ?? ColorOption.Defaults[0];
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("ErrName"), Loc.T("Ok"));
            return;
        }

        var category = _editId == 0
            ? new Category()
            : await service.GetByIdAsync(_editId) ?? new Category();

        category.Name = Name.Trim();
        category.Icon = string.IsNullOrWhiteSpace(Icon) ? "📦" : Icon.Trim();
        category.Color = (SelectedColor ?? ColorOption.Defaults[0]).Hex;

        if (category.Id == 0)
            category.Type = IsIncome ? TransactionType.Income : TransactionType.Expense;

        await service.SaveAsync(category);
        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private Task CancelAsync() => Shell.Current.GoToAsync("..");
}
