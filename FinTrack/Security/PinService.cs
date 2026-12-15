namespace FinTrack.Security;

public enum PinStatus
{
    Correct,
    Wrong,
    LockedOut
}

/// <param name="Status">Результат перевірки.</param>
/// <param name="LockedFor">Скільки ще чекати, якщо введення тимчасово заблоковано.</param>
public record PinCheckResult(PinStatus Status, TimeSpan LockedFor = default);

public interface IPinService
{
    Task<bool> IsEnabledAsync();

    /// <summary>Зберігає PIN (рівно 4 цифри). Інакше — <see cref="ArgumentException"/>.</summary>
    Task SetPinAsync(string pin);

    Task<PinCheckResult> VerifyAsync(string pin);
    Task DisableAsync();
}

/// <summary>
/// Керує PIN-кодом: у сховищі лежить лише хеш. Після <see cref="MaxAttempts"/> невдалих спроб
/// введення блокується на <see cref="LockoutDuration"/>. Лічильник живе в пам'яті, тож скидається
/// перезапуском застосунку — це захист від випадкового підбору, а не від зловмисника з доступом до пристрою.
/// </summary>
public class PinService(ISecretStore store, TimeProvider? time = null) : IPinService
{
    public const string StoreKey = "fintrack_pin";
    public const int PinLength = 4;
    public const int MaxAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromSeconds(30);

    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private int _failedAttempts;
    private DateTimeOffset _lockedUntil;

    public static bool IsValidFormat(string? pin) =>
        pin is { Length: PinLength } && pin.All(char.IsAsciiDigit);

    public async Task<bool> IsEnabledAsync() => !string.IsNullOrEmpty(await store.GetAsync(StoreKey));

    public async Task SetPinAsync(string pin)
    {
        if (!IsValidFormat(pin))
            throw new ArgumentException($"PIN must be exactly {PinLength} digits.", nameof(pin));

        await store.SetAsync(StoreKey, PinHasher.Hash(pin));
        ResetAttempts();
    }

    public async Task<PinCheckResult> VerifyAsync(string pin)
    {
        var now = _time.GetUtcNow();
        if (now < _lockedUntil)
            return new PinCheckResult(PinStatus.LockedOut, _lockedUntil - now);

        var stored = await store.GetAsync(StoreKey);
        if (string.IsNullOrEmpty(stored))
            return new PinCheckResult(PinStatus.Correct); // PIN не встановлено — нічого блокувати

        if (IsValidFormat(pin) && PinHasher.Verify(pin, stored))
        {
            ResetAttempts();
            return new PinCheckResult(PinStatus.Correct);
        }

        if (++_failedAttempts >= MaxAttempts)
        {
            _failedAttempts = 0;
            _lockedUntil = now + LockoutDuration;
            return new PinCheckResult(PinStatus.LockedOut, LockoutDuration);
        }

        return new PinCheckResult(PinStatus.Wrong);
    }

    public Task DisableAsync()
    {
        store.Remove(StoreKey);
        ResetAttempts();
        return Task.CompletedTask;
    }

    private void ResetAttempts()
    {
        _failedAttempts = 0;
        _lockedUntil = default;
    }
}
