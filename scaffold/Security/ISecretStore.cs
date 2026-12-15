namespace FinTrack.Security;

/// <summary>Сховище маленьких секретів (хеш PIN-коду). Окремий інтерфейс, щоб PinService можна було тестувати без MAUI.</summary>
public interface ISecretStore
{
    Task<string?> GetAsync(string key);
    Task SetAsync(string key, string value);
    void Remove(string key);
}
