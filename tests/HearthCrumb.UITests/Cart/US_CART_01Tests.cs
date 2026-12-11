namespace HearthCrumb.UITests.Carts;

/// <summary>
/// US-CART-01 "Add an item to my cart" (004 ui-contract §1–2). Uses 002's ItemDetail (<c>ItemDetail.AddToCart</c>) with an
/// item that has no options (Cinnamon roll), and the Cart mock scenarios <c>cart-empty</c> / <c>cart-at-limit</c>.
/// Layer 5 runs these at Compact and Expanded.
/// </summary>
public class US_CART_01Tests : UiTestBase
{
    private void AddCinnamonRoll()
    {
        SelectRegion("Menu");
        WaitFor("Menu.Page");
        Tap("Menu.Category.pastries");
        Tap("Menu.Item.cinnamon-roll");
        WaitFor("ItemDetail.Page");
        Tap("ItemDetail.AddToCart");
    }

    private string TextOf(string automationId)
    {
        WaitFor(automationId);
        return App.Query(q => q.All().Marked(automationId)).First().Text;
    }

    [Test]
    public void US_CART_01_S1_AddShowsConfirmationWithViewCart()
    {
        ApplyScenario("cart-empty");
        AddCinnamonRoll();

        WaitFor("CartBadge.AddedConfirmation");
        Tap("CartBadge.ViewCart");
        WaitFor("Cart.Page");
        TextOf("Cart.Line.cinnamon-roll.Name").Should().Be("Cinnamon roll");
        TextOf("Cart.Line.cinnamon-roll.Price").Should().Be("$4.25");
    }

    [Test]
    public void US_CART_01_S2_IdenticalConfigMergesQuantity()
    {
        ApplyScenario("cart-empty");
        AddCinnamonRoll();
        App.Back();
        AddCinnamonRoll();

        Tap("CartBadge.Button");
        WaitFor("Cart.Page");
        TextOf("Cart.Line.cinnamon-roll.Quantity").Should().Be("2");
        App.Query(q => q.All().Marked("Cart.Line.cinnamon-roll-2")).Should().BeEmpty("identical configurations merge into one line");
    }

    [Test]
    public void US_CART_01_S3_BadgeShowsCountWithAccessibleName()
    {
        ApplyScenario("cart-with-items");
        SelectRegion("Home");

        TextOf("CartBadge.Count").Should().Be("5");
        App.Query(q => q.All().Marked("CartBadge.Button")).First().Label.Should().Be("Cart, 5 items");
    }

    [Test]
    public void US_CART_01_S4_Over100ItemsPreventedWithExplanation()
    {
        ApplyScenario("cart-at-limit"); // 100 items
        AddCinnamonRoll();

        TextOf("CartBadge.LimitMessage").Should().Contain("up to 100 items");
        App.Back();
        TextOf("CartBadge.Count").Should().Be("100");
    }
}
