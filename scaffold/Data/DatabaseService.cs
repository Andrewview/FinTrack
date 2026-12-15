using FinTrack.Models;
using SQLite;

namespace FinTrack.Data;

/// <summary>
/// Відповідає за підключення до SQLite, створення таблиць і початкове наповнення довідників.
/// Реєструється як singleton. Шлях до файлу передається ззовні (у застосунку — папка даних програми,
/// у unit-тестах — тимчасовий файл), тому клас не залежить від MAUI.
/// </summary>
public class DatabaseService(string dbPath)
{
    public const string DefaultFileName = "fintrack.db3";

    private const SQLiteOpenFlags Flags =
        SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache;

    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _db;

    public string DbPath { get; } = dbPath;

    /// <summary>Закриває з'єднання (потрібно, наприклад, щоб видалити тимчасову базу після тесту).</summary>
    public async Task CloseAsync()
    {
        if (_db is { } db)
        {
            _db = null;
            await db.CloseAsync();
        }
    }

    public async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_db is not null)
            return _db;

        await _initLock.WaitAsync();
        try
        {
            if (_db is not null)
                return _db;

            var db = new SQLiteAsyncConnection(DbPath, Flags);
            await db.CreateTableAsync<Category>();
            await db.CreateTableAsync<Account>();
            await db.CreateTableAsync<FinanceTransaction>();
            await db.CreateTableAsync<Budget>();
            await db.CreateTableAsync<Transfer>();
            await db.CreateTableAsync<ExchangeRate>();
            await db.CreateTableAsync<AppSetting>();
            await SeedAsync(db);

            _db = db;
            return db;
        }
        finally
        {
            _initLock.Release();
        }
    }

    private static async Task SeedAsync(SQLiteAsyncConnection db)
    {
        if (await db.Table<Category>().CountAsync() == 0)
        {
            var categories = new List<Category>
            {
                new() { Name = "Їжа",       Icon = "🍔", Color = "#FF7043", Type = TransactionType.Expense },
                new() { Name = "Транспорт", Icon = "🚌", Color = "#42A5F5", Type = TransactionType.Expense },
                new() { Name = "Житло",     Icon = "🏠", Color = "#8D6E63", Type = TransactionType.Expense },
                new() { Name = "Розваги",   Icon = "🎬", Color = "#AB47BC", Type = TransactionType.Expense },
                new() { Name = "Здоров'я",  Icon = "💊", Color = "#EF5350", Type = TransactionType.Expense },
                new() { Name = "Одяг",      Icon = "👕", Color = "#26A69A", Type = TransactionType.Expense },
                new() { Name = "Інше",      Icon = "📦", Color = "#78909C", Type = TransactionType.Expense },

                new() { Name = "Зарплата",  Icon = "💼", Color = "#66BB6A", Type = TransactionType.Income },
                new() { Name = "Подарунок", Icon = "🎁", Color = "#FFCA28", Type = TransactionType.Income },
                new() { Name = "Інше",      Icon = "💰", Color = "#9CCC65", Type = TransactionType.Income },
            };
            await db.InsertAllAsync(categories);
        }

        if (await db.Table<Account>().CountAsync() == 0)
        {
            await db.InsertAllAsync(new[]
            {
                new Account { Name = "Готівка" },
                new Account { Name = "Картка" },
            });
        }
    }
}
