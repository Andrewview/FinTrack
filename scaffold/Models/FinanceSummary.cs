namespace FinTrack.Models;

/// <param name="Balance">Загальний баланс за весь час (початкові залишки + доходи − витрати).</param>
/// <param name="Income">Доходи за обраний період.</param>
/// <param name="Expense">Витрати за обраний період.</param>
public record FinanceSummary(decimal Balance, decimal Income, decimal Expense);
