namespace HearthCrumb.Abstractions;

/// <summary>A cached value and when it was stored, so screens can show "last updated" (NFR-REL-01).</summary>
public sealed record Cached<T>(T Value, DateTimeOffset LastUpdated);

/// <summary>
/// Durable JSON cache (F010, F042). Entries are never evicted automatically; removal is explicit.
/// Safe for device state: the Pickup Store, the Guest Cart and its outbox, dismissed Announcements.
/// </summary>
public interface IOfflineCache
{
    ValueTask<Cached<T>?> GetAsync<T>(string key, CancellationToken ct = default);

    ValueTask SetAsync<T>(string key, T value, CancellationToken ct = default);

    ValueTask RemoveAsync(string key, CancellationToken ct = default);

    /// <summary>Removes every entry. Used only by an explicit reset (DevPanel, sign-out data wipe).</summary>
    ValueTask ClearAsync(CancellationToken ct = default);
}
