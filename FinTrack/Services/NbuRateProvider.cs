using System.Text.Json;

namespace FinTrack.Services;

public interface INbuRateProvider
{
    /// <summary>Завантажує поточні курси НБУ: скільки гривень коштує одна одиниця валюти.</summary>
    Task<Dictionary<string, decimal>> FetchAsync(CancellationToken cancellationToken = default);
}

/// <summary>Розбір відповіді НБУ — окремо від мережі, щоб його можна було перевірити тестом.</summary>
public static class NbuRateParser
{
    /// <summary>
    /// Очікує JSON-масив на кшталт <c>[{"cc":"USD","rate":41.5,...}, ...]</c>.
    /// Записи без коду, без числового курсу або з нульовим курсом пропускаються.
    /// </summary>
    public static Dictionary<string, decimal> Parse(string json)
    {
        var result = new Dictionary<string, decimal>();

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            return result;

        foreach (var element in document.RootElement.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.Object
                || !element.TryGetProperty("cc", out var code) || code.ValueKind != JsonValueKind.String
                || !element.TryGetProperty("rate", out var rate) || rate.ValueKind != JsonValueKind.Number
                || !rate.TryGetDecimal(out var value) || value <= 0)
            {
                continue;
            }

            var key = code.GetString()?.Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(key))
                result[key] = value;
        }

        return result;
    }
}

/// <summary>Офіційний відкритий API НБУ (ендпоінт exchangenew, див. інструкцію НБУ до API курсів валют). Потрібен інтернет; помилки мережі передаються викликачеві.</summary>
public class NbuRateProvider : INbuRateProvider
{
    private const string Url = "https://bank.gov.ua/NBUStatService/v1/statdirectory/exchangenew?json";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    public async Task<Dictionary<string, decimal>> FetchAsync(CancellationToken cancellationToken = default)
    {
        var json = await Http.GetStringAsync(Url, cancellationToken);
        return NbuRateParser.Parse(json);
    }
}
