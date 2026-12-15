using FinTrack.Models;
using Microsoft.Maui.Graphics;

namespace FinTrack.Tests;

/// <summary>Чиста логіка моделі бюджету — без бази даних.</summary>
public class BudgetStatusTests
{
    [Fact]
    public void Без_ліміту_відсоток_і_перевищення_відсутні()
    {
        var status = new BudgetStatus { Limit = null, Spent = 100 };

        Assert.False(status.HasLimit);
        Assert.True(status.NoLimit);
        Assert.Equal(0, status.Ratio);
        Assert.Equal(0, status.Progress);
        Assert.False(status.IsExceeded);
    }

    [Fact]
    public void Нульовий_ліміт_вважається_відсутнім()
    {
        var status = new BudgetStatus { Limit = 0, Spent = 100 };

        Assert.False(status.HasLimit);
        Assert.False(status.IsExceeded);
    }

    [Fact]
    public void Відсоток_використання_рахується_від_ліміту()
    {
        var status = new BudgetStatus { Limit = 1000, Spent = 250 };

        Assert.True(status.HasLimit);
        Assert.Equal(0.25, status.Ratio, 5);
        Assert.False(status.IsExceeded);
    }

    [Fact]
    public void Рівно_ліміт_ще_не_є_перевищенням()
    {
        var status = new BudgetStatus { Limit = 1000, Spent = 1000 };

        Assert.Equal(1.0, status.Ratio, 5);
        Assert.False(status.IsExceeded);
    }

    [Fact]
    public void Перевищення_ліміту_визначається()
    {
        var status = new BudgetStatus { Limit = 1000, Spent = 1200 };

        Assert.Equal(1.2, status.Ratio, 5);
        Assert.True(status.IsExceeded);
    }

    [Fact]
    public void Смуга_прогресу_не_виходить_за_межі_одиниці()
    {
        var status = new BudgetStatus { Limit = 100, Spent = 250 };

        Assert.Equal(2.5, status.Ratio, 5);
        Assert.Equal(1.0, status.Progress, 5);
    }

    [Theory]
    [InlineData(50, "#43A047")]   // до 80% — зелений
    [InlineData(79, "#43A047")]
    [InlineData(80, "#F9A825")]   // від 80% — жовтий
    [InlineData(100, "#F9A825")]  // рівно ліміт — ще жовтий
    [InlineData(101, "#D32F2F")]  // перевищено — червоний
    public void Колір_смуги_залежить_від_використання_ліміту(int spent, string expectedHex)
    {
        var status = new BudgetStatus { Limit = 100, Spent = spent };

        Assert.Equal(Color.FromArgb(expectedHex), status.BarColor);
    }
}
