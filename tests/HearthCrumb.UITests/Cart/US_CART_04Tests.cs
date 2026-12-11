namespace HearthCrumb.UITests.Carts;

/// <summary>
/// US-CART-04 "Be warned about sold-out items and price changes" (004 ui-contract §1, CART-FR-011).
/// Scenarios: <c>cart-sold-out</c>, <c>cart-price-changed</c>, <c>cart-option-unavailable</c>.
/// </summary>
public class US_CART_04Tests : CartUiTestBase
{
    [Test]
    public void US_CART_04_S1_SoldOutLineIsFlaggedExcludedAndOffersSubstitute()
    {
        OpenCart("cart-sold-out");

        TextOf("Cart.Line.butter-croissant.Flag").Should().Be("Sold out at Elm Street today");
        TextOf("Cart.Line.butter-croissant.Price").Should().Be("Not in total");
        TextOf("Cart.Line.butter-croissant.Substitute").Should().Be("Try Pain au chocolat");
        TextOf("Cart.Subtotal").Should().Be("$29.70");
        TextOf("Cart.ExcludedLines").Should().Be("1 item isn't included in the total.");
        TextOf("Cart.CheckoutBlockedReason").Should().Be("Remove or replace Butter croissant to check out.");
        App.Query(q => q.All().Marked("Cart.Checkout")).First().Enabled.Should().BeFalse();
    }

    [Test]
    public void US_CART_04_S1_SubstituteReplacesTheSoldOutLine()
    {
        OpenCart("cart-sold-out");

        Tap("Cart.Line.butter-croissant.Substitute");
        App.WaitForNoElement(q => q.All().Marked("Cart.Line.butter-croissant"));
        TextOf("Cart.Line.pain-au-chocolat.Name").Should().Be("Pain au chocolat");
        App.Query(q => q.All().Marked("Cart.Checkout")).First().Enabled.Should().BeTrue();
    }

    [Test]
    public void US_CART_04_S2_PriceChangeIsShownAndTotalsUseTheNewPrice()
    {
        OpenCart("cart-price-changed");

        WaitFor("Cart.Notice.PriceChanged");
        TextOf("Cart.Line.almond-croissant.PriceChanged").Should().Be("Price changed from $4.50 to $4.75");
        TextOf("Cart.Subtotal").Should().Be("$29.70");
        Tap("Cart.Notice.PriceChanged.Dismiss");
        App.WaitForNoElement(q => q.All().Marked("Cart.Notice.PriceChanged"));
    }

    [Test]
    public void US_CART_04_S4_UnavailableOptionAsksToChooseAnother()
    {
        OpenCart("cart-option-unavailable");

        TextOf("Cart.Line.latte.Flag").Should().Be("An option isn't available at Elm Street");
        TextOf("Cart.Line.latte.Edit").Should().Be("Choose option");
        TextOf("Cart.CheckoutBlockedReason").Should().Be("Choose another option for Latte to check out.");

        Tap("Cart.Line.latte.Edit");
        WaitFor("ItemDetail.Page");
        Tap("ItemDetail.Option.latte-milk-whole");
        Tap("ItemDetail.UpdateCartLine");
        WaitFor("Cart.Page");
        App.WaitForNoElement(q => q.All().Marked("Cart.Line.latte.Flag"));
        App.Query(q => q.All().Marked("Cart.Checkout")).First().Enabled.Should().BeTrue();
    }
}
