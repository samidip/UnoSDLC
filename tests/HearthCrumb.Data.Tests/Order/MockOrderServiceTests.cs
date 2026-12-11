using HearthCrumb.Data.Mock;
using HearthCrumb.Models;

namespace HearthCrumb.Data.Tests.Order;

/// <summary>US-ORDER-02: live status, active order, guest link. ORDER-FR-007, ORDER-FR-008, ORDER-FR-009.</summary>
public class MockOrderServiceTests : OrderFixture
{
    [Test]
    public async Task US_ORDER_02_S1_ActiveOrderScenarioSeedsA142AtElmStreet()
    {
        await Control.ApplyScenarioAsync("active-order");
        Control.SetNow(Morning);
        var order = await Orders.GetOrderAsync(MockOrderBackOffice.ActiveOrderId, default);
        order.OrderNumber.Should().Be("A142");
        order.StoreName.Should().Be("Elm Street");
        order.Status.Should().Be(OrderStatus.Received);
        order.IsActive.Should().BeTrue();
    }

    [Test]
    public async Task US_ORDER_02_S2_StatusStreamYieldsTheNewStatusAfterAdvance()
    {
        await Control.ApplyScenarioAsync("active-order");
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var e = Orders.ObserveOrderAsync(MockOrderBackOffice.ActiveOrderId, TimeSpan.FromSeconds(15), cts.Token).GetAsyncEnumerator(cts.Token);

        (await e.MoveNextAsync()).Should().BeTrue();
        e.Current.Status.Should().Be(OrderStatus.Received);

        Control.AdvanceOrderStatus().Should().BeTrue();
        (await e.MoveNextAsync()).Should().BeTrue("the change arrives without waiting for the 15 s poll");
        e.Current.Status.Should().Be(OrderStatus.Preparing);
    }

    [Test]
    public async Task US_ORDER_02_S2_AdvanceScenarioMovesOneStep()
    {
        await Control.ApplyScenarioAsync("active-order");
        await Control.ApplyScenarioAsync("order-advance-status");
        (await Orders.GetOrderAsync(MockOrderBackOffice.ActiveOrderId, default)).Status.Should().Be(OrderStatus.Preparing);
    }

    [Test]
    public async Task US_ORDER_02_S3_ReadyForPickupHasPickupInstructions()
    {
        await Control.ApplyScenarioAsync("order-ready");
        var order = await Orders.GetOrderAsync(MockOrderBackOffice.ActiveOrderId, default);
        order.Status.Should().Be(OrderStatus.ReadyForPickup);
        order.PickupInstructions.Should().Contain("#A142");
    }

    [Test]
    public async Task US_ORDER_02_S4_ActiveOrderBecomesNullAfterPickedUp()
    {
        await Control.ApplyScenarioAsync("order-ready");
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var e = Orders.ObserveActiveOrderAsync(cts.Token).GetAsyncEnumerator(cts.Token);

        (await e.MoveNextAsync()).Should().BeTrue();
        e.Current!.OrderNumber.Should().Be("A142");

        Control.AdvanceOrderStatus();
        (await e.MoveNextAsync()).Should().BeTrue();
        e.Current.Should().BeNull("a Picked Up order is no longer active");
        Control.AdvanceOrderStatus().Should().BeFalse("Picked Up is the last step");
    }

    [Test]
    public async Task US_ORDER_02_S5_GuestLinkOpensWithoutSignIn()
    {
        await Control.ApplyScenarioAsync("active-order");
        Control.SignedInMemberId.Should().BeNull();
        var order = await Orders.GetOrderByLinkAsync(MockOrderBackOffice.ActiveOrderToken, default);
        order.OrderNumber.Should().Be("A142");
        await FluentActions.Awaiting(() => Orders.GetOrderByLinkAsync("gst_unknown_token_000000000", default))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    [Test]
    public async Task US_ORDER_02_S2_OfflinePollKeepsTheLastKnownStatus()
    {
        await Control.ApplyScenarioAsync("active-order");
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var e = Orders.ObserveOrderAsync(MockOrderBackOffice.ActiveOrderId, TimeSpan.FromMilliseconds(50), cts.Token).GetAsyncEnumerator(cts.Token);
        (await e.MoveNextAsync()).Should().BeTrue();

        Control.SetOffline(true);
        Control.AdvanceOrderStatus();
        await Task.Delay(200);
        Control.SetOffline(false);

        (await e.MoveNextAsync()).Should().BeTrue("the stream survives offline polls");
        e.Current.Status.Should().Be(OrderStatus.Preparing);
    }

    [Test]
    public async Task ResetDeviceState_ClearsOrders()
    {
        await Control.ApplyScenarioAsync("active-order");
        await Control.ResetDeviceStateAsync();
        BackOffice.Orders.Should().BeEmpty();
    }
}
