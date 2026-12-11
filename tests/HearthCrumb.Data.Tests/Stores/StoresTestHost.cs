using System.Collections.Concurrent;
using System.Text.Json;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Tests.Stores;

/// <summary>Mock-mode data layer over an in-memory cache that survives "restarts" (a new provider on the same cache).</summary>
internal sealed class StoresTestHost : IDisposable
{
    public static readonly DateTimeOffset SceneNow = new(2026, 12, 18, 14, 35, 0, TimeSpan.FromHours(-8));

    public StoresTestHost(JsonCache? cache = null)
    {
        Cache = cache ?? new JsonCache();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["DataMode"] = "Mock" }).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IOfflineCache>(Cache);
        services.AddHearthCrumbData(config);
        Services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        Control = Services.GetRequiredService<MockControl>();
        Control.SetNow(SceneNow);
    }

    public JsonCache Cache { get; }

    public ServiceProvider Services { get; }

    public MockControl Control { get; }

    public T Get<T>() where T : notnull => Services.GetRequiredService<T>();

    public void Dispose() => Services.Dispose();

    /// <summary>Round-trips values through JSON like the app's OfflineCache, so serialization problems show up here.</summary>
    internal sealed class JsonCache : IOfflineCache
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
        private readonly ConcurrentDictionary<string, (string Json, DateTimeOffset At)> _entries = new();

        public ValueTask<Cached<T>?> GetAsync<T>(string key, CancellationToken ct = default) =>
            ValueTask.FromResult(_entries.TryGetValue(key, out var e)
                ? new Cached<T>(JsonSerializer.Deserialize<T>(e.Json, Json)!, e.At)
                : null);

        public ValueTask SetAsync<T>(string key, T value, CancellationToken ct = default)
        {
            _entries[key] = (JsonSerializer.Serialize(value, Json), DateTimeOffset.Now);
            return ValueTask.CompletedTask;
        }

        public ValueTask RemoveAsync(string key, CancellationToken ct = default)
        {
            _entries.TryRemove(key, out _);
            return ValueTask.CompletedTask;
        }

        public ValueTask ClearAsync(CancellationToken ct = default)
        {
            _entries.Clear();
            return ValueTask.CompletedTask;
        }

        public bool Contains(string key) => _entries.ContainsKey(key);
    }
}
