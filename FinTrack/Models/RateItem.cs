namespace FinTrack.Models;

/// <summary>Рядок екрана «Валюти й курси».</summary>
public class RateItem
{
    public string Currency { get; init; } = string.Empty;
    public string BaseCurrency { get; init; } = string.Empty;
    public bool IsBase { get; init; }

    /// <summary>Скільки одиниць основної валюти дорівнює одній одиниці цієї. Для основної валюти — 1.</summary>
    public decimal? Rate { get; init; }

    /// <summary>Символ валюти для відображення в списку; для невідомих валют — значок обміну.</summary>
    public string Symbol => Currency.ToUpperInvariant() switch
    {
        "UAH" => "₴",
        "USD" => "$",
        "EUR" => "€",
        "GBP" => "£",
        "PLN" => "zł",
        "JPY" or "CNY" => "¥",
        "CHF" => "₣",
        _ => "💱",
    };

    public bool HasRate => IsBase || Rate.HasValue;
    public bool MissingRate => !HasRate;
    public bool IsEditable => !IsBase;

    public string RateText => IsBase ? "1" : Rate.HasValue ? Rate.Value.ToString("0.####") : "—";
}
