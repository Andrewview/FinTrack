using FinTrack.Security;

namespace FinTrack.Infrastructure;

/// <summary>Зберігає секрети в SecureStorage: Keystore на Android, DPAPI на Windows.</summary>
public class MauiSecretStore : ISecretStore
{
    public Task<string?> GetAsync(string key) => SecureStorage.Default.GetAsync(key);

    public Task SetAsync(string key, string value) => SecureStorage.Default.SetAsync(key, value);

    public void Remove(string key) => SecureStorage.Default.Remove(key);
}
