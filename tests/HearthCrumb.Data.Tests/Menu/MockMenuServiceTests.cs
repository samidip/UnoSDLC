using System.Collections.Immutable;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Tests.Menu;

/// <summary>US-MENU-01 / US-MENU-02: the mock menu and availability services (tasks T025, T035, T012).</summary>
public class MockMenuServiceTests
{
    private static readonly TimeSpan Pst = TimeSpan.FromHours(-8);
    private ServiceProvider _sp = null!;
    private MockControl _control = null!;
    private IMenuService _menu = null!;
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
        _menu = _sp.GetRequiredService<IMenuService>();
        _availability = _sp.GetRequiredService<IAvailabilityService>();
    }

    [TearDown]
    public void TearDown() => _sp.Dispose();

    [Test]
    public void Seed_PassesCatalogValidation()
    {
        MenuCatalogRules.Validate(SeedLoader.Load<StoreMenu>("menu.json")).Should().BeEmpty();
    }

    [Test]
    public async Task US_MENU_01_S1_ElmStreetMenu_ShowsCategoriesInBakeryOrder_WithoutNotOfferedItems()
    {
        _control.SetNow(new DateTimeOffset(2026, 12, 7, 9, 30, 0, Pst));
        var menu = await _menu.GetMenuAsync("elm-street", default);
        var availability = (await _availability.GetAvailabilityAsync("elm-street", default)).ToDictionary(a => a.MenuItemId);

        var categories = MenuCatalogRules.VisibleCategories(menu, availability, new DateOnly(2026, 12, 7));
        categories.Select(c => c.Id).Should().Equal("breads", "pastries", "cakes-tarts", "cookies-bars", "savory", "drinks", "seasonal");
        MenuCatalogRules.ItemsInCategory(menu, "cookies-bars", availability).Select(i => i.Id).Should().NotContain("pistachio-macaron");
    }

    [Test]
    public async Task US_MENU_01_S2_CardPrices_MatchTheSharedScenario()
    {
        var menu = await _menu.GetMenuAsync("elm-street", default);
        decimal Price(string id) => PricingRules.FromPrice(menu.MenuItems.Single(i => i.Id == id)).Price.Amount;

        Price("almond-croissant").Should().Be(4.75m);
        Price("sourdough-loaf").Should().Be(9.00m);
        PricingRules.FromPrice(menu.MenuItems.Single(i => i.Id == "latte")).Should().Be((Money.Usd(4.25m), true));
    }

    [Test]
    public async Task US_MENU_01_S4_WithoutStore_ReturnsTheCatalog()
    {
        var catalog = await _menu.GetMenuAsync(null, default);
        catalog.StoreId.Should().BeNull();
        catalog.MenuItems.Should().HaveCount(61);
    }

    [Test]
    public async Task StorePrices_DifferAtPikePlace_ForDrinksOnly()
    {
        var elm = await _menu.GetMenuAsync("elm-street", default);
        var pike = await _menu.GetMenuAsync("pike-place", default);

        pike.MenuItems.Single(i => i.Id == "latte").BasePrice.Should().Be(Money.Usd(4.50m));
        elm.MenuItems.Single(i => i.Id == "latte").BasePrice.Should().Be(Money.Usd(4.25m));
        pike.MenuItems.Single(i => i.Id == "almond-croissant").BasePrice.Should().Be(Money.Usd(4.75m));
    }

    [Test]
    public async Task Offline_ReturnsTheCachedMenu_OrFailsWithoutOne()
    {
        _control.SetOffline(true);
        await _menu.Invoking(m => m.GetMenuAsync("elm-street", default).AsTask()).Should().ThrowAsync<MockFailureException>();

        _control.SetOffline(false);
        await _menu.GetMenuAsync("elm-street", default);
        _control.SetOffline(true);
        (await _menu.GetMenuAsync("elm-street", default)).MenuItems.Should().HaveCount(61);
    }

    [Test]
    public async Task FailNextRequest_SurfacesAsAnError()
    {
        _control.FailNextRequest("MENU");
        await _menu.Invoking(m => m.GetMenuAsync("elm-street", default).AsTask()).Should().ThrowAsync<MockFailureException>();
    }

    [Test]
    public async Task US_MENU_02_S1_GetMenuItem_ReturnsTheFullItem()
    {
        var latte = await _menu.GetMenuItemAsync("latte", "elm-street", default);
        latte!.Allergens.Should().BeEquivalentTo([Allergen.Milk]);
        latte.MayContain.Should().BeEquivalentTo([Allergen.TreeNuts]);
        latte.Ingredients.Should().NotBeEmpty();
        latte.CaloriesPerServing.Should().BePositive();
    }

    [Test]
    public async Task US_MENU_02_S3_SparklingWater_DeclaresNoAllergens()
    {
        var water = await _menu.GetMenuItemAsync("sparkling-water", "elm-street", default);
        water!.Allergens.Should().BeEmpty();
        water.MayContain.Should().BeEmpty();
    }

    [Test]
    public async Task US_MENU_02_Edge_RemovedItem_ReturnsNull()
    {
        _control.RemoveMenuItem("latte");
        (await _menu.GetMenuItemAsync("latte", "elm-street", default)).Should().BeNull();

        await _control.ResetDeviceStateAsync();
        (await _menu.GetMenuItemAsync("latte", "elm-street", default)).Should().NotBeNull();
    }

    [Test]
    public async Task Availability_MovesSourdoughToTheMockClocksDate_AndMissingRowsMeanAvailable()
    {
        _control.SetNow(new DateTimeOffset(2027, 3, 15, 8, 0, 0, Pst));
        var rows = (await _availability.GetAvailabilityAsync("elm-street", default)).ToDictionary(a => a.MenuItemId);

        rows["sourdough-loaf"].AvailableFrom.Should().Be(new DateTimeOffset(2027, 3, 15, 11, 0, 0, Pst));
        rows["butter-croissant"].Status.Should().Be(Availability.SoldOut);
        rows["cinnamon-roll"].Status.Should().Be(Availability.LowStock);
        rows.Should().NotContainKey("almond-croissant");
        AvailabilityRules.Effective(rows.GetValueOrDefault("almond-croissant"), _control.NowOverride!.Value).Should().Be(Availability.Available);
        (await _availability.GetAvailabilityAsync("pike-place", default)).Should().BeEmpty();
    }

    [Test]
    public async Task SetAvailability_OverridesTheSeed_AndReset_Restores()
    {
        _control.SetNow(new DateTimeOffset(2026, 12, 7, 9, 30, 0, Pst));
        _control.SetAvailability("elm-street", "almond-croissant", Availability.AvailableFrom, new TimeOnly(14, 0));
        _control.SetAvailability("elm-street", "butter-croissant", Availability.Available);

        var rows = (await _availability.GetAvailabilityAsync("elm-street", default)).ToDictionary(a => a.MenuItemId);
        rows["almond-croissant"].AvailableFrom.Should().Be(new DateTimeOffset(2026, 12, 7, 14, 0, 0, Pst));
        rows["butter-croissant"].Status.Should().Be(Availability.Available);

        await _control.ResetDeviceStateAsync();
        rows = (await _availability.GetAvailabilityAsync("elm-street", default)).ToDictionary(a => a.MenuItemId);
        rows.Should().NotContainKey("almond-croissant");
        rows["butter-croissant"].Status.Should().Be(Availability.SoldOut);
    }

    [Test]
    public async Task ObserveAvailability_EmitsAgain_WhenTheMockChanges()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var e = _availability.ObserveAvailability("elm-street", cts.Token).GetAsyncEnumerator(cts.Token);

        (await e.MoveNextAsync()).Should().BeTrue();
        e.Current.Should().Contain(a => a.MenuItemId == "butter-croissant" && a.Status == Availability.SoldOut);

        _control.SetAvailability("elm-street", "butter-croissant", Availability.Available);
        (await e.MoveNextAsync()).Should().BeTrue();
        e.Current.Should().Contain(a => a.MenuItemId == "butter-croissant" && a.Status == Availability.Available);
    }

    [Test]
    public async Task Scenario_MenuUs04Availability_SetsMorningAndTheTwoStates()
    {
        await _control.ApplyScenarioAsync("menu-us04-availability");
        _control.NowOverride!.Value.TimeOfDay.Should().Be(new TimeSpan(9, 30, 0));

        var rows = (await _availability.GetAvailabilityAsync("elm-street", default)).ToDictionary(a => a.MenuItemId);
        rows["butter-croissant"].Status.Should().Be(Availability.SoldOut);
        AvailabilityRules.EvaluateAdd(rows["sourdough-loaf"], null, _control.NowOverride.Value).Should().BeOfType<AddDecision.RequiresScheduledPickup>();
    }

    private sealed class InMemoryCache : IOfflineCache
    {
        private readonly Dictionary<string, object?> _items = [];

        public ValueTask<Cached<T>?> GetAsync<T>(string key, CancellationToken ct = default) =>
            ValueTask.FromResult(_items.TryGetValue(key, out var v) ? new Cached<T>((T)v!, DateTimeOffset.Now) : null);

        public ValueTask SetAsync<T>(string key, T value, CancellationToken ct = default) { _items[key] = value; return ValueTask.CompletedTask; }

        public ValueTask RemoveAsync(string key, CancellationToken ct = default) { _items.Remove(key); return ValueTask.CompletedTask; }

        public ValueTask ClearAsync(CancellationToken ct = default) { _items.Clear(); return ValueTask.CompletedTask; }
    }
}
