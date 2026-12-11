using HearthCrumb.Abstractions;
using HearthCrumb.Data;
using HearthCrumb.Data.Mock;
using HearthCrumb.Data.Mock.Seed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Tests.Mock;

/// <summary>F037 / F039: the mock world is deterministic and fully controllable.</summary>
public class MockControlTests
{
    private ServiceProvider _sp = null!;
    private MockControl _control = null!;
    private InMemoryCache _cache = null!;

    [SetUp]
    public void SetUp()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["DataMode"] = "Mock" }).Build();
        _cache = new InMemoryCache();
        var services = new ServiceCollection();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IOfflineCache>(_cache);
        services.AddSingleton(new MockScenario("evening-closed", "STORE", "Elm Street closed", (c, ct) => { c.SetNow(new DateTimeOffset(2026, 12, 7, 19, 30, 0, TimeSpan.Zero)); return ValueTask.CompletedTask; }));
        services.AddHearthCrumbData(config);
        _sp = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        _control = _sp.GetRequiredService<MockControl>();
    }

    [TearDown]
    public void TearDown() => _sp.Dispose();

    [Test]
    public void MockMode_Replaces_Clock_And_Connectivity()
    {
        _sp.GetRequiredService<IClock>().Should().BeOfType<MockClock>();
        _sp.GetRequiredService<IConnectivity>().Should().BeOfType<MockConnectivity>();
    }

    [Test]
    public void SetNow_Freezes_TheMockClock()
    {
        var frozen = new DateTimeOffset(2026, 12, 7, 7, 45, 0, TimeSpan.FromHours(-8));
        _control.SetNow(frozen);
        _sp.GetRequiredService<IClock>().Now.Should().Be(frozen);

        _control.SetNow(null);
        _sp.GetRequiredService<IClock>().Now.Should().BeCloseTo(DateTimeOffset.Now, TimeSpan.FromSeconds(5));
    }

    [Test]
    public void SetOffline_Raises_ConnectivityChanged_Once()
    {
        var connectivity = _sp.GetRequiredService<IConnectivity>();
        var events = new List<bool>();
        connectivity.Changed += (_, online) => events.Add(online);

        _control.SetOffline(true);
        _control.SetOffline(true);
        _control.SetOffline(false);

        events.Should().Equal(false, true);
    }

    [Test]
    public async Task FailNextRequest_FailsExactlyOnce_InThatArea()
    {
        _control.FailNextRequest("MENU");

        await _control.Invoking(c => c.SimulateRequestAsync("CART").AsTask()).Should().NotThrowAsync();
        await _control.Invoking(c => c.SimulateRequestAsync("MENU").AsTask()).Should().ThrowAsync<MockFailureException>();
        await _control.Invoking(c => c.SimulateRequestAsync("MENU").AsTask()).Should().NotThrowAsync();
    }

    [Test]
    public async Task Offline_FailsEveryRequest()
    {
        _control.SetOffline(true);
        await _control.Invoking(c => c.SimulateRequestAsync("HOME").AsTask()).Should().ThrowAsync<MockFailureException>();
    }

    [Test]
    public async Task ApplyScenario_RunsTheRegisteredScenario()
    {
        _control.Scenarios.Select(s => s.Name).Should().Contain(["default", "evening-closed"]);
        await _control.ApplyScenarioAsync("evening-closed");
        _control.NowOverride!.Value.Hour.Should().Be(19);
    }

    [Test]
    public async Task ResetDeviceState_ClearsCache_AndEveryOverride()
    {
        await _cache.SetAsync("pickup-store", "elm-street");
        _control.SetOffline(true);
        _control.SetLatency(TimeSpan.FromSeconds(3));
        _control.SignInAs("maya");
        _control.SetNow(DateTimeOffset.UnixEpoch);

        await _control.ResetDeviceStateAsync();

        (await _cache.GetAsync<string>("pickup-store")).Should().BeNull();
        _control.IsOffline.Should().BeFalse();
        _control.Latency.Should().Be(TimeSpan.Zero);
        _control.SignedInMemberId.Should().BeNull();
        _control.NowOverride.Should().BeNull();
    }

    [Test]
    public async Task UnknownScenario_Throws()
    {
        await _control.Invoking(c => c.ApplyScenarioAsync("nope").AsTask()).Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public void ApiMode_DoesNotRegister_MockControl()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["DataMode"] = "Api" }).Build();
        using var sp = new ServiceCollection().AddHearthCrumbData(config).BuildServiceProvider();
        sp.GetService<IMockControl>().Should().BeNull();
    }

    private sealed class InMemoryCache : IOfflineCache
    {
        private readonly Dictionary<string, (object? Value, DateTimeOffset At)> _items = [];

        public ValueTask<Cached<T>?> GetAsync<T>(string key, CancellationToken ct = default) =>
            ValueTask.FromResult(_items.TryGetValue(key, out var e) ? new Cached<T>((T)e.Value!, e.At) : null);

        public ValueTask SetAsync<T>(string key, T value, CancellationToken ct = default)
        {
            _items[key] = (value, DateTimeOffset.Now);
            return ValueTask.CompletedTask;
        }

        public ValueTask RemoveAsync(string key, CancellationToken ct = default)
        {
            _items.Remove(key);
            return ValueTask.CompletedTask;
        }

        public ValueTask ClearAsync(CancellationToken ct = default)
        {
            _items.Clear();
            return ValueTask.CompletedTask;
        }
    }
}

public class SeedLoaderTests
{
    [Test]
    public void SharedScenario_IsEmbedded_AndReadable()
    {
        SeedLoader.Available().Should().Contain("scenario.json");
        var scenario = SeedLoader.Load<System.Text.Json.JsonElement>("scenario.json");
        scenario.GetProperty("pickupStoreId").GetString().Should().Be("elm-street");
        scenario.GetProperty("taxRate").GetDecimal().Should().Be(0.1025m);
    }
}
