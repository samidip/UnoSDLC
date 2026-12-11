using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Carts.CartTestData;

namespace HearthCrumb.Core.Tests.Carts;

/// <summary>US-CART-04 "Be warned about sold-out items and price changes" (CART-FR-011, CART-FR-012, D-09). Task T062.</summary>
public class CartRulesRevalidateTests
{
    private static readonly Dictionary<string, StoreAvailability> NoRows = [];

    [Test]
    public void US_CART_04_S1_SoldOutLineIsFlaggedExcludedAndBlocksWithSubstitute()
    {
        var cart = Shared() with { Lines = Shared().Lines.Add(Line("butter-croissant", 1, 3.75m)) };
        var rows = new Dictionary<string, StoreAvailability> { ["butter-croissant"] = Row("butter-croissant", Availability.SoldOut) };

        var result = CartRules.Revalidate(cart, rows, MenuItems(), RevalidationTrigger.CartOpened, Now);

        var butter = result.Cart.Lines.Single(l => l.MenuItemId == "butter-croissant");
        butter.Validation.Should().Be(CartLineValidation.SoldOut);
        butter.SuggestedSubstituteId.Should().BeOneOf("almond-croissant", "cinnamon-roll");
        result.Changes.Should().ContainSingle(c => c is CartLineChange.Flagged);
        result.CheckoutBlockers.Should().Equal(CheckoutBlocker.InvalidLines);
        result.CanCheckout.Should().BeFalse();
        CartRules.Summarize(result.Cart, 0.1025m).Subtotal.Should().Be(Money.Usd(29.70m));
    }

    [Test]
    public void US_CART_04_S1_ItemRemovedFromTheMenuIsNotOffered()
    {
        var cart = Cart(Line("stollen", 1, 12m));
        var result = CartRules.Revalidate(cart, NoRows, MenuItems(), RevalidationTrigger.CheckoutStart, Now);
        result.Cart.Lines[0].Validation.Should().Be(CartLineValidation.NotOffered);
        result.CanCheckout.Should().BeFalse();
    }

    [Test]
    public void US_CART_04_S2_PriceChangeIsShownWithThePreviousPrice()
    {
        var cart = Cart(Line("almond-croissant", 2, 4.50m));

        var result = CartRules.Revalidate(cart, NoRows, MenuItems(), RevalidationTrigger.CartOpened, Now);

        var line = result.Cart.Lines[0];
        line.UnitPrice.Should().Be(Money.Usd(4.75m));
        line.PreviousUnitPrice.Should().Be(Money.Usd(4.50m));
        result.Changes.Should().ContainSingle().Which.Should().Be(new CartLineChange.PriceChanged(line.LineId, Money.Usd(4.50m), Money.Usd(4.75m)));
        result.CanCheckout.Should().BeTrue();
    }

    [Test]
    public void OptionsArePricedPerConfiguration()
    {
        var result = CartRules.Revalidate(Cart(Latte()), NoRows, MenuItems(), RevalidationTrigger.CartOpened, Now);
        result.Changes.Should().BeEmpty("4.25 + 0.75 + 0.60 = 5.60");
    }

    [Test]
    public void US_CART_04_S3_StoreSwitchReevaluatesEveryLine()
    {
        var cart = Shared() with { StoreId = "pike-place" };
        var pike = MenuItems();
        pike["latte"] = pike["latte"] with { BasePrice = Money.Usd(4.50m) };

        var result = CartRules.Revalidate(cart, NoRows, pike, RevalidationTrigger.StoreChanged, Now);

        result.Trigger.Should().Be(RevalidationTrigger.StoreChanged);
        result.Cart.Lines[0].UnitPrice.Should().Be(Money.Usd(5.85m));
        result.Changes.OfType<CartLineChange.PriceChanged>().Should().ContainSingle();
    }

    [Test]
    public void US_CART_04_S4_UnavailableOptionFlagsTheLine()
    {
        var result = CartRules.Revalidate(Shared(), NoRows, MenuItems(oatAvailable: false), RevalidationTrigger.CartOpened, Now);

        result.Cart.Lines[0].Validation.Should().Be(CartLineValidation.OptionUnavailable);
        result.CheckoutBlockers.Should().Contain(CheckoutBlocker.InvalidLines);
    }

    [Test]
    public void AvailableLaterWarnsWithoutBlocking()
    {
        var at11 = new DateTimeOffset(2026, 12, 7, 11, 0, 0, TimeSpan.FromHours(-8));
        var rows = new Dictionary<string, StoreAvailability> { ["sourdough-loaf"] = Row("sourdough-loaf", Availability.AvailableFrom, at11) };

        var result = CartRules.Revalidate(Shared(), rows, MenuItems(), RevalidationTrigger.CartOpened, Now);

        var loaf = result.Cart.Lines[2];
        loaf.Validation.Should().Be(CartLineValidation.AvailableLater);
        loaf.AvailableFrom.Should().Be(new TimeOnly(11, 0));
        result.CanCheckout.Should().BeTrue();
    }

    [Test]
    public void FlagIsClearedWhenTheItemIsBack()
    {
        var cart = Cart(Line("butter-croissant", 1, 3.75m) with { Validation = CartLineValidation.SoldOut, SuggestedSubstituteId = "almond-croissant" });
        var result = CartRules.Revalidate(cart, NoRows, MenuItems(), RevalidationTrigger.CartOpened, Now);
        result.Cart.Lines[0].Validation.Should().Be(CartLineValidation.Valid);
        result.Cart.Lines[0].SuggestedSubstituteId.Should().BeNull();
        result.Changes.Should().ContainSingle(c => c is CartLineChange.Cleared);
    }

    [Test]
    public void OfflineBlocksCheckout_D09()
    {
        CartRules.Revalidate(Shared(), NoRows, MenuItems(), RevalidationTrigger.CheckoutStart, Now, isOnline: false)
            .CheckoutBlockers.Should().Equal(CheckoutBlocker.Offline);
    }
}
