using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Carts.CartTestData;

namespace HearthCrumb.Core.Tests.Carts;

/// <summary>US-CART-03 S4: a Cart untouched for 7 days expires (CART-FR-010). Task T044.</summary>
public class CartRulesExpiryTests
{
    [Test]
    public void US_CART_03_S4_SevenDaysSinceLastChangeExpires()
    {
        var cart = Shared() with { UpdatedAt = Now };
        CartRules.IsExpired(cart, Now.AddDays(7).AddMinutes(-1)).Should().BeFalse();
        CartRules.IsExpired(cart, Now.AddDays(7)).Should().BeTrue();
    }

    [Test]
    public void ExpiryCountsFromTheLastChange()
    {
        var cart = Shared() with { UpdatedAt = Now.AddDays(-6) };
        var touched = CartRules.SetQuantity(cart, cart.Lines[0].LineId, 1, Models.CartLimits.Default, Now).Cart;
        CartRules.IsExpired(touched, Now.AddDays(6)).Should().BeFalse();
        CartRules.IsExpired(cart, Now.AddDays(1)).Should().BeTrue();
    }
}
