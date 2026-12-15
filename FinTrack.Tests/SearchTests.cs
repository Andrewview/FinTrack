using FinTrack.Models;

namespace FinTrack.Tests;

/// <summary>Пошук і фільтри за текстом, категорією, рахунком та сумою.</summary>
public class SearchTests : DbTestBase
{
    private static readonly DateTime November = new(2026, 11, 10);

    private async Task SeedAsync()
    {
        var cash = await AccountAsync();
        var card = await AccountAsync("Картка");
        var food = await CategoryAsync("Їжа");
        var transport = await CategoryAsync("Транспорт");

        await Transactions.SaveAsync(new FinanceTransaction
        {
            Amount = 50, Type = TransactionType.Expense, CategoryId = food.Id, AccountId = cash.Id,
            Date = November, Note = "Піца з друзями",
        });
        await Transactions.SaveAsync(new FinanceTransaction
        {
            Amount = 200, Type = TransactionType.Expense, CategoryId = transport.Id, AccountId = card.Id,
            Date = November.AddDays(1), Note = "Таксі",
        });
        await Transactions.SaveAsync(new FinanceTransaction
        {
            Amount = 1000, Type = TransactionType.Expense, CategoryId = food.Id, AccountId = card.Id,
            Date = November.AddDays(2),
        });
        await TransferAsync(cash, card, 300m, 300m, November.AddDays(3), "Поповнення");
    }

    [Fact]
    public async Task Без_умов_повертає_все()
    {
        await SeedAsync();

        Assert.Equal(4, (await Transactions.SearchAsync(new TransactionFilter())).Count);
    }

    [Fact]
    public async Task Пошук_за_нотаткою_не_залежить_від_регістру()
    {
        await SeedAsync();

        var found = await Transactions.SearchAsync(new TransactionFilter(Search: "ПІЦА"));

        Assert.Equal("Піца з друзями", Assert.Single(found).Note);
    }

    [Fact]
    public async Task Пошук_знаходить_за_назвою_категорії()
    {
        await SeedAsync();

        var found = await Transactions.SearchAsync(new TransactionFilter(Search: "транспорт"));

        Assert.Equal("Таксі", Assert.Single(found).Note);
    }

    [Fact]
    public async Task Пошук_знаходить_за_назвою_рахунку_і_охоплює_перекази()
    {
        await SeedAsync();

        var found = await Transactions.SearchAsync(new TransactionFilter(Search: "картка"));

        Assert.Equal(3, found.Count); // дві операції по картці й переказ на неї
        Assert.Contains(found, i => i.IsTransfer);
    }

    [Fact]
    public async Task Фільтр_за_категорією_ховає_перекази()
    {
        await SeedAsync();
        var food = await CategoryAsync("Їжа");

        var found = await Transactions.SearchAsync(new TransactionFilter(CategoryId: food.Id));

        Assert.Equal(2, found.Count);
        Assert.All(found, i => Assert.False(i.IsTransfer));
    }

    [Fact]
    public async Task Фільтр_за_рахунком_включає_перекази_в_обидва_боки()
    {
        await SeedAsync();
        var cash = await AccountAsync();

        var found = await Transactions.SearchAsync(new TransactionFilter(AccountId: cash.Id));

        Assert.Equal(2, found.Count); // піца + переказ, де готівка — джерело
        Assert.Contains(found, i => i.IsTransfer);
    }

    [Fact]
    public async Task Фільтр_за_діапазоном_суми()
    {
        await SeedAsync();

        var found = await Transactions.SearchAsync(new TransactionFilter(MinAmount: 100, MaxAmount: 300));

        Assert.Equal(2, found.Count);
        Assert.All(found, i => Assert.InRange(i.Amount, 100m, 300m));
    }

    [Fact]
    public async Task Лише_мінімум_або_лише_максимум_працюють_окремо()
    {
        await SeedAsync();

        Assert.Single(await Transactions.SearchAsync(new TransactionFilter(MinAmount: 1000)));
        Assert.Single(await Transactions.SearchAsync(new TransactionFilter(MaxAmount: 50)));
    }

    [Fact]
    public async Task Умови_поєднуються_через_і()
    {
        await SeedAsync();
        var card = await AccountAsync("Картка");
        var food = await CategoryAsync("Їжа");

        var found = await Transactions.SearchAsync(
            new TransactionFilter(CategoryId: food.Id, AccountId: card.Id, MinAmount: 500));

        Assert.Equal(1000m, Assert.Single(found).Amount);
    }

    [Fact]
    public async Task Період_обмежує_результати()
    {
        await SeedAsync();

        var found = await Transactions.SearchAsync(
            new TransactionFilter(From: November.AddDays(1), To: November.AddDays(3)));

        Assert.Equal(2, found.Count);
    }

    [Fact]
    public async Task Результати_відсортовані_від_нових_до_старих()
    {
        await SeedAsync();

        var found = await Transactions.SearchAsync(new TransactionFilter());

        Assert.True(found.Zip(found.Skip(1)).All(p => p.First.Date >= p.Second.Date));
    }

    [Fact]
    public void HasCriteria_ігнорує_період_і_порожній_текст()
    {
        Assert.False(new TransactionFilter(From: DateTime.Today, To: DateTime.Today.AddDays(1)).HasCriteria);
        Assert.False(new TransactionFilter(Search: "   ").HasCriteria);
        Assert.True(new TransactionFilter(Search: "кава").HasCriteria);
        Assert.True(new TransactionFilter(MinAmount: 1).HasCriteria);
    }
}
