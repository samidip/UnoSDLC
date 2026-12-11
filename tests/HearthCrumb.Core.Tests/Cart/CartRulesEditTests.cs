using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Carts.CartTestData;

namespace HearthCrumb.Core.Tests.Carts;

/// <summary>US-CART-02 "Review and edit my cart": quantity, edit in place, remove and undo (CART-FR-003, CART-FR-006). Task T030.</summary>
public class CartRulesEditTests
{
    private static readonly CartLimits Limits = CartLimits.Default;

    [Test]
    public void US_CART_02_S2_QuantityChangeUpdatesLineAndTotals()
    {
        var cart = Shared();
        var latte = cart.Lines[0];

        var result = CartRules.SetQuantity(cart, latte.LineId, 3, Limits, Now);

        result.Outcome.Should().Be(CartMutationOutcome.Updated);
        result.Line!.LinePrice.Should().Be(Money.Usd(16.80m));
        CartRules.Summarize(result.Cart, 0.1025m).Subtotal.Should().Be(Money.Usd(35.30m));
        result.Cart.UpdatedAt.Should().Be(Now);
    }

    [Test]
    public void US_CART_02_S2_QuantityZeroRemovesTheLine()
    {
        var cart = Shared();
        var result = CartRules.SetQuantity(cart, cart.Lines[1].LineId, 0, Limits, Now);

        result.Outcome.Should().Be(CartMutationOutcome.Removed);
        result.Cart.Lines.Should().HaveCount(2).And.NotContain(l => l.MenuItemId == "almond-croissant");
    }

    [Test]
    public void SetQuantityAbove24OrOver100IsRefused()
    {
        var cart = Shared();
        CartRules.SetQuantity(cart, cart.Lines[0].LineId, 25, Limits, Now).Outcome.Should().Be(CartMutationOutcome.LineLimitReached);
        CartRules.SetQuantity(cart, cart.Lines[0].LineId, 5, new CartLimits(24, 7), Now).Outcome.Should().Be(CartMutationOutcome.CartLimitReached);
    }

    [Test]
    public void US_CART_02_S3_ReplaceLineKeepsIdAndPosition()
    {
        var cart = Shared();
        var latte = cart.Lines[0];
        var edited = latte with { LineId = Guid.NewGuid(), Options = [Small, Whole], UnitPrice = Money.Usd(4.25m), Quantity = 1 };

        var result = CartRules.ReplaceLine(cart, latte.LineId, edited, Limits, Now);

        result.Outcome.Should().Be(CartMutationOutcome.Updated);
        result.Cart.Lines[0].LineId.Should().Be(latte.LineId);
        result.Cart.Lines[0].Options.Select(o => o.Name).Should().Equal("Small", "Whole");
        result.Cart.Lines[0].LinePrice.Should().Be(Money.Usd(4.25m));
        result.Cart.Lines.Should().HaveCount(3);
    }

    [Test]
    public void US_CART_02_S3_ReplaceLineMergesWithIdenticalOtherLine()
    {
        var cart = Cart(Latte(2), Line("latte", 1, 4.25m, Small, Whole), Line("sourdough-loaf", 1, 9m));
        var small = cart.Lines[1];
        var edited = small with { Options = [Large, Oat], UnitPrice = Money.Usd(5.60m) };

        var result = CartRules.ReplaceLine(cart, small.LineId, edited, Limits, Now);

        result.Outcome.Should().Be(CartMutationOutcome.Merged);
        result.Cart.Lines.Should().HaveCount(2);
        result.Cart.Lines[0].Quantity.Should().Be(3);
        result.Cart.Lines[0].LineId.Should().Be(cart.Lines[0].LineId);
    }

    [Test]
    public void US_CART_04_S4_EditClearsTheOptionUnavailableFlag()
    {
        var latte = Latte() with { Validation = CartLineValidation.OptionUnavailable };
        var cart = Cart(latte);
        var edited = latte with { Options = [Large, Whole], UnitPrice = Money.Usd(5.00m) };

        var result = CartRules.ReplaceLine(cart, latte.LineId, edited, Limits, Now);

        result.Cart.Lines[0].Validation.Should().Be(CartLineValidation.Valid);
        CartRules.CheckoutBlockers(result.Cart, isOnline: true).Should().BeEmpty();
    }

    [Test]
    public void US_CART_02_S4_RemoveThenRestoreAtOriginalIndex()
    {
        var cart = Shared();
        var almond = cart.Lines[1];

        var removed = CartRules.RemoveLine(cart, almond.LineId, Now);
        var restored = CartRules.RestoreLine(removed.Cart, removed.Line!, 1, Now.AddSeconds(3));

        restored.Outcome.Should().Be(CartMutationOutcome.Restored);
        restored.Cart.Lines.Select(l => l.LineId).Should().Equal(cart.Lines.Select(l => l.LineId));
        restored.Cart.ItemCount.Should().Be(5);
    }

    [Test]
    public void RestoreMergesWhenAnIdenticalLineWasAddedMeanwhile()
    {
        var cart = Shared();
        var removed = CartRules.RemoveLine(cart, cart.Lines[0].LineId, Now);
        var readded = CartRules.AddLine(removed.Cart, new AddToCartRequest(Guid.NewGuid(), "elm-street", "latte", "Latte", null, [Large, Oat], 1, Money.Usd(5.60m)), Limits, Now);

        var restored = CartRules.RestoreLine(readded.Cart, removed.Line!, 0, Now);

        restored.Outcome.Should().Be(CartMutationOutcome.Merged);
        restored.Cart.Lines.Count(l => l.MenuItemId == "latte").Should().Be(1);
        restored.Cart.Lines.Single(l => l.MenuItemId == "latte").Quantity.Should().Be(3);
    }
}
