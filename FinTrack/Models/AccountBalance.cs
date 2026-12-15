namespace FinTrack.Models;

/// <summary>Рахунок із поточним балансом (початковий залишок + доходи − витрати).</summary>
public class AccountBalance
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Currency { get; init; } = string.Empty;
    public decimal Balance { get; init; }

    /// <summary>Іконка за назвою рахунку: готівка, картка, накопичення; інакше — гаманець.</summary>
    public string Icon
    {
        get
        {
            var name = Name.ToLowerInvariant();
            if (name.Contains("готів") || name.Contains("cash")) return "💵";
            if (name.Contains("карт") || name.Contains("card")) return "💳";
            if (name.Contains("накоп") || name.Contains("депоз") || name.Contains("saving") || name.Contains("deposit")) return "🏦";
            return "👛";
        }
    }

    public string BalanceText => $"{Balance:N2} {Currency}";
}
