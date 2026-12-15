using FinTrack.Data;
using FinTrack.Models;
using SQLite;

namespace FinTrack.Services;

/// <summary>
/// Перераховує суми в основну валюту. Створюється один раз на операцію (звіт, підрахунок балансу) —
/// курси й валюти рахунків завантажуються наперед, тож сам перерахунок не звертається до бази.
/// Якщо для валюти курс не задано, вона вважається рівною основній (курс 1).
/// </summary>
public sealed class MoneyConverter(
    string baseCurrency,
    IReadOnlyDictionary<string, decimal> rates,
    IReadOnlyDictionary<int, string> accountCurrency)
{
    public string Base { get; } = baseCurrency;

    public decimal RateOf(string? currency)
    {
        var code = currency?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code) || code == Base)
            return 1m;

        return rates.TryGetValue(code, out var rate) && rate > 0 ? rate : 1m;
    }

    public decimal ToBase(decimal amount, string? currency) => amount * RateOf(currency);

    /// <summary>Сума, записана за рахунком, → основна валюта (валюту рахунку визначає сам рахунок).</summary>
    public decimal ToBase(decimal amount, int accountId) =>
        ToBase(amount, accountCurrency.TryGetValue(accountId, out var currency) ? currency : null);
}

public interface ICurrencyService
{
    Task<string> GetBaseCurrencyAsync();

    /// <summary>
    /// Змінює основну валюту й перераховує збережені курси.
    /// Повертає <c>false</c>, якщо для нової основної валюти курсу не було: тоді всі курси скинуто.
    /// </summary>
    Task<bool> SetBaseCurrencyAsync(string currency);

    Task SetRateAsync(string currency, decimal rateToBase);
    Task<List<RateItem>> GetRateItemsAsync();

    /// <summary>
    /// Оновлює курси за таблицею «гривень за одиницю валюти» (формат НБУ). Повертає, скільки курсів оновлено.
    /// Працює для будь-якої основної валюти: курс рахується як відношення до гривні.
    /// </summary>
    Task<int> ApplyUahRatesAsync(IReadOnlyDictionary<string, decimal> uahPerUnit);

    Task<MoneyConverter> GetConverterAsync();
    Task<decimal> ConvertAsync(decimal amount, string fromCurrency, string toCurrency);
}

public class CurrencyService(DatabaseService database) : ICurrencyService
{
    public const string DefaultBase = "UAH";
    private const string BaseKey = "BaseCurrency";

    public static string Normalize(string? code) => code?.Trim().ToUpperInvariant() ?? string.Empty;

    public async Task<string> GetBaseCurrencyAsync()
    {
        var db = await database.GetConnectionAsync();
        var setting = await db.Table<AppSetting>().FirstOrDefaultAsync(s => s.Key == BaseKey);
        return string.IsNullOrWhiteSpace(setting?.Value) ? DefaultBase : setting.Value;
    }

    public async Task<bool> SetBaseCurrencyAsync(string currency)
    {
        var newBase = Normalize(currency);
        if (newBase.Length == 0)
            throw new ArgumentException("Currency code is empty.", nameof(currency));

        var db = await database.GetConnectionAsync();
        var oldBase = await GetBaseCurrencyAsync();
        if (newBase == oldBase)
            return true;

        // Курси зберігаються відносно основної валюти, тож при її зміні їх треба перерахувати:
        // 1 X = r старих одиниць, а 1 нова = k старих  →  1 X = r / k нових.
        var rates = await LoadRatesAsync(db);
        await db.DeleteAllAsync<ExchangeRate>();

        var preserved = rates.TryGetValue(newBase, out var newInOld) && newInOld > 0;
        if (preserved)
        {
            foreach (var (code, rate) in rates)
            {
                if (code != newBase)
                    await SaveRateAsync(db, code, rate / newInOld);
            }

            await SaveRateAsync(db, oldBase, 1m / newInOld);
        }

        await db.InsertOrReplaceAsync(new AppSetting { Key = BaseKey, Value = newBase });
        return preserved;
    }

    public async Task SetRateAsync(string currency, decimal rateToBase)
    {
        var code = Normalize(currency);
        if (code.Length == 0)
            throw new ArgumentException("Currency code is empty.", nameof(currency));
        if (rateToBase <= 0)
            throw new ArgumentOutOfRangeException(nameof(rateToBase), "Rate must be positive.");

        if (code == await GetBaseCurrencyAsync())
            return; // курс основної валюти до самої себе завжди 1

        var db = await database.GetConnectionAsync();
        await SaveRateAsync(db, code, rateToBase);
    }

    public async Task<List<RateItem>> GetRateItemsAsync()
    {
        var db = await database.GetConnectionAsync();
        var baseCurrency = await GetBaseCurrencyAsync();
        var rates = await LoadRatesAsync(db);

        var codes = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var account in await db.Table<Account>().ToListAsync())
        {
            var code = Normalize(account.Currency);
            if (code.Length > 0)
                codes.Add(code);
        }

        foreach (var code in rates.Keys)
            codes.Add(code);

        codes.Remove(baseCurrency);

        var items = new List<RateItem>
        {
            new() { Currency = baseCurrency, BaseCurrency = baseCurrency, IsBase = true, Rate = 1m },
        };

        foreach (var code in codes)
        {
            items.Add(new RateItem
            {
                Currency = code,
                BaseCurrency = baseCurrency,
                Rate = rates.TryGetValue(code, out var rate) ? rate : null,
            });
        }

        return items;
    }

    public async Task<int> ApplyUahRatesAsync(IReadOnlyDictionary<string, decimal> uahPerUnit)
    {
        var uah = new Dictionary<string, decimal>();
        foreach (var (code, rate) in uahPerUnit)
            uah[Normalize(code)] = rate;
        uah["UAH"] = 1m;

        var baseCurrency = await GetBaseCurrencyAsync();
        if (!uah.TryGetValue(baseCurrency, out var uahOfBase) || uahOfBase <= 0)
            return 0;

        var updated = 0;
        foreach (var item in await GetRateItemsAsync())
        {
            if (item.IsBase || !uah.TryGetValue(item.Currency, out var uahOfCurrency) || uahOfCurrency <= 0)
                continue;

            await SetRateAsync(item.Currency, uahOfCurrency / uahOfBase);
            updated++;
        }

        return updated;
    }

    public async Task<MoneyConverter> GetConverterAsync()
    {
        var db = await database.GetConnectionAsync();
        var baseCurrency = await GetBaseCurrencyAsync();
        var rates = await LoadRatesAsync(db);

        var accountCurrency = new Dictionary<int, string>();
        foreach (var account in await db.Table<Account>().ToListAsync())
            accountCurrency[account.Id] = Normalize(account.Currency);

        return new MoneyConverter(baseCurrency, rates, accountCurrency);
    }

    public async Task<decimal> ConvertAsync(decimal amount, string fromCurrency, string toCurrency)
    {
        var money = await GetConverterAsync();
        return amount * money.RateOf(fromCurrency) / money.RateOf(toCurrency);
    }

    private static async Task<Dictionary<string, decimal>> LoadRatesAsync(SQLiteAsyncConnection db)
    {
        var rates = new Dictionary<string, decimal>();
        foreach (var rate in await db.Table<ExchangeRate>().ToListAsync())
            rates[Normalize(rate.Currency)] = rate.RateToBase;
        return rates;
    }

    private static Task SaveRateAsync(SQLiteAsyncConnection db, string code, decimal rate) =>
        db.InsertOrReplaceAsync(new ExchangeRate { Currency = code, RateToBase = rate, UpdatedAt = DateTime.Now });
}
