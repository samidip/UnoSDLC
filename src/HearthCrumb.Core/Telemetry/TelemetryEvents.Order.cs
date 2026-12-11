namespace HearthCrumb.Telemetry;

/// <summary>Telemetry events for specs/005-order (from contracts/ui-contract.md). No personal or payment data.</summary>
public static partial class TelemetryEvents
{
    /// <summary>SC-ORDER-001 (start of timer), US-ORDER-01. Properties: storeId, isGuest, cartItemCount.</summary>
    public const string OrderCheckoutStarted = "order_checkout_started";

    /// <summary>SC-ORDER-003, SC-ORDER-001. Properties: orderId, isGuest, method, pickupKind, durationMs (start → success).</summary>
    public const string OrderSubmitSucceeded = "order_submit_succeeded";

    /// <summary>SC-ORDER-003. Properties: reasonCode (declined/conflict/network), method.</summary>
    public const string OrderSubmitFailed = "order_submit_failed";

    /// <summary>SC-ORDER-002. Properties: replayed=true.</summary>
    public const string OrderSubmitReplayed = "order_submit_replayed";

    /// <summary>SC-ORDER-002, NFR-REL-03. Properties: state.</summary>
    public const string OrderAttemptReconciled = "order_attempt_reconciled";

    /// <summary>US-ORDER-01 S4. Properties: method, platform.</summary>
    public const string OrderWalletUnavailable = "order_wallet_unavailable";

    /// <summary>US-ORDER-01 S8. Properties: (guest accepted Save details).</summary>
    public const string OrderDetailsSaved = "order_details_saved";

    /// <summary>US-ORDER-02. Properties: orderId, status, source (confirmation/banner/link/notification).</summary>
    public const string OrderStatusViewed = "order_status_viewed";

    /// <summary>SC-ORDER-004. Properties: orderId, from, to, estimatedReadyAt, at.</summary>
    public const string OrderStatusUpdated = "order_status_updated";

    /// <summary>US-ORDER-02 S5. Properties: valid.</summary>
    public const string OrderLinkOpened = "order_link_opened";

    /// <summary>US-ORDER-03. Properties: daysAhead, slotTime.</summary>
    public const string OrderSlotSelected = "order_slot_selected";

    /// <summary>US-ORDER-03 S5. Properties: .</summary>
    public const string OrderSlotConflicted = "order_slot_conflicted";

    /// <summary>US-ORDER-03 S4. Properties: .</summary>
    public const string OrderCalendarAdded = "order_calendar_added";

    /// <summary>US-ORDER-04. Properties: pagesLoaded.</summary>
    public const string OrderHistoryViewed = "order_history_viewed";

    /// <summary>US-ORDER-04 S3. Properties: action (save/print/share).</summary>
    public const string OrderReceiptShared = "order_receipt_shared";

    /// <summary>US-ORDER-05. Properties: mode, addedCount, unavailableCount, storeChanged.</summary>
    public const string OrderReorderCompleted = "order_reorder_completed";

    /// <summary>US-ORDER-06. Properties: refundOutcome / reason.</summary>
    public const string OrderCancelSucceeded = "order_cancel_succeeded";

    /// <summary>US-ORDER-06. Properties: refundOutcome / reason.</summary>
    public const string OrderCancelRefused = "order_cancel_refused";

    /// <summary>SC-ORDER-005. Properties: orderId, latencyMs (sentAt → opened).</summary>
    public const string OrderNotificationOpened = "order_notification_opened";

    /// <summary>US-ORDER-07 S4. Properties: granted.</summary>
    public const string OrderNotificationPrompted = "order_notification_prompted";

    /// <summary>US-ORDER-07 S4. Properties: granted.</summary>
    public const string OrderNotificationDecided = "order_notification_decided";

    /// <summary>US-ORDER-08. Properties: eligible.</summary>
    public const string OrderDeliveryQuoted = "order_delivery_quoted";
}
