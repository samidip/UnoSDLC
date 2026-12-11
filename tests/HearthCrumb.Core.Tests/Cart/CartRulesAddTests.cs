using System.Collections.Immutable;
using HearthCrumb.Models;
using HearthCrumb.Rules;

namespace HearthCrumb.Core.Tests.Carts;

/// <summary>US-CART-01: add a configured item (CART-FR-001..004, CART-FR-015, D-06). Shared scenario: Elm Street, tax 0.1025.</summary>
public class CartRulesAddTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 8, 0, 0, TimeSpan.FromHours(-8));
    private static readonly CartLimits Limits = CartLimits.Default;

    private static readonly CartLineOption Large = new("latte-size", "latte-size-large", "Large", Money.Usd(0.75m));
    private static readonly CartLineOption Oat = new("latte-milk", "latte-milk-oat", "Oat", Money.Usd(0.60m));

    internal static Models.Cart EmptyCart(string storeId = "elm-street") =>
        new("cart-1", new GuestOwner("device-1"), storeId, ImmutableList<CartLine>.Empty, null,
            ImmutableList<CartNotice>.Empty, ImmutableList<Guid>.Empty, Now.AddHours(-1));

    internal static AddToCartRequest Latte(int quantity = 2, params CartLineOption[] options) =>
        new(Guid.NewGuid(), "elm-street", "latte", "Latte", null,
            (options.Length == 0 ? [Large, Oat] : options).ToImmutableList(), quantity, Money.Usd(5.60m));

    internal static AddToCartRequest Item(string id, int quantity, decimal price = 4.25m, string storeId = "elm-street") =>
        new(Guid.NewGuid(), storeId, id, id, null, ImmutableList<CartLineOption>.Empty, quantity, Money.Usd(price));

    [Test]
    public void US_CART_01_S1_AddConfiguredItemAddsOneLine()
    {
        var result = CartRules.AddLine(EmptyCart(), Latte(2), Limits, Now);

        result.Outcome.Should().Be(CartMutationOutcome.Added);
        result.Cart.Lines.Should().ContainSingle();
        var line = result.Cart.Lines[0];
        line.Should().Be(result.Line);
        line.MenuItemId.Should().Be("latte");
        line.Options.Select(o => o.Name).Should().Equal("Large", "Oat");
        line.Quantity.Should().Be(2);
        line.UnitPrice.Should().Be(Money.Usd(5.60m));
        line.LinePrice.Should().Be(Money.Usd(11.20m));
        line.Validation.Should().Be(CartLineValidation.Valid);
        result.Cart.UpdatedAt.Should().Be(Now);
    }

    [Test]
    public void US_CART_01_S1_EmptyCartTakesTheRequestStore()
    {
        var result = CartRules.AddLine(EmptyCart(storeId: ""), Latte(1), Limits, Now);
        result.Cart.StoreId.Should().Be("elm-street");
    }

    [Test]
    public void US_CART_01_S2_IdenticalConfigurationMergesQuantity()
    {
        var first = CartRules.AddLine(EmptyCart(), Latte(2), Limits, Now);
        var second = CartRules.AddLine(first.Cart, Latte(3, Oat, Large), Limits, Now.AddMinutes(1)); // option order differs

        second.Outcome.Should().Be(CartMutationOutcome.Merged);
        second.Cart.Lines.Should().ContainSingle();
        second.Cart.Lines[0].Quantity.Should().Be(5);
        second.Cart.Lines[0].LineId.Should().Be(first.Line!.LineId);
    }

    [Test]
    public void US_CART_01_S2_DifferentOptionsCreateASecondLine()
    {
        var first = CartRules.AddLine(EmptyCart(), Latte(1), Limits, Now);
        var second = CartRules.AddLine(first.Cart, Latte(1, Large), Limits, Now);

        second.Outcome.Should().Be(CartMutationOutcome.Added);
        second.Cart.Lines.Should().HaveCount(2);
        var keys = CartRules.DisplayKeys(second.Cart);
        keys[second.Cart.Lines[0].LineId].Should().Be("latte");
        keys[second.Cart.Lines[1].LineId].Should().Be("latte-2");
    }

    [Test]
    public void US_CART_01_S2_MergeCappedAt24PerLine()
    {
        var at20 = CartRules.AddLine(EmptyCart(), Latte(20), Limits, Now);
        var to24 = CartRules.AddLine(at20.Cart, Latte(4), Limits, Now);
        to24.Outcome.Should().Be(CartMutationOutcome.Merged);
        to24.Cart.Lines[0].Quantity.Should().Be(24);

        var over = CartRules.AddLine(to24.Cart, Latte(1), Limits, Now);
        over.Outcome.Should().Be(CartMutationOutcome.LineLimitReached);
        over.Cart.Should().BeSameAs(to24.Cart);
    }

    [Test]
    public void US_CART_01_S3_ItemCountIsTotalQuantity()
    {
        var cart = CartRules.AddLine(EmptyCart(), Latte(2), Limits, Now).Cart;
        cart = CartRules.AddLine(cart, Item("almond-croissant", 3, 4.75m), Limits, Now).Cart;

        CartRules.ItemCount(cart).Should().Be(5);
        CartRules.ItemCount(EmptyCart()).Should().Be(0);
    }

    [Test]
    public void US_CART_01_S4_Over100ItemsPreventedWithReason()
    {
        var cart = EmptyCart();
        foreach (var id in new[] { "cinnamon-roll", "almond-croissant", "butter-croissant", "sourdough-loaf" })
            cart = CartRules.AddLine(cart, Item(id, 24), Limits, Now).Cart;
        CartRules.ItemCount(cart).Should().Be(96);

        var result = CartRules.AddLine(cart, Latte(5), Limits, Now);

        result.Outcome.Should().Be(CartMutationOutcome.CartLimitReached);
        result.Cart.Should().BeSameAs(cart);
        CartRules.AddLine(cart, Latte(4), Limits, Now).Outcome.Should().Be(CartMutationOutcome.Added);
    }

    [Test]
    public void US_CART_01_S4_CustomLimitsAreHonored()
    {
        var limits = new CartLimits(MaxPerLine: 3, MaxPerCart: 5);
        CartRules.AddLine(EmptyCart(), Latte(4), limits, Now).Outcome.Should().Be(CartMutationOutcome.LineLimitReached);

        var cart = CartRules.AddLine(EmptyCart(), Latte(3), limits, Now).Cart;
        CartRules.AddLine(cart, Item("cinnamon-roll", 3), limits, Now).Outcome.Should().Be(CartMutationOutcome.CartLimitReached);
    }

    [Test]
    public void RepeatedRequestIdIsIgnored_CART_FR_015()
    {
        var request = Latte(2);
        var first = CartRules.AddLine(EmptyCart(), request, Limits, Now);
        var again = CartRules.AddLine(first.Cart, request, Limits, Now);

        again.Outcome.Should().Be(CartMutationOutcome.Duplicate);
        again.Cart.Should().BeSameAs(first.Cart);
        again.Cart.Lines[0].Quantity.Should().Be(2);
    }

    [Test]
    public void RecentRequestIdsKeepTheLast50()
    {
        var cart = EmptyCart();
        for (var i = 0; i < 60; i++)
            cart = CartRules.AddLine(cart, Item("cinnamon-roll", 1) with { }, new CartLimits(1000, 1000), Now).Cart;
        cart.RecentRequestIds.Should().HaveCount(CartRules.RecentRequestIdCapacity);
    }

    [Test]
    public void OtherStoreIsRejected_D05()
    {
        var cart = CartRules.AddLine(EmptyCart(), Latte(1), Limits, Now).Cart;
        CartRules.AddLine(cart, Item("cinnamon-roll", 1, storeId: "pike-place"), Limits, Now).Outcome
            .Should().Be(CartMutationOutcome.StoreMismatch);
    }

    [Test]
    public void ConfigurationKeyMatchesCartLineKey()
    {
        var line = CartRules.AddLine(EmptyCart(), Latte(1, Oat, Large), Limits, Now).Line!;
        CartRules.ConfigurationKey("latte", [Large, Oat]).Should().Be(line.ConfigurationKey)
            .And.Be("latte|latte-milk-oat,latte-size-large");
    }

    [Test]
    public void SetQuantityRespectsLimitsAndZeroRemoves()
    {
        var cart = CartRules.AddLine(EmptyCart(), Latte(2), Limits, Now).Cart;
        var id = cart.Lines[0].LineId;

        CartRules.SetQuantity(cart, id, 3, Limits, Now).Cart.Lines[0].Quantity.Should().Be(3);
        CartRules.SetQuantity(cart, id, 25, Limits, Now).Outcome.Should().Be(CartMutationOutcome.LineLimitReached);
        var removed = CartRules.SetQuantity(cart, id, 0, Limits, Now);
        removed.Outcome.Should().Be(CartMutationOutcome.Removed);
        removed.Cart.IsEmpty.Should().BeTrue();
    }

    [Test]
    public void SummarizeUsesStoreTaxRate_SharedScenario()
    {
        // Latte Large Oat ×2 ($11.20) + Almond croissant ×2 ($9.50) + Sourdough loaf ×1 ($9.00) at Elm Street (0.1025)
        var cart = CartRules.AddLine(EmptyCart(), Latte(2), Limits, Now).Cart;
        cart = CartRules.AddLine(cart, Item("almond-croissant", 2, 4.75m), Limits, Now).Cart;
        cart = CartRules.AddLine(cart, Item("sourdough-loaf", 1, 9.00m), Limits, Now).Cart;

        var summary = CartRules.Summarize(cart, 0.1025m);

        summary.Subtotal.Should().Be(Money.Usd(29.70m));
        summary.Discount.Should().Be(Money.Zero);
        summary.EstimatedTax.Should().Be(Money.Usd(3.04m)); // 29.70 × 0.1025 = 3.044…
        summary.EstimatedTotal.Should().Be(Money.Usd(32.74m));
        summary.ItemCount.Should().Be(5);
        summary.ExcludedLineCount.Should().Be(0);
    }

    [Test]
    public void SummarizeExcludesFlaggedLines()
    {
        var cart = CartRules.AddLine(EmptyCart(), Latte(2), Limits, Now).Cart;
        cart = CartRules.AddLine(cart, Item("butter-croissant", 1, 3.75m), Limits, Now).Cart;
        cart = cart with { Lines = cart.Lines.SetItem(1, cart.Lines[1] with { Validation = CartLineValidation.SoldOut }) };

        var summary = CartRules.Summarize(cart, 0.1025m);
        summary.Subtotal.Should().Be(Money.Usd(11.20m));
        summary.ExcludedLineCount.Should().Be(1);
        CartRules.CheckoutBlockers(cart, isOnline: true).Should().Equal(CheckoutBlocker.InvalidLines);
    }

    [Test]
    public void CheckoutBlockersForEmptyAndOffline()
    {
        CartRules.CheckoutBlockers(EmptyCart(), isOnline: false).Should().Equal(CheckoutBlocker.EmptyCart, CheckoutBlocker.Offline);
        var cart = CartRules.AddLine(EmptyCart(), Latte(1), Limits, Now).Cart;
        CartRules.CheckoutBlockers(cart, isOnline: true).Should().BeEmpty();
    }
}
