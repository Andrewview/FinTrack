using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace FinTrack.Localization;

/// <summary>
/// Сервіс локалізації: рядки беруться з Resources/Strings/AppResources(.en).resx.
/// Мову можна змінити «наживо» — усі прив'язки {loc:Translate ...} оновляться автоматично.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    private const string PreferenceKey = "language";
    private const string ResourceBaseName = "FinTrack.Resources.Strings.AppResources";

    private readonly ResourceManager _resources = new(ResourceBaseName, typeof(Loc).Assembly);

    /// <summary>
    /// Регіональні налаштування системи (роздільник списків, десятковий знак, формат дати), запам'ятані ще до того,
    /// як мова застосунку підмінить поточну культуру. Потрібні, наприклад, для CSV: Excel розбирає файл за ними.
    /// </summary>
    public static CultureInfo SystemCulture { get; } = CultureInfo.CurrentCulture;

    public static Loc Instance { get; } = new();

    private Loc() => Culture = CultureFor("uk");

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Код мови: "uk" або "en".</summary>
    public string Language { get; private set; } = "uk";

    public CultureInfo Culture { get; private set; }

    /// <summary>Індексатор, до якого прив'язується XAML: {Binding [Key], Source=...}.</summary>
    public string this[string key] => _resources.GetString(key, Culture) ?? key;

    /// <summary>Читає збережену мову та застосовує її. Викликається один раз на старті.</summary>
    public void Initialize() => Apply(Preferences.Default.Get(PreferenceKey, "uk"), save: false);

    public void SetLanguage(string language) => Apply(language, save: true);

    public static string T(string key) => Instance[key];

    public static string T(string key, params object[] args) =>
        string.Format(Instance.Culture, Instance[key], args);

    /// <summary>«Листопад 2026» / "November 2026" залежно від мови.</summary>
    public static string MonthTitle(DateTime month)
    {
        var culture = Instance.Culture;
        var text = month.ToString("MMMM yyyy", culture);
        return char.ToUpper(text[0], culture) + text[1..];
    }

    private void Apply(string language, bool save)
    {
        Language = language == "en" ? "en" : "uk";
        Culture = CultureFor(Language);

        CultureInfo.DefaultThreadCurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        CultureInfo.CurrentCulture = Culture;
        CultureInfo.CurrentUICulture = Culture;

        if (save)
            Preferences.Default.Set(PreferenceKey, Language);

        // "Item[]" — спеціальне ім'я, яке повідомляє біндінгам, що змінився індексатор.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
    }

    private static CultureInfo CultureFor(string language) =>
        new(language == "en" ? "en-US" : "uk-UA");
}
