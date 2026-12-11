namespace HearthCrumb.UITests.Menu;

/// <summary>US-MENU-03 Choose options and see the price update (specs/002-menu/spec.md, task T047). Scenario <c>menu-baseline</c>, Elm Street.</summary>
public class US_MENU_03Tests : MenuTestBase
{
    [Test]
    public void US_MENU_03_S1_RequiredGroupDisablesAdd()
    {
        ApplyScenario("menu-baseline");
        OpenItem("drinks", "latte");

        TextOf("ItemDetail.OptionGroupRequired.latte-milk").Should().Be("Required");
        TextOf("ItemDetail.AddToCart").Should().Be("Choose a milk · $4.25");
        App.Query(q => q.All().Marked("ItemDetail.AddToCart")).First().Enabled.Should().BeFalse();

        Tap("ItemDetail.Option.latte-milk-whole");
        TextOf("ItemDetail.AddToCart").Should().Be("Add to cart · $4.25");
        App.Query(q => q.All().Marked("ItemDetail.AddToCart")).First().Enabled.Should().BeTrue();
        App.Back();
    }

    [Test]
    public void US_MENU_03_S2_TotalUpdatesOnOptionAndQuantity()
    {
        ApplyScenario("menu-baseline");
        OpenItem("drinks", "latte");

        Tap("ItemDetail.Option.latte-size-large");
        Tap("ItemDetail.Option.latte-milk-oat");
        TextOf("ItemDetail.Total").Should().Be("Total $5.60");
        TextOf("ItemDetail.AddToCart").Should().Be("Add to cart · $5.60");
        Tap("ItemDetail.QuantityIncrease");
        TextOf("ItemDetail.AddToCart").Should().Be("Add to cart · $11.20");
        App.Back();
    }

    [Test]
    public void US_MENU_03_S3_MultiSelectMaxDisablesWithExplanation()
    {
        ApplyScenario("menu-baseline");
        OpenItem("drinks", "latte");

        Tap("ItemDetail.Option.latte-addon-shot");
        Tap("ItemDetail.Option.latte-addon-vanilla");
        Tap("ItemDetail.Option.latte-addon-caramel");
        TextOf("ItemDetail.OptionGroupLimit.latte-addons").Should().Be("Up to 3 add-ons. Maximum reached.");
        App.Query(q => q.All().Marked("ItemDetail.Option.latte-addon-hazelnut")).First().Enabled.Should().BeFalse();
        App.Back();
    }

    [Test]
    public void US_MENU_03_S4_DefaultPreselected()
    {
        ApplyScenario("menu-baseline");
        OpenItem("drinks", "latte");

        App.Query(q => q.All().Marked("ItemDetail.Option.latte-size-small").Invoke("get_IsChecked")).First().Should().Be(true);
        App.Back();
    }

    [Test]
    public void US_MENU_03_S5_QuantityCappedAt24WithMessage()
    {
        ApplyScenario("menu-baseline");
        OpenItem("pastries", "almond-croissant");

        for (var i = 0; i < 24; i++) Tap("ItemDetail.QuantityIncrease");
        TextOf("ItemDetail.Quantity").Should().Be("24");
        WaitFor("ItemDetail.QuantityLimit");
        App.Back();
    }

    [Test]
    public void US_MENU_03_AddLatteWithOptions_HandsOffToCart()
    {
        ApplyScenario("menu-baseline");
        OpenItem("drinks", "latte");

        Tap("ItemDetail.Option.latte-size-large");
        Tap("ItemDetail.Option.latte-milk-oat");
        Tap("ItemDetail.AddToCart");
        WaitFor("CartBadge.AddedConfirmation"); // 004 owns the confirmation
        App.Back();
    }

    // US_MENU_03_EditLine_PreselectsAndReturnsCartLine needs 004's Cart "edit line" entry point (US-CART-02, I2, Cart agent):
    // Cart.Line.<key> → ItemDetail with ItemDetailArgs(menuItemId, line) → ItemDetail.UpdateCartLine. Layer 5 adds it once both merge.
}
