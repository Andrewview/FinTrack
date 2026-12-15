using System.Globalization;
using System.Text;
using FinTrack.Data;
using FinTrack.Localization;
using FinTrack.Models;

namespace FinTrack.Services;

public interface IExportService
{
    /// <summary>Зберігає всі операції у CSV-файл і повертає шлях до нього.</summary>
    Task<string> ExportCsvAsync();
}

public class ExportService(DatabaseService database) : IExportService
{
    // Роздільник полів і формат чисел беруться з регіональних налаштувань системи (не мови застосунку) — саме так їх очікує Excel
    // на цьому комп'ютері (в українській мові це «;» і десяткова кома, в англійській — «,» і крапка).
    private static readonly CultureInfo CsvCulture = Loc.SystemCulture;
    private static readonly char Separator = ResolveSeparator(CsvCulture);

    private static char ResolveSeparator(CultureInfo culture)
    {
        var separator = culture.TextInfo.ListSeparator is { Length: > 0 } list ? list[0] : ';';

        // Якщо роздільник збігається з десятковим знаком, числа «розпалися» б на дві колонки.
        return culture.NumberFormat.NumberDecimalSeparator.Length == 1 && separator == culture.NumberFormat.NumberDecimalSeparator[0]
            ? ';'
            : separator;
    }

    public async Task<string> ExportCsvAsync()
    {
        var db = await database.GetConnectionAsync();

        var transactions = await db.Table<FinanceTransaction>().OrderBy(t => t.Date).ToListAsync();
        var categories = (await db.Table<Category>().ToListAsync()).ToDictionary(c => c.Id);
        var accounts = (await db.Table<Account>().ToListAsync()).ToDictionary(a => a.Id);
        var transfers = await db.Table<Transfer>().ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(Separator,
            Loc.T("Date"), Loc.T("Type"), Loc.T("Category"), Loc.T("Account"), Loc.T("Amount"), Loc.T("Currency"), Loc.T("Note")));

        var rows = new List<(DateTime Date, string Line)>();

        foreach (var t in transactions)
        {
            categories.TryGetValue(t.CategoryId, out var category);
            accounts.TryGetValue(t.AccountId, out var account);

            rows.Add((t.Date, string.Join(Separator,
                t.Date.ToString("d", CsvCulture),
                Escape(t.Type == TransactionType.Income ? Loc.T("TypeIncome") : Loc.T("TypeExpense")),
                Escape(category?.Name),
                Escape(account?.Name),
                t.Amount.ToString("0.00", CsvCulture),
                Escape(account?.Currency),
                Escape(t.Note))));
        }

        // Переказ — два рядки: списання з одного рахунку й зарахування на інший, обидва в валюті свого рахунку.
        foreach (var t in transfers)
        {
            accounts.TryGetValue(t.FromAccountId, out var from);
            accounts.TryGetValue(t.ToAccountId, out var to);
            var type = Escape(Loc.T("TypeTransfer"));
            var date = t.Date.ToString("d", CsvCulture);

            rows.Add((t.Date, string.Join(Separator, date, type, string.Empty, Escape(from?.Name),
                (-t.AmountFrom).ToString("0.00", CsvCulture), Escape(from?.Currency), Escape(t.Note))));
            rows.Add((t.Date, string.Join(Separator, date, type, string.Empty, Escape(to?.Name),
                t.AmountTo.ToString("0.00", CsvCulture), Escape(to?.Currency), Escape(t.Note))));
        }

        foreach (var row in rows.OrderBy(r => r.Date))
            sb.AppendLine(row.Line);

        var path = Path.Combine(FileSystem.CacheDirectory, $"fintrack_{DateTime.Now:yyyyMMdd_HHmm}.csv");

        // UTF-8 з BOM, щоб Excel правильно показав кирилицю.
        await File.WriteAllTextAsync(path, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        return path;
    }

    private static string Escape(string? value)
    {
        value ??= string.Empty;

        // Захист від CSV-ін'єкції: значення, що починається з = + - @, Excel сприйняв би як формулу.
        if (value.Length > 0 && "=+-@".Contains(value[0]))
            value = "'" + value;

        if (value.IndexOfAny(new[] { Separator, '"', '\n', '\r' }) >= 0)
            value = "\"" + value.Replace("\"", "\"\"") + "\"";

        return value;
    }
}
