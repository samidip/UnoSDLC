using HearthCrumb.Abstractions;
using Uno.Extensions.Storage.KeyValueStorage;

namespace HearthCrumb.Infrastructure.Authentication;

/// <summary>
/// F043: credential storage. On iOS (Keychain) and Android (Keystore) Uno's IKeyValueStorage is already secure.
/// NFR-SEC-02 gap, tracked for 006: Desktop needs the OS secret store (DPAPI / Keychain / libsecret) and
/// WebAssembly keeps tokens in memory only. Until 006 lands, no credentials exist (mock sign-in has no secrets).
/// </summary>
public sealed class SecureStorage(IKeyValueStorage storage) : ISecureStorage
{
    public async ValueTask<string?> GetAsync(string key, CancellationToken ct = default) =>
        await storage.GetAsync<string>(key, ct);

    public ValueTask SetAsync(string key, string value, CancellationToken ct = default) =>
        storage.SetAsync(key, value, ct);

    public ValueTask RemoveAsync(string key, CancellationToken ct = default) =>
        storage.ClearAsync(key, ct);
}
