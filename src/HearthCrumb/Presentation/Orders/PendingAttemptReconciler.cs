using HearthCrumb.Abstractions;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;

namespace HearthCrumb.Presentation.Orders;

/// <summary>
/// Persists the in-flight checkout attempt (research R-02) and, at startup (F045 order 300), reconciles an attempt left
/// unfinished by a lost connection or a killed app: Succeeded → the Cart is cleared and the order shows in the
/// ActiveOrderBanner; Declined → forgotten; NotFound / unknown → kept so the next Place order reuses the same key.
/// US-ORDER-01 S7. ORDER-FR-005, NFR-REL-03.
/// </summary>
public sealed class PendingAttemptReconciler(IServiceProvider services, IOfflineCache cache, ITelemetry telemetry, ILogger<PendingAttemptReconciler> logger)
    : IStartupTask
{
    /// <summary>The plan names <c>IKeyValueStorage</c> <c>order.pending-attempt</c>; the foundation's durable store is IOfflineCache.</summary>
    public const string CacheKey = "order/pending-attempt";

    public int Order => 300;

    public static async ValueTask<CheckoutAttempt?> LoadAsync(IOfflineCache cache, CancellationToken ct) =>
        (await cache.GetAsync<CheckoutAttempt>(CacheKey, ct))?.Value;

    public static ValueTask SaveAsync(IOfflineCache cache, CheckoutAttempt attempt, CancellationToken ct) => cache.SetAsync(CacheKey, attempt, ct);

    public static ValueTask ClearAsync(IOfflineCache cache, CancellationToken ct) => cache.RemoveAsync(CacheKey, ct);

    public async ValueTask RunAsync(CancellationToken ct)
    {
        if (await LoadAsync(cache, ct) is not { } attempt) return;
        if (services.GetService<ICheckoutService>() is not { } checkout) return;
        try
        {
            var result = await checkout.ResolveAttemptAsync(attempt.IdempotencyKey, ct);
            telemetry.Track(TelemetryEvents.OrderAttemptReconciled, new Dictionary<string, object?> { ["state"] = result.State.ToString() });
            switch (result.State)
            {
                case AttemptState.Succeeded:
                    if (services.GetService<ICartService>() is { } cart) await cart.ClearAsync(ct);
                    await ClearAsync(cache, ct);
                    break;
                case AttemptState.Declined:
                    await ClearAsync(cache, ct);
                    break;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Unknown outcome: keep the attempt; Checkout reuses its key, so no second order or charge.
            logger.LogWarning(ex, "Could not reconcile the pending checkout attempt");
        }
    }
}
