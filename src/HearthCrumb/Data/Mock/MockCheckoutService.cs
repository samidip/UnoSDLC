using System.Collections.Immutable;
using HearthCrumb.Models;
using HearthCrumb.Services;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// Mock <see cref="ICheckoutService"/> over <see cref="MockOrderBackOffice"/>. US-ORDER-01 (WI-ORDER-01a).
/// ORDER-FR-001, ORDER-FR-002, ORDER-FR-005, NFR-REL-03.
/// </summary>
public sealed class MockCheckoutService(MockControl control, MockOrderBackOffice backOffice, IServiceProvider services) : ICheckoutService
{
    private const string Area = "ORDER";

    /// <summary>Quotes the device's Cart for the draft's store. ORDER-FR-002.</summary>
    public async Task<CheckoutQuote> GetQuoteAsync(CheckoutDraft draft, CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        // Resolved per call: ICartService is 004's, registered by its own AddCartMock.
        var cart = (ICartService?)services.GetService(typeof(ICartService))
            ?? throw new InvalidOperationException("ICartService is not registered (004-cart).");
        var current = await cart.GetCartAsync(ct);
        if (current is null || current.IsEmpty || current.CartId != draft.CartId)
            throw new InvalidOperationException("The Cart changed; return to the Cart.");
        var store = await backOffice.GetStoreAsync(draft.StoreId, ct);
        return backOffice.CreateQuote(current, store);
    }

    /// <summary>Scheduled pickup is US-ORDER-03 (I5): no slots yet.</summary>
    public async Task<IImmutableList<PickupSlot>> GetPickupSlotsAsync(string storeId, DateOnly date, CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        return ImmutableList<PickupSlot>.Empty;
    }

    /// <summary>ORDER-FR-005, NFR-REL-03.</summary>
    public async Task<SubmitResult> SubmitAsync(OrderSubmission submission, Guid idempotencyKey, CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        return await backOffice.SubmitAsync(submission, idempotencyKey, ct);
    }

    /// <summary>NFR-REL-03.</summary>
    public async Task<SubmitResult> ResolveAttemptAsync(Guid idempotencyKey, CancellationToken ct)
    {
        await control.SimulateRequestAsync(Area, ct);
        return backOffice.ResolveAttempt(idempotencyKey);
    }

    /// <summary>R3 (US-ORDER-08, PD-08).</summary>
    public Task<DeliveryQuote> GetDeliveryQuoteAsync(string storeId, DeliveryDetails address, CancellationToken ct) =>
        throw new NotSupportedException("Delivery is R3 (PD-08).");
}
