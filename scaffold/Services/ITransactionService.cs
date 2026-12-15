using FinTrack.Models;

namespace FinTrack.Services;

public interface ITransactionService
{
    /// <summary>Операції й перекази за період (без інших умов), від нових до старих.</summary>
    Task<List<TransactionItem>> GetItemsAsync(DateTime? from = null, DateTime? to = null);

    /// <summary>Пошук за умовами: текст, категорія, рахунок, діапазон сум, період. Повертає і операції, і перекази.</summary>
    Task<List<TransactionItem>> SearchAsync(TransactionFilter filter);

    Task<FinanceTransaction?> GetByIdAsync(int id);
    Task SaveAsync(FinanceTransaction transaction);
    Task DeleteAsync(int id);

    Task<List<Category>> GetCategoriesAsync(TransactionType? type = null);
    Task<List<Account>> GetAccountsAsync();

    /// <summary>
    /// Загальний баланс усіх рахунків + доходи/витрати за період [from, to) — усе в основній валюті.
    /// Перекази не є доходом чи витратою, але враховуються в балансі.
    /// </summary>
    Task<FinanceSummary> GetSummaryAsync(DateTime from, DateTime to);
}
