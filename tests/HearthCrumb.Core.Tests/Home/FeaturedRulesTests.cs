using System.Collections.Immutable;
using HearthCrumb.Core.Tests.Menu;
using HearthCrumb.Models;
using HearthCrumb.Rules;

namespace HearthCrumb.Core.Tests.Home;

/// <summary>US-HOME-01 featured selection (task T018). HOME-FR-001, HOME-FR-002, HOME-FR-003.</summary>
public class FeaturedRulesTests
{
    private const string Elm = "elm-street";
    private static readonly DateTimeOffset Now = MenuTestData.Now;

    private static FeaturedPlacement P(string item, int priority, string? store = null, int startedDaysAgo = 7, int endsInDays = 7, string? id = null) =>
        new(id ?? $"fp-{item}-{store ?? "chain"}", item, store, priority, Now.AddDays(-startedDaysAgo), Now.AddDays(endsInDays));

    private static MenuItem I(string id, decimal price = 4m) => MenuTestData.Item(id, "pastries", price);

    private static StoreAvailability A(string item, Availability status, DateTimeOffset? from = null) =>
        new(item, Elm, status, from, Now);

    private static Dictionary<string, StoreAvailability> Rows(params StoreAvailability[] rows) =>
        rows.ToDictionary(r => r.MenuItemId, StringComparer.Ordinal);

    private static readonly MenuItem[] TwelveItems = Enumerable.Range(1, 12).Select(i => I($"item-{i:00}", i)).ToArray();

    [Test]
    public void US_HOME_01_S1_ShowsAtMostEightFeaturedItems()
    {
        var placements = TwelveItems.Select((it, i) => P(it.Id, i + 1));
        var tiles = FeaturedRules.SelectForStore(placements, TwelveItems, null, Elm, Now);
        tiles.Should().HaveCount(FeaturedRules.MaxItems);
        tiles.Select(t => t.MenuItemId).Should().Equal(TwelveItems.Take(8).Select(i => i.Id));
        tiles.Select(t => t.Position).Should().Equal(Enumerable.Range(0, 8));
    }

    [Test]
    public void US_HOME_01_S1_EachTileHasNamePriceAndAvailability()
    {
        var items = new[] { I("cinnamon-roll", 4.25m) with { Name = "Cinnamon roll", PhotoUrls = ImmutableList.Create("https://img.example/cr.jpg") } };
        var tile = FeaturedRules.SelectForStore([P("cinnamon-roll", 1)], items, Rows(A("cinnamon-roll", Availability.LowStock)), Elm, Now).Single();

        tile.Name.Should().Be("Cinnamon roll");
        tile.ImageUrl.Should().Be(new Uri("https://img.example/cr.jpg"));
        tile.Price.Should().Be(Money.Usd(4.25m));
        tile.Availability.Should().Be(Availability.LowStock);
        tile.IsChainWide.Should().BeFalse();
    }

    [Test]
    public void US_HOME_01_S1_MissingAvailabilityRowMeansAvailable()
    {
        var tile = FeaturedRules.SelectForStore([P("a", 1)], [I("a")], Rows(), Elm, Now).Single();
        tile.Availability.Should().Be(Availability.Available);
    }

    [Test]
    public void US_HOME_01_S1_AvailableFromLaterTodayIsShownWithItsTime()
    {
        var at = Now.AddHours(2);
        var tile = FeaturedRules.SelectForStore([P("sourdough-loaf", 1)], [I("sourdough-loaf")], Rows(A("sourdough-loaf", Availability.AvailableFrom, at)), Elm, Now).Single();
        tile.Availability.Should().Be(Availability.AvailableFrom);
        tile.AvailableFrom.Should().Be(at);
    }

    [Test]
    public void US_HOME_01_S1_FromPriceForItemsWithPricedOptions()
    {
        var latte = MenuTestData.Item("latte", "drinks", 4.25m, groups: MenuTestData.LatteGroups);
        var tile = FeaturedRules.SelectForStore([P("latte", 1)], [latte], null, Elm, Now).Single();
        tile.Price.Should().Be(Money.Usd(4.25m));
        tile.IsFromPrice.Should().BeTrue();
    }

    [Test]
    public void US_HOME_01_S1_OrderedByPriorityThenNewestStart()
    {
        var placements = new[] { P("c", 3), P("a", 1), P("b", 2, startedDaysAgo: 5), P("d", 2, startedDaysAgo: 1) };
        FeaturedRules.SelectForStore(placements, [I("a"), I("b"), I("c"), I("d")], null, Elm, Now)
            .Select(t => t.MenuItemId).Should().Equal("a", "d", "b", "c");
    }

    [Test]
    public void US_HOME_01_S1_StoreSpecificPlacementComesFirstAtEqualPriority()
    {
        var placements = new[] { P("chain-item", 1), P("store-item", 1, Elm) };
        FeaturedRules.SelectForStore(placements, [I("chain-item"), I("store-item")], null, Elm, Now)
            .Select(t => t.MenuItemId).Should().Equal("store-item", "chain-item");
    }

    [Test]
    public void US_HOME_01_S1_OtherStoresPlacementsAreIgnored()
    {
        var placements = new[] { P("a", 1, "pike-place"), P("b", 2) };
        FeaturedRules.SelectForStore(placements, [I("a"), I("b")], null, Elm, Now).Select(t => t.MenuItemId).Should().Equal("b");
    }

