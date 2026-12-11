using HearthCrumb.Models;

namespace HearthCrumb.Services;

/// <summary>
/// Status stream, history, cancel, reorder. Publishes <c>EntityMessage&lt;Order&gt;</c> on submit, status change and
/// cancel. Owned by specs/005-order (data-model.md, F013).
/// </summary>
public partial interface IOrderService
{
    /// <summary>ORDER-FR-007, SC-ORDER-004.</summary>
    IAsyncEnumerable<Order> ObserveOrderAsync(string orderId, TimeSpan interval, CancellationToken ct);

    Task<Order> GetOrderAsync(string orderId, CancellationToken ct);

    /// <summary>Guest status link. ORDER-FR-009.</summary>
    Task<Order> GetOrderByLinkAsync(string statusToken, CancellationToken ct);

    /// <summary>Active-order banner and Home. ORDER-FR-008.</summary>
    IAsyncEnumerable<Order?> ObserveActiveOrderAsync(CancellationToken ct);

    /// <summary>ORDER-FR-012.</summary>
    Task<OrderPage> GetOrdersAsync(string? cursor, int limit, CancellationToken ct);

    /// <summary>Used by 001 (US-HOME-03).</summary>
    Task<Order?> GetLatestOrderAsync(CancellationToken ct);

    /// <summary>ORDER-FR-016, D-07.</summary>
    Task<CancelResult> CancelAsync(string orderId, CancellationToken ct);

    /// <summary>ORDER-FR-015.</summary>
    Task<ReorderPlan> GetReorderPlanAsync(string orderId, string storeId, CancellationToken ct);

    /// <summary>ORDER-FR-013.</summary>
    Task<Receipt> GetReceiptAsync(string orderId, CancellationToken ct);

    Task ResendConfirmationAsync(string orderId, string email, CancellationToken ct);

    /// <summary>ORDER-FR-014.</summary>
    Task ClaimGuestOrdersAsync(CancellationToken ct);

    /// <summary>US-ORDER-07.</summary>
    Task RegisterPushDeviceAsync(PushRegistration registration, CancellationToken ct);
}
