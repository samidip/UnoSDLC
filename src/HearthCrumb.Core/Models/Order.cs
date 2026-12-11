using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using HearthCrumb.Rules;

namespace HearthCrumb.Models;

/// <summary>
/// A submitted, paid request for items from a Pickup Store, with an Order Number shown to staff (glossary: Order).
/// Key: <see cref="OrderId"/>. ORDER-FR-002, ORDER-FR-003, ORDER-FR-004, ORDER-FR-006, ORDER-FR-007, ORDER-FR-009,
/// ORDER-FR-018, ORDER-FR-019.
/// </summary>
/// <param name="OrderNumber">e.g. <c>A142</c>; shown to staff.</param>
/// <param name="StoreName">Snapshot at submit (with address and phone). ORDER-FR-006, US-ORDER-06 S2.</param>
/// <param name="StoreAddress">Single-line snapshot at submit.</param>
/// <param name="StoreTimeZoneId">IANA id, snapshot of <c>Store.TimeZoneId</c> at submit; every order time is shown in this zone
/// (<see cref="StoreTime.ToStoreLocal(DateTimeOffset, string?)"/>). STORE-FR-004, SC-STORE-004 (PCR-01).</param>
/// <param name="MemberId">Null for Guest (D-02).</param>
/// <param name="Fulfillment"><see cref="FulfillmentMethod.Pickup"/> until R3 (D-01).</param>
/// <param name="Delivery">Required iff <see cref="FulfillmentMethod.Delivery"/>. ORDER-FR-018.</param>
/// <param name="Lines">1..; total quantity ≤ 100 (D-06).</param>
/// <param name="Total"><c>Subtotal − Discount + Tax (+ DeliveryFee)</c>; no tip (ORDER-FR-019, D-12).</param>
/// <param name="Status">Transitions via <see cref="OrderStatusRules"/>. ORDER-FR-007.</param>
/// <param name="History">Ordered by time.</param>
/// <param name="EstimatedReadyAt">ASAP estimate or slot start (SC-ORDER-004).</param>
/// <param name="PickupInstructions">Shown when Ready for Pickup (US-ORDER-02 S3).</param>
/// <param name="StatusToken">Read-only guest link token. ORDER-FR-009.</param>
/// <param name="DeliveryFee">R3 only (order-api.yaml); null for Pickup.</param>
public sealed partial record Order(
    [property: System.ComponentModel.DataAnnotations.Key] string OrderId,
    string OrderNumber,
    string StoreId,
    string StoreName,
    string StoreAddress,
    string StorePhone,
    string StoreTimeZoneId,
    CustomerContact Customer,
    string? MemberId,
    FulfillmentMethod Fulfillment,
    PickupTime PickupTime,
    DeliveryDetails? Delivery,
    IImmutableList<OrderLine> Lines,
    Money Subtotal,
    Money Discount,
    Money Tax,
    Money Total,
    Payment Payment,
    OrderStatus Status,
    IImmutableList<OrderStatusEvent> History,
    DateTimeOffset EstimatedReadyAt,
    string? PickupInstructions,
    string? StatusToken,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    Money? DeliveryFee = null)
{
    /// <summary>Customer may cancel only from Received (D-07). ORDER-FR-016.</summary>
    [JsonIgnore]
    public bool CanCancel => OrderStatusRules.CanCancel(Status);

    /// <summary>Not Picked Up, Cancelled or Delivered. ORDER-FR-008.</summary>
    [JsonIgnore]
    public bool IsActive => Status is not (OrderStatus.PickedUp or OrderStatus.Cancelled or OrderStatus.Delivered);
}

/// <summary>
/// Snapshot of a purchased line, created from a <see cref="CartLine"/> at submit; never mutated. Key: <see cref="LineId"/>.
/// </summary>
/// <param name="LineId">String on the wire (order-api.yaml); the mock uses the CartLine Guid's string form.</param>
/// <param name="Quantity">1..24 (D-06).</param>
/// <param name="Note">≤ 100 chars (CART-FR-013).</param>
public sealed partial record OrderLine(
    [property: System.ComponentModel.DataAnnotations.Key] string LineId,
    string MenuItemId,
    string ItemName,
    IImmutableList<OrderLineOption> SelectedOptions,
    int Quantity,
    string? Note,
    Money UnitPrice,
    Money LineTotal);

/// <summary>A chosen option snapshot on an Order Line.</summary>
public sealed record OrderLineOption(string Name, Money PriceDelta);

/// <summary>How the customer receives an order (glossary: Fulfillment Method). Delivery is R3 (D-01). ORDER-FR-018.</summary>
public enum FulfillmentMethod
{
    Pickup,
    Delivery,
}
