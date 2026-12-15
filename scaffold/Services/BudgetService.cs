using FinTrack.Data;
using FinTrack.Models;

namespace FinTrack.Services;

public interface IBudgetService
{
    /// <summary>Стан бюджетів усіх категорій витрат за місяць (категорії з лімітом — першими). Ліміти й витрати — в основній валюті.</summary>
    Task<List<BudgetStatus>> GetStatusesAsync(DateTime month);

    /// <summary>Стан бюджету однієї категорії за місяць, до якого належить <paramref name="date"/>.</summary>
    Task<BudgetStatus?> GetStatusAsync(int categoryId, DateTime date);

    /// <summary>Задає місячний ліміт. <c>null</c> або значення ≤ 0 прибирає ліміт.</summary>
    Task SetLimitAsync(int categoryId, decimal? limit);
}

public class BudgetService(DatabaseService database, ICurrencyService currencies) : IBudgetService
{
    public async Task<List<BudgetStatus>> GetStatusesAsync(DateTime month)
    {
        var db = await database.GetConnectionAsync();
        var money = await currencies.GetConverterAsync();

        var from = new DateTime(month.Year, month.Month, 1);
        var to = from.AddMonths(1);

        var categories = await db.Table<Category>().ToListAsync();

        var limits = (await db.Table<Budget>().ToListAsync())
            .GroupBy(b => b.CategoryId)
            .ToDictionary(g => g.Key, g => g.First().MonthlyLimit);

        var transactions = await db.Table<FinanceTransaction>()
            .Where(t => t.Date >= from && t.Date < to)
            .ToListAsync();

        var spent = transactions
            .Where(t => t.Type == TransactionType.Expense)
            .GroupBy(t => t.CategoryId)
            .ToDictionary(g => g.Key, g => g.Sum(t => money.ToBase(t.Amount, t.AccountId)));

        return categories
            .Where(c => c.Type == TransactionType.Expense)
            .Select(c => new BudgetStatus
            {
                CategoryId = c.Id,
                Name = c.Name,
                Icon = c.Icon,
                ColorHex = c.Color,
                Limit = limits.TryGetValue(c.Id, out var limit) ? (decimal?)limit : null,
                Spent = spent.GetValueOrDefault(c.Id),
                Currency = money.Base,
            })
            .OrderByDescending(s => s.HasLimit)
            .ThenByDescending(s => s.Spent)
            .ThenBy(s => s.Name)
            .ToList();
    }

    public async Task<BudgetStatus?> GetStatusAsync(int categoryId, DateTime date)
    {
        var all = await GetStatusesAsync(date);
        return all.FirstOrDefault(s => s.CategoryId == categoryId);
    }

    public async Task SetLimitAsync(int categoryId, decimal? limit)
    {
        var db = await database.GetConnectionAsync();
        var existing = await db.Table<Budget>().FirstOrDefaultAsync(b => b.CategoryId == categoryId);

        if (limit is null || limit <= 0)
        {
            if (existing is not null)
                await db.DeleteAsync(existing);
            return;
        }

        if (existing is null)
        {
            await db.InsertAsync(new Budget { CategoryId = categoryId, MonthlyLimit = limit.Value });
        }
        else
        {
            existing.MonthlyLimit = limit.Value;
            await db.UpdateAsync(existing);
        }
    }
}
