using Microsoft.Maui.Graphics;

namespace FinTrack.Models;

/// <summary>Стан бюджету категорії за місяць: ліміт (якщо заданий) і скільки вже витрачено.</summary>
public class BudgetStatus
{
    public int CategoryId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Icon { get; init; } = string.Empty;
    public string ColorHex { get; init; } = "#78909C";
    public decimal? Limit { get; init; }
    public decimal Spent { get; init; }

    /// <summary>Валюта, у якій задано ліміт і порахованo витрати (основна валюта застосунку).</summary>
    public string Currency { get; init; } = string.Empty;

    public bool HasLimit => Limit.HasValue && Limit.Value > 0;
    public bool NoLimit => !HasLimit;

    /// <summary>Скільки відсотків ліміту використано (1.0 = 100%). Без ліміту — 0.</summary>
    public double Ratio => HasLimit ? (double)(Spent / Limit!.Value) : 0;

    /// <summary>Значення для ProgressBar (обмежене 0..1).</summary>
    public double Progress => Math.Min(1.0, Ratio);

    public bool IsExceeded => Ratio > 1.0;

    public Color BarColor =>
        IsExceeded ? Color.FromArgb("#D32F2F") :
        Ratio >= 0.8 ? Color.FromArgb("#F9A825") :
        Color.FromArgb("#43A047");

    private string CurrencySuffix => string.IsNullOrEmpty(Currency) ? string.Empty : " " + Currency;

    public string Summary => HasLimit
        ? $"{Spent:N0} / {Limit!.Value:N0}{CurrencySuffix}"
        : $"{Spent:N0}{CurrencySuffix}";
}
