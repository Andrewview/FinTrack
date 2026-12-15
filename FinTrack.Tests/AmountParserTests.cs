using System.Globalization;
using FinTrack.Helpers;

namespace FinTrack.Tests;

public class AmountParserTests
{
    [Theory]
    [InlineData("12.5", "12.5")]
    [InlineData("12,5", "12.5")]
    [InlineData("100", "100")]
    [InlineData(" 1 200 ", "1200")]
    [InlineData("-5", "-5")]
    [InlineData("0,99", "0.99")]
    public void Коректне_значення_розбирається(string input, string expected)
    {
        var ok = AmountParser.TryParse(input, out var value);

        Assert.True(ok);
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("abc")]
    [InlineData("12abc")]
    [InlineData("1.2.3")]
    [InlineData("1e5")]
    public void Некоректне_значення_відхиляється(string? input)
    {
        var ok = AmountParser.TryParse(input, out var value);

        Assert.False(ok);
        Assert.Equal(0m, value);
    }
}
