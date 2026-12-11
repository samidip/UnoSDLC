using HearthCrumb.Data.Mock;
using HearthCrumb.Models;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Tests.Carts;

/// <summary>US-CART-03 S1, S4 and sign-out: the device Cart survives restarts, expires after 7 days (CART-FR-007, CART-FR-010). Task T046.</summary>
public class MockCartPersistenceTests : MockCartFixture
{
    [Test]
    public async Task US_CART_03_S1_GuestCartRestoredAfterRestart()
    {
        await Control.ApplyScenarioAsync("cart-with-items");

        using var restarted = Build(Cache);
        restarted.GetRequiredService<MockControl>().SetNow(Now);
        var cart = await restarted.GetRequiredService<MockCartService>().GetCartAsync(CancellationToken.None);

        cart!.Owner.Should().BeOfType<GuestOwner>();
        cart.Lines.Select(l => (l.MenuItemId, l.Quantity)).Should().Equal(("latte", 2), ("almond-croissant", 2), ("sourdough-loaf", 1));
    }

    [Test]
    public async Task US_CART_03_S4_CartUntouched7DaysClearedWithReason()
    {
        await Control.ApplyScenarioAsync("cart-expired");

        var cart = await CartAsync();
        cart.IsEmpty.Should().BeTrue();
        cart.Notices.Should().ContainSingle(n => n.Kind == CartNoticeKind.Expired);
    }

    [Test]
    public async Task CartTouched6DaysAgoIsKept()
    {
        await Control.ApplyScenarioAsync("cart-with-items");
        Control.SetNow(Now.AddDays(6));
        await Service.ReloadAsync(CancellationToken.None);
        (await CartAsync()).ItemCount.Should().Be(5);
    }

    [Test]
    public async Task OutboxSurvivesRestart()
    {
        await Control.ApplyScenarioAsync("cart-sign-in-merge");
        Control.SetOffline(true);
        await Service.AddLineAsync(Request("cinnamon-roll", "Cinnamon roll", 1, 4.25m), CancellationToken.None);
        Cache.Contains(MockCartService.OutboxKey).Should().BeTrue();

        using var restarted = Build(Cache);
        var control = restarted.GetRequiredService<MockControl>();
        control.SetNow(Now);
        control.SignInAs("maya");
        var service = restarted.GetRequiredService<MockCartService>();
        (await service.GetCartAsync(CancellationToken.None))!.Lines.Should().Contain(l => l.MenuItemId == "cinnamon-roll");
    }

    [Test]
    public async Task SignOutResetsToAnEmptyGuestCart()
    {
        await Control.ApplyScenarioAsync("cart-sign-in-merge");
        await Service.OnSignedOutAsync(CancellationToken.None);

        var cart = await CartAsync();
        cart.IsEmpty.Should().BeTrue();
        cart.Owner.Should().BeOfType<GuestOwner>();
    }
}
