using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Services;

/// <summary>Quote, pickup slots, submit with an idempotency key. Owned by specs/005-order (data-model.md, F013).</summary>
public partial interface ICheckoutService
{
    /// <summary><c>POST /checkout/quote</c>. ORDER-FR-002.</summary>
    Task<CheckoutQuote> GetQuoteAsync(CheckoutDraft draft, CancellationToken ct);

    /// <summary><c>GET /stores/{storeId}/pickup-slots</c>. ORDER-FR-010.</summary>
    Task<IImmutableList<PickupSlot>> GetPickupSlotsAsync(string storeId, DateOnly date, CancellationToken ct);

    /// <summary><c>POST /checkout/orders</c> with <c>Idempotency-Key</c>. ORDER-FR-005, ORDER-FR-011.</summary>
    Task<SubmitResult> SubmitAsync(OrderSubmission submission, Guid idempotencyKey, CancellationToken ct);

    /// <summary><c>GET /checkout/attempts/{key}</c>. NFR-REL-03.</summary>
    Task<SubmitResult> ResolveAttemptAsync(Guid idempotencyKey, CancellationToken ct);

    /// <summary>R3. ORDER-FR-018.</summary>
    Task<DeliveryQuote> GetDeliveryQuoteAsync(string storeId, DeliveryDetails address, CancellationToken ct);
}
