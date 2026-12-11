namespace HearthCrumb.UITests.Menu;

/// <summary>US-MENU-02 View item details and allergens (specs/002-menu/spec.md). Scenario <c>menu-baseline</c>.</summary>
public class US_MENU_02Tests : MenuTestBase
{
    [Test]
    public void US_MENU_02_S1_DetailShowsAllFields()
    {
        ApplyScenario("menu-baseline");
        OpenItem("drinks", "latte");

        foreach (var id in new[] { "ItemDetail.Photo", "ItemDetail.Name", "ItemDetail.Price", "ItemDetail.Description", "ItemDetail.Ingredients",
                                   "ItemDetail.Calories", "ItemDetail.Allergen.milk", "ItemDetail.MayContainAllergen.tree-nuts",
                                   "ItemDetail.DietaryTag.vegetarian", "ItemDetail.AllergenDisclaimer" })
            WaitFor(id);
        TextOf("ItemDetail.Name").Should().Be("Latte");
        TextOf("ItemDetail.Price").Should().Be("from $4.25");
        App.Back();
    }

    [Test]
    public void US_MENU_02_S2_AllergensTextLabelledDisclaimerVisible()
    {
        ApplyScenario("menu-baseline");
        OpenItem("pastries", "butter-croissant");

        TextOf("ItemDetail.Allergen.milk").Should().Be("Milk");
        TextOf("ItemDetail.Allergen.eggs").Should().Be("Eggs");
        TextOf("ItemDetail.Allergen.wheat").Should().Be("Wheat");
        IsVisible("ItemDetail.AllergenDisclaimer").Should().BeTrue("the disclaimer is on screen without scrolling (NFR-A11Y-04)");
        App.Back();
    }

    [Test]
    public void US_MENU_02_S3_NoAllergensDeclared()
    {
        ApplyScenario("menu-baseline");
        OpenItem("drinks", "sparkling-water");

        TextOf("ItemDetail.NoAllergens").Should().Be("No major allergens declared");
        WaitFor("ItemDetail.AllergenDisclaimer");
        App.Back();
    }

    [Test]
    public void US_MENU_02_S4_ScreenReaderOrder()
    {
        ApplyScenario("menu-baseline");
        OpenItem("pastries", "butter-croissant");

        string[] order = ["ItemDetail.Name", "ItemDetail.Price", "ItemDetail.Availability", "ItemDetail.Allergen.milk", "ItemDetail.AllergenDisclaimer"];
        var tops = order.Select(id => App.Query(q => q.All().Marked(id)).First().Rect.Y).ToList();
        tops.Should().BeInAscendingOrder("reading order is name, price, availability, allergens, disclaimer");
        App.Back();
    }

    [Test]
    public void US_MENU_02_AddToCart_HandsOffToCart()
    {
        ApplyScenario("menu-baseline");
        OpenItem("pastries", "almond-croissant");

        TextOf("ItemDetail.AddToCart").Should().Be("Add to cart · $4.75");
        Tap("ItemDetail.QuantityIncrease");
        TextOf("ItemDetail.Quantity").Should().Be("2");
        Tap("ItemDetail.AddToCart");
        WaitFor("CartBadge.AddedConfirmation"); // 004 owns the confirmation
        App.Back();
    }

    // Edge case "item removed while detail is open": covered below the UI by MockMenuServiceTests.US_MENU_02_Edge_RemovedItem_ReturnsNull;
    // the ItemDetail.Removed state needs a DevPanel action while the page is open (Layer 5).
}
