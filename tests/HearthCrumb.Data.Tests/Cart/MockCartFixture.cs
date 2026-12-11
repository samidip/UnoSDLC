using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Text.Json;
using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock;
using HearthCrumb.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Uno.Extensions.Reactive.Messaging;

namespace HearthCrumb.Data.Tests.Carts;

/// <summary>Mock-mode container for Cart service tests: JSON cache, isolated messenger, mock clock frozen at 8:00 AM Seattle time.</summary>
public abstract class MockCartFixture
{
    protected static readonly DateTimeOffset Now = new(2026, 12, 7, 8, 0, 0, TimeSpan.FromHours(-8));

    protected ServiceProvider Sp = null!;
    protected SharedCache Cache = null!;
    protected MockControl Control = null!;
    protected IMessenger Messenger = null!;
    protected readonly List<object> Messages = [];

    protected MockCartService Service => Sp.GetRequiredService<MockCartService>();

    [SetUp]
    public void SetUpContainer()
    {
        Messages.Clear();
        Cache = new SharedCache();
        Sp = Build(Cache);
        Messenger = Sp.GetRequiredService<IMessenger>();
        Messenger.Register<MockCartFixture, EntityMessage<Models.Cart>>(this, (r, m) => r.Messages.Add(m));
        Control = Sp.GetRequiredService<MockControl>();
        Control.SetNow(Now);
    }

    [TearDown]
    public void TearDownContainer()
    {
        Messenger.UnregisterAll(this);
        Sp.Dispose();
    }

    /// <summary>A second app process on the same device (restart) shares the durable cache.</summary>
    protected static ServiceProvider Build(IOfflineCache cache)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["DataMode"] = "Mock", ["Cart:SyncIntervalSeconds"] = "3600" }).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton(cache);
        services.AddSingleton<IMessenger>(new WeakReferenceMessenger());
        services.AddHearthCrumbData(config);
        return services.BuildServiceProvider();
    }

    protected async Task<Models.Cart> CartAsync() => (await Service.GetCartAsync(CancellationToken.None))!;

    protected static AddToCartRequest Request(string id, string name, int quantity, decimal price) =>
        new(Guid.NewGuid(), "elm-street", id, name, null, ImmutableList<CartLineOption>.Empty, quantity, Money.Usd(price));

    /// <summary>JSON round-trip like the app's OfflineCache.</summary>
    protected sealed class SharedCache : IOfflineCache
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
        private readonly ConcurrentDictionary<string, string> _entries = new();

        public bool Contains(string key) => _entries.ContainsKey(key);

        public ValueTask<Cached<T>?> GetAsync<T>(string key, CancellationToken ct = default) =>
            ValueTask.FromResult(_entries.TryGetValue(key, out var json) ? new Cached<T>(JsonSerializer.Deserialize<T>(json, Json)!, Now) : null);

        public ValueTask SetAsync<T>(string key, T value, CancellationToken ct = default)
        {
            _entries[key] = JsonSerializer.Serialize(value, Json);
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
    }
}
