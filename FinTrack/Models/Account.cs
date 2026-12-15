using SQLite;

namespace FinTrack.Models;

public class Account
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public decimal InitialBalance { get; set; }

    [MaxLength(8)]
    public string Currency { get; set; } = "UAH";

    /// <summary>«Картка (UAH)» — для списків вибору.</summary>
    [Ignore]
    public string Display => string.IsNullOrEmpty(Currency) ? Name : $"{Name} ({Currency})";
}
