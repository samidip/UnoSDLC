namespace HearthCrumb.UITests.Home;

/// <summary>
/// US-HOME-01 See what's fresh today at my store (specs/001-home/spec.md, task T019). Scenarios: <c>home-us01-elm-street</c>
/// (Elm Street at 9:30 AM: butter croissant sold out, sourdough from 11:00 AM, cinnamon roll low stock),
/// <c>home-us01-sourdough-sold-out</c>, <c>home-us01-no-store</c>, <c>home-us01-no-featured</c>.
/// </summary>
public class US_HOME_01Tests : HomeUiTestBase
{
    [Test]
    public void US_HOME_01_S1_ShowsUpToEightFeaturedWithPhotoNamePriceAvailability()
    {
        GivenScenario("home-us01-elm-street");
        WaitFor(Tile("gingerbread-cookie"));

        App.Query(q => q.All().Marked(Tile("pain-au-chocolat"))).Should().BeEmpty("only 8 tiles are shown");
        foreach (var id in ElmStreetFeatured)
        {
            IsVisible(Tile(id)).Should().BeTrue(id);
            IsVisible($"{Tile(id)}.Image").Should().BeTrue(id);
            IsVisible($"{Tile(id)}.Name").Should().BeTrue(id);
            IsVisible($"{Tile(id)}.Price").Should().BeTrue(id);
            IsVisible($"{Tile(id)}.Availability").Should().BeTrue(id);
        }
        TextOf($"{Tile("cinnamon-roll")}.Name").Should().Be("Cinnamon roll");
        TextOf($"{Tile("cinnamon-roll")}.Price").Should().Be("$4.25");
        TextOf($"{Tile("cinnamon-roll")}.Availability").Should().Be("Only a few left");
        TextOf($"{Tile("sourdough-loaf")}.Availability").Should().Be("Available from 11:00 AM");
        TextOf($"{Tile("almond-croissant")}.Availability").Should().Be("Available");
    }

    [Test]
    public void US_HOME_01_S2_SoldOutItemIsNotShownAsOrderable()
    {
        GivenScenario("home-us01-elm-street");
        WaitFor(Tile("gingerbread-cookie"));
        App.Query(q => q.All().Marked(Tile("butter-croissant"))).Should().BeEmpty("the seeded sold-out croissant is hidden");

        GivenScenario("home-us01-sourdough-sold-out");
        App.WaitForNoElement(q => q.All().Marked(Tile("sourdough-loaf")), timeout: TimeSpan.FromSeconds(10));
        WaitFor(Tile("pain-au-chocolat"));
        VisibleTileCount(ElmStreetFeatured.Append("pain-au-chocolat")).Should().Be(8, "the grid backfills to 8");
    }

    [Test]
    public void US_HOME_01_S3_NoStoreShowsChainWideWithoutPriceAndChooseStorePrompt()
    {
        GivenScenario("home-us01-no-store");
        WaitFor("Home.ChooseStorePrompt");
        WaitFor(Tile("almond-croissant"));

        foreach (var id in ChainFeatured)
        {
            IsVisible(Tile(id)).Should().BeTrue(id);
            IsVisible($"{Tile(id)}.Price").Should().BeFalse(id);
            IsVisible($"{Tile(id)}.Availability").Should().BeFalse(id);
        }
        IsVisible("Home.StartOrder").Should().BeTrue("it reads Choose a store (US-HOME-02 S3)");
    }

    [Test]
    public void US_HOME_01_S4_SelectingFeaturedOpensItemDetail()
    {
        GivenScenario("home-us01-elm-street");
        Tap(Tile("almond-croissant"));

        WaitFor("ItemDetail.Page");
        TextOf("ItemDetail.Name").Should().Be("Almond croissant");
        App.Back();
        WaitFor("Home.Page");
    }

    [Test]
    public void US_HOME_01_Edge_NoFeaturedShowsTopCategories()
    {
        GivenScenario("home-us01-no-featured");
        WaitFor("Home.TopCategories.Item.breads");

        App.Query(q => q.All().Marked(Tile("almond-croissant"))).Should().BeEmpty();
        IsVisible("Home.TopCategories.Item.pastries").Should().BeTrue();
    }

    [Test]
    public void US_HOME_01_Edge_FeaturedFailureShowsRetryAndRecovers()
    {
        GivenScenario("home-featured-fails");
        WaitFor("Home.Featured.Retry");

        Tap("Home.Featured.Retry");
        WaitFor(Tile("gingerbread-cookie"));
    }
}
