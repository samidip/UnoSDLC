using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Models;

namespace HearthCrumb.Data.Tests.Carts;

/// <summary>US-CART-04: revalidation against 002 menu/availability and the Cart mock overrides (CART-FR-011, CART-FR-012). Task T063.</summary>
public class MockCartRevalidationTests : MockCartFixture
{
    [Test]
    public async Task US_CART_04_S1_SoldOutLineFlaggedAndCheckoutBlocked()
    {
        await Control.ApplyScenarioAsync("cart-sold-out");

        var result = await Service.RevalidateAsync(RevalidationTrigger.CheckoutStart, CancellationToken.None);

        var butter = result.Cart.Lines.Single(l => l.MenuItemId == "butter-croissant");
        butter.Validation.Should().Be(CartLineValidation.SoldOut);
        butter.SuggestedSubstituteId.Should().NotBeNullOrEmpty();
        result.CanCheckout.Should().BeFalse();
        result.CheckoutBlockers.Should().Contain(CheckoutBlocker.InvalidLines);
    }

    [Test]
    public async Task US_CART_04_S2_PriceChangeShownWithNotice()
    {
        await Control.ApplyScenarioAsync("cart-price-changed");

        var cart = await CartAsync();
        var almond = cart.Lines.Single(l => l.MenuItemId == "almond-croissant");
        almond.UnitPrice.Should().Be(Money.Usd(4.75m));
        almond.PreviousUnitPrice.Should().Be(Money.Usd(4.50m));
        var notice = cart.Notices.Should().ContainSingle(n => n.Kind == CartNoticeKind.PriceChanged).Subject;

        await Service.DismissNoticeAsync(notice.NoticeId, CancellationToken.None);
        (await CartAsync()).Lines.Should().OnlyContain(l => l.PreviousUnitPrice == null);
    }

    [Test]
    public async Task US_CART_04_S2_SetPriceOverrideIsPickedUp()
    {
        await Control.ApplyScenarioAsync("cart-with-items");
        Control.SetPrice("elm-street", "sourdough-loaf", Money.Usd(9.50m));

        var result = await Service.RevalidateAsync(RevalidationTrigger.CartOpened, CancellationToken.None);

        result.Cart.Lines.Single(l => l.MenuItemId == "sourdough-loaf").UnitPrice.Should().Be(Money.Usd(9.50m));
    }

    [Test]
    public async Task US_CART_04_S3_StoreSwitchRevalidatesWithSummary()
    {
        await Control.ApplyScenarioAsync("cart-with-items");

        Messenger.Send(new PickupStoreChangedMessage("elm-street", "pike-place", PickupStoreChangeReason.UserChoice, Now));
        await WaitForAsync(async () => (await CartAsync()).Notices.Any(n => n.Kind == CartNoticeKind.StoreChanged));

        var cart = await CartAsync();
        cart.StoreId.Should().Be("pike-place");
        cart.Lines[0].UnitPrice.Should().Be(Money.Usd(5.85m), "Pike Place drinks cost $0.25 more");
        var notice = cart.Notices.Single(n => n.Kind == CartNoticeKind.StoreChanged);
        notice.Args[0].Should().Be("Pike Place");
        notice.Args[1].Should().Be("1");
    }

    [Test]
    public async Task US_CART_04_S4_UnavailableOptionFlagged()
    {
        await Control.ApplyScenarioAsync("cart-option-unavailable");
        (await CartAsync()).Lines[0].Validation.Should().Be(CartLineValidation.OptionUnavailable);
    }

    [Test]
    public async Task OfflineRevalidationKeepsLinesAndBlocks()
    {
        await Control.ApplyScenarioAsync("cart-with-items");
        Control.SetOffline(true);
        var result = await Service.RevalidateAsync(RevalidationTrigger.CheckoutStart, CancellationToken.None);
        result.CheckoutBlockers.Should().Contain(CheckoutBlocker.Offline);
        result.Cart.ItemCount.Should().Be(5);
    }

    private static async Task WaitForAsync(Func<Task<bool>> condition)
    {
        for (var i = 0; i < 50 && !await condition(); i++) await Task.Delay(20);
    }
}
