using FinTrack.Security;
using FinTrack.ViewModels;
using FinTrack.Views;

namespace FinTrack.Infrastructure;

public interface IPinDialogService
{
    /// <summary>Показує екран введення PIN і повертає <c>true</c>, якщо користувач ввів його правильно.</summary>
    Task<bool> UnlockAsync();

    /// <summary>Створення нового PIN із підтвердженням. <c>false</c> — користувач скасував.</summary>
    Task<bool> CreateAsync();

    /// <summary>Перевірка поточного PIN (перед зміною чи вимкненням).</summary>
    Task<bool> VerifyAsync();
}

public class PinDialogService(IServiceProvider services) : IPinDialogService
{
    public Task<bool> UnlockAsync() => ShowAsync(PinMode.Unlock);
    public Task<bool> CreateAsync() => ShowAsync(PinMode.Create);
    public Task<bool> VerifyAsync() => ShowAsync(PinMode.Verify);

    private async Task<bool> ShowAsync(PinMode mode)
    {
        var navigation = Shell.Current?.Navigation ?? Application.Current?.Windows[0].Page?.Navigation;
        if (navigation is null)
            return false;

        var viewModel = (PinViewModel)services.GetService(typeof(PinViewModel))!;
        viewModel.Mode = mode;

        var page = new PinPage(viewModel);
        await navigation.PushModalAsync(page, animated: false);

        var result = await viewModel.Result;

        await navigation.PopModalAsync(animated: false);
        return result;
    }
}
