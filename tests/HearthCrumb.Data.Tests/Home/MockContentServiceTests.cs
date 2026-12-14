using System.Collections.Immutable;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Tests.Home;

/// <summary>
/// US-HOME-01 content from the mock back-office (task T010), plus the seeded Home the integrator should see: the featured
/// tiles for Elm Street and chain-wide, computed from the same services and rules HomeModel uses. HOME-FR-001..003, HOME-FR-011.
/// </summary>
public class MockContentServiceTests
{
    private static readonly TimeSpan Pst = TimeSpan.FromHours(-8);
    private static readonly DateTimeOffset SceneNow = new(2026, 12, 7, 9, 30, 0, Pst);

    private ServiceProvider _sp = null!;
    private MockControl _control = null!;
    private IOfflineCache _cache = null!;
    private IContentService _content = null!;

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
        _cache = _sp.GetRequiredService<IOfflineCache>();
        _content = _sp.GetRequiredService<IContentService>();
        _control.SetNow(SceneNow);
    }

    [TearDown]
    public void TearDown() => _sp.Dispose();

    [Test]
    public async Task US_HOME_01_S3_NoStoreReturnsChainWidePlacementsOnly()
    {
        var result = await _content.GetFeaturedPlacementsAsync(null, CancellationToken.None);
        result.Value.Should().NotBeEmpty().And.OnlyContain(p => p.StoreId == null);
        result.Value.Should().HaveCount(10);
        result.IsFromCache.Should().BeFalse();
    }

    [Test]
    public async Task US_HOME_01_S1_StoreReturnsStoreSpecificPlusChainWide()
    {
        var result = await _content.GetFeaturedPlacementsAsync("elm-street", CancellationToken.None);
        result.Value.Should().Contain(p => p.StoreId == "elm-street").And.Contain(p => p.StoreId == null);
        result.Value.Should().NotContain(p => p.StoreId != null && p.StoreId != "elm-street");

        var pike = await _content.GetFeaturedPlacementsAsync("pike-place", CancellationToken.None);
        pike.Value.Should().OnlyContain(p => p.StoreId == null);
    }

    [Test]
    public async Task OnlineFetchWritesTheCache()
    {
        await _content.GetFeaturedPlacementsAsync("elm-street", CancellationToken.None);
        var cached = await _cache.GetAsync<IImmutableList<FeaturedPlacement>>(MockContentService.FeaturedKey("elm-street"));
        cached.Should().NotBeNull();
        cached!.Value.Should().NotBeEmpty();
    }

    [Test]
    public async Task OfflineReturnsTheCachedCopyMarkedFromCache()
    {
        var online = await _content.GetFeaturedPlacementsAsync("elm-street", CancellationToken.None);
        _control.SetOffline(true);

        var offline = await _content.GetFeaturedPlacementsAsync("elm-street", CancellationToken.None);

        offline.IsFromCache.Should().BeTrue();
        offline.Value.Select(p => p.Id).Should().Equal(online.Value.Select(p => p.Id));
    }

    [Test]
    public async Task OfflineWithNoCacheThrows()
    {
        _control.SetOffline(true);
        await _content.Invoking(c => c.GetFeaturedPlacementsAsync("elm-street", CancellationToken.None).AsTask())
            .Should().ThrowAsync<MockFailureException>();
    }

    [Test]
    public async Task FailNextRequestFailsOnceThenRecovers()
    {
        _control.FailNextRequest("HOME");
        await _content.Invoking(c => c.GetFeaturedPlacementsAsync(null, CancellationToken.None).AsTask())
            .Should().ThrowAsync<MockFailureException>();
        (await _content.GetFeaturedPlacementsAsync(null, CancellationToken.None)).Value.Should().NotBeEmpty();
    }

    [Test]
    public async Task AnnouncementsAreActiveAndNewestFirst()
    {
        var result = await _content.GetAnnouncementsAsync("elm-street", CancellationToken.None);
        result.Value.Select(a => a.Id).Should().Equal("gingerbread-launch", "winter-menu", "holiday-hours", "oat-milk-week");
    }

    [Test]
    public async Task DismissalsPersistPerDeviceAndPruneEndedAnnouncements()
    {
        await _content.DismissAnnouncementAsync("holiday-hours", CancellationToken.None);
        await _content.DismissAnnouncementAsync("thanksgiving-preorder", CancellationToken.None); // ended 2026-11-28
        (await _content.GetDismissedAnnouncementIdsAsync(CancellationToken.None)).Should().BeEquivalentTo(["holiday-hours"]);
    }

    [Test]
    public void SeedPlacementsReferenceSeededMenuItemsAndStores()
    {
        var seed = SeedLoader.Load<ContentSeed>("content.json");
        var menu = SeedLoader.Load<StoreMenu>("menu.json");
        var itemIds = menu.MenuItems.Select(i => i.Id).ToHashSet();
        seed.FeaturedPlacements.Should().OnlyContain(p => itemIds.Contains(p.MenuItemId) && FeaturedRules.IsValid(p));
        seed.FeaturedPlacements.Where(p => p.StoreId != null).Select(p => p.StoreId).Distinct().Should().Equal("elm-street");
        seed.Announcements.Where(a => a.Link?.Type == AnnouncementLinkType.MenuItem).Should().OnlyContain(a => itemIds.Contains(a.Link!.Target));
    }

    // ---- The seeded Home (what the integrator sees with the home-us01-* scenarios) ----

    private async Task<IImmutableList<HomeFeaturedItem>> ElmStreetTilesAsync()
    {
        var menu = await _sp.GetRequiredService<IMenuService>().GetMenuAsync("elm-street", CancellationToken.None);
        var rows = (await _sp.GetRequiredService<IAvailabilityService>().GetAvailabilityAsync("elm-street", CancellationToken.None))
            .ToDictionary(a => a.MenuItemId);
        var placements = await _content.GetFeaturedPlacementsAsync("elm-street", CancellationToken.None);
        return FeaturedRules.SelectForStore(placements.Value, menu.MenuItems, rows, "elm-street", SceneNow);
    }

    [Test]
    public async Task US_HOME_01_S1_SeededElmStreetShowsEightTilesWithPriceAndAvailability()
    {
        var tiles = await ElmStreetTilesAsync();

        tiles.Select(t => t.MenuItemId).Should().Equal(
            "gingerbread-cookie", "almond-croissant", "sourdough-loaf", "cinnamon-roll",
            "latte", "flourless-chocolate-cake", "vegan-gf-brownie", "snickerdoodle");
        tiles.Should().OnlyContain(t => t.Price != null && t.Availability != null);
        tiles.Single(t => t.MenuItemId == "cinnamon-roll").Availability.Should().Be(Availability.LowStock);
        var sourdough = tiles.Single(t => t.MenuItemId == "sourdough-loaf");
        sourdough.Availability.Should().Be(Availability.AvailableFrom);
        sourdough.AvailableFrom.Should().Be(new DateTimeOffset(2026, 12, 7, 11, 0, 0, Pst));
        tiles.Single(t => t.MenuItemId == "latte").IsFromPrice.Should().BeTrue();
    }

    [Test]
    public async Task US_HOME_01_S2_SeededSoldOutButterCroissantIsHidden_AndSourdoughSellOutBackfills()
    {
        (await ElmStreetTilesAsync()).Should().NotContain(t => t.MenuItemId == "butter-croissant");

        _control.SetAvailability("elm-street", "sourdough-loaf", Availability.SoldOut);
        var tiles = await ElmStreetTilesAsync();

        tiles.Should().HaveCount(8);
        tiles.Should().NotContain(t => t.MenuItemId == "sourdough-loaf");
        tiles.Last().MenuItemId.Should().Be("pain-au-chocolat");
    }

    [Test]
    public async Task US_HOME_01_S3_SeededChainWideShowsEightTilesWithoutPrice()
    {
        var menu = await _sp.GetRequiredService<IMenuService>().GetMenuAsync(null, CancellationToken.None);
        var placements = await _content.GetFeaturedPlacementsAsync(null, CancellationToken.None);

        var tiles = FeaturedRules.SelectChainWide(placements.Value, menu.MenuItems, SceneNow);

        tiles.Select(t => t.MenuItemId).Should().Equal(
            "almond-croissant", "cinnamon-roll", "sourdough-loaf", "butter-croissant",
            "latte", "flourless-chocolate-cake", "vegan-gf-brownie", "snickerdoodle");
        tiles.Should().OnlyContain(t => t.Price == null && t.Availability == null);
    }

    [Test]
    public async Task US_HOME_01_Edge_AllFeaturedSoldOutLeavesNoTiles()
    {
        foreach (var id in SeedLoader.Load<ContentSeed>("content.json").FeaturedPlacements.Select(p => p.MenuItemId).Distinct())
            _control.SetAvailability("elm-street", id, Availability.SoldOut);
        (await ElmStreetTilesAsync()).Should().BeEmpty();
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
