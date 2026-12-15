using FinTrack.Models;

namespace FinTrack.Tests;

public class StatisticsServiceTests : DbTestBase
{
    private static readonly DateTime From = new(2026, 11, 1);
    private static readonly DateTime To = new(2026, 12, 1);

    [Fact]
    public async Task Суми_і_частки_за_категоріями_рахуються_та_сортуються_за_спаданням()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        var transport = await CategoryAsync("Транспорт");

        await AddAsync(300, TransactionType.Expense, food, cash, new DateTime(2026, 11, 3));
        await AddAsync(100, TransactionType.Expense, food, cash, new DateTime(2026, 11, 9));
        await AddAsync(100, TransactionType.Expense, transport, cash, new DateTime(2026, 11, 12));

        var stats = await Statistics.GetCategoryBreakdownAsync(From, To, TransactionType.Expense);

        Assert.Equal(2, stats.Count);

        Assert.Equal("Їжа", stats[0].Name);
        Assert.Equal(400m, stats[0].Amount);
        Assert.Equal(0.8, stats[0].Share, 3);

        Assert.Equal("Транспорт", stats[1].Name);
        Assert.Equal(100m, stats[1].Amount);
        Assert.Equal(0.2, stats[1].Share, 3);
    }

    [Fact]
    public async Task Частки_в_сумі_дають_сто_відсотків()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        var transport = await CategoryAsync("Транспорт");
        var fun = await CategoryAsync("Розваги");

        await AddAsync(33, TransactionType.Expense, food, cash, new DateTime(2026, 11, 3));
        await AddAsync(33, TransactionType.Expense, transport, cash, new DateTime(2026, 11, 4));
        await AddAsync(34, TransactionType.Expense, fun, cash, new DateTime(2026, 11, 5));

        var stats = await Statistics.GetCategoryBreakdownAsync(From, To, TransactionType.Expense);

        Assert.Equal(1.0, stats.Sum(s => s.Share), 5);
    }

    [Fact]
    public async Task Враховується_лише_обраний_тип_операцій()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        var salary = await CategoryAsync("Зарплата", TransactionType.Income);

        await AddAsync(100, TransactionType.Expense, food, cash, new DateTime(2026, 11, 3));
        await AddAsync(5000, TransactionType.Income, salary, cash, new DateTime(2026, 11, 4));

        var expenses = await Statistics.GetCategoryBreakdownAsync(From, To, TransactionType.Expense);
        var incomes = await Statistics.GetCategoryBreakdownAsync(From, To, TransactionType.Income);

        Assert.Equal("Їжа", Assert.Single(expenses).Name);
        Assert.Equal("Зарплата", Assert.Single(incomes).Name);
    }

    [Fact]
    public async Task Операції_поза_періодом_не_потрапляють_у_розбивку()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");

        await AddAsync(100, TransactionType.Expense, food, cash, new DateTime(2026, 10, 31));
        await AddAsync(100, TransactionType.Expense, food, cash, new DateTime(2026, 12, 1));

        var stats = await Statistics.GetCategoryBreakdownAsync(From, To, TransactionType.Expense);

        Assert.Empty(stats);
    }

    [Fact]
    public async Task У_розбивці_є_колір_та_іконка_категорії()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        await AddAsync(100, TransactionType.Expense, food, cash, new DateTime(2026, 11, 3));

        var stat = Assert.Single(await Statistics.GetCategoryBreakdownAsync(From, To, TransactionType.Expense));

        Assert.Equal(food.Color, stat.ColorHex);
        Assert.Equal(food.Icon, stat.Icon);
    }

    [Fact]
    public async Task Динаміка_повертає_задану_кількість_місяців_у_хронологічному_порядку_через_межу_року()
    {
        var trend = await Statistics.GetMonthlyTrendAsync(new DateTime(2026, 2, 15), 6);

        Assert.Equal(6, trend.Count);
        Assert.Equal(new DateTime(2025, 9, 1), trend[0].Month);
        Assert.Equal(new DateTime(2026, 2, 1), trend[5].Month);
    }

    [Fact]
    public async Task Динаміка_рахує_доходи_й_витрати_по_місяцях()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        var salary = await CategoryAsync("Зарплата", TransactionType.Income);

        await AddAsync(1000, TransactionType.Income, salary, cash, new DateTime(2025, 12, 5));
        await AddAsync(150, TransactionType.Expense, food, cash, new DateTime(2025, 12, 6));
        await AddAsync(50, TransactionType.Expense, food, cash, new DateTime(2025, 12, 28));
        await AddAsync(70, TransactionType.Expense, food, cash, new DateTime(2026, 2, 1));
        await AddAsync(999, TransactionType.Expense, food, cash, new DateTime(2025, 8, 31)); // поза вікном

        var trend = await Statistics.GetMonthlyTrendAsync(new DateTime(2026, 2, 15), 6);

        // Вересень 2025 … лютий 2026: індекс 3 — грудень, 4 — січень, 5 — лютий
        Assert.Equal(1000m, trend[3].Income);
        Assert.Equal(200m, trend[3].Expense);
        Assert.Equal(0m, trend[4].Income);
        Assert.Equal(0m, trend[4].Expense);
        Assert.Equal(70m, trend[5].Expense);
        Assert.Equal(0m, trend[0].Expense);  // серпень у вікно не входить
    }

    [Fact]
    public async Task По_днях_повертається_запис_на_кожен_день_періоду_і_порожні_дні_мають_нулі()
    {
        var days = await Statistics.GetDailyAsync(From, To);

        Assert.Equal(30, days.Count);  // листопад
        Assert.Equal(new DateTime(2026, 11, 1), days[0].Day);
        Assert.Equal(new DateTime(2026, 11, 30), days[29].Day);
        Assert.All(days, d =>
        {
            Assert.Equal(0m, d.Income);
            Assert.Equal(0m, d.Expense);
        });
    }

    [Fact]
    public async Task По_днях_суми_групуються_за_датою_незалежно_від_часу_операції()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        var salary = await CategoryAsync("Зарплата", TransactionType.Income);

        await AddAsync(100, TransactionType.Expense, food, cash, new DateTime(2026, 11, 5, 8, 30, 0));
        await AddAsync(40, TransactionType.Expense, food, cash, new DateTime(2026, 11, 5, 21, 15, 0));
        await AddAsync(2000, TransactionType.Income, salary, cash, new DateTime(2026, 11, 5, 12, 0, 0));
        await AddAsync(15, TransactionType.Expense, food, cash, new DateTime(2026, 11, 6));

        var days = await Statistics.GetDailyAsync(From, To);

        Assert.Equal(140m, days[4].Expense);
        Assert.Equal(2000m, days[4].Income);
        Assert.Equal(15m, days[5].Expense);
        Assert.Equal(0m, days[5].Income);
        Assert.Equal(0m, days[3].Expense);
    }

    [Fact]
    public async Task По_днях_не_включає_операції_поза_періодом()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");

        await AddAsync(500, TransactionType.Expense, food, cash, new DateTime(2026, 10, 31, 23, 59, 0));
        await AddAsync(700, TransactionType.Expense, food, cash, new DateTime(2026, 12, 1));

        var days = await Statistics.GetDailyAsync(From, To);

        Assert.Equal(0m, days.Sum(d => d.Expense));
    }
}
