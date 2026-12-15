using FinTrack.Models;

namespace FinTrack.Drawables;

/// <summary>
/// Кільцева діаграма на Microsoft.Maui.Graphics: працює однаково на всіх платформах і не потребує сторонніх пакетів.
/// Кожен сегмент — многокутник, наближений точками дуги (крок ≈ 2°).
/// </summary>
public class DonutDrawable : IDrawable
{
    public IReadOnlyList<CategoryStat> Data { get; set; } = [];

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var cx = dirtyRect.Center.X;
        var cy = dirtyRect.Center.Y;
        var outer = Math.Min(dirtyRect.Width, dirtyRect.Height) / 2f - 4f;
        if (outer <= 0)
            return;

        var inner = outer * 0.62f;
        var total = Data.Sum(d => d.Amount);

        if (total <= 0)
        {
            // Порожній стан — сіре кільце.
            canvas.FillColor = Colors.Gray.WithAlpha(0.2f);
            canvas.FillPath(RingSegment(cx, cy, outer, inner, -Math.PI / 2, 2 * Math.PI));
            return;
        }

        var start = -Math.PI / 2; // початок угорі
        foreach (var item in Data)
        {
            var sweep = (double)(item.Amount / total) * 2 * Math.PI;
            if (sweep <= 0)
                continue;

            canvas.FillColor = item.ColorValue;
            canvas.FillPath(RingSegment(cx, cy, outer, inner, start, sweep));
            start += sweep;
        }
    }

    private static PathF RingSegment(float cx, float cy, float outer, float inner, double start, double sweep)
    {
        var steps = Math.Max(2, (int)Math.Ceiling(sweep / (Math.PI / 90)));
        var path = new PathF();

        // Зовнішня дуга за годинниковою стрілкою…
        for (var i = 0; i <= steps; i++)
        {
            var angle = start + sweep * i / steps;
            var x = cx + outer * (float)Math.Cos(angle);
            var y = cy + outer * (float)Math.Sin(angle);
            if (i == 0) path.MoveTo(x, y); else path.LineTo(x, y);
        }

        // …і внутрішня дуга у зворотний бік.
        for (var i = steps; i >= 0; i--)
        {
            var angle = start + sweep * i / steps;
            path.LineTo(cx + inner * (float)Math.Cos(angle), cy + inner * (float)Math.Sin(angle));
        }

        path.Close();
        return path;
    }
}
