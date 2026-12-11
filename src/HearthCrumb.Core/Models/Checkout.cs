using System.Collections.Immutable;

namespace HearthCrumb.Models;

/// <summary>State of a checkout attempt (R-02 reconciliation). ORDER-FR-005.</summary>
public enum AttemptState
{
    Pending,
    Succeeded,
    Declined,
    Conflict,
    InProgress,
    NotFound,
}

/// <summary>Why submit was refused with a conflict. ORDER-FR-001, ORDER-FR-011.</summary>
public enum CheckoutConflict
{
    SlotFull,
    QuoteChanged,
    StoreNotAccepting,
    CartInvalid,
}

/// <summary>Checkout form state.</summary>
public sealed record CheckoutDraft(
    string StoreId,
    string CartId,
    FulfillmentMethod Fulfillment,
    PickupTime PickupTime,
    CustomerContact? CustomerContact,
    PaymentMethodType? PaymentMethodType,
    DeliveryDetails? DeliveryDetails);

/// <summary>Server-priced quote for the Cart; no tip field (D-12). ORDER-FR-002, ORDER-FR-019.</summary>
/// <param name="StoreTimeZoneId">IANA id of the store; formats <see cref="AsapEstimate"/> on the store's clock (PCR-01, STORE-FR-004).</param>
public sealed record CheckoutQuote(
    string QuoteId,
    string StoreId,
    string StoreTimeZoneId,
    IImmutableList<OrderLine> Lines,
    Money Subtotal,
    Money Discount,
    Money Tax,
    Money? DeliveryFee,
    Money Total,
    DateTimeOffset AsapEstimate,
    DateTimeOffset ExpiresAt);

/// <summary>Body of <c>POST /checkout/orders</c>. The token is single-use and never persisted. ORDER-FR-005.</summary>
public sealed record OrderSubmission(
    string QuoteId,
    CustomerContact CustomerContact,
    PickupTime PickupTime,
    FulfillmentMethod Fulfillment,
    DeliveryDetails? DeliveryDetails,
    PaymentToken PaymentToken);

/// <summary>
/// A submit attempt, persisted in <c>IKeyValueStorage</c> key <c>order.pending-attempt</c> (R-02) so an unfinished
/// checkout is reconciled at startup (NFR-REL-03). ORDER-FR-005.
/// </summary>
public sealed record CheckoutAttempt(
    Guid IdempotencyKey,
    string QuoteId,
    string CartHash,
    DateTimeOffset CreatedAt,
    AttemptState State);

/// <summary>Result of submit or attempt resolution. ORDER-FR-005, ORDER-FR-011.</summary>
/// <param name="Replayed">True when the server returned a stored result for the idempotency key (SC-ORDER-002).</param>
/// <param name="NewQuote">With <see cref="CheckoutConflict.QuoteChanged"/>.</param>
public sealed record SubmitResult(
    AttemptState State,
    Order? Order,
    CheckoutConflict? Conflict,
    string? DeclineReason,
    bool Replayed,
    CheckoutQuote? NewQuote);

/// <summary>Delivery eligibility and price for an address (US-ORDER-08, R3). ORDER-FR-018.</summary>
public sealed record DeliveryQuote(
    bool IsEligible,
    string? ZoneId,
    Money? Fee,
    DateTimeOffset? WindowStart,
    DateTimeOffset? WindowEnd,
    bool SuggestPickup);
