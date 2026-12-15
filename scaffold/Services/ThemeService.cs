namespace FinTrack.Services;

/// <summary>Тема оформлення: "system" (за системою), "light" або "dark". Вибір зберігається між запусками.</summary>
public static class ThemeService
{
    private const string PreferenceKey = "theme";

    public static string Current => Preferences.Default.Get(PreferenceKey, "system");

    public static void Set(string theme)
    {
        Preferences.Default.Set(PreferenceKey, theme);
        Apply(theme);
    }

    public static void Apply(string? theme = null)
    {
        if (Application.Current is not { } app)
            return;

        app.UserAppTheme = (theme ?? Current) switch
        {
            "dark" => AppTheme.Dark,
            "light" => AppTheme.Light,
            _ => AppTheme.Unspecified,
        };
    }
}
