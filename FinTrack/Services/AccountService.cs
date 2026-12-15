using FinTrack.Data;
using FinTrack.Models;

namespace FinTrack.Services;

public interface IAccountService
{
    Task<List<AccountBalance>> GetBalancesAsync();
    Task<Account?> GetByIdAsync(int id);
    Task SaveAsync(Account account);

    /// <summary>Чи є за рахунком операції або перекази (тоді не можна змінювати валюту й видаляти рахунок).</summary>
    Task<bool> HasOperationsAsync(int accountId);

    /// <summary>Видаляє рахунок, якщо за ним немає операцій і це не останній рахунок.</summary>
    Task<DeleteResult> TryDeleteAsync(int id);
}

public class AccountService(DatabaseService database) : IAccountService
{
    public async Task<List<AccountBalance>> GetBalancesAsync()
    {
        var db = await database.GetConnectionAsync();
        var accounts = await db.Table<Account>().ToListAsync();
        var transactions = await db.Table<FinanceTransaction>().ToListAsync();
        var transfers = await db.Table<Transfer>().ToListAsync();

        return accounts
            .OrderBy(a => a.Name)
            .Select(a =>
            {
                var own = transactions.Where(t => t.AccountId == a.Id).ToList();
                var income = own.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
                var expense = own.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);
                var sent = transfers.Where(t => t.FromAccountId == a.Id).Sum(t => t.AmountFrom);
                var received = transfers.Where(t => t.ToAccountId == a.Id).Sum(t => t.AmountTo);

                return new AccountBalance
                {
                    Id = a.Id,
                    Name = a.Name,
                    Currency = a.Currency,
                    Balance = a.InitialBalance + income - expense - sent + received,
                };
            })
            .ToList();
    }

    public async Task<Account?> GetByIdAsync(int id)
    {
        var db = await database.GetConnectionAsync();
        return await db.Table<Account>().FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task SaveAsync(Account account)
    {
        var db = await database.GetConnectionAsync();
        if (account.Id == 0)
            await db.InsertAsync(account);
        else
            await db.UpdateAsync(account);
    }

    public async Task<bool> HasOperationsAsync(int accountId)
    {
        var db = await database.GetConnectionAsync();

        var transactions = await db.Table<FinanceTransaction>().CountAsync(t => t.AccountId == accountId);
        if (transactions > 0)
            return true;

        var transfers = await db.Table<Transfer>()
            .CountAsync(t => t.FromAccountId == accountId || t.ToAccountId == accountId);
        return transfers > 0;
    }

    public async Task<DeleteResult> TryDeleteAsync(int id)
    {
        var db = await database.GetConnectionAsync();

        if (await db.Table<Account>().CountAsync() <= 1)
            return DeleteResult.LastItem;

        if (await HasOperationsAsync(id))
            return DeleteResult.InUse;

        await db.DeleteAsync<Account>(id);
        return DeleteResult.Success;
    }
}
