using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Localization;
using FinTrack.Models;
using FinTrack.Services;

namespace FinTrack.ViewModels;

public partial class AccountsViewModel(IAccountService service) : ObservableObject
{
    public ObservableCollection<AccountBalance> Items { get; } = [];

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadAsync()
    {
        var list = await service.GetBalancesAsync();

        Items.Clear();
        foreach (var item in list)
            Items.Add(item);
    }

    [RelayCommand]
    private Task AddAsync() => Shell.Current.GoToAsync(Routes.AccountEdit);

    [RelayCommand]
    private Task EditAsync(AccountBalance account) =>
        Shell.Current.GoToAsync($"{Routes.AccountEdit}?id={account.Id}");

    [RelayCommand]
    private async Task DeleteAsync(AccountBalance account)
    {
        var confirmed = await Shell.Current.DisplayAlertAsync(
            Loc.T("DeleteAccountTitle"), account.Name, Loc.T("Delete"), Loc.T("Cancel"));
        if (!confirmed)
            return;

        var result = await service.TryDeleteAsync(account.Id);
        if (result != DeleteResult.Success)
        {
            var message = result == DeleteResult.LastItem ? Loc.T("LastAccount") : Loc.T("AccountInUse");
            await Shell.Current.DisplayAlertAsync(Loc.T("Error"), message, Loc.T("Ok"));
            return;
        }

        await LoadAsync();
    }
}
