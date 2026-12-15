using FinTrack.Data;
using FinTrack.Models;
using FinTrack.Services;

namespace FinTrack.Tests;

/// <summary>
/// Базовий клас для тестів, яким потрібна база даних. Кожен тест отримує власну порожню SQLite-базу
/// (тимчасовий файл), яка після тесту видаляється, — тож тести не впливають один на одного
/// і не чіпають реальні дані застосунку.
/// Після створення в базі є стартові дані: категорії («Їжа», «Транспорт», «Зарплата» тощо)
/// та рахунки «Готівка» і «Картка» з нульовим залишком.
/// </summary>
public abstract class DbTestBase : IAsyncLifetime
{
    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"fintrack-test-{Guid.NewGuid():N}.db3");

    protected DatabaseService Database { get; }
    protected TransactionService Transactions { get; }
    protected CategoryService Categories { get; }
    protected AccountService Accounts { get; }
    protected BudgetService Budgets { get; }
    protected StatisticsService Statistics { get; }
    protected CurrencyService Currencies { get; }
    protected TransferService Transfers { get; }

    protected DbTestBase()
    {
        Database = new DatabaseService(_dbPath);
        Currencies = new CurrencyService(Database);
        Transfers = new TransferService(Database);
        Transactions = new TransactionService(Database, Currencies);
        Categories = new CategoryService(Database);
        Accounts = new AccountService(Database);
        Budgets = new BudgetService(Database, Currencies);
        Statistics = new StatisticsService(Database, Currencies);
    }

    /// <summary>Створює таблиці та стартові дані ще до початку тесту.</summary>
    public Task InitializeAsync() => Database.GetConnectionAsync();

    public async Task DisposeAsync()
    {
        await Database.CloseAsync();
        try
        {
            File.Delete(_dbPath);
        }
        catch (IOException)
        {
            // Тимчасовий файл не вдалося видалити — це не помилка тесту.
        }
    }

    protected async Task<Category> CategoryAsync(string name, TransactionType type = TransactionType.Expense)
    {
        var all = await Categories.GetAsync(type);
        return all.First(c => c.Name == name);
    }

    protected async Task<Account> AccountAsync(string name = "Готівка")
    {
        var all = await Transactions.GetAccountsAsync();
        return all.First(a => a.Name == name);
    }

    /// <summary>Створює додатковий рахунок (наприклад, у доларах).</summary>
    protected async Task<Account> NewAccountAsync(string name, string currency, decimal initial = 0)
    {
        var account = new Account { Name = name, Currency = currency, InitialBalance = initial };
        await Accounts.SaveAsync(account);
        return account;
    }

    protected async Task<Transfer> TransferAsync(
        Account from, Account to, decimal amountFrom, decimal amountTo, DateTime date, string? note = null)
    {
        var transfer = new Transfer
        {
            FromAccountId = from.Id, ToAccountId = to.Id,
            AmountFrom = amountFrom, AmountTo = amountTo, Date = date, Note = note,
        };
        await Transfers.SaveAsync(transfer);
        return transfer;
    }

    protected async Task<FinanceTransaction> AddAsync(
        decimal amount, TransactionType type, Category category, Account account, DateTime date)
    {
        var transaction = new FinanceTransaction
        {
            Amount = amount,
            Type = type,
            CategoryId = category.Id,
            AccountId = account.Id,
            Date = date,
        };
        await Transactions.SaveAsync(transaction);
        return transaction;
    }
}
