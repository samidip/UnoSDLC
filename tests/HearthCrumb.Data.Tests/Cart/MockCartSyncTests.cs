using HearthCrumb.Data.Mock;
using HearthCrumb.Models;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Tests.Carts;

/// <summary>US-CART-02/03: Member sync with MockCartServer, merge on sign-in, offline outbox (CART-FR-008, CART-FR-009). Task T047.</summary>
public class MockCartSyncTests : MockCartFixture
{
    private MockCartServer Server => Sp.GetRequiredService<MockCartServer>();

    [Test]
    public async Task US_CART_03_S3_SignInMergesAndSummarizes()
    {
        await Control.ApplyScenarioAsync("cart-sign-in-merge");

        var cart = await CartAsync();
        cart.Owner.Should().Be(new MemberOwner("maya"));
        cart.Lines.Select(l => (l.MenuItemId, l.Quantity)).Should().Equal(("latte", 3), ("almond-croissant", 3), ("sourdough-loaf", 1));
        var notice = cart.Notices.Should().ContainSingle(n => n.Kind == CartNoticeKind.Merged).Subject;
        notice.Args.Should().Equal("2", "1", "", "");
        Server.Get("maya")!.Lines.Sum(l => l.Quantity).Should().Be(7, "the merged Cart is saved to the account");
    }

    [Test]
    public async Task MergeIsIdempotent()
    {
        await Control.ApplyScenarioAsync("cart-sign-in-merge");
        var again = await Service.MergeOnSignInAsync(CancellationToken.None);
        again.HasChanges.Should().BeFalse();
        (await CartAsync()).ItemCount.Should().Be(7);
    }

    [Test]
    public async Task US_CART_03_S2_RemoteChangeAppliedWithinOnePoll()
    {
        await Control.ApplyScenarioAsync("cart-sign-in-merge");
        var id = (await CartAsync()).CartId;
        Messages.Clear();

        Control.SimulateRemoteCartChange("maya", "cinnamon-roll", 2);
        await Service.SyncNowAsync();

        var cart = await CartAsync();
        cart.CartId.Should().Be(id);
        cart.Lines.Should().Contain(l => l.MenuItemId == "cinnamon-roll" && l.Quantity == 2);
        Messages.OfType<Uno.Extensions.Reactive.Messaging.EntityMessage<Models.Cart>>().Should().NotBeEmpty();
    }

    [Test]
    public async Task LocalEditsReachTheServer()
    {
        await Control.ApplyScenarioAsync("cart-sign-in-merge");
        var latte = (await CartAsync()).Lines[0];

        await Service.SetQuantityAsync(latte.LineId, 5, CancellationToken.None);

        Server.Get("maya")!.Lines.Single(l => l.LineId == latte.LineId).Quantity.Should().Be(5);
    }

    [Test]
    public async Task OfflineEditsAreFlushedInOrderOnReconnect()
    {
        await Control.ApplyScenarioAsync("cart-sign-in-merge");
        Control.SetOffline(true);
        await Service.AddLineAsync(Request("cinnamon-roll", "Cinnamon roll", 1, 4.25m), CancellationToken.None);
        var roll = (await CartAsync()).Lines.Single(l => l.MenuItemId == "cinnamon-roll");
        await Service.SetQuantityAsync(roll.LineId, 3, CancellationToken.None);
        Server.Get("maya")!.Lines.Should().NotContain(l => l.MenuItemId == "cinnamon-roll");

        Control.SetOffline(false);
        await Service.SyncNowAsync();

        Server.Get("maya")!.Lines.Single(l => l.MenuItemId == "cinnamon-roll").Quantity.Should().Be(3);
        Cache.Contains(MockCartService.OutboxKey).Should().BeFalse();
    }

    [Test]
    public async Task RemoteChangeOverridingAPendingEditRaisesASyncConflictNotice()
    {
        await Control.ApplyScenarioAsync("cart-sign-in-merge");
        var latte = (await CartAsync()).Lines[0];
        Control.SetOffline(true);
        await Service.SetQuantityAsync(latte.LineId, 4, CancellationToken.None);
        Control.SetNow(Now.AddMinutes(1));
        Control.SimulateRemoteCartChange("maya", "latte", 9);

        Control.SetOffline(false);
        await Service.SyncNowAsync();

        var cart = await CartAsync();
        cart.Lines[0].Quantity.Should().Be(9);
        cart.Notices.Should().Contain(n => n.Kind == CartNoticeKind.SyncConflict);
    }
}
