using FinTrack.Infrastructure;
using FinTrack.Services;
using FinTrack.Views;

namespace FinTrack;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Застосовуємо збережену тему (світла / темна / системна).
        ThemeService.Apply();

        // Сторінки, які відкриваються поверх вкладок.
        Routing.RegisterRoute(Routes.AddTransaction, typeof(AddTransactionPage));
        Routing.RegisterRoute(Routes.Categories, typeof(CategoriesPage));
        Routing.RegisterRoute(Routes.CategoryEdit, typeof(CategoryEditPage));
        Routing.RegisterRoute(Routes.Accounts, typeof(AccountsPage));
        Routing.RegisterRoute(Routes.AccountEdit, typeof(AccountEditPage));
        Routing.RegisterRoute(Routes.TransferEdit, typeof(TransferPage));
        Routing.RegisterRoute(Routes.Currencies, typeof(CurrenciesPage));

        // Блокування PIN-кодом: на старті й після повернення з фону.
        Loaded += async (_, _) =>
        {
            if (GetLock() is { } appLock)
                await appLock.LockIfNeededAsync();
        };
    }

    protected override void OnNavigated(ShellNavigatedEventArgs args)
    {
        base.OnNavigated(args);

        // Підписуємося на події вікна один раз, коли воно вже існує.
        if (_windowHooked || Window is not { } window)
            return;

        _windowHooked = true;
        window.Deactivated += (_, _) => GetLock()?.OnDeactivated();
        window.Activated += async (_, _) =>
        {
            if (GetLock() is { } appLock)
                await appLock.OnActivatedAsync();
        };
    }

    private bool _windowHooked;

    private static AppLockService? GetLock() =>
        Application.Current?.Handler?.MauiContext?.Services.GetService<AppLockService>();
}
