using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Localization;
using FinTrack.Security;

namespace FinTrack.ViewModels;

public enum PinMode
{
    /// <summary>Вхід у застосунок: скасувати не можна.</summary>
    Unlock,

    /// <summary>Створення нового PIN із повторним введенням.</summary>
    Create,

    /// <summary>Підтвердження поточного PIN (перед зміною чи вимкненням), можна скасувати.</summary>
    Verify
}

public partial class PinViewModel(IPinService pin) : ObservableObject
{
    private readonly TaskCompletionSource<bool> _result = new();
    private string _entered = string.Empty;
    private string? _firstEntry;
    private PinMode _mode = PinMode.Unlock;

    /// <summary>Завершується, коли PIN прийнято (<c>true</c>) або користувач скасував (<c>false</c>).</summary>
    public Task<bool> Result => _result.Task;

    public PinMode Mode
    {
        get => _mode;
        set
        {
            _mode = value;
            Prompt = Loc.T(value == PinMode.Create ? "PinNew" : "PinEnter");
            OnPropertyChanged(nameof(CanCancel));
        }
    }

    public bool CanCancel => Mode != PinMode.Unlock;

    [ObservableProperty]
    private string prompt = Loc.T("PinEnter");

    [ObservableProperty]
    private string error = string.Empty;

    /// <summary>Чотири «крапки»: заповнені відповідають уже введеним цифрам.</summary>
    public ObservableCollection<string> Dots { get; } = ["○", "○", "○", "○"];

    [RelayCommand]
    private async Task DigitAsync(string digit)
    {
        if (_entered.Length >= PinService.PinLength)
            return;

        _entered += digit;
        Error = string.Empty;
        UpdateDots();

        if (_entered.Length == PinService.PinLength)
            await SubmitAsync();
    }

    [RelayCommand]
    private void Backspace()
    {
        if (_entered.Length == 0)
            return;

        _entered = _entered[..^1];
        UpdateDots();
    }

    [RelayCommand]
    private void Cancel()
    {
        if (CanCancel)
            _result.TrySetResult(false);
    }

    private async Task SubmitAsync()
    {
        var value = _entered;

        if (Mode == PinMode.Create)
        {
            await SubmitCreateAsync(value);
            return;
        }

        var check = await pin.VerifyAsync(value);
        switch (check.Status)
        {
            case PinStatus.Correct:
                _result.TrySetResult(true);
                break;
            case PinStatus.LockedOut:
                Fail(Loc.T("PinLocked", Math.Ceiling(check.LockedFor.TotalSeconds)));
                break;
            default:
                Fail(Loc.T("PinWrong"));
                break;
        }
    }

    private async Task SubmitCreateAsync(string value)
    {
        if (_firstEntry is null)
        {
            _firstEntry = value;
            Prompt = Loc.T("PinConfirm");
            Reset();
            return;
        }

        if (_firstEntry != value)
        {
            _firstEntry = null;
            Prompt = Loc.T("PinNew");
            Fail(Loc.T("PinMismatch"));
            return;
        }

        await pin.SetPinAsync(value);
        _result.TrySetResult(true);
    }

    private void Fail(string message)
    {
        Reset();
        Error = message;
    }

    private void Reset()
    {
        _entered = string.Empty;
        UpdateDots();
    }

    private void UpdateDots()
    {
        for (var i = 0; i < Dots.Count; i++)
            Dots[i] = i < _entered.Length ? "●" : "○";
    }
}
