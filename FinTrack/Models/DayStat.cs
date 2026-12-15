namespace FinTrack.Models;

/// <summary>Доходи та витрати за один день (для стовпчикової діаграми «огляд за днями»).</summary>
public record DayStat(DateTime Day, decimal Income, decimal Expense);
