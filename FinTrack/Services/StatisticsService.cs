using FinTrack.Data;
using FinTrack.Models;

namespace FinTrack.Services;

public interface IStatisticsService
{
    /// <summary>Суми за категоріями за період [from, to) для обраного типу операцій (в основній валюті), від більшої до меншої.</summary>
    Task<List<CategoryStat>> GetCategoryBreakdownAsync(DateTime from, DateTime to, TransactionType type);

    /// <summary>Доходи/витрати (в основній валюті) за останні <paramref name="months"/> місяців, що закінчуються <paramref name="endMonth"/>.</summary>
    Task<List<MonthStat>> GetMonthlyTrendAsync(DateTime endMonth, int months);

    /// <summary>Доходи/витрати (в основній валюті) по кожному дню періоду [from, to). Дні без операцій повертаються з нулями.</summary>
    Task<List<DayStat>> GetDailyAsync(DateTime from, DateTime to);
}

public class StatisticsService(DatabaseService database, ICurrencyService currencies) : IStatisticsService
{
    public async Task<List<CategoryStat>> GetCategoryBreakdownAsync(DateTime from, DateTime to, TransactionType type)
    {
        var db = await database.GetConnectionAsync();
        var money = await currencies.GetConverterAsync();

        var transactions = await db.Table<FinanceTransaction>()
            .Where(t => t.Date >= from && t.Date < to)
            .ToListAsync();
        var categories = (await db.Table<Category>().ToListAsync()).ToDictionary(c => c.Id);

        var sums = transactions
            .Where(t => t.Type == type)
            .GroupBy(t => t.CategoryId)
            .Select(g => (CategoryId: g.Key, Amount: g.Sum(t => money.ToBase(t.Amount, t.AccountId))))
            .OrderByDescending(x => x.Amount)
            .ToList();

        var total = sums.Sum(x => x.Amount);

        return sums.Select(x =>
        {
            categories.TryGetValue(x.CategoryId, out var category);
            return new CategoryStat
            {
                CategoryId = x.CategoryId,
                Name = category?.Name ?? "—",
                Icon = category?.Icon ?? "❔",
                ColorHex = category?.Color ?? "#78909C",
                Amount = x.Amount,
                Share = total > 0 ? (double)(x.Amount / total) : 0,
            };
        }).ToList();
    }

    public async Task<List<MonthStat>> GetMonthlyTrendAsync(DateTime endMonth, int months)
    {
        var db = await database.GetConnectionAsync();
        var money = await currencies.GetConverterAsync();

        var last = new DateTime(endMonth.Year, endMonth.Month, 1);
        var first = last.AddMonths(-(months - 1));
        var to = last.AddMonths(1);

        var transactions = await db.Table<FinanceTransaction>()
            .Where(t => t.Date >= first && t.Date < to)
            .ToListAsync();

        var result = new List<MonthStat>(months);
        for (var i = 0; i < months; i++)
        {
            var month = first.AddMonths(i);
            var inMonth = transactions
                .Where(t => t.Date.Year == month.Year && t.Date.Month == month.Month)
                .ToList();

            result.Add(new MonthStat(
                month,
                inMonth.Where(t => t.Type == TransactionType.Income).Sum(t => money.ToBase(t.Amount, t.AccountId)),
                inMonth.Where(t => t.Type == TransactionType.Expense).Sum(t => money.ToBase(t.Amount, t.AccountId))));
        }

        return result;
    }

    public async Task<List<DayStat>> GetDailyAsync(DateTime from, DateTime to)
    {
        var db = await database.GetConnectionAsync();
        var money = await currencies.GetConverterAsync();

        var start = from.Date;
        var end = to.Date;

        var transactions = await db.Table<FinanceTransaction>()
            .Where(t => t.Date >= start && t.Date < end)
            .ToListAsync();

        var byDay = transactions.GroupBy(t => t.Date.Date).ToDictionary(g => g.Key, g => g.ToList());

        var result = new List<DayStat>();
        for (var day = start; day < end; day = day.AddDays(1))
        {
            byDay.TryGetValue(day, out var items);
            items ??= [];

            result.Add(new DayStat(
                day,
                items.Where(t => t.Type == TransactionType.Income).Sum(t => money.ToBase(t.Amount, t.AccountId)),
                items.Where(t => t.Type == TransactionType.Expense).Sum(t => money.ToBase(t.Amount, t.AccountId))));
        }

        return result;
    }
}
