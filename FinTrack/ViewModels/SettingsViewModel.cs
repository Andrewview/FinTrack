using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Localization;
using FinTrack.Infrastructure;
using FinTrack.Security;
using FinTrack.Services;

namespace FinTrack.ViewModels;

public partial class SettingsViewModel(
    IExportService export,
    IPinService pin,
    IPinDialogService pinDialog) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPinDisabled))]
    private bool isPinEnabled;

    public bool IsPinDisabled => !IsPinEnabled;

    [RelayCommand]
    private async Task LoadAsync() => IsPinEnabled = await pin.IsEnabledAsync();

    [RelayCommand]
    private async Task EnablePinAsync()
    {
        if (await pinDialog.CreateAsync())
            IsPinEnabled = await pin.IsEnabledAsync();
    }

    [RelayCommand]
    private async Task ChangePinAsync()
    {
        // Спершу підтверджуємо старий PIN, потім створюємо новий.
        if (await pinDialog.VerifyAsync())
            await pinDialog.CreateAsync();
    }

    [RelayCommand]
    private async Task DisablePinAsync()
    {
        if (!await pinDialog.VerifyAsync())
            return;

        await pin.DisableAsync();
        IsPinEnabled = false;
    }

    [RelayCommand]
    private Task OpenCurrenciesAsync() => Shell.Current.GoToAsync(Routes.Currencies);

    [ObservableProperty]
    private string theme = ThemeService.Current;

    [ObservableProperty]
    private string language = Loc.Instance.Language;

    partial void OnThemeChanged(string value) => ThemeService.Set(value);

    partial void OnLanguageChanged(string value) => Loc.Instance.SetLanguage(value);

    [RelayCommand]
    private Task OpenCategoriesAsync() => Shell.Current.GoToAsync(Routes.Categories);

    [RelayCommand]
    private Task OpenAccountsAsync() => Shell.Current.GoToAsync(Routes.Accounts);

    [RelayCommand]
    private async Task ExportAsync()
    {
        try
        {
            var path = await export.ExportCsvAsync();
            await Share.Default.RequestAsync(new ShareFileRequest(Loc.T("ExportTitle"), new ShareFile(path)));
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("ExportFailed", ex.Message), Loc.T("Ok"));
        }
    }
}
