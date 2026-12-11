namespace HearthCrumb.Telemetry;

/// <summary>Telemetry events for specs/004-cart (from contracts/ui-contract.md). No personal or payment data.</summary>
public static partial class TelemetryEvents
{
    /// <summary>US-CART-01. Properties: menuItemId, quantity, outcome (Added/Merged), itemCount.</summary>
    public const string CartLineAdded = "cart_line_added";

    /// <summary>CART-FR-015. Properties: source (command/request/server).</summary>
    public const string CartAddDuplicateIgnored = "cart_add_duplicate_ignored";

    /// <summary>US-CART-01 S4, D-06. Properties: limit (line/cart).</summary>
    public const string CartLimitReached = "cart_limit_reached";

    /// <summary>US-CART-02, SC-CART-001 (005 compares cartHash at submit). Properties: lineCount, itemCount, cartHash.</summary>
    public const string CartReviewOpened = "cart_review_opened";

    /// <summary>US-CART-02 S2. Properties: from, to.</summary>
    public const string CartLineQuantityChanged = "cart_line_quantity_changed";

    /// <summary>US-CART-02 S3. Properties: menuItemId, merged.</summary>
    public const string CartLineEdited = "cart_line_edited";

    /// <summary>US-CART-02 S4. Properties: menuItemId.</summary>
    public const string CartLineRemoved = "cart_line_removed";

    /// <summary>US-CART-02 S4. Properties: menuItemId.</summary>
    public const string CartLineRestored = "cart_line_restored";

    /// <summary>SC-CART-004. Properties: durationMs, lineCount, itemCount.</summary>
    public const string CartEditSessionCompleted = "cart_edit_session_completed";

    /// <summary>US-CART-03 S1. Properties: ownerKind, lineCount.</summary>
    public const string CartRestored = "cart_restored";

    /// <summary>SC-CART-003, US-CART-03 S2. Properties: latencyMs (server UpdatedAt → applied).</summary>
    public const string CartSyncApplied = "cart_sync_applied";

    /// <summary>US-CART-03, edge case Offline. Properties: linesAffected.</summary>
    public const string CartSyncConflict = "cart_sync_conflict";

    /// <summary>US-CART-03 S3. Properties: combinedLines, addedLines, capped, dropped.</summary>
    public const string CartMerged = "cart_merged";

    /// <summary>US-CART-03 S4. Properties: ageDays.</summary>
    public const string CartExpiredCleared = "cart_expired_cleared";

    /// <summary>US-CART-04, CART-FR-011. Properties: trigger, flaggedCount, priceChangedCount.</summary>
    public const string CartRevalidationCompleted = "cart_revalidation_completed";

    /// <summary>SC-CART-002. Properties: reasons, trigger.</summary>
    public const string CartCheckoutBlocked = "cart_checkout_blocked";

    /// <summary>US-CART-04 S1. Properties: fromItemId, toItemId.</summary>
    public const string CartSubstituteUsed = "cart_substitute_used";

    /// <summary>US-CART-05. Properties: length.</summary>
    public const string CartNoteSaved = "cart_note_saved";

    /// <summary>US-CART-06. Properties: reason.</summary>
    public const string CartPromoApplied = "cart_promo_applied";

    /// <summary>US-CART-06. Properties: reason.</summary>
    public const string CartPromoRejected = "cart_promo_rejected";

    /// <summary>US-CART-06. Properties: reason.</summary>
    public const string CartPromoRemoved = "cart_promo_removed";
}
