using FinTrack.Services;

namespace FinTrack.Tests;

public class NbuRateParserTests
{
    [Fact]
    public void Розбирає_відповідь_НБУ()
    {
        const string json = """
            [
              {"r030":840,"txt":"Долар США","rate":41.5,"cc":"USD","exchangedate":"24.11.2026"},
              {"r030":978,"txt":"Євро","rate":44.25,"cc":"EUR","exchangedate":"24.11.2026"}
            ]
            """;

        var rates = NbuRateParser.Parse(json);

        Assert.Equal(2, rates.Count);
        Assert.Equal(41.5m, rates["USD"]);
        Assert.Equal(44.25m, rates["EUR"]);
    }

    [Fact]
    public void Пропускає_некоректні_записи()
    {
        const string json = """
            [
              {"cc":"USD","rate":41.5},
              {"cc":"BAD"},
              {"rate":10},
              {"cc":"ZERO","rate":0},
              {"cc":"STR","rate":"12"},
              42
            ]
            """;

        var rates = NbuRateParser.Parse(json);

        Assert.Equal(41.5m, Assert.Single(rates).Value);
    }

    [Fact]
    public void Код_валюти_нормалізується_до_верхнього_регістру()
    {
        var rates = NbuRateParser.Parse("""[{"cc":" usd ","rate":41}]""");

        Assert.True(rates.ContainsKey("USD"));
    }

    [Fact]
    public void Не_масив_дає_порожній_результат()
    {
        Assert.Empty(NbuRateParser.Parse("""{"cc":"USD","rate":41}"""));
    }
}
