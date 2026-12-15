using SQLite;

namespace FinTrack.Models;

/// <summary>Курс валюти до основної: 1 одиниця <see cref="Currency"/> = <see cref="RateToBase"/> одиниць основної валюти.</summary>
public class ExchangeRate
{
    [PrimaryKey, MaxLength(8)]
    public string Currency { get; set; } = string.Empty;

    public decimal RateToBase { get; set; }

    public DateTime UpdatedAt { get; set; }
}
