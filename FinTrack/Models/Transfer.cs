using SQLite;

namespace FinTrack.Models;

/// <summary>
/// Переказ між двома рахунками. Не є ні доходом, ні витратою: гроші лише переходять з рахунку на рахунок.
/// Суми зберігаються окремо, бо рахунки можуть бути в різних валютах (списано 100 USD → зараховано 4 000 UAH).
/// </summary>
public class Transfer
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int FromAccountId { get; set; }

    [Indexed]
    public int ToAccountId { get; set; }

    /// <summary>Скільки списано з рахунку-джерела (у його валюті).</summary>
    public decimal AmountFrom { get; set; }

    /// <summary>Скільки зараховано на рахунок-отримувач (у його валюті).</summary>
    public decimal AmountTo { get; set; }

    [Indexed]
    public DateTime Date { get; set; } = DateTime.Today;

    [MaxLength(500)]
    public string? Note { get; set; }
}