    [Test]
    public void US_HOME_01_S1_DedupesByMenuItemKeepingTheBestPlacement()
    {
        var placements = new[] { P("a", 5), P("a", 2, Elm), P("b", 3) };
        var tiles = FeaturedRules.SelectForStore(placements, [I("a"), I("b")], null, Elm, Now);
        tiles.Select(t => t.MenuItemId).Should().Equal("a", "b");
    }

    [Test]
    public void US_HOME_01_S1_WindowStartsInclusiveEndsExclusive()
    {
        var startsNow = new FeaturedPlacement("starts", "a", null, 1, Now, Now.AddDays(1));
        var endsNow = new FeaturedPlacement("ends", "b", null, 1, Now.AddDays(-1), Now);
        var future = new FeaturedPlacement("future", "c", null, 1, Now.AddMinutes(1), Now.AddDays(1));
        FeaturedRules.SelectForStore([startsNow, endsNow, future], [I("a"), I("b"), I("c")], null, Elm, Now)
            .Select(t => t.MenuItemId).Should().Equal("a");
    }

    [Test]
    public void US_HOME_01_S1_InvalidPlacementIsDroppedNotThrown()
    {
        var invalid = new FeaturedPlacement("bad", "a", null, 1, Now.AddDays(1), Now.AddDays(-1));
        var act = () => FeaturedRules.SelectForStore([invalid, P("b", 2)], [I("a"), I("b")], null, Elm, Now);
        act.Should().NotThrow().Which.Select(t => t.MenuItemId).Should().Equal("b");
        FeaturedRules.IsValid(invalid).Should().BeFalse();
    }

    [Test]
    public void US_HOME_01_S1_ItemsMissingFromTheStoreMenuAreDropped()
    {
        FeaturedRules.SelectForStore([P("gone", 1), P("a", 2)], [I("a")], null, Elm, Now).Select(t => t.MenuItemId).Should().Equal("a");
    }

    [Test]
    public void US_HOME_01_S2_SoldOutAndNotOfferedAreHiddenAndBackfilled()
    {
        var placements = TwelveItems.Select((it, i) => P(it.Id, i + 1));
        var rows = Rows(A("item-02", Availability.SoldOut), A("item-05", Availability.NotOffered));

        var tiles = FeaturedRules.SelectForStore(placements, TwelveItems, rows, Elm, Now);

        tiles.Should().HaveCount(8);
        tiles.Select(t => t.MenuItemId).Should().NotContain(["item-02", "item-05"]);
        tiles.Select(t => t.MenuItemId).Should().Contain(["item-09", "item-10"]);
        tiles.Should().OnlyContain(t => t.Availability != Availability.SoldOut && t.Availability != Availability.NotOffered);
    }

    [Test]
    public void US_HOME_01_S2_AvailableFromThatHasPassedIsAvailable()
    {
        var tile = FeaturedRules.SelectForStore([P("a", 1)], [I("a")], Rows(A("a", Availability.AvailableFrom, Now.AddHours(-1))), Elm, Now).Single();
        tile.Availability.Should().Be(Availability.Available);
        tile.AvailableFrom.Should().BeNull();
    }

    [Test]
    public void US_HOME_01_S3_ChainWideHasNoPriceOrAvailabilityAndIgnoresStorePlacements()
    {
        var placements = new[] { P("store-item", 1, Elm), P("a", 2), P("b", 3) };
        var tiles = FeaturedRules.SelectChainWide(placements, [I("store-item"), I("a"), I("b")], Now);

        tiles.Select(t => t.MenuItemId).Should().Equal("a", "b");
        tiles.Should().OnlyContain(t => t.Price == null && t.Availability == null && t.AvailableFrom == null && t.IsChainWide);
    }

    [Test]
    public void US_HOME_01_S3_ChainWideIsLimitedToEight()
    {
        var placements = TwelveItems.Select((it, i) => P(it.Id, i + 1));
        FeaturedRules.SelectChainWide(placements, TwelveItems, Now).Should().HaveCount(8);
    }

    [Test]
    public void US_HOME_01_Edge_NothingQualifiesGivesAnEmptyList()
    {
        FeaturedRules.SelectForStore([P("a", 1)], [I("a")], Rows(A("a", Availability.SoldOut)), Elm, Now).Should().BeEmpty();
        FeaturedRules.SelectForStore([], [I("a")], null, Elm, Now).Should().BeEmpty();
        FeaturedRules.SelectChainWide([P("a", 1, Elm)], [I("a")], Now).Should().BeEmpty();
    }

    [Test]
    public void US_HOME_01_Edge_TopCategoriesAreTheFirstFourVisibleInBakeryOrder()
    {
        var menu = MenuTestData.BuildMenu(
            MenuTestData.Item("b1", "breads", 5), MenuTestData.Item("p1", "pastries", 4), MenuTestData.Item("d1", "drinks", 3),
            MenuTestData.Item("s1", "savory", 6), MenuTestData.Item("x1", "seasonal", 3));

        FeaturedRules.TopCategories(menu, null, MenuTestData.Today).Select(c => c.Id)
            .Should().Equal("breads", "pastries", "savory", "drinks");
    }

    [Test]
    public void TileKeyChangesWithAvailability()
    {
        var available = FeaturedRules.SelectForStore([P("a", 1)], [I("a")], null, Elm, Now).Single();
        var low = FeaturedRules.SelectForStore([P("a", 1)], [I("a")], Rows(A("a", Availability.LowStock)), Elm, Now).Single();
        low.TileKey.Should().NotBe(available.TileKey);
    }
}
