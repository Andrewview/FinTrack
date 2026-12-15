using FinTrack.Security;

namespace FinTrack.Infrastructure;

/// <summary>
/// Блокує застосунок PIN-кодом: на старті та після повернення з фону, якщо пройшло більше <see cref="GracePeriod"/>.
/// </summary>
public class AppLockService(IPinService pin, IPinDialogService dialog)
{
    public static readonly TimeSpan GracePeriod = TimeSpan.FromSeconds(30);

    private DateTime? _backgroundedAt;
    private bool _locking;

    public void OnDeactivated() => _backgroundedAt ??= DateTime.UtcNow;

    public async Task OnActivatedAsync()
    {
        var since = _backgroundedAt;
        _backgroundedAt = null;

        if (since is { } at && DateTime.UtcNow - at < GracePeriod)
            return;

        // Перший запуск (since == null) і повернення після тривалої паузи — обидва вимагають PIN.
        await LockIfNeededAsync();
    }

    public async Task LockIfNeededAsync()
    {
        if (_locking || !await pin.IsEnabledAsync())
            return;

        _locking = true;
        try
        {
            while (!await dialog.UnlockAsync())
            {
                // Екран не можна закрити без правильного PIN, тож сюди потрапляємо лише при збої показу.
                await Task.Delay(500);
            }
        }
        finally
        {
            _locking = false;
        }
    }
}
