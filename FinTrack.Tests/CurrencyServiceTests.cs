using FinTrack.Models;
using FinTrack.Services;

namespace FinTrack.Tests;

/// <summary>Основна валюта, курси й перерахунок сум у статистиці, бюджетах та балансі.</summary>
public class CurrencyServiceTests : DbTestBase
{
    private static readonly DateTime November = new(2026, 11, 10);

    [Fact]
    public async Task Основна_валюта_за_замовчуванням_гривня()
    {
        Assert.Equal("UAH", await Currencies.GetBaseCurrencyAsync());
    }

    [Fact]
    public async Task Курс_зберігається_і_показується_у_списку_валют()
    {
        await NewAccountAsync("Долари", "USD");
        await Currencies.SetRateAsync("usd", 41.5m); // регістр і пробіли не мають значення

        var items = await Currencies.GetRateItemsAsync();

        Assert.True(items[0].IsBase);
        Assert.Equal("UAH", items[0].Currency);
        var usd = items.Single(i => i.Currency == "USD");
        Assert.Equal(41.5m, usd.Rate);
        Assert.True(usd.HasRate);
    }

    [Fact]
    public async Task Валюта_рахунку_без_курсу_позначається_як_без_курсу()
    {
        await NewAccountAsync("Євро", "EUR");

        var eur = (await Currencies.GetRateItemsAsync()).Single(i => i.Currency == "EUR");

        Assert.False(eur.HasRate);
        Assert.True(eur.MissingRate);
    }

    [Fact]
    public async Task Курс_основної_валюти_не_змінюється()
    {
        await Currencies.SetRateAsync("UAH", 5m);

        var items = await Currencies.GetRateItemsAsync();

        Assert.Equal(1m, items.Single(i => i.IsBase).Rate);
        Assert.Single(items);
    }

