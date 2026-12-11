namespace HearthCrumb.Telemetry
{
    /// <summary>Product telemetry seam (Constitution VII). Implementations must honor IAnalyticsConsent (NFR-OBS-03).</summary>
    public interface ITelemetry
    {
        void Track(string eventName, IReadOnlyDictionary<string, object?>? properties = null);

        void TrackError(string eventName, Exception exception, IReadOnlyDictionary<string, object?>? properties = null);
    }

    /// <summary>Analytics consent flag. Set by 006 Settings; on by default per PD-13 / DD-08.</summary>
    public interface IAnalyticsConsent
    {
        bool IsGranted { get; }

        void Set(bool granted);
    }

    /// <summary>Event names, snake_case area_object_action. One partial class per area.</summary>
    public static partial class TelemetryEvents
    {
        public const string AppLaunched = "app_launch_started";
        public const string AppContentShown = "app_content_shown";
        public const string ShellTabSelected = "shell_tab_selected";
        public const string AppConnectivityChanged = "app_connectivity_changed";
        public const string AppErrorShown = "app_error_shown";

        // Account
        public const string AcctPreferencesUpdated = "acct_preferences_updated";
        public const string AcctAnalyticsConsentGranted = "acct_analytics_consent_granted";

        // Cart
        public const string CartLineAdded = "cart_line_added";
        public const string CartAddDuplicateIgnored = "cart_add_duplicate_ignored";
        public const string CartLimitReached = "cart_limit_reached";
        public const string CartReviewOpened = "cart_review_opened";
        public const string CartLineQuantityChanged = "cart_line_quantity_changed";
        public const string CartLineEdited = "cart_line_edited";
        public const string CartLineRemoved = "cart_line_removed";
        public const string CartLineRestored = "cart_line_restored";
        public const string CartEditSessionCompleted = "cart_edit_session_completed";
        public const string CartRestored = "cart_restored";
        public const string CartSyncApplied = "cart_sync_applied";
        public const string CartSyncConflict = "cart_sync_conflict";
        public const string CartMerged = "cart_merged";
        public const string CartExpiredCleared = "cart_expired_cleared";
        public const string CartRevalidationCompleted = "cart_revalidation_completed";
        public const string CartCheckoutBlocked = "cart_checkout_blocked";
        public const string CartSubstituteUsed = "cart_substitute_used";
        public const string CartNoteSaved = "cart_note_saved";
        public const string CartPromoApplied = "cart_promo_applied";
        public const string CartPromoRejected = "cart_promo_rejected";
        public const string CartPromoRemoved = "cart_promo_removed";

        // Menu
        public const string MenuScreenViewed = "menu_screen_viewed";
        public const string MenuCategorySelected = "menu_category_selected";
        public const string MenuListScrolled = "menu_list_scrolled";
        public const string MenuItemViewed = "menu_item_viewed";
        public const string MenuAllergensViewed = "menu_allergens_viewed";
        public const string MenuOptionChanged = "menu_option_changed";
        public const string MenuQuantityLimited = "menu_quantity_limited";
        public const string MenuItemAddBlocked = "menu_item_add_blocked";
        public const string MenuAlternativeSelected = "menu_alternative_selected";
        public const string MenuPickupScheduled = "menu_pickup_scheduled";
        public const string MenuAvailabilityRefreshed = "menu_availability_refreshed";
        public const string MenuSearchStarted = "menu_search_started";
        public const string MenuSearchResultOpened = "menu_search_result_opened";
        public const string MenuSearchEmpty = "menu_search_empty";
        public const string MenuFilterApplied = "menu_filter_applied";
        public const string MenuFavoriteToggled = "menu_favorite_toggled";

        // Order
        public const string OrderCheckoutStarted = "order_checkout_started";
        public const string OrderSubmitSucceeded = "order_submit_succeeded";
        public const string OrderSubmitFailed = "order_submit_failed";
        public const string OrderSubmitReplayed = "order_submit_replayed";
        public const string OrderAttemptReconciled = "order_attempt_reconciled";
        public const string OrderWalletUnavailable = "order_wallet_unavailable";
        public const string OrderDetailsSaved = "order_details_saved";
        public const string OrderStatusViewed = "order_status_viewed";
        public const string OrderStatusUpdated = "order_status_updated";
        public const string OrderLinkOpened = "order_link_opened";
        public const string OrderSlotSelected = "order_slot_selected";
        public const string OrderSlotConflicted = "order_slot_conflicted";
        public const string OrderCalendarAdded = "order_calendar_added";
        public const string OrderHistoryViewed = "order_history_viewed";
        public const string OrderReceiptShared = "order_receipt_shared";
        public const string OrderReorderCompleted = "order_reorder_completed";
        public const string OrderCancelSucceeded = "order_cancel_succeeded";
        public const string OrderCancelRefused = "order_cancel_refused";
        public const string OrderNotificationOpened = "order_notification_opened";
        public const string OrderNotificationPrompted = "order_notification_prompted";
        public const string OrderNotificationDecided = "order_notification_decided";
        public const string OrderDeliveryQuoted = "order_delivery_quoted";

        // Stores
        public const string StoreSearchOpened = "store_search_opened";
        public const string StorePromptShown = "store_prompt_shown";
        public const string StoreLocationGranted = "store_location_granted";
        public const string StoreLocationDeclined = "store_location_declined";
        public const string StoreSearchSubmitted = "store_search_submitted";
        public const string StoreListExpanded = "store_list_expanded";
        public const string StoreSelectionCompleted = "store_selection_completed";
        public const string StoreSelectionBlocked = "store_selection_blocked";
        public const string StoreSwitchWarned = "store_switch_warned";
        public const string StoreSelectionInvalidated = "store_selection_invalidated";
        public const string StoreDetailViewed = "store_detail_viewed";
        public const string StoreDirectionsOpened = "store_directions_opened";
        public const string StoreCallStarted = "store_call_started";
        public const string StorePhoneCopied = "store_phone_copied";
        public const string StoreMapOpened = "store_map_opened";
        public const string StoreMarkerSelected = "store_marker_selected";
    }
}
