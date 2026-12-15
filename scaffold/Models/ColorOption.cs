using Microsoft.Maui.Graphics;

namespace FinTrack.Models;

/// <summary>Колір із палітри вибору категорії.</summary>
public record ColorOption(string Hex)
{
    public Color Value => Color.FromArgb(Hex);

    public static IReadOnlyList<ColorOption> Defaults { get; } = new[]
    {
        "#EF5350", "#FF7043", "#FFCA28", "#9CCC65", "#66BB6A", "#26A69A",
        "#42A5F5", "#5C6BC0", "#AB47BC", "#8D6E63", "#78909C", "#512BD4",
    }.Select(hex => new ColorOption(hex)).ToList();
}
