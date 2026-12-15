using FinTrack.Data;
using FinTrack.Infrastructure;
using FinTrack.Localization;
using FinTrack.Security;
using FinTrack.Services;
using FinTrack.ViewModels;
using FinTrack.Views;
using Microsoft.Extensions.Logging;

namespace FinTrack;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        // Мова має бути застосована до створення першого екрана.
        Loc.Instance.Initialize();

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                fonts.AddFont("MaterialIcons-Regular.ttf", "MaterialIcons"); // іконки інтерфейсу (Icons.cs)
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        // Дані та сервіси
        builder.Services.AddSingleton(_ => new DatabaseService(
            Path.Combine(FileSystem.AppDataDirectory, DatabaseService.DefaultFileName)));
        builder.Services.AddSingleton<ITransactionService, TransactionService>();
        builder.Services.AddSingleton<ICategoryService, CategoryService>();
        builder.Services.AddSingleton<IAccountService, AccountService>();
        builder.Services.AddSingleton<IStatisticsService, StatisticsService>();
        builder.Services.AddSingleton<IBudgetService, BudgetService>();
        builder.Services.AddSingleton<IExportService, ExportService>();
        builder.Services.AddSingleton<ICurrencyService, CurrencyService>();
        builder.Services.AddSingleton<ITransferService, TransferService>();
        builder.Services.AddSingleton<INbuRateProvider, NbuRateProvider>();

        // Безпека: PIN-код і блокування застосунку
        builder.Services.AddSingleton<ISecretStore, MauiSecretStore>();
        builder.Services.AddSingleton<IPinService>(sp => new PinService(sp.GetRequiredService<ISecretStore>()));
        builder.Services.AddSingleton<IPinDialogService, PinDialogService>();
        builder.Services.AddSingleton<AppLockService>();

        // ViewModels
        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<AddTransactionViewModel>();
        builder.Services.AddTransient<StatsViewModel>();
        builder.Services.AddTransient<BudgetsViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<CategoriesViewModel>();
        builder.Services.AddTransient<CategoryEditViewModel>();
        builder.Services.AddTransient<AccountsViewModel>();
        builder.Services.AddTransient<AccountEditViewModel>();
        builder.Services.AddTransient<TransferViewModel>();
        builder.Services.AddTransient<CurrenciesViewModel>();
        builder.Services.AddTransient<PinViewModel>();

        // Views
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<AddTransactionPage>();
        builder.Services.AddTransient<StatsPage>();
        builder.Services.AddTransient<BudgetsPage>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<CategoriesPage>();
        builder.Services.AddTransient<CategoryEditPage>();
        builder.Services.AddTransient<AccountsPage>();
        builder.Services.AddTransient<AccountEditPage>();
        builder.Services.AddTransient<TransferPage>();
        builder.Services.AddTransient<CurrenciesPage>();

        return builder.Build();
    }
}
