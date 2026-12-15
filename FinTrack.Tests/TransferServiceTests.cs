using FinTrack.Models;

namespace FinTrack.Tests;

/// <summary>Перекази між рахунками: баланси, підсумки, валідація та відображення у списку.</summary>
public class TransferServiceTests : DbTestBase
{
    private static readonly DateTime November = new(2026, 11, 10);
    private static readonly DateTime From = new(2026, 11, 1);
    private static readonly DateTime To = new(2026, 12, 1);

    [Fact]
    public async Task Переказ_в_одній_валюті_змінює_баланси_обох_рахунків()
    {
        var cash = await AccountAsync();
        var card = await AccountAsync("Картка");
        cash.InitialBalance = 500;
        await Accounts.SaveAsync(cash);

        await TransferAsync(cash, card, 200m, 200m, November);

        var balances = await Accounts.GetBalancesAsync();
        Assert.Equal(300m, balances.Single(b => b.Name == "Готівка").Balance);
        Assert.Equal(200m, balances.Single(b => b.Name == "Картка").Balance);
    }

    [Fact]
    public async Task Переказ_між_валютами_списує_одну_суму_а_зараховує_іншу()
    {
        var card = await AccountAsync("Картка");
        card.InitialBalance = 10_000;
        await Accounts.SaveAsync(card);
        var usd = await NewAccountAsync("Долари", "USD");

        await TransferAsync(card, usd, 4000m, 100m, November);

        var balances = await Accounts.GetBalancesAsync();
        Assert.Equal(6000m, balances.Single(b => b.Name == "Картка").Balance);
        Assert.Equal(100m, balances.Single(b => b.Name == "Долари").Balance);
    }

    [Fact]
    public async Task Переказ_не_є_ні_доходом_ні_витратою()
    {
        var cash = await AccountAsync();
        var card = await AccountAsync("Картка");
        cash.InitialBalance = 500;
        await Accounts.SaveAsync(cash);

        await TransferAsync(cash, card, 200m, 200m, November);

        var summary = await Transactions.GetSummaryAsync(From, To);
        Assert.Equal(0m, summary.Income);
        Assert.Equal(0m, summary.Expense);
        Assert.Equal(500m, summary.Balance); // гроші лише переїхали
    }

    [Fact]
    public async Task Загальний_баланс_змінюється_лише_на_різницю_курсів()
    {
        var card = await AccountAsync("Картка");
        card.InitialBalance = 4000;
        await Accounts.SaveAsync(card);
        var usd = await NewAccountAsync("Долари", "USD");
        await Currencies.SetRateAsync("USD", 40m);

        // Списано 4000 грн, зараховано 99 USD (≈ 3960 грн): різниця — комісія 40 грн.
        await TransferAsync(card, usd, 4000m, 99m, November);

        var summary = await Transactions.GetSummaryAsync(From, To);
        Assert.Equal(3960m, summary.Balance);
    }

    [Fact]
    public async Task Переказ_показується_у_списку_з_обома_рахунками()
    {
        var cash = await AccountAsync();
        var card = await AccountAsync("Картка");
        await TransferAsync(cash, card, 50m, 50m, November, "На картку");

        var item = Assert.Single(await Transactions.GetItemsAsync());

        Assert.Equal(ItemKind.Transfer, item.Kind);
        Assert.True(item.IsTransfer);
        Assert.False(item.IsCategoryItem);
        Assert.Equal("Готівка", item.AccountName);
        Assert.Equal("Картка", item.ToAccountName);
        Assert.Contains("Готівка → Картка", item.Subtitle);
    }

    [Fact]
    public async Task Текст_суми_переказу_між_валютами_показує_обидві_суми()
    {
        var card = await AccountAsync("Картка");
        var usd = await NewAccountAsync("Долари", "USD");
        await TransferAsync(card, usd, 4000m, 100m, November);

        var item = Assert.Single(await Transactions.GetItemsAsync());

        Assert.Contains("UAH", item.AmountText);
        Assert.Contains("USD", item.AmountText);
        Assert.Contains("→", item.AmountText);
    }

    [Fact]
    public async Task Однакові_рахунки_відхиляються()
    {
        var cash = await AccountAsync();

        await Assert.ThrowsAsync<ArgumentException>(() => TransferAsync(cash, cash, 10m, 10m, November));
    }

    [Fact]
    public async Task Недодатні_суми_відхиляються()
    {
        var cash = await AccountAsync();
        var card = await AccountAsync("Картка");

        await Assert.ThrowsAsync<ArgumentException>(() => TransferAsync(cash, card, 0m, 10m, November));
        await Assert.ThrowsAsync<ArgumentException>(() => TransferAsync(cash, card, 10m, -1m, November));
    }

    [Fact]
    public async Task Редагування_змінює_наявний_переказ()
    {
        var cash = await AccountAsync();
        var card = await AccountAsync("Картка");
        var transfer = await TransferAsync(cash, card, 50m, 50m, November);

        transfer.AmountFrom = 70m;
        transfer.AmountTo = 70m;
        await Transfers.SaveAsync(transfer);

        Assert.Single(await Transactions.GetItemsAsync());
        Assert.Equal(70m, (await Transfers.GetByIdAsync(transfer.Id))!.AmountFrom);
    }

    [Fact]
    public async Task Видалений_переказ_повертає_баланси()
    {
        var cash = await AccountAsync();
        var card = await AccountAsync("Картка");
        var transfer = await TransferAsync(cash, card, 50m, 50m, November);

        await Transfers.DeleteAsync(transfer.Id);

        Assert.Empty(await Transactions.GetItemsAsync());
        Assert.All(await Accounts.GetBalancesAsync(), b => Assert.Equal(0m, b.Balance));
    }

    [Fact]
    public async Task Рахунок_із_переказами_не_можна_видалити()
    {
        var cash = await AccountAsync();
        var card = await AccountAsync("Картка");
        await TransferAsync(cash, card, 50m, 50m, November);

        Assert.Equal(DeleteResult.InUse, await Accounts.TryDeleteAsync(card.Id));
        Assert.Equal(DeleteResult.InUse, await Accounts.TryDeleteAsync(cash.Id));
    }

    [Fact]
    public async Task Перекази_не_потрапляють_у_статистику_категорій()
    {
        var cash = await AccountAsync();
        var card = await AccountAsync("Картка");
        await TransferAsync(cash, card, 50m, 50m, November);

        var stats = await Statistics.GetCategoryBreakdownAsync(From, To, TransactionType.Expense);

        Assert.Empty(stats);
    }
}
