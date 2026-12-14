using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using HearthCrumb.Abstractions;
using Windows.Storage;

namespace HearthCrumb.Infrastructure.Cache;

/// <summary>
/// F029 / F042: JSON files under the app's local folder (IndexedDB-backed on WebAssembly). Entries are never evicted
/// automatically. Each entry stores the value with the time it was written, so reads return <see cref="Cached{T}"/>.
/// </summary>
[UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Cached values are Core records (src/HearthCrumb/Core); LinkerConfig.xml keeps the HearthCrumb assembly untrimmed.")]
[UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Reflection-based JSON on purpose for the generic cache; no NativeAOT target uses it.")]
public sealed class OfflineCache(IClock clock, ILogger<OfflineCache> logger) : IOfflineCache
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _gate = new(1, 1);

    private static string Root => Path.Combine(ApplicationData.Current.LocalFolder.Path, "offline-cache");

    public async ValueTask<Cached<T>?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        var path = PathFor(key);
        if (!File.Exists(path)) return null;
        await _gate.WaitAsync(ct);
        try
        {
            await using var stream = File.OpenRead(path);
            var entry = await JsonSerializer.DeserializeAsync<Entry<T>>(stream, Json, ct);
            return entry is null ? null : new Cached<T>(entry.Value, entry.LastUpdated);
        }
        catch (JsonException ex)
        {
            // A corrupt entry is reported and treated as a miss; it is not deleted (no automatic eviction).
            logger.LogWarning(ex, "Offline cache entry {Key} could not be read", key);
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask SetAsync<T>(string key, T value, CancellationToken ct = default)
    {
        Directory.CreateDirectory(Root);
        var path = PathFor(key);
        var temp = path + ".tmp";
        await _gate.WaitAsync(ct);
        try
        {
            await using (var stream = File.Create(temp))
            {
                await JsonSerializer.SerializeAsync(stream, new Entry<T>(value, clock.Now), Json, ct);
            }
            File.Move(temp, path, overwrite: true);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask RemoveAsync(string key, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            File.Delete(PathFor(key));
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask ClearAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true);
        }
        finally
        {
            _gate.Release();
        }
    }

    private static string PathFor(string key)
    {
        var safe = string.Concat(key.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '_'));
        return Path.Combine(Root, safe + ".json");
    }

    private sealed record Entry<T>(T Value, DateTimeOffset LastUpdated);
}
