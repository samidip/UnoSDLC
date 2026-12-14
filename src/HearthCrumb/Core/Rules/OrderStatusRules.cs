using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>
/// Order Status state machine (data-model.md). US-ORDER-02, US-ORDER-06. ORDER-FR-007, ORDER-FR-008, ORDER-FR-016, D-07.
/// </summary>
public static partial class OrderStatusRules
{
    private static readonly IImmutableList<OrderStatus> PickupSteps =
        ImmutableList.Create(OrderStatus.Received, OrderStatus.Preparing, OrderStatus.ReadyForPickup, OrderStatus.PickedUp);

    private static readonly IImmutableList<OrderStatus> DeliverySteps =
        ImmutableList.Create(OrderStatus.Received, OrderStatus.Preparing, OrderStatus.OutForDelivery, OrderStatus.Delivered);

    /// <summary>Forward, one-step transitions of the state machine only. ORDER-FR-007.</summary>
    public static bool CanTransition(OrderStatus from, OrderStatus to) => (from, to) switch
    {
        // ORDER-FR-007
        (OrderStatus.Received, OrderStatus.Preparing) => true,
        // ORDER-FR-016, D-07: customer (or store) cancels while Received
        (OrderStatus.Received, OrderStatus.Cancelled) => true,
        (OrderStatus.Preparing, OrderStatus.ReadyForPickup) => true,
        (OrderStatus.ReadyForPickup, OrderStatus.PickedUp) => true,
        // R3 Delivery only (FCR-04, PD-08)
        (OrderStatus.Preparing, OrderStatus.OutForDelivery) => true,
        (OrderStatus.OutForDelivery, OrderStatus.Delivered) => true,
        _ => false,
    };

    /// <summary>
    /// Applies an event. Stale events (older <c>At</c>), repeats, backward moves and events after a terminal status are
    /// ignored so polling never moves the UI backward. A forward jump (a missed poll) is accepted; Cancelled is accepted
    /// from any active status because the store may cancel (reflected, not a customer action). ORDER-FR-007.
    /// </summary>
    public static Order Apply(Order order, OrderStatusEvent statusEvent)
    {
        // ORDER-FR-007
        if (statusEvent.At < order.UpdatedAt) return order;
        if (statusEvent.Status == order.Status || !IsActive(order.Status)) return order;
        var accepted = statusEvent.Status == OrderStatus.Cancelled
            || Rank(order.Fulfillment, statusEvent.Status) > Rank(order.Fulfillment, order.Status);
        if (!accepted) return order;
        return order with
        {
            Status = statusEvent.Status,
            History = order.History.Add(statusEvent),
            UpdatedAt = statusEvent.At,
        };
    }

    /// <summary>Customer cancellation only from Received. ORDER-FR-016, D-07.</summary>
    public static bool CanCancel(OrderStatus status) => status == OrderStatus.Received; // ORDER-FR-016

    /// <summary>Not PickedUp, Cancelled or Delivered. ORDER-FR-008.</summary>
    public static bool IsActive(OrderStatus status) =>
        status is not (OrderStatus.PickedUp or OrderStatus.Cancelled or OrderStatus.Delivered); // ORDER-FR-008

    /// <summary>The visible progress steps for a fulfillment method. ORDER-FR-007.</summary>
    public static IImmutableList<OrderStatus> Steps(FulfillmentMethod fulfillment) =>
        fulfillment == FulfillmentMethod.Delivery ? DeliverySteps : PickupSteps; // ORDER-FR-007

    /// <summary>The next step after <paramref name="status"/>, or null at the end / when terminal. ORDER-FR-007.</summary>
    public static OrderStatus? Next(OrderStatus status, FulfillmentMethod fulfillment)
    {
        if (!IsActive(status)) return null;
        var steps = Steps(fulfillment);
        var i = steps.IndexOf(status);
        return i >= 0 && i + 1 < steps.Count ? steps[i + 1] : null;
    }

    /// <summary>Per-step state for the progress indicator: Done, Current or Upcoming. ORDER-FR-007, NFR-A11Y-04.</summary>
    public static StepState GetStepState(OrderStatus current, OrderStatus step, FulfillmentMethod fulfillment)
    {
        if (current == OrderStatus.Cancelled) return step == OrderStatus.Received ? StepState.Done : StepState.Upcoming;
        var steps = Steps(fulfillment);
        var c = steps.IndexOf(current);
        var s = steps.IndexOf(step);
        if (s < c) return StepState.Done;
        if (s == c) return current is OrderStatus.PickedUp or OrderStatus.Delivered ? StepState.Done : StepState.Current;
        return StepState.Upcoming;
    }

    private static int Rank(FulfillmentMethod fulfillment, OrderStatus status) => Steps(fulfillment).IndexOf(status);
}

/// <summary>State of one progress step (US-ORDER-02 S1). Shown as text, never color alone (NFR-A11Y-04).</summary>
public enum StepState
{
    Done,
    Current,
    Upcoming,
}
