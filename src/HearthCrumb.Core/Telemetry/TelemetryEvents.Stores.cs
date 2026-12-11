namespace HearthCrumb.Telemetry;

/// <summary>Telemetry events for specs/003-stores (from contracts/ui-contract.md). No personal or payment data.</summary>
public static partial class TelemetryEvents
{
    /// <summary>SC-STORE-001, US-STORE-01/03. Properties: mode, caller (home/menu/checkout/other), hasPickupStore.</summary>
    public const string StoreSearchOpened = "store_search_opened";

    /// <summary>US-STORE-01 S2, FR-002. Properties: —.</summary>
    public const string StorePromptShown = "store_prompt_shown";

    /// <summary>US-STORE-01, SC-STORE-002. Properties: —.</summary>
    public const string StoreLocationGranted = "store_location_granted";

    /// <summary>SC-STORE-002. Properties: stage (preprompt/os/services_off).</summary>
    public const string StoreLocationDeclined = "store_location_declined";

    /// <summary>US-STORE-03, FR-003. Properties: queryKind (zip/city/name/unknown), outcome.</summary>
    public const string StoreSearchSubmitted = "store_search_submitted";

    /// <summary>US-STORE-03 S3. Properties: —.</summary>
    public const string StoreListExpanded = "store_list_expanded";

    /// <summary>SC-STORE-001, SC-STORE-002, US-STORE-02. Properties: storeId, elapsedMs since store_search_opened, locationDeclined, firstTime, via (list/map/detail).</summary>
    public const string StoreSelectionCompleted = "store_selection_completed";

    /// <summary>US-STORE-02 S4, FR-006. Properties: storeId, reason (not_accepting/inactive).</summary>
    public const string StoreSelectionBlocked = "store_selection_blocked";

    /// <summary>US-STORE-02 S3, FR-007. Properties: confirmed (bool, sent on resolve).</summary>
    public const string StoreSwitchWarned = "store_switch_warned";

    /// <summary>edge case. Properties: —.</summary>
    public const string StoreSelectionInvalidated = "store_selection_invalidated";

    /// <summary>US-STORE-04. Properties: storeId, hasSpecialHours.</summary>
    public const string StoreDetailViewed = "store_detail_viewed";

    /// <summary>US-STORE-04 S3, FR-009. Properties: target (android/ios/web).</summary>
    public const string StoreDirectionsOpened = "store_directions_opened";

    /// <summary>US-STORE-04 S4. Properties: storeId.</summary>
    public const string StoreCallStarted = "store_call_started";

    /// <summary>US-STORE-04 S4. Properties: storeId.</summary>
    public const string StorePhoneCopied = "store_phone_copied";

    /// <summary>US-STORE-05 S1. Properties: layout (toggle/side_by_side).</summary>
    public const string StoreMapOpened = "store_map_opened";

    /// <summary>US-STORE-05 S2. Properties: storeId.</summary>
    public const string StoreMarkerSelected = "store_marker_selected";
}
