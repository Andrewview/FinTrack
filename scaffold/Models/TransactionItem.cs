using Microsoft.Maui.Graphics;

namespace FinTrack.Models;

public enum ItemKind
{
    Expense,
    Income,
    Transfer
}

/// <summary>Рядок списку на головному екрані: витрата, дохід або переказ — з уже підтягнутими назвами.</summary>
public class TransactionItem
{
    public int Id { get; init; }
    public ItemKind Kind { get; init; }

    /// <summary>Сума у валюті рахунку. Для переказу — сума списання.</summary>
    public decimal Amount { get; init; }

    /// <summary>Лише для переказу: сума зарахування.</summary>
    public decimal AmountTo { get; init; }

    public string Currency { get; init; } = string.Empty;
    public string CurrencyTo { get; init; } = string.Empty;
    public DateTime Date { get; init; }
    public string? Note { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public string CategoryIcon { get; init; } = string.Empty;
    public string AccountName { get; init; } = string.Empty;
    public string ToAccountName { get; init; } = string.Empty;

    public bool IsIncome => Kind == ItemKind.Income;
    public bool IsTransfer => Kind == ItemKind.Transfer;
    public bool IsCategoryItem => Kind != ItemKind.Transfer;

    public string AmountText => Kind switch
    {
        ItemKind.Income => $"+{Amount:N2} {Currency}".TrimEnd(),
        ItemKind.Expense => $"−{Amount:N2} {Currency}".TrimEnd(),
        _ => string.Equals(Currency, CurrencyTo, StringComparison.OrdinalIgnoreCase)
            ? $"{Amount:N2} {Currency}".TrimEnd()
            : $"{Amount:N2} {Currency} → {AmountTo:N2} {CurrencyTo}",
    };

    public Color AmountColor => Kind switch
    {
        ItemKind.Income => Color.FromArgb("#34A853"),
        ItemKind.Expense => Color.FromArgb("#E5484D"),
        _ => Color.FromArgb("#546E7A"),
    };

    public string DateText => Date.ToString("dd.MM.yyyy");

    public string Subtitle
    {
        get
        {
            var place = IsTransfer ? $"{AccountName} → {ToAccountName}" : AccountName;
            return string.IsNullOrWhiteSpace(Note)
                ? $"{place} · {DateText}"
                : $"{Note} · {place} · {DateText}";
        }
    }
}
