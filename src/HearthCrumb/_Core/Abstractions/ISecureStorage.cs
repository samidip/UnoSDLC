namespace HearthCrumb.Abstractions;

/// <summary>Credential storage backed by the OS secret store (NFR-SEC-02, F043).</summary>
public interface ISecureStorage
{
    ValueTask<string?> GetAsync(string key, CancellationToken ct = default);

    ValueTask SetAsync(string key, string value, CancellationToken ct = default);

    ValueTask RemoveAsync(string key, CancellationToken ct = default);
}
