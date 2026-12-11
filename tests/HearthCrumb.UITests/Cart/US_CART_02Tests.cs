namespace HearthCrumb.UITests.Carts;

/// <summary>
/// US-CART-02 "Review and edit my cart" (004 ui-contract §1). Scenario <c>cart-with-items</c>: Latte (Large, Oat) ×2 at $5.60,
/// Almond croissant ×2 at $4.75, Sourdough loaf ×1 at $9.00, Elm Street. Layer 5 runs these at Compact and Expanded.
/// </summary>
public class US_CART_02Tests : CartUiTestBase
{
    [Test]
    public void US_CART_02_S1_LinesShowOptionsAndTotals()
    {
        OpenCart("cart-with-items");

        TextOf("Cart.Line.latte.Name").Should().Be("Latte");
        TextOf("Cart.Line.latte.Options").Should().StartWith("Large · Oat");
        TextOf("Cart.Line.latte.Quantity").Should().Be("2");
        TextOf("Cart.Line.latte.Price").Should().Be("$11.20");
        TextOf("Cart.Subtotal").Should().Be("$29.70");
        TextOf("Cart.EstimatedTax").Should().Be("$3.04");
        TextOf("Cart.EstimatedTotal").Should().Be("$32.74");
        TextOf("Cart.Checkout").ToLowerInvariant().Should().Contain("checkout");
    }

    [Test]
    public void US_CART_02_S2_QuantityChangesUpdateTotalsAndZeroAsksToRemove()
    {
        OpenCart("cart-with-items");

        Tap("Cart.Line.sourdough-loaf.Increase");
        TextOf("Cart.Line.sourdough-loaf.Quantity").Should().Be("2");
        TextOf("Cart.Subtotal").Should().Be("$38.70");

        Tap("Cart.Line.sourdough-loaf.Decrease");
        Tap("Cart.Line.sourdough-loaf.Decrease");
        WaitFor("Cart.RemoveConfirm");
        Tap("Cart.RemoveConfirm.Cancel");
        TextOf("Cart.Line.sourdough-loaf.Quantity").Should().Be("1");

        Tap("Cart.Line.sourdough-loaf.Decrease");
        Tap("Cart.RemoveConfirm.Remove");
        App.WaitForNoElement(q => q.All().Marked("Cart.Line.sourdough-loaf"));
        TextOf("Cart.Subtotal").Should().Be("$20.70");
    }

    [Test]
    public void US_CART_02_S3_EditOptionsReplacesTheLine()
    {
        OpenCart("cart-with-items");

        Tap("Cart.Line.latte.Edit");
        WaitFor("ItemDetail.Page");
        Tap("ItemDetail.Option.latte-milk-whole");
        Tap("ItemDetail.UpdateCartLine");

        WaitFor("Cart.Page");
        TextOf("Cart.Line.latte.Options").Should().StartWith("Large · Whole");
        TextOf("Cart.Line.latte.Quantity").Should().Be("2");
        TextOf("Cart.Line.latte.Price").Should().Be("$10.00");
    }

    [Test]
    public void US_CART_02_S4_RemoveOffersUndo()
    {
        OpenCart("cart-with-items");

        Tap("Cart.Line.almond-croissant.Remove");
        WaitFor("Cart.UndoBar"); // "Removed Almond croissant"
        App.Query(q => q.All().Marked("Cart.Line.almond-croissant")).Should().BeEmpty();
        Tap("Cart.Undo");
        TextOf("Cart.Line.almond-croissant.Quantity").Should().Be("2");
        TextOf("Cart.Subtotal").Should().Be("$29.70");
    }

    [Test]
    public void US_CART_02_S5_EmptyCartShowsBrowseMenu()
    {
        OpenCart("cart-empty");

        WaitFor("Cart.Empty");
        Tap("Cart.BrowseMenu");
        WaitFor("Menu.Page");
    }

    [Test]
    public void US_CART_02_S6_ExpandedMenuShowsCartPanel()
    {
        ApplyScenario("cart-with-items");
        SelectRegion("Menu");
        WaitFor("Menu.Page");

        // Layer 5 runs this at Expanded (1280); at Compact the panel is collapsed.
        if (!IsShown("Menu.CartPanel")) Assert.Ignore("Cart side panel shows at Expanded only.");
        WaitFor("Cart.Panel");
        TextOf("Cart.Line.latte.Quantity").Should().Be("2");
        Tap("Cart.Line.latte.Increase");
        TextOf("CartBadge.Count").Should().Be("6");
    }
}
