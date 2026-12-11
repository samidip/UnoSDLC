using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock;
using HearthCrumb.Models;
using HearthCrumb.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Tests.Menu;

/// <summary>US-MENU-04 live availability from the mock service (task T056). MENU-FR-010.</summary>
public class MockAvailabilityServiceTests
{
    private ServiceProvider _sp = null!;
    private MockControl _control = null!;
    private IAvailabilityService _availability = null!;

    [SetUp]
    public void SetUp()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["DataMode"] = "Mock" }).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IOfflineCache, InMemoryCache>();
        services.AddHearthCrumbData(config);
        _sp = services.BuildServiceProvider();
        _control = _sp.GetRequiredService<MockControl>();
        _availability = _sp.GetRequiredService<IAvailabilityService>();
    }

    [TearDown]
    public void TearDown() => _sp.Dispose();

    [Test]
    public async Task US_MENU_04_S5_Observe_EmitsInitialList_ThenWithinOneSecondOfAChange()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var e = _availability.ObserveAvailability("elm-street", cts.Token).GetAsyncEnumerator(cts.Token);

        (await e.MoveNextAsync()).Should().BeTrue();
        e.Current.Single(a => a.MenuItemId == "cinnamon-roll").Status.Should().Be(Availability.LowStock);

        var next = e.MoveNextAsync().AsTask();
        var started = DateTime.UtcNow;
        _control.SetAvailability("elm-street", "cinnamon-roll", Availability.SoldOut);
        (await next).Should().BeTrue();
        (DateTime.UtcNow - started).Should().BeLessThan(TimeSpan.FromSeconds(1));
        e.Current.Single(a => a.MenuItemId == "cinnamon-roll").Status.Should().Be(Availability.SoldOut);
    }

    [Test]
    public async Task Observe_StopsOnCancellation()
    {
        using var cts = new CancellationTokenSource();
        var e = _availability.ObserveAvailability("elm-street", cts.Token).GetAsyncEnumerator(cts.Token);
        (await e.MoveNextAsync()).Should().BeTrue();
        var next = e.MoveNextAsync().AsTask();
        cts.Cancel();
        var finished = await Task.WhenAny(next, Task.Delay(TimeSpan.FromSeconds(2)));
        finished.Should().BeSameAs(next);
        (next.IsCanceled || next.IsFaulted || next.Result == false).Should().BeTrue();
        await e.DisposeAsync();
    }

    [Test]
    public async Task US_MENU_04_Scenario_SellOutLive_ClearsOverridesAndListsTheScenario()
    {
        _control.SetAvailability("elm-street", "latte", Availability.SoldOut);
        await _control.ApplyScenarioAsync("menu-us04-sellout-live");
        var rows = (await _availability.GetAvailabilityAsync("elm-street", default)).ToDictionary(a => a.MenuItemId);
        rows.ContainsKey("latte").Should().BeFalse("the scenario starts from the seed");
        rows["cinnamon-roll"].Status.Should().Be(Availability.LowStock, "the sell-out happens 15 s later");
    }

    [Test]
    public async Task US_MENU_04_S2_SoldOutButterCroissant_SuggestsPainAuChocolatAtElmStreet()
    {
        await _control.ApplyScenarioAsync("menu-us04-availability");
        var menu = await _sp.GetRequiredService<IMenuService>().GetMenuAsync("elm-street", default);
        var rows = (await _availability.GetAvailabilityAsync("elm-street", default)).ToDictionary(a => a.MenuItemId);
        var croissant = menu.MenuItems.Single(i => i.Id == "butter-croissant");

        var alternative = HearthCrumb.Rules.AvailabilityRules.SuggestAlternative(croissant, menu, rows);
        alternative!.Id.Should().Be("pain-au-chocolat");
    }

    private sealed class InMemoryCache : IOfflineCache
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, object?> _items = [];

        public ValueTask<Cached<T>?> GetAsync<T>(string key, CancellationToken ct = default) =>
            ValueTask.FromResult(_items.TryGetValue(key, out var v) ? new Cached<T>((T)v!, DateTimeOffset.Now) : null);

        public ValueTask SetAsync<T>(string key, T value, CancellationToken ct = default) { _items[key] = value; return ValueTask.CompletedTask; }

        public ValueTask RemoveAsync(string key, CancellationToken ct = default) { _items.TryRemove(key, out _); return ValueTask.CompletedTask; }

        public ValueTask ClearAsync(CancellationToken ct = default) { _items.Clear(); return ValueTask.CompletedTask; }
    }
}
