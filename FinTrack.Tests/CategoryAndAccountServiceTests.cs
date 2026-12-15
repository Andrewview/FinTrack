using FinTrack.Models;

namespace FinTrack.Tests;

public class CategoryServiceTests : DbTestBase
{
    [Fact]
    public async Task Категорію_без_операцій_можна_видалити()
    {
        var category = new Category { Name = "Тест", Type = TransactionType.Expense };
        await Categories.SaveAsync(category);

        var result = await Categories.TryDeleteAsync(category.Id);

        Assert.Equal(DeleteResult.Success, result);
        Assert.Null(await Categories.GetByIdAsync(category.Id));
    }

    [Fact]
    public async Task Категорію_з_операціями_видалити_не_можна()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        await AddAsync(10, TransactionType.Expense, food, cash, new DateTime(2026, 11, 1));

        var result = await Categories.TryDeleteAsync(food.Id);

        Assert.Equal(DeleteResult.InUse, result);
        Assert.NotNull(await Categories.GetByIdAsync(food.Id));
    }

    [Fact]
    public async Task Разом_із_категорією_видаляється_її_ліміт()
    {
        var category = new Category { Name = "Тест", Type = TransactionType.Expense };
        await Categories.SaveAsync(category);
        await Budgets.SetLimitAsync(category.Id, 500);

        await Categories.TryDeleteAsync(category.Id);

        var db = await Database.GetConnectionAsync();
        Assert.Equal(0, await db.Table<Budget>().CountAsync());
    }

    [Fact]
    public async Task Перейменування_категорії_зберігається()
    {
        var food = await CategoryAsync("Їжа");

        food.Name = "Продукти";
        food.Color = "#112233";
        await Categories.SaveAsync(food);

        var saved = await Categories.GetByIdAsync(food.Id);
        Assert.Equal("Продукти", saved!.Name);
        Assert.Equal("#112233", saved.Color);
    }

    [Fact]
    public async Task Нова_категорія_отримує_ідентифікатор_і_з_являється_у_списку_свого_типу()
    {
        var category = new Category { Name = "Кафе", Icon = "☕", Type = TransactionType.Expense };

        await Categories.SaveAsync(category);

        Assert.NotEqual(0, category.Id);
        Assert.Contains(await Categories.GetAsync(TransactionType.Expense), c => c.Name == "Кафе");
        Assert.DoesNotContain(await Categories.GetAsync(TransactionType.Income), c => c.Name == "Кафе");
    }
}

public class AccountServiceTests : DbTestBase
{
    [Fact]
    public async Task Баланс_рахунку_це_початковий_залишок_плюс_доходи_мінус_витрати()
    {
        var cash = await AccountAsync();
        cash.InitialBalance = 100;
        await Accounts.SaveAsync(cash);

        var food = await CategoryAsync("Їжа");
        var salary = await CategoryAsync("Зарплата", TransactionType.Income);
        await AddAsync(50, TransactionType.Income, salary, cash, new DateTime(2026, 11, 1));
        await AddAsync(30, TransactionType.Expense, food, cash, new DateTime(2026, 11, 2));

        var balances = await Accounts.GetBalancesAsync();

        Assert.Equal(120m, balances.First(b => b.Name == "Готівка").Balance);
        Assert.Equal(0m, balances.First(b => b.Name == "Картка").Balance);   // чужі операції не впливають
    }

    [Fact]
    public async Task Рахунок_з_операціями_видалити_не_можна()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        await AddAsync(10, TransactionType.Expense, food, cash, new DateTime(2026, 11, 1));

        var result = await Accounts.TryDeleteAsync(cash.Id);

        Assert.Equal(DeleteResult.InUse, result);
        Assert.NotNull(await Accounts.GetByIdAsync(cash.Id));
    }

    [Fact]
    public async Task Рахунок_без_операцій_можна_видалити()
    {
        var card = await AccountAsync("Картка");

        var result = await Accounts.TryDeleteAsync(card.Id);

        Assert.Equal(DeleteResult.Success, result);
        Assert.Null(await Accounts.GetByIdAsync(card.Id));
    }

    [Fact]
    public async Task Останній_рахунок_видалити_не_можна()
    {
        var cash = await AccountAsync();
        var card = await AccountAsync("Картка");
        await Accounts.TryDeleteAsync(card.Id);          // лишається один рахунок

        var result = await Accounts.TryDeleteAsync(cash.Id);

        Assert.Equal(DeleteResult.LastItem, result);
        Assert.NotNull(await Accounts.GetByIdAsync(cash.Id));
    }

    [Fact]
    public async Task Новий_рахунок_зберігається_з_валютою_та_залишком()
    {
        var account = new Account { Name = "Депозит", InitialBalance = 2500, Currency = "USD" };

        await Accounts.SaveAsync(account);

        var saved = await Accounts.GetByIdAsync(account.Id);
        Assert.Equal("Депозит", saved!.Name);
        Assert.Equal(2500m, saved.InitialBalance);
        Assert.Equal("USD", saved.Currency);
    }
}
