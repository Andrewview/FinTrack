using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Helpers;
using FinTrack.Localization;
using FinTrack.Models;
using FinTrack.Services;

namespace FinTrack.ViewModels;

public partial class CurrenciesViewModel(ICurrencyService currencies, INbuRateProvider nbu) : ObservableObject
{
    private static readonly string[] CommonCurrencies = ["UAH", "USD", "EUR", "PLN", "GBP"];

    [ObservableProperty]
    private string baseCurrency = CurrencyService.DefaultBase;

    public ObservableCollection<RateItem> Items { get; } = [];

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadAsync()
    {
        var items = await currencies.GetRateItemsAsync();
        BaseCurrency = await currencies.GetBaseCurrencyAsync();

        Items.Clear();
        foreach (var item in items)
            Items.Add(item);
    }

    [RelayCommand]
    private async Task ChooseBaseAsync()
    {
        var other = Loc.T("OtherCurrency");
        var options = CommonCurrencies.Where(c => c != BaseCurrency).Append(other).ToArray();

        var choice = await Shell.Current.DisplayActionSheetAsync(
            Loc.T("ChooseBaseCurrency"), Loc.T("Cancel"), null, options);

        if (string.IsNullOrEmpty(choice) || choice == Loc.T("Cancel"))
            return;

        if (choice == other)
        {
            choice = await Shell.Current.DisplayPromptAsync(
                Loc.T("ChooseBaseCurrency"), Loc.T("EnterCurrencyCode"),
                Loc.T("Save"), Loc.T("Cancel"), maxLength: 3);

            if (string.IsNullOrWhiteSpace(choice))
                return;
        }

        var preserved = await currencies.SetBaseCurrencyAsync(choice);
        if (!preserved)
            await Shell.Current.DisplayAlertAsync(Loc.T("ManageCurrencies"), Loc.T("RatesReset"), Loc.T("Ok"));

        await LoadAsync();
    }

    [RelayCommand]
    private async Task EditRateAsync(RateItem item)
    {
        if (!item.IsEditable)
            return;

        var answer = await Shell.Current.DisplayPromptAsync(
            Loc.T("RateTitle", item.Currency),
            Loc.T("RateMsg", item.Currency, item.BaseCurrency),
            Loc.T("Save"), Loc.T("Cancel"),
            placeholder: "0",
            maxLength: 12,
            keyboard: Keyboard.Numeric,
            initialValue: item.Rate?.ToString("0.####", CultureInfo.InvariantCulture) ?? string.Empty);

        if (string.IsNullOrWhiteSpace(answer))
            return;

        if (!AmountParser.TryParse(answer, out var rate) || rate <= 0)
        {
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), Loc.T("ErrAmount"), Loc.T("Ok"));
            return;
        }

        await currencies.SetRateAsync(item.Currency, rate);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task FetchNbuAsync()
    {
        try
        {
            var rates = await nbu.FetchAsync();
            var updated = await currencies.ApplyUahRatesAsync(rates);
            await Shell.Current.DisplayAlertAsync(
                Loc.T("ManageCurrencies"), Loc.T("RatesUpdated", updated), Loc.T("Ok"));
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                Loc.T("Error"), Loc.T("RatesFetchFailed", ex.Message), Loc.T("Ok"));
        }
    }
}
