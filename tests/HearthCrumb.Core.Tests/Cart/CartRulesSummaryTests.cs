using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Carts.CartTestData;

namespace HearthCrumb.Core.Tests.Carts;

/// <summary>US-CART-02 S1: subtotal, estimated tax at the store rate and estimated total (CART-FR-005). Tasks T031, T098.</summary>
public class CartRulesSummaryTests
{
    [Test]
    public void US_CART_02_S1_TotalsOfTheSharedCart()
    {
        var summary = CartRules.Summarize(Shared(), 0.1025m);

        summary.Subtotal.Should().Be(Money.Usd(29.70m));
        summary.EstimatedTax.Should().Be(Money.Usd(3.04m));
        summary.EstimatedTotal.Should().Be(Money.Usd(32.74m));
        summary.ItemCount.Should().Be(5);
        summary.ExcludedLineCount.Should().Be(0);
    }

    [Test]
    public void US_CART_04_S1_FlaggedLinesAreExcluded()
    {
        var cart = Shared();
        cart = cart with { Lines = cart.Lines.Add(Line("butter-croissant", 1, 3.75m) with { Validation = CartLineValidation.SoldOut }) };

        var summary = CartRules.Summarize(cart, 0.1025m);

        summary.Subtotal.Should().Be(Money.Usd(29.70m));
        summary.ExcludedLineCount.Should().Be(1);
    }

    [Test]
    public void US_CART_02_S5_EmptyCartIsZero()
    {
        var summary = CartRules.Summarize(Cart(), 0.1025m);
        summary.EstimatedTotal.Should().Be(Money.Zero);
        summary.ItemCount.Should().Be(0);
    }

    [Test]
    public void SC_CART_004_FortyItemTenLineCartSummarizesFast()
    {
        var cart = Cart(Enumerable.Range(0, 10).Select(i => Line($"item-{i}", 4, 3.95m)).ToArray());
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 100; i++) CartRules.Summarize(cart, 0.1025m);
        watch.Elapsed.Should().BeLessThan(TimeSpan.FromMilliseconds(100 * 100));
        CartRules.Summarize(cart, 0.1025m).ItemCount.Should().Be(40);
    }
}
