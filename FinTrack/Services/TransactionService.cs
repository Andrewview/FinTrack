using FinTrack.Data;
using FinTrack.Models;

namespace FinTrack.Services;

public class TransactionService(DatabaseService database, ICurrencyService currencies) : ITransactionService
{
    public Task<List<TransactionItem>> GetItemsAsync(DateTime? from = null, DateTime? to = null) =>
        SearchAsync(new TransactionFilter(from, to));

    public async Task<List<TransactionItem>> SearchAsync(TransactionFilter filter)
    {
        var db = await database.GetConnectionAsync();

        var transactionQuery = db.Table<FinanceTransaction>();
        var transferQuery = db.Table<Transfer>();

        if (filter.From is { } from)
        {
            transactionQuery = transactionQuery.Where(t => t.Date >= from);
            transferQuery = transferQuery.Where(t => t.Date >= from);
        }

        if (filter.To is { } to)
        {
            transactionQuery = transactionQuery.Where(t => t.Date < to);
            transferQuery = transferQuery.Where(t => t.Date < to);
        }

        var transactions = await transactionQuery.ToListAsync();
        var transfers = await transferQuery.ToListAsync();
        var categories = (await db.Table<Category>().ToListAsync()).ToDictionary(c => c.Id);
        var accounts = (await db.Table<Account>().ToListAsync()).ToDictionary(a => a.Id);

        var term = filter.Search?.Trim();
        var items = new List<TransactionItem>();

        foreach (var t in transactions)
        {
            categories.TryGetValue(t.CategoryId, out var category);
            accounts.TryGetValue(t.AccountId, out var account);

            if (filter.CategoryId is { } categoryId && t.CategoryId != categoryId) continue;
            if (filter.AccountId is { } accountId && t.AccountId != accountId) continue;
            if (filter.MinAmount is { } min && t.Amount < min) continue;
            if (filter.MaxAmount is { } max && t.Amount > max) continue;
            if (!string.IsNullOrEmpty(term)
                && !Contains(t.Note, term) && !Contains(category?.Name, term) && !Contains(account?.Name, term))
            {
                continue;
            }

            items.Add(new TransactionItem
            {
                Id = t.Id,
                Kind = t.Type == TransactionType.Income ? ItemKind.Income : ItemKind.Expense,
                Amount = t.Amount,
                Currency = account?.Currency ?? string.Empty,
                Date = t.Date,
                Note = t.Note,
                CategoryName = category?.Name ?? "—",
                CategoryIcon = category?.Icon ?? "❔",
                AccountName = account?.Name ?? "—",
            });
        }

        // Перекази не мають категорії, тому фільтр за категорією їх приховує.
        if (filter.CategoryId is null)
        {
            foreach (var t in transfers)
            {
                accounts.TryGetValue(t.FromAccountId, out var fromAccount);
                accounts.TryGetValue(t.ToAccountId, out var toAccount);

                if (filter.AccountId is { } accountId && t.FromAccountId != accountId && t.ToAccountId != accountId) continue;
                if (filter.MinAmount is { } min && t.AmountFrom < min) continue;
                if (filter.MaxAmount is { } max && t.AmountFrom > max) continue;
                if (!string.IsNullOrEmpty(term)
                    && !Contains(t.Note, term) && !Contains(fromAccount?.Name, term) && !Contains(toAccount?.Name, term))
                {
                    continue;
                }

                items.Add(new TransactionItem
                {
                    Id = t.Id,
                    Kind = ItemKind.Transfer,
                    Amount = t.AmountFrom,
                    AmountTo = t.AmountTo,
                    Currency = fromAccount?.Currency ?? string.Empty,
                    CurrencyTo = toAccount?.Currency ?? string.Empty,
                    Date = t.Date,
                    Note = t.Note,
                    CategoryIcon = "🔁",
                    AccountName = fromAccount?.Name ?? "—",
                    ToAccountName = toAccount?.Name ?? "—",
                });
            }
        }

        return items.OrderByDescending(i => i.Date).ThenByDescending(i => i.Id).ToList();
    }

    public async Task<FinanceTransaction?> GetByIdAsync(int id)
    {
        var db = await database.GetConnectionAsync();
        return await db.Table<FinanceTransaction>().FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task SaveAsync(FinanceTransaction transaction)
    {
        var db = await database.GetConnectionAsync();
        if (transaction.Id == 0)
            await db.InsertAsync(transaction);
        else
            await db.UpdateAsync(transaction);
    }

    public async Task DeleteAsync(int id)
    {
        var db = await database.GetConnectionAsync();
        await db.DeleteAsync<FinanceTransaction>(id);
    }

    public async Task<List<Category>> GetCategoriesAsync(TransactionType? type = null)
    {
        var db = await database.GetConnectionAsync();
        var all = await db.Table<Category>().ToListAsync();
        return (type is { } t ? all.Where(c => c.Type == t) : all).ToList();
    }

    public async Task<List<Account>> GetAccountsAsync()
    {
        var db = await database.GetConnectionAsync();
        return await db.Table<Account>().ToListAsync();
    }

    public async Task<FinanceSummary> GetSummaryAsync(DateTime from, DateTime to)
    {
        var db = await database.GetConnectionAsync();
        var money = await currencies.GetConverterAsync();

        var accounts = await db.Table<Account>().ToListAsync();
        var all = await db.Table<FinanceTransaction>().ToListAsync();
        var transfers = await db.Table<Transfer>().ToListAsync();

        var initial = accounts.Sum(a => money.ToBase(a.InitialBalance, a.Currency));

        decimal Sum(IEnumerable<FinanceTransaction> source, TransactionType type) =>
            source.Where(t => t.Type == type).Sum(t => money.ToBase(t.Amount, t.AccountId));

        // Переказ змінює баланс лише на різницю курсів: списане з одного рахунку й зараховане на інший.
        var transferNet = transfers.Sum(t =>
            money.ToBase(t.AmountTo, t.ToAccountId) - money.ToBase(t.AmountFrom, t.FromAccountId));

        var period = all.Where(t => t.Date >= from && t.Date < to).ToList();

        return new FinanceSummary(
            initial + Sum(all, TransactionType.Income) - Sum(all, TransactionType.Expense) + transferNet,
            Sum(period, TransactionType.Income),
            Sum(period, TransactionType.Expense));
    }

    private static bool Contains(string? text, string term) =>
        text?.Contains(term, StringComparison.CurrentCultureIgnoreCase) == true;
}
