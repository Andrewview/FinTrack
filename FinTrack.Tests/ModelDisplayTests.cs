using FinTrack.Models;

namespace FinTrack.Tests;

/// <summary>Іконки та символи, які показуються в списках.</summary>
public class ModelDisplayTests
{
    [Theory]
    [InlineData("Готівка", "💵")]
    [InlineData("Cash wallet", "💵")]
    [InlineData("Картка", "💳")]
    [InlineData("Visa card", "💳")]
    [InlineData("Накопичення", "🏦")]
    [InlineData("Депозит", "🏦")]
    [InlineData("Щось інше", "👛")]
    public void Іконка_рахунку_залежить_від_назви(string name, string expected)
    {
        Assert.Equal(expected, new AccountBalance { Name = name }.Icon);
    }

    [Theory]
    [InlineData("UAH", "₴")]
    [InlineData("usd", "$")]
    [InlineData("EUR", "€")]
    [InlineData("PLN", "zł")]
    [InlineData("XYZ", "💱")]
    public void Символ_валюти_не_залежить_від_регістру(string code, string expected)
    {
        Assert.Equal(expected, new RateItem { Currency = code }.Symbol);
    }

    [Fact]
    public void Назва_категорії_у_списку_без_іконки_не_має_зайвого_пробілу()
    {
        // Так виглядає пункт «Усі категорії» у фільтрі.
        Assert.Equal("Усі категорії", new Category { Name = "Усі категорії", Icon = "" }.Display);
        Assert.Equal("🍔 Їжа", new Category { Name = "Їжа", Icon = "🍔" }.Display);
    }
}
