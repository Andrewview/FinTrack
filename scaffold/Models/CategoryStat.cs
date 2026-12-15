using Microsoft.Maui.Graphics;

namespace FinTrack.Models;

/// <summary>Сума за категорією за період (для кільцевої діаграми та списку).</summary>
public class CategoryStat
{
    public int CategoryId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Icon { get; init; } = string.Empty;
    public string ColorHex { get; init; } = "#78909C";
    public decimal Amount { get; init; }

    /// <summary>Частка від загальної суми, 0..1.</summary>
    public double Share { get; init; }

    public Color ColorValue => Color.FromArgb(ColorHex);
    public string AmountText => Amount.ToString("N2");
    public string ShareText => Share.ToString("P0");

    /// <summary>Підпис справа в рядку розбивки: «сума · частка».</summary>
    public string Summary => $"{AmountText}  ·  {ShareText}";
}