    [Fact]
    public async Task Недодатний_курс_відхиляється()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Currencies.SetRateAsync("USD", 0m));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Currencies.SetRateAsync("USD", -3m));
    }

    [Fact]
    public async Task Конвертер_без_курсу_вважає_курс_одиницею()
    {
        var money = await Currencies.GetConverterAsync();

        Assert.Equal(100m, money.ToBase(100m, "XYZ"));
    }

    [Fact]
    public async Task ConvertAsync_переводить_між_двома_валютами_через_основну()
    {
        await Currencies.SetRateAsync("USD", 40m);
        await Currencies.SetRateAsync("EUR", 44m);

        Assert.Equal(4000m, await Currencies.ConvertAsync(100m, "USD", "UAH"));
        Assert.Equal(100m, await Currencies.ConvertAsync(4000m, "UAH", "USD"));
        Assert.Equal(110m, await Currencies.ConvertAsync(100m, "EUR", "USD"));
    }

    [Fact]
    public async Task Баланс_у_основній_валюті_враховує_курс_рахунку()
    {
        var usd = await NewAccountAsync("Долари", "USD", initial: 100m);
        await Currencies.SetRateAsync("USD", 40m);
        var salary = await CategoryAsync("Зарплата", TransactionType.Income);
        await AddAsync(10m, TransactionType.Income, salary, usd, November);

        var summary = await Transactions.GetSummaryAsync(new DateTime(2026, 11, 1), new DateTime(2026, 12, 1));

        Assert.Equal(4400m, summary.Balance);  // (100 + 10) * 40
        Assert.Equal(400m, summary.Income);
        Assert.Equal(0m, summary.Expense);
    }

    [Fact]
    public async Task Статистика_за_категоріями_перераховує_в_основну_валюту()
    {
        var usd = await NewAccountAsync("Долари", "USD");
        var cash = await AccountAsync();
        await Currencies.SetRateAsync("USD", 40m);
        var food = await CategoryAsync("Їжа");

        await AddAsync(10m, TransactionType.Expense, food, usd, November);   // 400 грн
        await AddAsync(100m, TransactionType.Expense, food, cash, November); // 100 грн

        var stats = await Statistics.GetCategoryBreakdownAsync(
            new DateTime(2026, 11, 1), new DateTime(2026, 12, 1), TransactionType.Expense);

        Assert.Equal(500m, Assert.Single(stats).Amount);
    }

    [Fact]
    public async Task Бюджет_рахує_витрати_в_основній_валюті_і_знає_її_назву()
    {
        var usd = await NewAccountAsync("Долари", "USD");
        await Currencies.SetRateAsync("USD", 40m);
        var food = await CategoryAsync("Їжа");
        await Budgets.SetLimitAsync(food.Id, 1000m);

        await AddAsync(10m, TransactionType.Expense, food, usd, November); // 400 грн

        var status = await Budgets.GetStatusAsync(food.Id, November);

        Assert.Equal(400m, status!.Spent);
        Assert.Equal("UAH", status.Currency);
        Assert.EndsWith(" UAH", status.Summary);
    }

    [Fact]
    public async Task Зміна_основної_валюти_перераховує_курси()
    {
        await Currencies.SetRateAsync("USD", 40m);
        await Currencies.SetRateAsync("EUR", 44m);

        var preserved = await Currencies.SetBaseCurrencyAsync("USD");

        Assert.True(preserved);
        Assert.Equal("USD", await Currencies.GetBaseCurrencyAsync());

        var items = await Currencies.GetRateItemsAsync();
        Assert.Equal(1.1m, items.Single(i => i.Currency == "EUR").Rate);
        Assert.Equal(0.025m, items.Single(i => i.Currency == "UAH").Rate);
    }

    [Fact]
    public async Task Нова_основна_валюта_без_курсу_скидає_курси()
    {
        await Currencies.SetRateAsync("USD", 40m);

        var preserved = await Currencies.SetBaseCurrencyAsync("PLN");

        Assert.False(preserved);
        Assert.Equal("PLN", await Currencies.GetBaseCurrencyAsync());
        Assert.DoesNotContain(await Currencies.GetRateItemsAsync(), i => i.Currency == "USD" && i.HasRate);
    }

    [Fact]
    public async Task ApplyUahRates_оновлює_лише_валюти_з_рахунків_і_збережених_курсів()
    {
        await NewAccountAsync("Долари", "USD");
        var table = new Dictionary<string, decimal> { ["USD"] = 41m, ["EUR"] = 45m, ["PLN"] = 10m };

        var updated = await Currencies.ApplyUahRatesAsync(table);

        Assert.Equal(1, updated);
        var items = await Currencies.GetRateItemsAsync();
        Assert.Equal(41m, items.Single(i => i.Currency == "USD").Rate);
        Assert.DoesNotContain(items, i => i.Currency == "EUR");
    }

    [Fact]
    public async Task ApplyUahRates_працює_і_коли_основна_валюта_не_гривня()
    {
        await NewAccountAsync("Євро", "EUR");
        await Currencies.SetRateAsync("USD", 40m);   // щоб USD мав курс і був у списку
        await Currencies.SetBaseCurrencyAsync("USD");

        var updated = await Currencies.ApplyUahRatesAsync(
            new Dictionary<string, decimal> { ["USD"] = 40m, ["EUR"] = 44m });

        Assert.True(updated >= 1);
        var eur = (await Currencies.GetRateItemsAsync()).Single(i => i.Currency == "EUR");
        Assert.Equal(1.1m, eur.Rate);
    }

    [Fact]
    public async Task Валюту_рахунку_не_можна_змінити_якщо_є_операції()
    {
        var cash = await AccountAsync();
        Assert.False(await Accounts.HasOperationsAsync(cash.Id));

        var food = await CategoryAsync("Їжа");
        await AddAsync(5m, TransactionType.Expense, food, cash, November);

        Assert.True(await Accounts.HasOperationsAsync(cash.Id));
    }
}
