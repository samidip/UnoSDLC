using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Order.OrderTestData;

namespace HearthCrumb.Core.Tests.Order;

/// <summary>US-ORDER-02: the Order Status state machine. ORDER-FR-007, ORDER-FR-008, ORDER-FR-016, D-07.</summary>
public class OrderStatusRulesTests
{
    private static readonly (OrderStatus From, OrderStatus To)[] Allowed =
    [
        (OrderStatus.Received, OrderStatus.Preparing),
        (OrderStatus.Received, OrderStatus.Cancelled),
        (OrderStatus.Preparing, OrderStatus.ReadyForPickup),
        (OrderStatus.ReadyForPickup, OrderStatus.PickedUp),
        (OrderStatus.Preparing, OrderStatus.OutForDelivery),
        (OrderStatus.OutForDelivery, OrderStatus.Delivered),
    ];

    [Test]
    public void US_ORDER_02_S2_OnlyStateMachineTransitionsAreAllowed()
    {
        foreach (var from in Enum.GetValues<OrderStatus>())
        foreach (var to in Enum.GetValues<OrderStatus>())
        {
            OrderStatusRules.CanTransition(from, to).Should().Be(Allowed.Contains((from, to)), $"{from} → {to}");
        }
    }

    [Test]
    public void US_ORDER_02_S1_PickupHasFourLabeledSteps() =>
        OrderStatusRules.Steps(FulfillmentMethod.Pickup).Should()
            .Equal(OrderStatus.Received, OrderStatus.Preparing, OrderStatus.ReadyForPickup, OrderStatus.PickedUp);

    [Test]
    public void US_ORDER_02_S1_StepStatesDoneCurrentUpcoming()
    {
        OrderStatusRules.GetStepState(OrderStatus.Preparing, OrderStatus.Received, FulfillmentMethod.Pickup).Should().Be(StepState.Done);
        OrderStatusRules.GetStepState(OrderStatus.Preparing, OrderStatus.Preparing, FulfillmentMethod.Pickup).Should().Be(StepState.Current);
        OrderStatusRules.GetStepState(OrderStatus.Preparing, OrderStatus.PickedUp, FulfillmentMethod.Pickup).Should().Be(StepState.Upcoming);
        OrderStatusRules.GetStepState(OrderStatus.PickedUp, OrderStatus.PickedUp, FulfillmentMethod.Pickup).Should().Be(StepState.Done);
    }

    [Test]
    public void US_ORDER_02_S2_ApplyMovesForward()
    {
        var order = OrderStatusRules.Apply(AnOrder(), new OrderStatusEvent(OrderStatus.Preparing, Morning.AddMinutes(2), StatusEventSource.Store));
        order.Status.Should().Be(OrderStatus.Preparing);
        order.History.Should().HaveCount(2);
        order.UpdatedAt.Should().Be(Morning.AddMinutes(2));
    }

    [Test]
    public void US_ORDER_02_S2_ApplyIgnoresStaleEvents()
    {
        var order = AnOrder(OrderStatus.Preparing, Morning.AddMinutes(5));
        OrderStatusRules.Apply(order, new OrderStatusEvent(OrderStatus.ReadyForPickup, Morning.AddMinutes(4), StatusEventSource.Store))
            .Should().BeSameAs(order);
    }

    [Test]
    public void US_ORDER_02_S2_ApplyNeverMovesBackward()
    {
        var order = AnOrder(OrderStatus.ReadyForPickup);
        OrderStatusRules.Apply(order, new OrderStatusEvent(OrderStatus.Preparing, Morning.AddMinutes(9), StatusEventSource.Store))
            .Should().BeSameAs(order);
    }

    [Test]
    public void US_ORDER_02_S2_ApplyAcceptsAForwardJumpFromAMissedPoll() =>
        OrderStatusRules.Apply(AnOrder(), new OrderStatusEvent(OrderStatus.ReadyForPickup, Morning.AddMinutes(9), StatusEventSource.Store))
            .Status.Should().Be(OrderStatus.ReadyForPickup);

    [Test]
    public void US_ORDER_02_S2_ApplyIgnoresEventsAfterPickedUp()
    {
        var order = AnOrder(OrderStatus.PickedUp);
        OrderStatusRules.Apply(order, new OrderStatusEvent(OrderStatus.Cancelled, Morning.AddMinutes(9), StatusEventSource.Store))
            .Should().BeSameAs(order);
    }

    [Test]
    public void US_ORDER_02_S2_NextFollowsTheSteps()
    {
        OrderStatusRules.Next(OrderStatus.Received, FulfillmentMethod.Pickup).Should().Be(OrderStatus.Preparing);
        OrderStatusRules.Next(OrderStatus.ReadyForPickup, FulfillmentMethod.Pickup).Should().Be(OrderStatus.PickedUp);
        OrderStatusRules.Next(OrderStatus.PickedUp, FulfillmentMethod.Pickup).Should().BeNull();
        OrderStatusRules.Next(OrderStatus.Cancelled, FulfillmentMethod.Pickup).Should().BeNull();
    }

    [TestCase(OrderStatus.Received, true)]
    [TestCase(OrderStatus.Preparing, true)]
    [TestCase(OrderStatus.ReadyForPickup, true)]
    [TestCase(OrderStatus.PickedUp, false)]
    [TestCase(OrderStatus.Cancelled, false)]
    [TestCase(OrderStatus.Delivered, false)]
    public void US_ORDER_02_S4_ActiveUntilPickedUpOrCancelled(OrderStatus status, bool active)
    {
        OrderStatusRules.IsActive(status).Should().Be(active);
        AnOrder(status).IsActive.Should().Be(active);
    }

    [TestCase(OrderStatus.Received, true)]
    [TestCase(OrderStatus.Preparing, false)]
    [TestCase(OrderStatus.ReadyForPickup, false)]
    [TestCase(OrderStatus.PickedUp, false)]
    [TestCase(OrderStatus.Cancelled, false)]
    public void CanCancel_OnlyWhileReceived_D07(OrderStatus status, bool expected) =>
        AnOrder(status).CanCancel.Should().Be(expected);
}
