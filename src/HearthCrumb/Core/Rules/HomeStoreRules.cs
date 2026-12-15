using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>
/// Home's store card and what "Start order" does (US-HOME-02). Pure: time comes in as an argument; hours come from
/// <see cref="StoreHoursRules"/> (003) in the store's own time zone. HOME-FR-004, HOME-FR-005, HOME-FR-006.
/// </summary>
public static class HomeStoreRules
{
    /// <summary>How often Home re-evaluates the card, so the estimate and open/closed stay current (research R-05).</summary>
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(5);

    public static HomeStoreSummary Summarize(Store? store, DateTimeOffset now)
    {
        // HOME-FR-005: no Pickup Store routes through store selection
        if (store is null) return HomeStoreSummary.None;

        var status = StoreHoursRules.GetStatus(store, now);
        var isOpen = status.State != StoreOpenState.Closed;
        var nextOpening = InStoreZone(status.NextOpenLocal, store);
        var summary = new HomeStoreSummary(
            store.Id,
            store.Name,
            StartOrderMode.Unavailable,
            isOpen,
            null,
            nextOpening,
            null,
            InStoreZone(status.ClosesAtLocal, store),
            status.State == StoreOpenState.ClosingSoon);

        // HOME-FR-006: not accepting orders wins over the hours; the card offers another store
        if (!store.IsAcceptingOrders) return summary with { UnavailableReason = store.NotAcceptingOrdersReason };

        // HOME-FR-004: open → ASAP estimate; closed → next opening; nothing to schedule for → unavailable
        if (isOpen) return summary with { Mode = StartOrderMode.Asap, AsapEstimate = TimeSpan.FromMinutes(store.AsapEstimateMinutes) };
        return nextOpening is null ? summary : summary with { Mode = StartOrderMode.Scheduled };
    }

    /// <summary>A store-local wall-clock time with the store's UTC offset at that time.</summary>
    private static DateTimeOffset? InStoreZone(DateTime? local, Store store)
    {
        if (local is not { } time) return null;
        StoreHoursRules.TryGetZone(store.TimeZoneId, out var zone);
        return new DateTimeOffset(time, zone.GetUtcOffset(time));
    }
}
