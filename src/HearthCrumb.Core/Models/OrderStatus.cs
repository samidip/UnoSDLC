namespace HearthCrumb.Models;

/// <summary>Order lifecycle stage (glossary: Order Status). Transitions via <c>OrderStatusRules</c>. ORDER-FR-007.</summary>
public enum OrderStatus
{
    Received,
    Preparing,
    ReadyForPickup,
    PickedUp,
    Cancelled,
    /// <summary>R3 Delivery only (FCR-04, gated PD-08).</summary>
    OutForDelivery,
    /// <summary>R3 Delivery only (FCR-04, gated PD-08).</summary>
    Delivered,
}

/// <summary>Who produced a status event.</summary>
public enum StatusEventSource
{
    System,
    Store,
}

/// <summary>One entry in an Order's status history. ORDER-FR-007.</summary>
public sealed record OrderStatusEvent(OrderStatus Status, DateTimeOffset At, StatusEventSource Source);
