using SQLite;

namespace FinTrack.Models;

/// <summary>Місячний ліміт витрат для категорії. Для однієї категорії — не більше одного запису.</summary>
public class Budget
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int CategoryId { get; set; }

    public decimal MonthlyLimit { get; set; }
}
