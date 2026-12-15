namespace HearthCrumb.Models;

/// <summary>What Home's one primary action does for the Pickup Store. US-HOME-02, HOME-FR-005.</summary>
public enum StartOrderMode
{
    /// <summary>No Pickup Store: choose one first, then the Menu (S3).</summary>
    NoStore,

    /// <summary>Open: order for ASAP pickup (S1, S2).</summary>
    Asap,

    /// <summary>Closed with a next opening: scheduled pickup instead of ASAP (S4).</summary>
    Scheduled,

    /// <summary>Not taking app orders, or closed with no opening ahead: choose another store (edge case).</summary>
    Unavailable,
}

/// <summary>
/// Derived (not persisted). Home's store card, produced by <c>HomeStoreRules.Summarize</c>. Times carry the store's own UTC
/// offset, so their wall clock is the store's. US-HOME-02, HOME-FR-004.
/// </summary>
/// <param name="AsapEstimate">Set only when <see cref="Mode"/> is Asap.</param>
/// <param name="NextOpening">Set only when the store is closed and opens again within 14 days.</param>
/// <param name="UnavailableReason">The store's reason when it isn't accepting orders; null when closed until further notice.</param>
/// <param name="ClosesAt">Closing time while open (the card's "Open until 7:00 PM").</param>
/// <param name="IsClosingSoon">Open, but closing within <c>StoreHoursRules.ClosingSoonWindow</c>.</param>
public sealed record HomeStoreSummary(
    string? StoreId,
    string? StoreName,
    StartOrderMode Mode,
    bool IsOpen,
    TimeSpan? AsapEstimate,
    DateTimeOffset? NextOpening,
    string? UnavailableReason,
    DateTimeOffset? ClosesAt = null,
    bool IsClosingSoon = false)
{
    public static readonly HomeStoreSummary None = new(null, null, StartOrderMode.NoStore, false, null, null, null);
}
