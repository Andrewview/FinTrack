using FinTrack.Models;

namespace FinTrack.Tests;

public class TransactionServiceTests : DbTestBase
{
    [Fact]
    public async Task Баланс_враховує_початковий_залишок_доходи_та_витрати()
    {
        var cash = await AccountAsync();
        cash.InitialBalance = 500;
        await Accounts.SaveAsync(cash);

        var food = await CategoryAsync("Їжа");
        var salary = await CategoryAsync("Зарплата", TransactionType.Income);

        await AddAsync(1000, TransactionType.Income, salary, cash, new DateTime(2026, 11, 5));
        await AddAsync(300, TransactionType.Expense, food, cash, new DateTime(2026, 11, 6));

        var summary = await Transactions.GetSummaryAsync(new DateTime(2026, 11, 1), new DateTime(2026, 12, 1));

        Assert.Equal(1200m, summary.Balance);  // 500 + 1000 − 300
        Assert.Equal(1000m, summary.Income);
        Assert.Equal(300m, summary.Expense);
    }

    [Fact]
    public async Task Доходи_і_витрати_рахуються_лише_за_обраний_період_а_баланс_за_весь_час()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        var salary = await CategoryAsync("Зарплата", TransactionType.Income);

        await AddAsync(200, TransactionType.Income, salary, cash, new DateTime(2026, 10, 31)); // жовтень
        await AddAsync(50, TransactionType.Expense, food, cash, new DateTime(2026, 11, 1));    // листопад

        var summary = await Transactions.GetSummaryAsync(new DateTime(2026, 11, 1), new DateTime(2026, 12, 1));

        Assert.Equal(0m, summary.Income);
        Assert.Equal(50m, summary.Expense);
        Assert.Equal(150m, summary.Balance);   // 200 − 50 за весь час
    }

    [Fact]
    public async Task Кінець_періоду_не_включається()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");

        await AddAsync(70, TransactionType.Expense, food, cash, new DateTime(2026, 12, 1)); // вже грудень

        var summary = await Transactions.GetSummaryAsync(new DateTime(2026, 11, 1), new DateTime(2026, 12, 1));

        Assert.Equal(0m, summary.Expense);
    }

    [Fact]
    public async Task Список_операцій_фільтрується_за_періодом_і_сортується_від_нових_до_старих()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");

        await AddAsync(10, TransactionType.Expense, food, cash, new DateTime(2026, 10, 31));
        await AddAsync(20, TransactionType.Expense, food, cash, new DateTime(2026, 11, 10));
        await AddAsync(30, TransactionType.Expense, food, cash, new DateTime(2026, 11, 20));

        var items = await Transactions.GetItemsAsync(new DateTime(2026, 11, 1), new DateTime(2026, 12, 1));

        Assert.Equal(2, items.Count);
        Assert.Equal(30m, items[0].Amount);   // новіша — першою
        Assert.Equal(20m, items[1].Amount);
    }

    [Fact]
    public async Task У_списку_підтягуються_назви_категорії_та_рахунку()
    {
        var card = await AccountAsync("Картка");
        var food = await CategoryAsync("Їжа");

        await AddAsync(10, TransactionType.Expense, food, card, new DateTime(2026, 11, 10));

        var item = Assert.Single(await Transactions.GetItemsAsync());

        Assert.Equal("Їжа", item.CategoryName);
        Assert.Equal("Картка", item.AccountName);
        Assert.False(item.IsIncome);
    }

    [Fact]
    public async Task Видалена_операція_зникає_зі_списку()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        var transaction = await AddAsync(10, TransactionType.Expense, food, cash, new DateTime(2026, 11, 10));

        await Transactions.DeleteAsync(transaction.Id);

        Assert.Empty(await Transactions.GetItemsAsync());
        Assert.Null(await Transactions.GetByIdAsync(transaction.Id));
    }

    [Fact]
    public async Task Редагування_змінює_наявну_операцію_а_не_створює_нову()
    {
        var cash = await AccountAsync();
        var food = await CategoryAsync("Їжа");
        var transaction = await AddAsync(10, TransactionType.Expense, food, cash, new DateTime(2026, 11, 10));

        transaction.Amount = 25;
        transaction.Note = "Обід";
        await Transactions.SaveAsync(transaction);

        var items = await Transactions.GetItemsAsync();
        var saved = await Transactions.GetByIdAsync(transaction.Id);

        Assert.Single(items);
        Assert.Equal(25m, saved!.Amount);
        Assert.Equal("Обід", saved.Note);
    }

    [Fact]
    public async Task Категорії_фільтруються_за_типом_операції()
    {
        var expense = await Transactions.GetCategoriesAsync(TransactionType.Expense);
        var income = await Transactions.GetCategoriesAsync(TransactionType.Income);

        Assert.All(expense, c => Assert.Equal(TransactionType.Expense, c.Type));
        Assert.All(income, c => Assert.Equal(TransactionType.Income, c.Type));
        Assert.Contains(expense, c => c.Name == "Їжа");
        Assert.Contains(income, c => c.Name == "Зарплата");
    }
}
