namespace HearthCrumb.UITests.Menu;

/// <summary>US-MENU-01 Browse the menu by category (specs/002-menu/spec.md). Scenario <c>menu-baseline</c>, Pickup Store Elm Street.</summary>
public class US_MENU_01Tests : MenuTestBase
{
    private static readonly string[] BakeryOrder = ["breads", "pastries", "cakes-tarts", "cookies-bars", "savory", "drinks", "seasonal"];

    [Test]
    public void US_MENU_01_S1_CategoriesInOrderFirstSelected()
    {
        ApplyScenario("menu-baseline");
        OpenMenu();

        var tops = BakeryOrder.Select(id =>
            App.Query(q => q.All().Marked($"Menu.Category.{id}")).Where(r => r.Rect.Width > 0).Select(r => IsCompact ? r.Rect.X : r.Rect.Y).First()).ToList();
        tops.Should().BeInAscendingOrder();
        WaitFor("Menu.Item.sourdough-loaf");
    }

    [Test]
    public void US_MENU_01_S2_SelectCategoryShowsCards()
    {
        ApplyScenario("menu-baseline");
        OpenMenu();
        SelectCategory("drinks");

        WaitFor("Menu.ItemPhoto.latte");
        TextOf("Menu.ItemName.latte").Should().Be("Latte");
        TextOf("Menu.ItemDescription.latte").Should().NotBeNullOrEmpty();
        TextOf("Menu.ItemPrice.latte").Should().Be("from $4.25");

        SelectCategory("pastries");
        TextOf("Menu.ItemPrice.almond-croissant").Should().Be("$4.75");
        TextOf("Menu.ItemAvailability.butter-croissant").Should().Be("Sold out");
        TextOf("Menu.ItemAvailability.cinnamon-roll").Should().Be("Only a few left");
    }

    [Test]
    public void US_MENU_01_S3a_CompactChipSelectorAboveList()
    {
        ApplyScenario("menu-baseline");
        OpenMenu();
        if (!IsCompact) Assert.Ignore("Compact-only scenario: run with a < 600 epx window (Layer 5 sizes the run).");

        IsVisible("Menu.CategorySelector").Should().BeTrue();
        IsVisible("Menu.CategoryList").Should().BeFalse();
        var chips = App.Query(q => q.All().Marked("Menu.CategorySelector")).First().Rect;
        var list = App.Query(q => q.All().Marked("Menu.ItemList")).First().Rect;
        chips.Y.Should().BeLessThan(list.Y);
    }

    [Test]
    public void US_MENU_01_S3b_ExpandedCategoriesBesideItems()
    {
        ApplyScenario("menu-baseline");
        OpenMenu();
        if (IsCompact || !IsVisible("Menu.CategoryList")) Assert.Ignore("Expanded-only scenario: run with a ≥ 1024 epx window.");

        var categories = App.Query(q => q.All().Marked("Menu.CategoryList")).First().Rect;
        var list = App.Query(q => q.All().Marked("Menu.ItemList")).First().Rect;
        categories.X.Should().BeLessThan(list.X);
        IsVisible("Menu.CategorySelector").Should().BeFalse();
        WaitFor("Menu.CartPanel");
    }

    [Test]
    public void US_MENU_01_S4_NoStoreShowsPromptWithoutAvailability()
    {
        ApplyScenario("default"); // fresh install: no Pickup Store
        OpenMenu();

        WaitFor("Menu.StorePrompt");
        WaitFor("Menu.Item.sourdough-loaf");
        IsVisible("Menu.ItemAvailability.sourdough-loaf").Should().BeFalse();

        Tap("Menu.StorePromptChoose");
        WaitFor("StorePicker.Page");
        App.Back();
    }
}
