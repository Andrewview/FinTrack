using SQLite;

namespace FinTrack.Models;

public class FinanceTransaction
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public decimal Amount { get; set; }

    public TransactionType Type { get; set; }

    [Indexed]
    public int CategoryId { get; set; }

    [Indexed]
    public int AccountId { get; set; }

    [Indexed]
    public DateTime Date { get; set; } = DateTime.Today;

    [MaxLength(500)]
    public string? Note { get; set; }
}
