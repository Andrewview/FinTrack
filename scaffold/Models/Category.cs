using SQLite;

namespace FinTrack.Models;

public class Category
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public string Icon { get; set; } = "💰";

    /// <summary>Колір у форматі #RRGGBB.</summary>
    public string Color { get; set; } = "#512BD4";

    /// <summary>Для яких операцій категорія доступна (витрата або дохід).</summary>
    public TransactionType Type { get; set; }

    [Ignore]
    public string Display => $"{Icon} {Name}".Trim();

    [Ignore]
    public Microsoft.Maui.Graphics.Color ColorValue => Microsoft.Maui.Graphics.Color.FromArgb(Color);
}
