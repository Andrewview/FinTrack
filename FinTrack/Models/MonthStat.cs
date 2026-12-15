namespace FinTrack.Models;

/// <summary>Доходи та витрати за один місяць (для стовпчикової діаграми динаміки).</summary>
public record MonthStat(DateTime Month, decimal Income, decimal Expense);
