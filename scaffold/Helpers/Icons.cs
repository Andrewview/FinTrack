namespace FinTrack.Helpers;

/// <summary>
/// Іконки інтерфейсу: коди символів шрифту Material Icons (Google, ліцензія Apache 2.0).
/// Шрифт підключено в <c>MauiProgram</c> під псевдонімом <see cref="FontFamily"/>; кожна іконка — один символ,
/// тож її колір задається звичайним <c>TextColor</c> (або <c>Color</c> у <c>FontImageSource</c>).
/// </summary>
public static class Icons
{
    /// <summary>Псевдонім шрифту, зареєстрований у MauiProgram.</summary>
    public const string FontFamily = "MaterialIcons";

    // Вкладки
    public const string Home = "\ue88a";
    public const string PieChart = "\ue6c4";
    public const string Target = "\ue8e1";      // track_changes
    public const string Settings = "\ue8b8";

    // Дії
    public const string Add = "\ue145";
    public const string Transfer = "\ue8d4";    // swap_horiz
    public const string ChevronLeft = "\ue5cb";
    public const string ChevronRight = "\ue5cc";

    // Фінанси
    public const string TrendingUp = "\ue8e5";
    public const string TrendingDown = "\ue8e3";
    public const string Receipt = "\uef6e";     // receipt_long
    public const string SearchOff = "\uea76";
    public const string Label = "\ue892";       // категорії
    public const string CreditCard = "\ue870";  // рахунки
    public const string Exchange = "\ueb70";    // currency_exchange
    public const string Export = "\ue2c6";      // file_upload

    // Безпека
    public const string Lock = "\ue897";
    public const string LockOpen = "\ue898";
    public const string Key = "\ue0da";         // vpn_key
}
