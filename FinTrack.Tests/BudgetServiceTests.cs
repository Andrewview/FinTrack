using FinTrack.Models;

namespace FinTrack.Tests;

public class BudgetServiceTests : DbTestBase
{
    private static readonly DateTime November = new(2026, 11, 15);

    [Fact]
    public async Task Без_ліміту_витрати_рахуються_але_бюджету_немає()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        await AddAsync(120, TransactionType.Expense, food, cash, November);

        var status = await Budgets.GetStatusAsync(food.Id, November);

        Assert.NotNull(status);
        Assert.False(status!.HasLimit);
        Assert.Equal(120m, status.Spent);
    }

    [Fact]
    public async Task Ліміт_і_витрати_дають_відсоток_використання()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        await Budgets.SetLimitAsync(food.Id, 1000);
        await AddAsync(250, TransactionType.Expense, food, cash, November);
        await AddAsync(250, TransactionType.Expense, food, cash, November.AddDays(3));

        var status = await Budgets.GetStatusAsync(food.Id, November);

        Assert.Equal(1000m, status!.Limit);
        Assert.Equal(500m, status.Spent);
        Assert.Equal(0.5, status.Ratio, 5);
        Assert.False(status.IsExceeded);
    }

    [Fact]
    public async Task Перевищення_ліміту_визначається()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        await Budgets.SetLimitAsync(food.Id, 1000);
        await AddAsync(1200, TransactionType.Expense, food, cash, November);

        var status = await Budgets.GetStatusAsync(food.Id, November);

        Assert.True(status!.IsExceeded);
    }

    [Fact]
    public async Task Рівно_ліміт_не_вважається_перевищенням()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        await Budgets.SetLimitAsync(food.Id, 1000);
        await AddAsync(1000, TransactionType.Expense, food, cash, November);

        var status = await Budgets.GetStatusAsync(food.Id, November);

        Assert.False(status!.IsExceeded);
    }

    [Fact]
    public async Task Враховуються_лише_витрати_цієї_категорії_за_цей_місяць()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        var transport = await CategoryAsync("Транспорт");

        await AddAsync(100, TransactionType.Expense, food, cash, November);                       // враховується
        await AddAsync(999, TransactionType.Expense, transport, cash, November);                  // інша категорія
        await AddAsync(888, TransactionType.Expense, food, cash, new DateTime(2026, 10, 20));     // інший місяць
        await AddAsync(777, TransactionType.Expense, food, cash, new DateTime(2026, 12, 1));      // інший місяць

        var status = await Budgets.GetStatusAsync(food.Id, November);

        Assert.Equal(100m, status!.Spent);
    }

    [Fact]
    public async Task Порожній_ліміт_прибирає_бюджет()
    {
        var food = await CategoryAsync("Їжа");
        await Budgets.SetLimitAsync(food.Id, 500);

        await Budgets.SetLimitAsync(food.Id, null);

        var status = await Budgets.GetStatusAsync(food.Id, November);
        Assert.False(status!.HasLimit);
    }

    [Fact]
    public async Task Нульовий_ліміт_прибирає_бюджет()
    {
        var food = await CategoryAsync("Їжа");
        await Budgets.SetLimitAsync(food.Id, 500);

        await Budgets.SetLimitAsync(food.Id, 0);

        var status = await Budgets.GetStatusAsync(food.Id, November);
        Assert.False(status!.HasLimit);
    }

    [Fact]
    public async Task Повторне_задання_ліміту_оновлює_значення_а_не_дублює_запис()
    {
        var food = await CategoryAsync("Їжа");

        await Budgets.SetLimitAsync(food.Id, 500);
        await Budgets.SetLimitAsync(food.Id, 800);

        var status = await Budgets.GetStatusAsync(food.Id, November);
        var db = await Database.GetConnectionAsync();

        Assert.Equal(800m, status!.Limit);
        Assert.Equal(1, await db.Table<Budget>().CountAsync());
    }

    [Fact]
    public async Task Категорії_з_лімітом_йдуть_першими()
    {
        var transport = await CategoryAsync("Транспорт");
        await Budgets.SetLimitAsync(transport.Id, 300);

        var statuses = await Budgets.GetStatusesAsync(November);

        Assert.Equal(transport.Id, statuses[0].CategoryId);
        Assert.True(statuses[0].HasLimit);
    }

    [Fact]
    public async Task Бюджети_є_лише_для_категорій_витрат()
    {
        var salary = await CategoryAsync("Зарплата", TransactionType.Income);

        var statuses = await Budgets.GetStatusesAsync(November);

        Assert.DoesNotContain(statuses, s => s.CategoryId == salary.Id);
        Assert.Null(await Budgets.GetStatusAsync(salary.Id, November));
    }
}
