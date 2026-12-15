using System.Globalization;
using FinTrack.Models;

namespace FinTrack.Drawables;

/// <summary>Стовпчикова діаграма «доходи / витрати по місяцях».</summary>
public class TrendDrawable : IDrawable
{
    private static readonly Color IncomeColor = Color.FromArgb("#43A047");
    private static readonly Color ExpenseColor = Color.FromArgb("#E5484D");

    public IReadOnlyList<MonthStat> Data { get; set; } = [];

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (Data.Count == 0)
            return;

        const float labelHeight = 18f;
        const float top = 8f;

        var chartHeight = dirtyRect.Height - labelHeight - top;
        if (chartHeight <= 0)
            return;

        var max = Data.Max(m => Math.Max(m.Income, m.Expense));
        if (max <= 0)
            max = 1;

        var groupWidth = dirtyRect.Width / Data.Count;
        var barWidth = Math.Min(24f, groupWidth / 3f);
        var baseline = top + chartHeight;

        canvas.StrokeColor = Colors.Gray.WithAlpha(0.5f);
        canvas.StrokeSize = 1;
        canvas.DrawLine(dirtyRect.Left, baseline, dirtyRect.Right, baseline);

        canvas.FontSize = 11;
        canvas.FontColor = Colors.Gray;

        for (var i = 0; i < Data.Count; i++)
        {
            var month = Data[i];
            var centerX = dirtyRect.Left + groupWidth * i + groupWidth / 2f;

            var incomeHeight = (float)(month.Income / max) * chartHeight;
            var expenseHeight = (float)(month.Expense / max) * chartHeight;

            canvas.FillColor = IncomeColor;
            canvas.FillRoundedRectangle(centerX - barWidth - 2f, baseline - incomeHeight, barWidth, incomeHeight, 3f);

            canvas.FillColor = ExpenseColor;
            canvas.FillRoundedRectangle(centerX + 2f, baseline - expenseHeight, barWidth, expenseHeight, 3f);

            canvas.DrawString(
                month.Month.ToString("MMM", CultureInfo.CurrentCulture),
                centerX - groupWidth / 2f, baseline + 2f, groupWidth, labelHeight,
                HorizontalAlignment.Center, VerticalAlignment.Top);
        }
    }
}
