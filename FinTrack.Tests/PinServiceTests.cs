using FinTrack.Security;

namespace FinTrack.Tests;

public class PinServiceTests
{
    private sealed class FakeStore : ISecretStore
    {
        public Dictionary<string, string> Data { get; } = [];
        public Task<string?> GetAsync(string key) => Task.FromResult(Data.GetValueOrDefault(key));
        public Task SetAsync(string key, string value) { Data[key] = value; return Task.CompletedTask; }
        public void Remove(string key) => Data.Remove(key);
    }

    private sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly FakeStore _store = new();
    private readonly FakeTime _time = new();

    private PinService Create() => new(_store, _time);

    [Fact]
    public async Task За_замовчуванням_PIN_вимкнений()
    {
        Assert.False(await Create().IsEnabledAsync());
    }

    [Fact]
    public async Task Встановлений_PIN_вмикає_захист_і_перевіряється()
    {
        var pin = Create();

        await pin.SetPinAsync("1234");

        Assert.True(await pin.IsEnabledAsync());
        Assert.Equal(PinStatus.Correct, (await pin.VerifyAsync("1234")).Status);
        Assert.Equal(PinStatus.Wrong, (await pin.VerifyAsync("4321")).Status);
    }

    [Fact]
    public async Task У_сховищі_лежить_хеш_а_не_сам_PIN()
    {
        await Create().SetPinAsync("1234");

        var stored = _store.Data[PinService.StoreKey];

        Assert.NotEqual("1234", stored);
        Assert.Equal(3, stored.Split('.').Length);
    }

    [Fact]
    public async Task Той_самий_PIN_дає_різні_хеші_завдяки_солі()
    {
        var first = Create();
        await first.SetPinAsync("1234");
        var hash1 = _store.Data[PinService.StoreKey];

        await first.SetPinAsync("1234");
        var hash2 = _store.Data[PinService.StoreKey];

        Assert.NotEqual(hash1, hash2);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("12345")]
    [InlineData("12a4")]
    [InlineData("")]
    [InlineData("١٢٣٤")] // арабсько-індійські цифри не підходять
    public async Task Некоректний_формат_PIN_відхиляється(string pin)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Create().SetPinAsync(pin));
    }

    [Fact]
    public async Task Після_п_яти_помилок_введення_блокується()
    {
        var pin = Create();
        await pin.SetPinAsync("1234");

        for (var i = 0; i < PinService.MaxAttempts - 1; i++)
            Assert.Equal(PinStatus.Wrong, (await pin.VerifyAsync("0000")).Status);

        var locked = await pin.VerifyAsync("0000");
        Assert.Equal(PinStatus.LockedOut, locked.Status);
        Assert.Equal(PinService.LockoutDuration, locked.LockedFor);

        // Навіть правильний PIN у період блокування не приймається.
        Assert.Equal(PinStatus.LockedOut, (await pin.VerifyAsync("1234")).Status);
    }

    [Fact]
    public async Task Після_закінчення_блокування_PIN_знову_приймається()
    {
        var pin = Create();
        await pin.SetPinAsync("1234");
        for (var i = 0; i < PinService.MaxAttempts; i++)
            await pin.VerifyAsync("0000");

        _time.Now += PinService.LockoutDuration + TimeSpan.FromSeconds(1);

        Assert.Equal(PinStatus.Correct, (await pin.VerifyAsync("1234")).Status);
    }

    [Fact]
    public async Task Правильний_PIN_скидає_лічильник_помилок()
    {
        var pin = Create();
        await pin.SetPinAsync("1234");

        for (var i = 0; i < PinService.MaxAttempts - 1; i++)
            await pin.VerifyAsync("0000");
        await pin.VerifyAsync("1234");

        // Знову є повний запас спроб.
        for (var i = 0; i < PinService.MaxAttempts - 1; i++)
            Assert.Equal(PinStatus.Wrong, (await pin.VerifyAsync("0000")).Status);
    }

    [Fact]
    public async Task Вимкнення_видаляє_PIN()
    {
        var pin = Create();
        await pin.SetPinAsync("1234");

        await pin.DisableAsync();

        Assert.False(await pin.IsEnabledAsync());
        Assert.Empty(_store.Data);
    }

    [Fact]
    public void Хешер_відхиляє_пошкоджений_запис()
    {
        Assert.False(PinHasher.Verify("1234", "сміття"));
        Assert.False(PinHasher.Verify("1234", "100000.!!!.???"));
        Assert.False(PinHasher.Verify("1234", "0.AAAA.AAAA"));
    }
}
