using FinTrack.Models;

namespace FinTrack.Drawables;

/// <summary>
/// Стовпчикова діаграма «доходи / витрати по днях» обраного місяця: заокруглені стовпчики,
/// тонка сітка та підписи днів (1, 5, 10 … останній день).
/// </summary>
public class DailyBarsDrawable : IDrawable
{
    public static readonly Color IncomeColor = Color.FromArgb("#43A047");
    public static readonly Color ExpenseColor = Color.FromArgb("#E5484D");

    public IReadOnlyList<DayStat> Data { get; set; } = [];

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Data.Count == 0)
            return;

        const float labelHeight = 18f;
        const float top = 6f;

        var chartHeight = dirtyRect.Height - labelHeight - top;
        if (chartHeight <= 0)
            return;

        var max = Data.Max(d => Math.Max(d.Income, d.Expense));
        if (max <= 0)
            max = 1;

        var slot = dirtyRect.Width / Data.Count;
        var barWidth = Math.Clamp(slot * 0.34f, 2f, 10f);
        var baseline = top + chartHeight;

        // Горизонтальна сітка: три лінії.
        canvas.StrokeColor = Colors.Gray.WithAlpha(0.18f);
        canvas.StrokeSize = 1;
        for (var i = 0; i <= 3; i++)
        {
            var y = top + chartHeight * i / 3f;
            canvas.DrawLine(dirtyRect.Left, y, dirtyRect.Right, y);
        }

        canvas.FontSize = 10;
        canvas.FontColor = Colors.Gray;

        for (var i = 0; i < Data.Count; i++)
        {
            var day = Data[i];
            var centerX = dirtyRect.Left + slot * i + slot / 2f;

            DrawBar(canvas, centerX - barWidth - 0.5f, baseline, barWidth, day.Income, max, chartHeight, IncomeColor);
            DrawBar(canvas, centerX + 0.5f, baseline, barWidth, day.Expense, max, chartHeight, ExpenseColor);

            if (ShouldLabel(i, Data.Count))
            {
                canvas.DrawString(
                    day.Day.Day.ToString("00"),
                    centerX - 14f, baseline + 3f, 28f, labelHeight,
                    HorizontalAlignment.Center, VerticalAlignment.Top);
            }
        }
    }

    /// <summary>
    /// Підписуємо 1-й день, кожен п'ятий і останній день місяця — якщо між ним і останнім «п'ятим»
    /// є щонайменше три дні (інакше підписи злипаються).
    /// </summary>
    internal static bool ShouldLabel(int index, int count)
    {
        var day = index + 1;
        if (day == 1 || day % 5 == 0)
            return true;

        return day == count && count % 5 >= 3;
    }

    private static void DrawBar(ICanvas canvas, float x, float baseline, float width, decimal value, decimal max, float chartHeight, Color color)
    {
        if (value <= 0)
            return;

        // Мінімум 3 px, щоб навіть мала сума була помітна.
        var height = Math.Max(3f, (float)(value / max) * chartHeight);
        canvas.FillColor = color;
        canvas.FillRoundedRectangle(x, baseline - height, width, height, Math.Min(3f, width / 2f));
    }
}
